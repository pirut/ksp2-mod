package addons

import (
	"encoding/json"
	"errors"
	"fmt"
	"io"
	"io/fs"
	"os"
	"path/filepath"
	"regexp"
	"strconv"
	"strings"
)

var (
	moduleDLL      = regexp.MustCompile(`(?i)^ModuleManager((?:\.[0-9]+)*)\.dll$`)
	numericVersion = regexp.MustCompile(`^[0-9]{1,8}(?:\.[0-9]{1,8}){1,3}$`)
)

func checkSelection(variant string, weather bool) error {
	if variant != "full" && variant != "core" {
		return errors.New("Choose Core or Full.")
	}
	if variant == "core" && weather {
		return errors.New("Cloud layers require Full.")
	}
	return nil
}

type inventory struct {
	managed  bool
	top      map[string]bool
	dlls     map[string][]string
	versions map[string]string
}

// Discover nested copies too. A repacked mod with its own plugin may otherwise
// leave KSP loading two versions after a seemingly safe installation.
func inspect(root string) (inventory, error) {
	in := inventory{top: map[string]bool{}, dlls: map[string][]string{}, versions: map[string]string{}}
	if !filepath.IsAbs(root) {
		return in, errors.New("Select a local KSP folder.")
	}
	data := filepath.Join(root, "GameData")
	for _, dir := range []string{root, data} {
		info, err := os.Lstat(dir)
		if err != nil {
			return in, err
		}
		if !info.IsDir() || linked(info) {
			return in, errors.New("Game folders must be ordinary local directories.")
		}
	}
	entries, err := os.ReadDir(root)
	if err != nil {
		return in, err
	}
	for _, entry := range entries {
		if strings.EqualFold(entry.Name(), "CKAN") {
			in.managed = true
		}
	}
	err = filepath.WalkDir(data, func(name string, d fs.DirEntry, err error) error {
		if err != nil {
			return err
		}
		if name == data {
			return nil
		}
		rel, err := filepath.Rel(data, name)
		if err != nil {
			return err
		}
		rel = filepath.ToSlash(rel)
		key := strings.ToLower(d.Name())
		if d.Type()&fs.ModeSymlink != 0 {
			return fmt.Errorf("Cannot check a linked GameData item (%s).", rel)
		}
		if rel == d.Name() {
			in.top[key] = true
		}
		if !d.IsDir() && !strings.HasSuffix(key, ".dll") && !strings.HasSuffix(key, ".version") {
			return nil
		}
		info, err := d.Info()
		if err != nil {
			return err
		}
		if linked(info) {
			return fmt.Errorf("Cannot check a linked GameData item (%s).", rel)
		}
		if d.IsDir() {
			if key == "plugindata" {
				return fs.SkipDir
			}
			return nil
		}
		if !info.Mode().IsRegular() {
			return fmt.Errorf("Cannot check the file %s.", rel)
		}
		if strings.HasSuffix(key, ".dll") {
			if moduleDLL.MatchString(key) {
				key = "modulemanager.dll"
			}
			in.dlls[key] = append(in.dlls[key], rel)
		} else {
			in.versions[strings.ToLower(rel)] = name
		}
		return nil
	})
	return in, err
}

func readVersion(name string) (version, title string) {
	f, err := os.Open(name)
	if err != nil {
		return "", ""
	}
	defer f.Close()
	body, err := io.ReadAll(io.LimitReader(f, 64<<10))
	if err != nil {
		return "", ""
	}
	var avc struct {
		Name    string
		Version json.RawMessage
	}
	if json.Unmarshal([]byte(strings.TrimPrefix(string(body), "\ufeff")), &avc) != nil {
		return "", ""
	}
	if json.Unmarshal(avc.Version, &version) != nil {
		var parts struct{ Major, Minor, Patch, Build int }
		if json.Unmarshal(avc.Version, &parts) == nil && parts.Major > 0 {
			version = fmt.Sprintf("%d.%d.%d.%d", parts.Major, parts.Minor, parts.Patch, parts.Build)
		}
	}
	if !numericVersion.MatchString(version) {
		version = ""
	}
	return version, avc.Name
}

func below(version, minimum string) bool {
	if !numericVersion.MatchString(version) || minimum == "" {
		return false
	}
	tuple := func(s string) (v [4]int) {
		for i, part := range strings.Split(s, ".") {
			v[i], _ = strconv.Atoi(part)
		}
		return
	}
	a, b := tuple(version), tuple(minimum)
	for i := range a {
		if a[i] != b[i] {
			return a[i] < b[i]
		}
	}
	return false
}

