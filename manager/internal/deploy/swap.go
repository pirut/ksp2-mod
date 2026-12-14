package deploy

import (
	"errors"
	"fmt"
	"io/fs"
	"os"
	"path"
	"path/filepath"
	"strings"
	"time"
)

func ensureDirectory(path string) error {
	if err := os.Mkdir(path, 0755); err != nil && !os.IsExist(err) {
		return err
	}
	return checkDirectory(path)
}

func writeNew(root *os.Root, name string, data []byte) error {
	f, err := root.OpenFile(name, os.O_WRONLY|os.O_CREATE|os.O_EXCL, 0644)
	if err != nil {
		return err
	}
	if _, err = f.Write(data); err == nil {
		err = f.Sync()
	}
	closeErr := f.Close()
	if err != nil {
		return err
	}
	return closeErr
}

// All copying and validation happens outside GameData on the same volume.
// The only writes to GameData itself are renames of the Farbound directory.
func (e *Engine) stage(base, variant string, weather bool) (string, error) {
	files := e.files(variant, weather)
	if files == nil {
		return "", errors.New("choose Core or Full, with clouds only for Full")
	}
	dir, err := os.MkdirTemp(base, "Stage-")
	if err != nil {
		return "", err
	}
	ok := false
	defer func() {
		if !ok {
			_ = os.RemoveAll(dir)
		}
	}()
	root, err := os.OpenRoot(dir)
	if err != nil {
		return "", err
	}
	defer root.Close()
	for name, item := range files {
		var subdir string
		for _, part := range strings.Split(path.Dir(name), "/") {
			subdir = filepath.Join(subdir, part)
			if err := root.Mkdir(subdir, 0755); err != nil && !os.IsExist(err) {
				return "", err
			}
			info, err := root.Lstat(subdir)
			if err != nil || !info.IsDir() || isLink(info) {
				return "", fmt.Errorf("unexpected staging folder %s", subdir)
			}
		}
		data, err := unpack(item.file)
		if err != nil {
			return "", err
		}
		if err := writeNew(root, filepath.FromSlash(name), data); err != nil {
			return "", err
		}
	}
	check, err := e.inspectDirectory(dir)
	if err != nil {
		return "", err
	}
	if !check.Verified || check.Variant != variant || check.Weather != weather {
		return "", errors.New("staged file verification failed, original installation unchanged")
	}
	ok = true
	return dir, nil
}

func (p paths) archiveCurrent(digest string) (archive, error) {
	when := time.Now().UTC()
	last, _, err := p.latest()
	if err != nil {
		return archive{}, err
	}
	if !when.After(last.created) {
		when = last.created.Add(time.Nanosecond)
	}
	a := archive{filepath.Join(p.backups, when.Format(backupFormat)), when}
	if err := os.Mkdir(a.base, 0755); err != nil {
		return archive{}, err
	}
	root, err := os.OpenRoot(a.base)
	if err != nil {
		return archive{}, err
	}
	defer root.Close()
	if err := writeNew(root, filepath.Base(a.checksum()), []byte(digest)); err != nil {
		return archive{}, err
	}
	if err := move(p.target, a.payload()); err != nil {
		return archive{}, fmt.Errorf("could not archive Farbound, close KSP first: %w", err)
	}
	return a, nil
}

// Refuse to overwrite even an empty destination or a broken link.
func move(from, to string) error {
	if err := checkDirectory(from); err != nil {
		return err
	}
	if _, err := os.Lstat(to); err == nil {
		return fs.ErrExist
	} else if !os.IsNotExist(err) {
		return err
	}
	return os.Rename(from, to)
}

type operation int

const (
	install operation = iota
	disable
	restore
)

func (e *Engine) Install(root, variant string, weather bool) error {
	if e.files(variant, weather) == nil {
		return errors.New("choose Core or Full, with clouds only for Full")
	}
	return e.change(root, install, variant, weather)
}

func (e *Engine) Disable(root string) error { return e.change(root, disable, "", false) }
func (e *Engine) Restore(root string) error { return e.change(root, restore, "", false) }

func (e *Engine) change(root string, which operation, variant string, weather bool) error {
	operations.Lock()
	defer operations.Unlock()
	p, err := layout(root)
	if err != nil {
		return err
	}
	if err := ensureDirectory(p.store); err != nil {
		return err
	}
	lock, err := acquire(filepath.Join(p.store, "deploy.lock"))
	if err != nil {
		return fmt.Errorf("unable to lock this game folder, close other managers and check permissions: %w", err)
	}
	defer lock.Close()
	if err := ensureDirectory(p.backups); err != nil {
		return err
	}
	active, err := e.inspectDirectory(p.target)
	if err != nil {
		return err
	}
	if active.Installed && !active.recognizable {
		return errors.New("unrecognized content in GameData/Farbound, move the folder aside manually")
	}
	var incoming string
	var previous archive
	switch which {
	case install:
		if active.Verified && active.Variant == variant && active.Weather == weather {
			return nil
		}
		incoming, err = e.stage(p.store, variant, weather)
		if err != nil {
			return err
		}
	case disable:
		if !active.Installed {
			return errors.New("Farbound is already disabled")
		}
	case restore:
		var count int
		previous, count, err = p.latest()
		if err != nil {
			return err
		}
		if count == 0 {
			return errors.New("no Farbound backup available")
		}
		_, ok, err := e.inspectBackup(previous)
		if err != nil {
			return err
		}
		if !ok {
			return errors.New("backup contents changed, restore cancelled")
		}
		incoming = previous.payload()
	}
	if which == install {
		// Only delete a private stage on failure. Never delete an existing backup.
		defer func() {
			if incoming != "" {
				_ = os.RemoveAll(incoming)
			}
		}()
	}
	if err := e.replace(p, active, incoming); err != nil {
		return err
	}
	incoming = ""
	if which == restore {
		// The old payload now lives in GameData. Remove only its old receipt
		// and empty container. Any unrelated files in the container survive.
		_ = os.Remove(previous.checksum())
		_ = os.Remove(previous.base)
	}
	return nil
}

func (e *Engine) replace(p paths, active inspection, incoming string) error {
	if !active.Installed {
		return move(incoming, p.target)
	}
	archived, err := p.archiveCurrent(active.digest)
	if err != nil {
		return err
	}
	// A tool outside the manager could have edited the mod during staging.
	// Recheck the archived bytes before accepting a replacement or disable.
	_, valid, err := e.inspectBackup(archived)
	if err == nil && !valid {
		err = errors.New("Farbound changed while preparing the switch")
	}
	if err == nil && incoming != "" {
		err = move(incoming, p.target)
	}
	if err == nil {
		return nil
	}
	if undo := move(archived.payload(), p.target); undo != nil {
		return fmt.Errorf("switch failed (%v), original preserved at %s, inspect it before playing: %w", err, archived.payload(), undo)
	}
	_ = os.Remove(archived.checksum())
	_ = os.Remove(archived.base)
	return fmt.Errorf("switch failed, previous files restored: %w", err)
}
