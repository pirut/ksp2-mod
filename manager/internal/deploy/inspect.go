package deploy

import (
	"crypto/sha256"
	"encoding/hex"
	"errors"
	"fmt"
	"io"
	"io/fs"
	"os"
	"path"
	"path/filepath"
	"regexp"
	"sort"
	"strings"
	"sync"
	"time"
)

type Status struct {
	Installed      bool     `json:"installed"`
	Variant        string   `json:"variant"`
	Version        string   `json:"version"`
	Weather        bool     `json:"weather"`
	Verified       bool     `json:"verified"`
	Changed        []string `json:"changed"`
	Backup         bool     `json:"backup"`
	BackupVariant  string   `json:"backupVariant"`
	BackupVersion  string   `json:"backupVersion"`
	BackupWeather  bool     `json:"backupWeather"`
	BackupVerified bool     `json:"backupVerified"`
	BackupCount    int      `json:"backupCount"`
	BackupCreated  string   `json:"backupCreated"`
}

const backupFormat = "20060102T150405.000000000Z"

var operations sync.Mutex

type paths struct{ target, store, backups string }

func layout(root string) (paths, error) {
	if root == "" {
		return paths{}, errors.New("select a game directory")
	}
	root = filepath.Clean(root)
	game := filepath.Join(root, "GameData")
	for _, dir := range []string{root, game} {
		if err := checkDirectory(dir); err != nil {
			return paths{}, err
		}
	}
	manager := filepath.Join(root, "FarboundManager")
	p := paths{filepath.Join(game, "Farbound"), manager, filepath.Join(manager, "Backups")}
	for _, dir := range []string{p.store, p.backups, p.target} {
		if err := checkDirectory(dir); err != nil && !os.IsNotExist(err) {
			return paths{}, err
		}
	}
	return p, nil
}

func checkDirectory(dir string) error {
	info, err := os.Lstat(dir)
	if err != nil {
		return err
	}
	if !info.IsDir() || isLink(info) {
		return fmt.Errorf("expected an ordinary directory at %s", dir)
	}
	return nil
}

func readFile(name string, initial fs.FileInfo, maxMemory int64) (string, []byte, error) {
	if isLink(initial) || !initial.Mode().IsRegular() {
		return "", nil, fmt.Errorf("links and special files are unsupported at %s", name)
	}
	f, err := os.Open(name)
	if err != nil {
		return "", nil, err
	}
	defer f.Close()
	actual, err := f.Stat()
	if err != nil || !os.SameFile(initial, actual) {
		return "", nil, fmt.Errorf("file changed while opening %s", name)
	}
	h := sha256.New()
	var data []byte
	var n int64
	if maxMemory > 0 && initial.Size() <= maxMemory {
		data, err = io.ReadAll(io.LimitReader(f, maxMemory+1))
		n = int64(len(data))
		h.Write(data)
	} else {
		n, err = io.Copy(h, f)
	}
	if err != nil {
		return "", nil, err
	}
	final, err := f.Stat()
	if err != nil || initial.Size() != n || final.Size() != n || !final.ModTime().Equal(initial.ModTime()) {
		return "", nil, fmt.Errorf("file changed while reading %s", name)
	}
	return hex.EncodeToString(h.Sum(nil)), data, nil
}

type inspection struct {
	Status
	digest       string
	recognizable bool
}

var cache = regexp.MustCompile("^Systems/Cache/[A-Za-z0-9_-]+[.]bin$")

func (e *Engine) terrainCache(name string) bool {
	if !cache.MatchString(name) {
		return false
	}
	body := strings.TrimSuffix(path.Base(name), ".bin")
	_, known := e.full["Systems/PluginData/"+body+"_Color.png"]
	return known || body == "Oriven" || body == "Caldris"
}

