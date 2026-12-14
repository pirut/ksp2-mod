package library

import (
	"crypto/sha256"
	"encoding/hex"
	"encoding/json"
	"errors"
	"fmt"
	"io"
	"io/fs"
	"os"
	"path/filepath"
	"slices"
	"strings"
	"time"

	"farbound.local/manager/internal/host"
)

// Snapshot identifies immutable save content by the digest of its manifest.
// The manifest and data stay on the selected installation's drive.
type Snapshot struct {
	ID      string    `json:"id"`
	Created time.Time `json:"created"`
	Size    int64     `json:"size"`
	Saves   int       `json:"saves"`
	Variant string    `json:"variant"`
}

const maxManifest = 32 << 20

type manifest struct {
	Format  int       `json:"format"`
	Created time.Time `json:"created"`
	Variant string    `json:"variant"`
	inventory
}

func snapshotDir(root string, create bool) (string, error) {
	p := root
	for _, name := range []string{"FarboundManager", "Snapshots"} {
		p = filepath.Join(p, name)
		if create {
			if err := os.Mkdir(p, 0700); err != nil && !errors.Is(err, fs.ErrExist) {
				return "", err
			}
		}
		if err := host.ValidateFolder(p); err != nil {
			return "", err
		}
	}
	return p, nil
}

// A missing or partial mod installation can still be backed up. Do not open
// that backup under a different set of celestial bodies.
func variant(root string) string {
	fb := filepath.Join(root, "GameData", "Farbound")
	if err := host.ValidateFolder(fb); err != nil {
		if errors.Is(err, fs.ErrNotExist) {
			return "stock"
		}
		return "unknown"
	}
	file := func(dir, name string) bool {
		if err := host.ValidateFolder(filepath.Join(fb, dir)); err != nil {
			return false
		}
		i, err := os.Lstat(filepath.Join(fb, dir, name))
		return err == nil && safeType(i) && i.Mode().IsRegular()
	}
	if !file("Plugins", "Farbound.dll") {
		return "unknown"
	}
	if _, err := os.Lstat(filepath.Join(fb, "Systems")); errors.Is(err, fs.ErrNotExist) {
		return "core"
	}
	if file("Systems", "Oriven.cfg") && file("Systems", "Caldris.cfg") {
		return "full"
	}
	return "unknown"
}

func identifier(b []byte) string {
	sum := sha256.Sum256(b)
	return hex.EncodeToString(sum[:])
}

func validID(id string) bool {
	if len(id) != sha256.Size*2 || strings.ToLower(id) != id {
		return false
	}
	_, err := hex.DecodeString(id)
	return err == nil
}

func writeManifest(folder string, list inventory, kind string) (string, error) {
	m := manifest{1, time.Now().UTC(), kind, list}
	buf, err := json.Marshal(m)
	if err != nil {
		return "", err
	}
	if len(buf) > maxManifest {
		return "", errors.New("The save inventory exceeds 32 MiB.")
	}
	f, err := os.OpenFile(filepath.Join(folder, "snapshot.json"), os.O_CREATE|os.O_EXCL|os.O_WRONLY, 0600)
	if err != nil {
		return "", err
	}
	if _, err = f.Write(buf); err == nil {
		err = f.Sync()
	}
	if closeErr := f.Close(); err == nil {
		err = closeErr
	}
	if err != nil {
		return "", err
	}
	return identifier(buf), nil
}

func readManifest(dir, id string) (manifest, error) {
	var m manifest
	if !validID(id) {
		return m, errors.New("Invalid save snapshot ID.")
	}
	path := filepath.Join(dir, id)
	if err := host.ValidateFolder(filepath.Join(path, "saves")); err != nil {
		return m, err
	}
	info, err := os.Lstat(filepath.Join(path, "snapshot.json"))
	if err != nil {
		return m, err
	}
	if !safeType(info) || info.IsDir() || info.Size() > maxManifest {
		return m, errors.New("Invalid snapshot manifest.")
	}
	f, err := os.OpenInRoot(path, "snapshot.json")
	if err != nil {
		return m, err
	}
	defer f.Close()
	buf, err := io.ReadAll(io.LimitReader(f, maxManifest+1))
	if err != nil {
		return m, err
	}
	if len(buf) > maxManifest || identifier(buf) != id || json.Unmarshal(buf, &m) != nil || m.Format != 1 || m.Created.IsZero() || m.Size < 0 || m.Saves < 0 {
		return m, errors.New("Save snapshot metadata is damaged or incomplete.")
	}
	return m, nil
}

// Snapshots returns newest first. It is read-only and skips incomplete
// transactions. Save payload hashes are checked on restore, not on every poll.
func Snapshots(root string) ([]Snapshot, error) {
	if _, err := host.Validate(root); err != nil {
		return nil, err
	}
	result := []Snapshot{}
	dir, err := snapshotDir(root, false)
	if errors.Is(err, fs.ErrNotExist) {
		return result, nil
	}
	if err != nil {
		return nil, err
	}
	items, err := os.ReadDir(dir)
	if err != nil {
		return nil, err
	}
	for _, item := range items {
		if !item.IsDir() || !validID(item.Name()) {
			continue
		}
		m, err := readManifest(dir, item.Name())
		if err != nil {
			continue
		}
		result = append(result, Snapshot{item.Name(), m.Created, m.Size, m.Saves, m.Variant})
	}
	slices.SortFunc(result, func(a, b Snapshot) int { return b.Created.Compare(a.Created) })
	return result, nil
}

func current(root string) (inventory, error) {
	src := filepath.Join(root, "saves")
	if err := host.ValidateFolder(src); err != nil {
		return inventory{}, err
	}
	return scan(src, false)
}

