package host

import (
	"path/filepath"
	"regexp"
	"strings"
)

// Read only the string pairs needed from Steam's KeyValues files. A library
// is either a numbered string (older Steam) or a "path" inside a numbered
// record. Sizes, app IDs and timestamps cannot qualify as absolute paths.
var (
	libraryLine = regexp.MustCompile("(?im)^[ \\t]*\"(?:path|[0-9]+)\"[ \\t]+\"([^\"\\r\\n]+)\"")
	installLine = regexp.MustCompile("(?im)^[ \\t]*\"installdir\"[ \\t]+\"([^\"\\r\\n]+)\"")
)

const steamGame = "Kerbal Space Program"

func findGames(steamRoots, standalone []string) []string {
	seen := map[string]bool{}
	games := []string{}
	addGame := func(path string) {
		key := strings.ToLower(filepath.Clean(path))
		if !seen[key] && localPath(path) {
			seen[key] = true
			if _, err := Validate(path); err == nil {
				games = append(games, filepath.Clean(path))
			}
		}
	}
	checked := map[string]bool{}
	addLibrary := func(dir string) {
		if !localPath(dir) {
			return
		}
		apps := filepath.Join(dir, "steamapps")
		key := strings.ToLower(apps)
		if checked[key] || len(checked) >= 64 {
			return
		}
		checked[key] = true
		if ValidateFolder(apps) != nil {
			return
		}
		data, _ := textPrefix(filepath.Join(apps, "appmanifest_220200.acf"), 1<<20)
		if item := installLine.FindStringSubmatch(data); item != nil {
			name := item[1]
			if filepath.IsLocal(name) && name != "." && !strings.ContainsAny(name, "/\\:") {
				addGame(filepath.Join(apps, "common", name))
			}
		}
		addGame(filepath.Join(apps, "common", steamGame))
	}
	for _, root := range steamRoots {
		if !localPath(root) {
			continue
		}
		addLibrary(root)
		for _, subdir := range []string{"steamapps", "config"} {
			dir := filepath.Join(root, subdir)
			if ValidateFolder(dir) != nil {
				continue
			}
			data, _ := textPrefix(filepath.Join(dir, "libraryfolders.vdf"), 1<<20)
			for _, pair := range libraryLine.FindAllStringSubmatch(data, -1) {
				addLibrary(strings.ReplaceAll(pair[1], "\\\\", "\\"))
			}
		}
	}
	for _, game := range standalone {
		addGame(game)
	}
	return games
}