func (e *Engine) inspectDirectory(dir string) (inspection, error) {
	s := inspection{Status: Status{Changed: []string{}}}
	if err := checkDirectory(dir); err != nil {
		if os.IsNotExist(err) {
			return s, nil
		}
		return s, err
	}
	s.Installed = true
	found := map[string]string{}
	fingerprint := sha256.New()
	systems := false
	// WalkDir does not follow symlinks. Lstat independently checks NTFS junctions
	// and other reparse points before any recursion or read of their contents.
	err := filepath.WalkDir(dir, func(name string, de fs.DirEntry, err error) error {
		if err != nil {
			return err
		}
		rel, err := filepath.Rel(dir, name)
		if err != nil {
			return err
		}
		rel = filepath.ToSlash(rel)
		info, err := os.Lstat(name)
		if err != nil {
			return err
		}
		if isLink(info) {
			return fmt.Errorf("linked file or directory cannot be managed: %s", rel)
		}
		if strings.EqualFold(rel, "Systems") {
			systems = true
		}
		if strings.EqualFold(rel, "Systems/Weather") {
			s.Weather = true
		}
		if info.IsDir() {
			fmt.Fprintf(fingerprint, "D%q\n", rel)
			return nil
		}
		var limit int64
		if rel == plugin {
			limit = maxFileBytes
		}
		digest, data, err := readFile(name, info, limit)
		if err != nil {
			return err
		}
		if rel == plugin {
			s.Version = e.version
			if digest != e.core[plugin].digest {
				s.Version = versionOf(data)
			}
		}
		found[rel] = digest
		fmt.Fprintf(fingerprint, "F%q:%s\n", rel, digest)
		return nil
	})
	if err != nil {
		return s, err
	}
	s.digest = hex.EncodeToString(fingerprint.Sum(nil))
	s.recognizable = len(found) == 0 || found[plugin] != "" || found[parts] != "" || found["Systems/Oriven.cfg"] != ""
	if !s.recognizable {
		for name, hash := range found {
			if hash == e.full[name].digest {
				s.recognizable = true
				break
			}
		}
	}
	switch {
	case systems:
		s.Variant = "full"
	case s.recognizable && len(found) > 0:
		s.Variant = "core"
	default:
		s.Variant = "unknown"
	}
	expected := e.files(s.Variant, s.Weather)
	for name, entry := range expected {
		if found[name] != entry.digest {
			s.Changed = append(s.Changed, name)
		}
	}
	for name := range found {
		if _, ok := expected[name]; ok {
			continue
		}
		// Kopernicus builds these after a successful first load.
		if systems && e.terrainCache(name) {
			continue
		}
		s.Changed = append(s.Changed, name)
	}
	sort.Strings(s.Changed)
	s.Verified = expected != nil && len(s.Changed) == 0
	return s, nil
}

type archive struct {
	base    string
	created time.Time
}

func (a archive) payload() string  { return filepath.Join(a.base, "Farbound") }
func (a archive) checksum() string { return filepath.Join(a.base, "tree.sha256") }

// A timestamped receipt is prepared before the old tree moves. Only folders
// containing both are finished backups. No paths come from receipt contents.
func (p paths) latest() (archive, int, error) {
	items, err := os.ReadDir(p.backups)
	if os.IsNotExist(err) {
		return archive{}, 0, nil
	}
	if err != nil {
		return archive{}, 0, err
	}
	var last archive
	count := 0
	for _, item := range items {
		when, err := time.Parse(backupFormat, item.Name())
		if err != nil || item.Name() != when.Format(backupFormat) {
			continue
		}
		a := archive{filepath.Join(p.backups, item.Name()), when}
		if err := checkDirectory(a.base); err != nil {
			return archive{}, 0, err
		}
		if err := checkDirectory(a.payload()); err != nil {
			if os.IsNotExist(err) {
				continue
			}
			return archive{}, 0, err
		}
		count++
		last = a
	}
	return last, count, nil
}

func (e *Engine) inspectBackup(a archive) (inspection, bool, error) {
	b, err := e.inspectDirectory(a.payload())
	if err != nil || !b.Installed {
		return b, false, err
	}
	f, err := os.Lstat(a.checksum())
	if os.IsNotExist(err) {
		return b, false, nil
	}
	if err != nil {
		return b, false, err
	}
	if f.Size() != 64 {
		return b, false, nil
	}
	_, text, err := readFile(a.checksum(), f, 64)
	return b, b.recognizable && string(text) == b.digest, err
}

// Inspect is read-only, including after an interrupted operation.
func (e *Engine) Inspect(root string) (Status, error) {
	operations.Lock()
	defer operations.Unlock()
	p, err := layout(root)
	if err != nil {
		return Status{}, err
	}
	active, err := e.inspectDirectory(p.target)
	if err != nil {
		return Status{}, err
	}
	last, count, err := p.latest()
	if err != nil || count == 0 {
		return active.Status, err
	}
	backup, valid, err := e.inspectBackup(last)
	if err != nil {
		return active.Status, err
	}
	s := active.Status
	s.Backup = true
	s.BackupCount = count
	s.BackupCreated = last.created.Format(time.RFC3339Nano)
	s.BackupVariant = backup.Variant
	s.BackupWeather = backup.Weather
	s.BackupVersion = backup.Version
	s.BackupVerified = valid
	return s, nil
}
