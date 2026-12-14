package addons

import (
	"context"
	"errors"
	"fmt"
	"io/fs"
	"net/http"
	"os"
	"path/filepath"
	"slices"
	"strings"
	"sync"
	"time"

	"farbound.local/manager/internal/host"
)

var installing sync.Mutex

// Install only adds missing selected dependencies. It never updates an existing
// one. A CKAN-managed instance is always left to CKAN.
func Install(root, variant string, weather bool, approved []string) error {
	installing.Lock()
	defer installing.Unlock()
	client := &http.Client{CheckRedirect: githubRedirect, Timeout: 35 * time.Second}
	return installChecked(root, variant, weather, catalog, client, moveNew, approved)
}

func plan(rows []Addon, pins []release) ([]release, error) {
	var add []release
	for i, row := range rows {
		if !row.Required || row.State == "ready" {
			continue
		}
		if !row.CanInstall {
			return nil, fmt.Errorf("%s: %s", row.Name, row.Note)
		}
		add = append(add, pins[i])
	}
	return add, nil
}

func prepare(root, variant string, weather bool, pins []release, client *http.Client) error {
	data := filepath.Join(root, "GameData")
	if err := os.Mkdir(data, 0700); err != nil {
		return err
	}
	dir, err := os.OpenRoot(data)
	if err != nil {
		return err
	}
	defer dir.Close()
	ctx, cancel := context.WithTimeout(context.Background(), 90*time.Second)
	defer cancel()
	for _, p := range pins {
		body, err := download(ctx, client, p)
		if err == nil {
			err = unpack(body, dir, p)
		}
		if err != nil {
			return fmt.Errorf("%s: %w", p.name, err)
		}
	}
	for _, row := range scan(root, variant, weather, pins) {
		if row.State != "ready" {
			return fmt.Errorf("%s failed staging checks: %s", row.Name, row.Note)
		}
	}
	return nil
}

// Materialize file identity before moving. Windows can defer an Lstat identity
// lookup until os.SameFile, at which point the original name no longer exists.
func identity(path string) (fs.FileInfo, error) {
	f, err := os.Open(path)
	if err != nil {
		return nil, err
	}
	defer f.Close()
	return f.Stat()
}

type move func(old, new string) error

type entry struct {
	src, dst string
	info     fs.FileInfo
}

func (e entry) undo() error {
	current, err := os.Lstat(e.dst)
	if err != nil {
		return err
	}
	if linked(current) || !os.SameFile(e.info, current) {
		return fmt.Errorf("rollback stopped because %s changed", e.dst)
	}
	return moveNew(e.dst, e.src)
}

func installChecked(root, variant string, weather bool, pins []release, client *http.Client, publish move, approved []string) (err error) {
	variant = strings.ToLower(variant)
	if err = checkSelection(variant, weather); err != nil {
		return err
	}
	if root == "" {
		return errors.New("Select a KSP folder first.")
	}
	missing, err := plan(scan(root, variant, weather, pins), pins)
	if err != nil || len(missing) == 0 {
		return err
	}
	data := filepath.Join(root, "GameData")
	if !slices.EqualFunc(missing, approved, func(pin release, id string) bool { return pin.id == id }) {
		return errors.New("The dependency list has changed. Refresh and review the downloads again.")
	}
	original, err := identity(data)
	if err != nil {
		return err
	}
	stage, err := os.MkdirTemp(root, ".farbound-dependencies-")
	if err != nil {
		return err
	}
	defer os.RemoveAll(stage)
	if err = prepare(stage, variant, weather, missing, client); err != nil {
		return err
	}

	// Re-scan after network I/O. A new plugin, a CKAN install, or a swapped
	// GameData directory invalidates the original plan.
	latest, err := plan(scan(root, variant, weather, pins), pins)
	if err != nil {
		return err
	}
	current, err := os.Lstat(data)
	if err != nil || linked(current) || !os.SameFile(original, current) || !slices.Equal(missing, latest) {
		return errors.New("GameData changed during download. Refresh the dependency check.")
	}
	if running, checkErr := host.Running(); checkErr != nil {
		return fmt.Errorf("could not confirm that KSP is closed: %w", checkErr)
	} else if running {
		return errors.New("KSP started during download. Close it before installing dependencies.")
	}
	var moved []entry
	defer func() {
		if err == nil {
			return
		}
		for _, e := range slices.Backward(moved) {
			if undoErr := e.undo(); undoErr != nil {
				err = errors.Join(err, fmt.Errorf("Check %s after an incomplete rollback: %w", e.dst, undoErr))
			}
		}
	}()
	for _, p := range missing {
		e := entry{src: filepath.Join(stage, "GameData", p.target), dst: filepath.Join(data, p.target)}
		e.info, err = identity(e.src)
		if err != nil {
			return err
		}
		if err = publish(e.src, e.dst); err != nil {
			return fmt.Errorf("cannot add %s: %w", p.name, err)
		}
		moved = append(moved, e)
	}
	for _, row := range scan(root, variant, weather, pins) {
		if row.Required && row.State != "ready" {
			return fmt.Errorf("could not verify %s: %s", row.Name, row.Note)
		}
	}
	return nil
}
