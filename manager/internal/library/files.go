// Package library manages clean copies of KSP and snapshots of entire save folders.
package library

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
	"strings"
	"time"

	"farbound.local/manager/internal/host"
)

type entry struct {
	Path     string `json:"path"`
	Dir      bool   `json:"dir,omitempty"`
	Size     int64  `json:"size,omitempty"`
	SHA      string `json:"sha256,omitempty"`
	Modified int64  `json:"modified,omitempty"`
}

type inventory struct {
	Files []entry `json:"files"`
	Size  int64   `json:"size"`
	Saves int     `json:"saves"`
}

func safeType(i fs.FileInfo) bool {
	return i.Mode()&fs.ModeSymlink == 0 && !reparse(i) && (i.IsDir() || i.Mode().IsRegular())
}

func vacant(p string) error {
	if _, err := os.Lstat(p); errors.Is(err, fs.ErrNotExist) {
		return nil
	} else if err != nil {
		return err
	}
	return fmt.Errorf("the destination already exists: %s", p)
}

// Select the runtime and stock content explicitly. Never copy an arbitrary DLL
// next to the executable, an old mod loader, a player's settings or save folders.
func keepStock(name string, dir bool) bool {
	name = strings.ToLower(name)
	top, rest, child := strings.Cut(name, "/")
	switch top {
	case "gamedata":
		if !child {
			return dir
		}
		group, _, below := strings.Cut(rest, "/")
		return (group == "squad" || group == "squadexpansion") && (dir || below)
	case "ksp_x64_data", "monobleedingedge", "ships", "internals", "resources", "ui", "sounds", "training", "tutorials", "missions":
		return child || dir
	case "ksp_x64.exe", "unityplayer.dll", "unitycrashhandler64.exe", "steam_api64.dll", "buildid64.txt", "buildid.txt", "readme.txt", "readme.rtf", "eula.txt", "license.txt", "steam_appid.txt":
		return !dir && !child
	}
	return false
}

func scan(root string, stock bool) (inventory, error) {
	var result inventory
	campaigns := make(map[string]struct{})
	r, err := os.OpenRoot(root)
	if err != nil {
		return result, err
	}
	defer r.Close()
	err = fs.WalkDir(r.FS(), ".", func(name string, d fs.DirEntry, err error) error {
		if err != nil {
			return err
		}
		if name == "." {
			return nil
		}
		if stock && !keepStock(name, d.IsDir()) {
			if d.IsDir() {
				return fs.SkipDir
			}
			return nil
		}
		// Localize rejects device names, drive-relative paths and alternate data
		// streams on Windows. All destinations below come from this walk, never
		// untrusted paths supplied by a manifest.
		if _, err := filepath.Localize(name); err != nil || strings.ContainsAny(name, `\:`) {
			return fmt.Errorf("unsupported file name %q", name)
		}
		i, err := d.Info()
		if err != nil {
			return err
		}
		if !safeType(i) {
			return fmt.Errorf("linked or special file %s cannot be copied", name)
		}
		e := entry{Path: name, Dir: i.IsDir()}
		if !e.Dir {
			e.Size = i.Size()
			e.Modified = i.ModTime().UnixNano()
			if e.Size < 0 || result.Size+e.Size < 0 {
				return errors.New("The folder is too large to copy.")
			}
			result.Size += e.Size
			// Count each campaign just once, even when only a named save or
			// automatic backup survives. Match the manager's save inspection.
			if !stock && strings.EqualFold(path.Ext(name), ".sfs") {
				group, file, ok := strings.Cut(name, "/")
				dir := path.Dir(file)
				if ok && (dir == "." || strings.EqualFold(dir, "Backup")) &&
					!strings.EqualFold(group, "scenarios") && !strings.EqualFold(group, "training") {
					campaigns[group] = struct{}{}
				}
			}
		}
		result.Files = append(result.Files, e)
		return nil
	})
	result.Saves = len(campaigns)
	return result, err
}

// Stream files in bounded chunks. A large save or Unity resource should still
// move the progress bar. Throttle updates for thousands of small part files.
type meter struct {
	total, done, last int64
	notify            func(int64, int64)
}

func (m *meter) Write(p []byte) (int, error) {
	m.done += int64(len(p))
	if m.notify != nil && (m.done-m.last >= 524288 || m.done == m.total) {
		m.notify(m.done, m.total)
		m.last = m.done
	}
	return len(p), nil
}

