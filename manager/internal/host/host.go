// Package host provides the local KSP installation checks and Windows shell
// integration. Merely discovering or validating an installation is read-only.
package host

import (
	"errors"
	"fmt"
	"io"
	"io/fs"
	"net/url"
	"os"
	"path/filepath"
	"regexp"
	"runtime"
	"strconv"
	"strings"
)

const gameExecutable = "KSP_x64.exe"
const supported = "1.12.5"

// Reject share and device namespaces before querying a candidate filesystem.
// A Steam library on another local drive is fine.
func localPath(path string) bool {
	if !filepath.IsAbs(path) || strings.IndexByte(path, 0) >= 0 {
		return false
	}
	if runtime.GOOS == "windows" {
		vol := filepath.VolumeName(path)
		if len(vol) != 2 || vol[1] != ':' || strings.Contains(path[2:], ":") {
			return false
		}
		for _, part := range strings.FieldsFunc(path[2:], func(c rune) bool { return c == '/' || c == '\\' }) {
			if strings.HasSuffix(part, " ") || strings.HasSuffix(part, ".") || !filepath.IsLocal(part) {
				return false
			}
		}
	}
	for _, part := range strings.Split(filepath.ToSlash(path), "/") {
		if part == ".." {
			return false
		}
	}
	return true
}

func plainItem(path string, directory bool) error {
	info, err := os.Lstat(path)
	if err != nil {
		return err
	}
	if info.Mode()&os.ModeSymlink != 0 || reparsePoint(info) {
		return errors.New("linked or redirected paths are unsupported")
	}
	if (directory && !info.IsDir()) || (!directory && !info.Mode().IsRegular()) {
		return errors.New("expected a regular file or folder")
	}
	return nil
}

// ValidateFolder checks each ancestor from the volume down so a link cannot forward inspection
// to an unrelated location. Keep the macOS system temp aliases usable in tests.
func ValidateFolder(path string) error {
	if !localPath(path) || !localDrive(path) {
		return errors.New("Choose an absolute folder on a local drive.")
	}
	path = filepath.Clean(path)
	dir := filepath.VolumeName(path) + string(os.PathSeparator)
	for _, part := range strings.Split(strings.TrimPrefix(path, dir), string(os.PathSeparator)) {
		dir = filepath.Join(dir, part)
		if runtime.GOOS == "darwin" && (dir == "/var" || dir == "/tmp") {
			if target, err := os.Readlink(dir); err == nil && filepath.Clean(filepath.Join("/", target)) == "/private"+dir {
				dir = "/private" + dir
			}
		}
		if err := plainItem(dir, true); err != nil {
			return err
		}
	}
	return nil
}

// Validate returns an empty version if the installation has all required files
// but lacks identifiable version metadata. Callers can show this distinction.
func Validate(root string) (string, error) {
	if err := ValidateFolder(root); err != nil {
		return "", fmt.Errorf("Cannot use that game folder. %w", err)
	}
	for _, rel := range []string{gameExecutable, "GameData", "GameData/Squad", "KSP_x64_Data", "KSP_x64_Data/Managed", "KSP_x64_Data/Managed/Assembly-CSharp.dll"} {
		dir := rel != gameExecutable && !strings.HasSuffix(rel, ".dll")
		if err := plainItem(filepath.Join(root, rel), dir); err != nil {
			return "", fmt.Errorf("Select the KSP folder containing %s. Check %s (%w).", gameExecutable, rel, err)
		}
	}
	return detectVersion(root)
}

func textPrefix(name string, limit int64) (string, error) {
	if err := plainItem(name, false); err != nil {
		if errors.Is(err, fs.ErrNotExist) {
			return "", nil
		}
		return "", err
	}
	f, err := os.Open(name)
	if err != nil {
		return "", err
	}
	defer f.Close()
	data, err := io.ReadAll(io.LimitReader(f, limit))
	if err != nil {
		return "", err
	}
	return strings.TrimPrefix(string(data), "\uFEFF"), nil
}

var (
	buildLine  = regexp.MustCompile("(?im)^[ \t]*build[ \t]*id[ \t]*=[ \t]*([0-9]+)\\b")
	readmeLine = regexp.MustCompile("(?im)^[ \t]*version[ \t:=]+([0-9]+\\.[0-9]+\\.[0-9]+)\\b")
)

func detectVersion(root string) (string, error) {
	// KSP build numbers, distinct from Steam depot IDs. The 64-bit marker
	// takes priority over legacy files retained after an in-place upgrade.
	// See https://github.com/KSP-CKAN/CKAN-meta/blob/master/builds.json.
	for _, name := range []string{"buildID64.txt", "buildID.txt"} {
		data, err := textPrefix(filepath.Join(root, name), 64<<10)
		if err != nil {
			return "", fmt.Errorf("Cannot read %s (%w).", name, err)
		}
		if m := buildLine.FindStringSubmatch(data); m != nil {
			id, err := strconv.Atoi(m[1])
			if err != nil || id <= 0 {
				continue
			}
			if id == 3190 {
				return supported, nil
			}
			if id < 3190 {
				return "", fmt.Errorf("Found older KSP build %d. Farbound requires KSP %s.", id, supported)
			}
			// A future build number does not establish an exact version.
			// Do not trust an older 32-bit marker in the same folder.
			break
		}
	}
	readme, err := textPrefix(filepath.Join(root, "readme.txt"), 64<<10)
	if err != nil {
		return "", fmt.Errorf("Cannot read readme.txt (%w).", err)
	}
	if m := readmeLine.FindStringSubmatch(readme); m != nil {
		if m[1] != supported {
			return m[1], fmt.Errorf("Found KSP %s. Farbound requires KSP %s.", m[1], supported)
		}
		return supported, nil
	}
	return "", nil
}

// Only allow the manager's own ephemeral loopback origin to reach the shell.
// The URL may carry a per-process capability in its fragment.
func validUI(raw string) bool {
	u, err := url.Parse(raw)
	if err != nil || u.Scheme != "http" || u.User != nil || (u.Hostname() != "127.0.0.1" && u.Hostname() != "localhost" && u.Hostname() != "::1") || strings.ContainsAny(raw, "\\\"\r\n\t ") {
		return false
	}
	port, err := strconv.Atoi(u.Port())
	return err == nil && port > 0 && port <= 65535
}

func launchArgs(smoke bool) []string {
	if smoke {
		return []string{"-farbound-smoke"}
	}
	return nil
}