func (i inventory) unchanged(root string) error {
	latest, err := current(root)
	if err != nil {
		return err
	}
	if !slices.EqualFunc(i.Files, latest.Files, func(a, b entry) bool {
		a.SHA = ""
		return a == b
	}) {
		return errors.New("Saves changed. Close the game and retry.")
	}
	return nil
}

// Backup copies all save data, including named saves, craft, persistent
// state, mod data, and empty subdirectories. It never edits the live tree.
func Backup(root string, progress func(done, total int64)) error {
	return BackupWithDisabledEdition(root, "", progress)
}

// BackupWithDisabledEdition preserves the planet pack of a temporarily
// disabled installation. The manager supplies the archived edition, never
// the profile's desired edition. An empty value uses the installed files.
func BackupWithDisabledEdition(root, disabled string, progress func(done, total int64)) error {
	if _, err := host.Validate(root); err != nil {
		return err
	}
	list, err := current(root)
	if errors.Is(err, fs.ErrNotExist) || err == nil && len(list.Files) == 0 {
		return errors.New("There are no saves to back up yet.")
	}
	if err != nil {
		return err
	}
	installed := variant(root)
	kind := installed
	if disabled != "" {
		if installed != "stock" {
			return errors.New("The disabled installation has changed. Refresh and retry.")
		}
		if disabled != "core" && disabled != "full" && disabled != "unknown" {
			return errors.New("Invalid disabled Farbound edition.")
		}
		kind = disabled
	}
	dir, err := snapshotDir(root, true)
	if err != nil {
		return err
	}
	temp, err := os.MkdirTemp(dir, ".backup-")
	if err != nil {
		return err
	}
	defer os.RemoveAll(temp)
	target := filepath.Join(temp, "saves")
	if err = os.Mkdir(target, 0700); err != nil {
		return err
	}
	if progress != nil {
		progress(0, list.Size)
	}
	if err = list.stream(filepath.Join(root, "saves"), target, &meter{total: list.Size, notify: progress}, true); err != nil {
		return err
	}
	if err = list.unchanged(root); err != nil {
		return err
	}
	if installed != variant(root) {
		return errors.New("Farbound changed during the backup. Please retry.")
	}
	id, err := writeManifest(temp, list, kind)
	if err != nil {
		return err
	}
	dest := filepath.Join(dir, id)
	if err = vacant(dest); err != nil {
		return err
	}
	return os.Rename(temp, dest)
}

// Restore writes verified data to a fresh folder first. If live saves exist,
// archive the original directory intact before publishing the replacement.
// A failed final rename rolls the original directory back where possible.
// In a power loss after the first rename the old saves remain a valid snapshot.
func Restore(root, id string, progress func(done, total int64)) error {
	if _, err := host.Validate(root); err != nil {
		return err
	}
	dir, err := snapshotDir(root, false)
	if err != nil {
		return err
	}
	m, err := readManifest(dir, id)
	if err != nil {
		return err
	}
	kind := variant(root)
	if kind == "unknown" || kind != m.Variant {
		return errors.New("Restore requires the same Farbound edition and planet pack as this snapshot.")
	}
	src := filepath.Join(dir, id, "saves")
	incoming, err := scan(src, false)
	if err != nil {
		return err
	}
	matches := func(hashes bool) bool {
		return incoming.Size == m.Size && incoming.Saves == m.Saves && slices.EqualFunc(incoming.Files, m.Files, func(a, b entry) bool {
			a.Modified = 0
			b.Modified = 0
			if !hashes {
				b.SHA = ""
			}
			return a == b
		})
	}
	if !matches(false) {
		return errors.New("The snapshot file list or size has changed.")
	}
	active := filepath.Join(root, "saves")
	existing, err := current(root)
	hadOriginal := err == nil
	if err != nil && !errors.Is(err, fs.ErrNotExist) {
		return err
	}
	temp, err := os.MkdirTemp(dir, ".restore-")
	if err != nil {
		return err
	}
	defer os.RemoveAll(temp)
	total := existing.Size + incoming.Size
	progressMeter := &meter{total: total, notify: progress}
	if progress != nil {
		progress(0, total)
	}
	if err = incoming.stream(src, temp, progressMeter, true); err != nil {
		return err
	}
	if !matches(true) {
		return errors.New("Snapshot checksum mismatch. Your current saves were left in place.")
	}
	if hadOriginal {
		if err = existing.stream(active, "", progressMeter, true); err != nil {
			return err
		}
		if err = existing.unchanged(root); err != nil {
			return err
		}
	}
	if kind != variant(root) {
		return errors.New("Farbound changed during the restore. Please retry.")
	}
	var archived string
	if hadOriginal {
		before, err := os.MkdirTemp(dir, ".before-restore-")
		if err != nil {
			return err
		}
		defer os.RemoveAll(before)
		oldID, err := writeManifest(before, existing, kind)
		if err != nil {
			return err
		}
		backup := filepath.Join(dir, oldID)
		if err = vacant(backup); err != nil {
			return err
		}
		if err = os.Rename(before, backup); err != nil {
			return err
		}
		archived = filepath.Join(backup, "saves")
		if err = os.Rename(active, archived); err != nil {
			return fmt.Errorf("could not archive the existing saves: %w", err)
		}
	}
	if err = vacant(active); err == nil {
		err = os.Rename(temp, active)
	}
	if err == nil || !hadOriginal {
		return err
	}
	if vacant(active) != nil || os.Rename(archived, active) != nil {
		return fmt.Errorf("restore could not complete. Your previous saves remain at %s: %w", archived, err)
	}
	return fmt.Errorf("restore rolled back to the previous saves: %w", err)
}
