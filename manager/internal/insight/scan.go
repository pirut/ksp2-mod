package insight

import (
	"bufio"
	"bytes"
	"encoding/json"
	"errors"
	"io"
	"io/fs"
	"os"
	"path/filepath"
	"regexp"
	"slices"
	"strconv"
	"strings"
)

type Report struct {
	Saves           int      `json:"saves"`
	FarboundSaves   int      `json:"farboundSaves"`
	SavesIncomplete bool     `json:"savesIncomplete"`
	Mods            []Mod    `json:"mods"`
	Evidence        Evidence `json:"evidence"`
	Warnings        []string `json:"warnings"`
}

// Mod describes a top-level GameData directory or a loose plugin. Path is
// relative to GameData. Treat names as local information in support exports.
type Mod struct {
	Name    string `json:"name"`
	Version string `json:"version"`
	Path    string `json:"path"`
	Stock   bool   `json:"stock"`
	DLLs    int    `json:"dlls"`
}

type scanner struct {
	Report
	root                     *os.Root
	entries                  int
	saveBytes, metadataBytes int64
	dlls                     map[string]bool
	systems                  bool
	pluginTime               int64
}

func (s *scanner) warn(message string) { s.Warnings = appendIssue(s.Warnings, message) }

// Scan is read-only. Use a validated local KSP root. Each walk has a separate
// budget so an extensive mod collection cannot suppress the save check.
func Scan(root string) Report {
	s := scanner{
		Report:    Report{Mods: []Mod{}, Warnings: []string{}, Evidence: Analyze(nil, false)},
		saveBytes: 64 << 20, metadataBytes: 8 << 20, dlls: make(map[string]bool),
	}
	info, err := os.Lstat(root)
	if err == nil && plain(info) && info.IsDir() {
		s.root, err = os.OpenRoot(root)
	}
	if err != nil || s.root == nil {
		s.warn("Could not read the selected game folder.")
		s.SavesIncomplete = true
		return s.Report
	}
	defer s.root.Close()
	s.entries = 20000
	s.scanSaves()
	if s.SavesIncomplete {
		s.warn("The save scan was incomplete. Check for links, unreadable files or very large saves.")
	}
	s.entries = 100000
	if !s.each("GameData", s.mod) {
		s.warn(inventoryWarning)
	}
	slices.SortFunc(s.Mods, func(a, b Mod) int {
		return strings.Compare(strings.ToLower(a.Path), strings.ToLower(b.Path))
	})
	s.scanLog()
	return s.Report
}

func plain(info fs.FileInfo) bool {
	return info.Mode()&fs.ModeSymlink == 0 && !reparse(info) && (info.IsDir() || info.Mode().IsRegular())
}

// Walk direct children in batches. No filepath.WalkDir or ReadDir(-1)
// because a directory can contain more entries than the scan budget.
func (s *scanner) each(path string, visit func(string, fs.FileInfo)) bool {
	info, err := s.root.Lstat(path)
	if err != nil || !plain(info) || !info.IsDir() || s.entries <= 0 {
		return false
	}
	dir, err := s.root.Open(path)
	if err != nil {
		return false
	}
	defer dir.Close()
	complete := true
	for {
		batch, err := dir.ReadDir(128)
		for _, entry := range batch {
			if s.entries <= 0 {
				return false
			}
			s.entries--
			info, err := entry.Info()
			if err != nil || !plain(info) {
				complete = false
				continue
			}
			visit(filepath.Join(path, entry.Name()), info)
		}
		if err != nil {
			return complete && err == io.EOF
		}
	}
}

func (s *scanner) scanLog() {
	info, err := s.root.Lstat("KSP.log")
	if errors.Is(err, fs.ErrNotExist) {
		return
	}
	if err == nil && plain(info) && info.Mode().IsRegular() {
		if f, err := s.root.Open("KSP.log"); err == nil {
			defer f.Close()
			s.Evidence = Analyze(f, s.systems)
			s.Evidence.LogTime = info.ModTime().Unix()
			if s.Evidence.OtherErrors > 0 {
				s.warn("KSP.log contains additional errors or exceptions. Check the original log locally.")
			}
			if s.pluginTime > s.Evidence.LogTime && s.Evidence.Version != "" {
				s.warn("The Farbound plugin is newer than KSP.log. Run diagnostics again.")
				if s.Evidence.State == "passed" {
					s.Evidence.State = "incomplete"
					s.Evidence.Summary = "The log predates the installed plugin."
					s.Evidence.Issues = appendIssue(s.Evidence.Issues, "Run diagnostics with the current plugin.")
				}
			}
			return
		}
	}
	s.Evidence.State = "incomplete"
	s.Evidence.Summary = "Could not read KSP.log."
	s.warn("KSP.log is unavailable or linked. Close KSP and rescan.")
}