func (row *Addon) conflict(note string) {
	row.State = "conflict"
	row.CanInstall = false
	row.Note = note
}

func (in inventory) check(root, variant string, p release, row *Addon) {
	target := strings.ToLower(p.target)
	key := strings.ToLower(p.dll)
	if p.id == "ModuleManager" {
		key = "modulemanager.dll"
	}
	if p.id == "EnvironmentalVisualEnhancements" && (in.top["stockvolumetricclouds"] || in.top["environmentalvisualenhancements-lr"]) {
		row.conflict("Another cloud pack is present. Leave cloud layers off or use a separate game copy.")
		return
	}
	hits := in.dlls[key]
	switch {
	case len(hits) > 1:
		row.conflict("Multiple plugin copies detected. Keep one compatible copy in GameData.")
		return
	case len(hits) == 0:
		if in.top[target] {
			row.conflict("The existing " + p.target + " entry is missing " + p.dll + ". Repair it manually.")
		} else if p.download == "" {
			row.Note = "Optional multiplayer client. Install with Harmony 2 and match the server version."
		} else if in.managed {
			row.Note = "CKAN manages this game. Install with CKAN."
		} else if row.Required {
			row.CanInstall = true
			row.Note = "Available from the project release."
		} else if p.id == "EnvironmentalVisualEnhancements" {
			row.Note = "Optional with Full. Enable cloud layers to include EVE Redux."
		} else {
			row.Note = "Included in the dependency check for Full."
		}
		return
	}
	file := hits[0]
	info, err := os.Lstat(filepath.Join(root, "GameData", filepath.FromSlash(file)))
	if err != nil || linked(info) || !info.Mode().IsRegular() || info.Size() == 0 {
		row.conflict("The plugin at " + file + " is empty or unreadable. Repair the existing copy.")
		return
	}
	if p.id == "ModuleManager" {
		match := moduleDLL.FindStringSubmatch(file)
		if match == nil {
			row.conflict("Move the existing ModuleManager DLL to the top of GameData.")
			return
		}
		row.Detected = strings.TrimPrefix(match[1], ".")
	} else {
		folder, _, nested := strings.Cut(file, "/")
		if !nested || !strings.EqualFold(folder, p.target) {
			row.conflict("An existing plugin at " + file + " is outside " + p.target + ". Check it before installing.")
			return
		}
		for _, prefix := range []string{target + "/", target + "/plugins/"} {
			if meta, ok := in.versions[prefix+strings.ToLower(p.metadata)]; ok {
				var title string
				row.Detected, title = readVersion(meta)
				if p.id == "EnvironmentalVisualEnhancements" && title != "" && !strings.Contains(strings.ToLower(title), "redux") {
					row.conflict("Existing EVE metadata does not identify Redux. Check the cloud plugin.")
					return
				}
				break
			}
		}
	}
	minimum := p.minimum
	if p.id == "ModuleManager" && variant == "core" {
		minimum = ""
	}
	if below(row.Detected, minimum) {
		row.conflict("Found " + row.Detected + ". Install " + minimum + " or newer with your existing mod manager.")
		return
	}
	row.State = "ready"
	row.Note = "Found " + file + "."
	if row.Detected == "" {
		row.Note += " Version unverified."
	}
}

// Scan is read-only. With no root selected it returns a non-installable catalog.
func Scan(root, variant string, weather bool) []Addon {
	return scan(root, variant, weather, catalog)
}

func scan(root, variant string, weather bool, pins []release) []Addon {
	variant = strings.ToLower(variant)
	var in inventory
	err := checkSelection(variant, weather)
	if root != "" && err == nil {
		in, err = inspect(root)
	}
	rows := make([]Addon, len(pins))
	for i, p := range pins {
		row := Addon{ID: p.id, Name: p.name, Version: p.version, Target: p.target, URL: p.page, DownloadBytes: p.size, State: "missing", Required: p.needed(variant, weather)}
		switch {
		case err != nil:
			row.conflict(err.Error())
		case root == "":
			row.Note = "Select a KSP folder to check this plugin."
		default:
			in.check(root, variant, p, &row)
		}
		rows[i] = row
	}
	return rows
}
