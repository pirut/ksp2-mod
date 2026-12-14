package main

import (
	"encoding/json"
	"errors"
	"fmt"
	"os"
	"path/filepath"
	"strings"
	"time"

	"farbound.local/manager/internal/host"
)

type profile struct {
	ID         string    `json:"id"`
	Name       string    `json:"name"`
	Root       string    `json:"root"`
	Edition    string    `json:"edition"`
	Clouds     bool      `json:"clouds"`
	Updated    time.Time `json:"updated"`
	Milestones int       `json:"milestones"`
}
type settings struct {
	Profiles []profile `json:"profiles"`
	Active   string    `json:"active"`
}

func readSettings(path string) (settings, error) {
	var cfg settings
	data, err := os.ReadFile(path)
	if os.IsNotExist(err) {
		return cfg, nil
	}
	if err != nil {
		return cfg, err
	}
	if err = json.Unmarshal(data, &cfg); err != nil {
		return cfg, fmt.Errorf("Could not read the local profile list. Your installations are unchanged. %w", err)
	}
	return cfg, nil
}

func (s *server) save(next settings) error {
	parent := filepath.Dir(s.file)
	if err := os.MkdirAll(parent, 0700); err != nil {
		return err
	}
	f, err := os.CreateTemp(parent, ".profiles-*.tmp")
	if err != nil {
		return err
	}
	defer os.Remove(f.Name())
	enc := json.NewEncoder(f)
	enc.SetIndent("", "  ")
	err = enc.Encode(next)
	if err == nil {
		err = f.Sync()
	}
	closeErr := f.Close()
	if err == nil {
		err = closeErr
	}
	if err != nil {
		return err
	}
	if err = os.Rename(f.Name(), s.file); err != nil {
		return err
	}
	s.config = next
	return nil
}

func (c settings) clone() settings {
	return settings{Profiles: append([]profile{}, c.Profiles...), Active: c.Active}
}

func (c settings) find(id string) *profile {
	for i := range c.Profiles {
		if id != "" && c.Profiles[i].ID == id {
			return &c.Profiles[i]
		}
	}
	return nil
}

func validName(name string) bool {
	if name == "" || len([]rune(name)) > 48 || strings.Trim(name, ". ") != name ||
		strings.ContainsAny(name, "/\\:*?\"<>|") || !filepath.IsLocal(name) {
		return false
	}
	return strings.IndexFunc(name, func(c rune) bool { return c < 32 || c == 127 }) < 0
}

func (s *server) connect(root, name, edition string, clouds bool) error {
	root = filepath.Clean(strings.TrimSpace(root))
	if _, err := host.Validate(root); err != nil {
		return err
	}
	next := s.config.clone()
	for _, p := range next.Profiles {
		if strings.EqualFold(root, p.Root) {
			next.Active = p.ID
			return s.save(next)
		}
	}
	if name == "" {
		name = filepath.Base(root)
	}
	if !validName(name) {
		return errors.New("Use a short profile name without path separators or reserved characters.")
	}
	status, err := s.engine.Inspect(root)
	if err != nil {
		return err
	}
	if status.Installed && validEdition(status.Variant) {
		edition = status.Variant
	}
	if !validEdition(edition) {
		edition = "full"
	}
	p := profile{ID: newID()[:16], Name: name, Root: root, Edition: edition, Clouds: (status.Weather || (!status.Installed && clouds)) && edition == "full"}
	next.Profiles = append(next.Profiles, p)
	next.Active = p.ID
	return s.save(next)
}

func validEdition(v string) bool { return v == "core" || v == "full" }

func (s *server) change(c command) error {
	next := s.config.clone()
	p := next.find(c.ID)
	if p == nil {
		return errors.New("Choose a connected installation first.")
	}
	switch c.Action {
	case "select":
		next.Active = p.ID
	case "forget":
		for i, v := range next.Profiles {
			if v.ID != c.ID {
				continue
			}
			next.Profiles = append(next.Profiles[:i], next.Profiles[i+1:]...)
			if next.Active == c.ID {
				next.Active = ""
				if len(next.Profiles) > 0 {
					next.Active = next.Profiles[0].ID
				}
			}
			break
		}
	case "rename":
		if !validName(c.Name) {
			return errors.New("Enter a valid name up to 48 characters.")
		}
		p.Name = c.Name
	case "guide":
		if c.Milestones < 0 || c.Milestones > 65535 {
			return errors.New("Invalid checklist.")
		}
		p.Milestones = c.Milestones
	case "configure":
		if !validEdition(c.Edition) || (c.Edition == "core" && c.Clouds) {
			return errors.New("Choose a supported edition and cloud setting.")
		}
		p.Edition, p.Clouds = c.Edition, c.Clouds
	}
	return s.save(next)
}