func streamFile(src, dst *os.Root, e *entry, buf []byte, progress *meter, digest bool) error {
	local := filepath.FromSlash(e.Path)
	in, err := src.Open(local)
	if err != nil {
		return err
	}
	defer in.Close()
	same := func() bool {
		i, err := in.Stat()
		if err != nil || !safeType(i) || i.IsDir() || i.Size() != e.Size || i.ModTime().UnixNano() != e.Modified {
			return false
		}
		cur, err := src.Lstat(local)
		return err == nil && safeType(cur) && os.SameFile(i, cur)
	}
	if !same() {
		return fmt.Errorf("file changed during the operation: %s", e.Path)
	}
	var out *os.File
	writers := []io.Writer{progress}
	if dst != nil {
		out, err = dst.OpenFile(local, os.O_CREATE|os.O_EXCL|os.O_WRONLY, 0600)
		if err != nil {
			return err
		}
		writers = append(writers, out)
	}
	h := sha256.New()
	if digest {
		writers = append(writers, h)
	}
	n, err := io.CopyBuffer(io.MultiWriter(writers...), io.LimitReader(in, e.Size+1), buf)
	if out != nil {
		if closeErr := out.Close(); err == nil {
			err = closeErr
		}
	}
	if err != nil {
		return err
	}
	if n != e.Size || !same() {
		return fmt.Errorf("file changed during the operation: %s", e.Path)
	}
	if digest {
		e.SHA = hex.EncodeToString(h.Sum(nil))
	}
	return nil
}

// With no target this computes hashes without copying the current files.
// That lets restore archive the original directory by renaming it intact.
func (i inventory) stream(source, target string, progress *meter, digest bool) error {
	if err := host.ValidateFolder(source); err != nil {
		return err
	}
	src, err := os.OpenRoot(source)
	if err != nil {
		return err
	}
	defer src.Close()
	var dst *os.Root
	if target != "" {
		if err := host.ValidateFolder(target); err != nil {
			return err
		}
		dst, err = os.OpenRoot(target)
		if err != nil {
			return err
		}
		defer dst.Close()
	}
	buf := make([]byte, 512*1024)
	for j := range i.Files {
		e := &i.Files[j]
		if e.Dir {
			if dst != nil {
				if err := dst.Mkdir(filepath.FromSlash(e.Path), 0700); err != nil {
					return err
				}
			}
		} else {
			if err := streamFile(src, dst, e, buf, progress, digest); err != nil {
				return err
			}
			if dst != nil && digest {
				when := time.Unix(0, e.Modified)
				if err := os.Chtimes(filepath.Join(target, filepath.FromSlash(e.Path)), when, when); err != nil {
					return err
				}
			}
		}
	}
	return nil
}

// Clone creates a private KSP instance on the destination volume. It never
// shares writable game files through links or modifies an existing instance.
func Clone(source, destination string, progress func(done, total int64)) error {
	if _, err := host.Validate(source); err != nil {
		return err
	}
	parent, name := filepath.Split(strings.TrimRight(destination, "/\\"))
	if !filepath.IsLocal(name) || name == "." || strings.TrimSpace(name) == "" || strings.HasSuffix(name, ".") || strings.HasSuffix(name, " ") || strings.ContainsAny(name, `\:`) {
		return errors.New("Choose a new folder name.")
	}
	if err := host.ValidateFolder(parent); err != nil {
		return err
	}
	destination = filepath.Join(parent, name)
	if err := vacant(destination); err != nil {
		return err
	}
	srcInfo, err := os.Lstat(source)
	if err != nil {
		return err
	}
	for p := parent; ; p = filepath.Dir(p) {
		info, e := os.Lstat(p)
		if e != nil {
			return e
		}
		if os.SameFile(info, srcInfo) {
			return errors.New("Choose a destination outside the original game.")
		}
		if filepath.Dir(p) == p {
			break
		}
	}
	list, err := scan(source, true)
	if err != nil {
		return err
	}
	temp, err := os.MkdirTemp(parent, ".farbound-clone-")
	if err != nil {
		return err
	}
	defer os.RemoveAll(temp)
	if progress != nil {
		progress(0, list.Size)
	}
	if err = list.stream(source, temp, &meter{total: list.Size, notify: progress}, false); err != nil {
		return err
	}
	if err = os.Mkdir(filepath.Join(temp, "saves"), 0700); err != nil {
		return err
	}
	if _, err = host.Validate(temp); err != nil {
		return err
	}
	if err := vacant(destination); err != nil {
		return err
	}
	return os.Rename(temp, destination)
}