var moduleDLL = regexp.MustCompile(`(?i)^ModuleManager(?:\.([0-9]+(?:\.[0-9]+){1,3}))?\.dll$`)

const inventoryWarning = "The GameData scan was incomplete. Check for links, inaccessible files or unusually large folders."

func (s *scanner) mod(path string, info fs.FileInfo) {
	name := info.Name()
	if !info.IsDir() && !strings.EqualFold(filepath.Ext(name), ".dll") {
		return
	}
	if len(s.Mods) >= 2048 {
		s.warn(inventoryWarning)
		return
	}
	mod := Mod{Path: name, Name: name}
	if info.IsDir() {
		mod.Stock = strings.EqualFold(name, "Squad") || strings.EqualFold(name, "SquadExpansion")
		s.inspectFolder(&mod, path, 0)
	} else {
		mod.Name = strings.TrimSuffix(name, filepath.Ext(name))
		if m := moduleDLL.FindStringSubmatch(name); m != nil {
			mod.Name = "ModuleManager"
			mod.Version = m[1]
		}
		s.plugin(&mod, name)
	}
	s.Mods = append(s.Mods, mod)
}

func (s *scanner) inspectFolder(mod *Mod, path string, depth int) {
	if depth >= 24 {
		s.warn(inventoryWarning)
		return
	}
	if strings.EqualFold(filepath.Base(path), "GameData") {
		s.warn("A nested GameData folder was found. Check the installation layout before launching.")
	}
	// A leftover Systems/Cache directory alone does not install worlds.
	isSystems := strings.EqualFold(filepath.ToSlash(path), "GameData/Farbound/Systems")
	if !s.each(path, func(child string, info fs.FileInfo) {
		if info.IsDir() {
			s.inspectFolder(mod, child, depth+1)
			return
		}
		name := info.Name()
		switch strings.ToLower(filepath.Ext(name)) {
		case ".cfg":
			if isSystems && (strings.EqualFold(name, "Oriven.cfg") || strings.EqualFold(name, "Caldris.cfg") || strings.EqualFold(name, "Longwave.cfg")) {
				s.systems = true
			}
		case ".dll":
			s.plugin(mod, name)
			if strings.EqualFold(filepath.ToSlash(child), "GameData/Farbound/Plugins/Farbound.dll") {
				s.pluginTime = info.ModTime().Unix()
			}
		case ".version":
			// A matching filename is authoritative over bundled libraries.
			matches := strings.EqualFold(strings.TrimSuffix(name, filepath.Ext(name)), mod.Name)
			if (depth == 0 && mod.Version == "") || matches {
				if v := s.modVersion(child, info.Size()); v != "" {
					mod.Version = v
				}
			}
		}
	}) {
		s.warn(inventoryWarning)
	}
}

func (s *scanner) plugin(mod *Mod, name string) {
	mod.DLLs++
	key := strings.ToLower(name)
	if moduleDLL.MatchString(name) {
		key = "modulemanager.dll"
	}
	if s.dlls[key] {
		switch key {
		case "modulemanager.dll":
			s.warn("Multiple ModuleManager DLLs found. Check which version should load.")
		case "farbound.dll":
			s.warn("More than one Farbound DLL was found in GameData.")
		default:
			s.warn("Duplicate DLL filenames were found in GameData. Check the installed plugins.")
		}
	}
	s.dlls[key] = true
	if key == "kerbalism.dll" {
		s.warn("Kerbalism disables Farbound’s stock science instrument patch.")
	}
	// Match the optional binary gravity guard in src/Worlds/BinaryMath.cs.
	for _, token := range []string{"principia", "ksp_plugin_adapter", "nbody", "sigmabinary", "sigma.binary", "lmpclient", "lmpcommon", "lunamultiplayer", "darkmultiplayer", "dmpclient"} {
		if strings.Contains(key, token) {
			s.warn("A gravity or multiplayer plugin may disable Farbound’s optional binary gravity mode.")
			break
		}
	}
}

func (s *scanner) modVersion(path string, size int64) string {
	if size <= 0 || size > 64<<10 || size > s.metadataBytes {
		return ""
	}
	s.metadataBytes -= size
	f, err := s.root.Open(path)
	if err != nil {
		return ""
	}
	defer f.Close()
	b, err := io.ReadAll(io.LimitReader(f, size))
	if err != nil {
		return ""
	}
	var data struct{ Version json.RawMessage }
	if json.Unmarshal(bytes.TrimPrefix(b, []byte("\uFEFF")), &data) != nil {
		return ""
	}
	var text string
	if json.Unmarshal(data.Version, &text) == nil && version.MatchString(text) {
		return text
	}
	var fields struct{ Major, Minor, Patch, Build *uint32 }
	if json.Unmarshal(data.Version, &fields) != nil || fields.Major == nil || fields.Minor == nil {
		return ""
	}
	chunks := []string{}
	for _, n := range []*uint32{fields.Major, fields.Minor, fields.Patch, fields.Build} {
		if n == nil {
			break
		}
		chunks = append(chunks, strconv.FormatUint(uint64(*n), 10))
	}
	return strings.Join(chunks, ".")
}

func (s *scanner) scanSaves() {
	if _, err := s.root.Lstat("saves"); errors.Is(err, fs.ErrNotExist) {
		return
	}
	if !s.each("saves", func(path string, info fs.FileInfo) {
		if !info.IsDir() || strings.EqualFold(info.Name(), "scenarios") || strings.EqualFold(info.Name(), "training") {
			return
		}
		var files []string
		collect := func(child string, file fs.FileInfo) {
			if !file.IsDir() && strings.EqualFold(filepath.Ext(child), ".sfs") {
				files = append(files, child)
				if strings.EqualFold(file.Name(), "persistent.sfs") {
					files[0], files[len(files)-1] = child, files[0]
				}
			}
		}
		if !s.each(path, func(child string, file fs.FileInfo) {
			if file.IsDir() && strings.EqualFold(file.Name(), "Backup") {
				if !s.each(child, collect) {
					s.SavesIncomplete = true
				}
			} else {
				collect(child, file)
			}
		}) {
			s.SavesIncomplete = true
		}
		if len(files) == 0 {
			return
		}
		s.Saves++
		for _, name := range files {
			if s.saveHasMod(name) {
				s.FarboundSaves++
				break
			}
		}
	}) {
		s.SavesIncomplete = true
	}
}

// Limit detection to game fields. A player can name a vessel or game
// "Farbound" without ever having installed the mod.
func (s *scanner) saveHasMod(path string) bool {
	if s.saveBytes <= 0 {
		s.SavesIncomplete = true
		return false
	}
	f, err := s.root.Open(path)
	if err != nil {
		s.SavesIncomplete = true
		return false
	}
	defer f.Close()
	input := &io.LimitedReader{R: f, N: s.saveBytes}
	defer func() { s.saveBytes = input.N }()
	lines := bufio.NewScanner(input)
	lines.Buffer(nil, 1<<20)
	for lines.Scan() {
		key, value, ok := bytes.Cut(lines.Bytes(), []byte("="))
		if !ok {
			continue
		}
		value = bytes.TrimSpace(value)
		switch string(bytes.TrimSpace(key)) {
		case "name":
			switch string(value) {
			case "FarboundExpeditionScenario", "FarboundAgencyScenario", "FarboundFlightDeck", "SettlementScenario", "YardScenario",
				"FarboundPlant", "FarboundPulseDrive", "FarboundFinish", "FarboundWing", "FarboundCentrifuge", "FarboundBay":
				return true
			}
			if slices.Contains(resources, string(value)) || slices.Contains(parts, string(value)) || slices.Contains(instruments, string(value)) || string(value) == "farboundLongwave" {
				return true
			}
		case "part":
			id, _, _ := bytes.Cut(value, []byte("_"))
			if string(id) == "farboundLongwave" || slices.Contains(parts, string(id)) || slices.Contains(instruments, string(id)) {
				return true
			}
		case "body", "landedAt", "referenceBody":
			if slices.Contains(worlds, string(value)) {
				return true
			}
		}
	}
	if lines.Err() != nil || input.N == 0 {
		s.SavesIncomplete = true
	}
	return false
}
