package library

import (
	"errors"
	"io/fs"
	"os"
	"path/filepath"
	"strings"
	"testing"
	"time"
)

func must(t *testing.T, err error) {
	t.Helper()
	if err != nil {
		t.Fatal(err)
	}
}

func write(t *testing.T, path, data string) {
	t.Helper()
	must(t, os.MkdirAll(filepath.Dir(path), 0700))
	must(t, os.WriteFile(path, []byte(data), 0600))
}

func check(t *testing.T, path, data string) {
	t.Helper()
	b, err := os.ReadFile(path)
	must(t, err)
	if string(b) != data {
		t.Fatalf("wrong contents in %s", path)
	}
}

func absent(t *testing.T, path string) {
	t.Helper()
	if _, err := os.Lstat(path); !errors.Is(err, fs.ErrNotExist) {
		t.Fatalf("expected %s to be absent, got %v", path, err)
	}
}

func rejected(t *testing.T, err error) {
	t.Helper()
	if err == nil {
		t.Fatal("operation should have failed")
	}
}

func link(t *testing.T, target, path string) {
	t.Helper()
	if err := os.Symlink(target, path); err != nil {
		t.Skipf("symlinks unavailable: %v", err)
	}
}

func game(t *testing.T) string {
	t.Helper()
	root := filepath.Join(t.TempDir(), "Kerbal Space Program")
	for _, name := range []string{
		"KSP_x64.exe", "UnityPlayer.dll", "KSP_x64_Data/Managed/Assembly-CSharp.dll",
		"KSP_x64_Data/globalgamemanagers", "MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll",
		"GameData/Squad/Parts/command.cfg", "GameData/SquadExpansion/Serenity/Parts/rotor.cfg",
		"Ships/VAB/Stock.craft", "Internals/Spaces/space.cfg",
	} {
		write(t, filepath.Join(root, name), name)
	}
	write(t, filepath.Join(root, "buildID64.txt"), "build id = 3190")
	return root
}

const campaign = "Mun Base ☾/persistent.sfs"

func saves(root string) string   { return filepath.Join(root, "saves") }
func archive(root string) string { return filepath.Join(root, "FarboundManager", "Snapshots") }

func snapshots(t *testing.T, root string, count int) []Snapshot {
	t.Helper()
	list, err := Snapshots(root)
	must(t, err)
	if len(list) != count {
		t.Fatalf("got %d snapshots, expected %d", len(list), count)
	}
	return list
}

func progress(t *testing.T) func(int64, int64) {
	t.Helper()
	var last, expected int64 = -1, -1
	t.Cleanup(func() {
		if last != expected || expected <= 0 {
			t.Errorf("wrong final progress %d/%d", last, expected)
		}
	})
	return func(done, total int64) {
		if last == -1 {
			if done != 0 {
				t.Fatal("no initial progress")
			}
			expected = total
		}
		if total != expected || done < last || done > total {
			t.Fatalf("bad progress %d/%d", done, total)
		}
		last = done
	}
}

func TestCloneOnlyCopiesStockContent(t *testing.T) {
	source := game(t)
	dest := filepath.Join(t.TempDir(), "Farbound")
	omit := []string{
		"GameData/Mod/Plugins/mod.dll", "GameData/ModuleManager.4.2.3.dll",
		"GameData/Farbound/Plugins/Farbound.dll", "GameData/ModuleManager.ConfigCache",
		"CKAN/registry.json", "FarboundManager/Snapshots/old/snapshot.json",
		"Screenshots/shot.png", "saves/" + campaign, "KSP.log", "version.dll",
		"settings.cfg", "Logs/log.txt", "doorstop_config.ini", "unrelated.txt",
	}
	for _, name := range omit {
		write(t, filepath.Join(source, name), "private")
	}
	// Exercise chunked progress as well as multiple small files.
	write(t, filepath.Join(source, "KSP_x64_Data/level0"), strings.Repeat("x", 600000))
	must(t, Clone(source, dest, progress(t)))
	for _, name := range omit {
		absent(t, filepath.Join(dest, name))
		check(t, filepath.Join(source, name), "private")
	}
	for _, name := range []string{
		"KSP_x64.exe", "UnityPlayer.dll", "KSP_x64_Data/Managed/Assembly-CSharp.dll",
		"MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll", "GameData/Squad/Parts/command.cfg",
		"GameData/SquadExpansion/Serenity/Parts/rotor.cfg", "Ships/VAB/Stock.craft",
	} {
		check(t, filepath.Join(dest, name), name)
	}
	check(t, filepath.Join(dest, "buildID64.txt"), "build id = 3190")
	entries, err := os.ReadDir(saves(dest))
	must(t, err)
	if len(entries) != 0 {
		t.Fatal("copied live saves")
	}
	write(t, filepath.Join(dest, "UnityPlayer.dll"), "new")
	check(t, filepath.Join(source, "UnityPlayer.dll"), "UnityPlayer.dll")
}

func TestCloneNeverOverwritesOrPublishesPartialTrees(t *testing.T) {
	source := game(t)
	parent := t.TempDir()
	dest := filepath.Join(parent, "copy")
	existing := filepath.Join(parent, "other")
	write(t, filepath.Join(existing, "file"), "original")
	for _, name := range []string{source, existing, filepath.Join(source, "copy"), filepath.Join(source, "GameData/Squad/nested"), dest + ".", dest + " "} {
		rejected(t, Clone(source, name, nil))
	}
	check(t, filepath.Join(existing, "file"), "original")
	rejected(t, Clone(source, dest, func(done, total int64) {
		if done == 0 {
			must(t, os.Remove(filepath.Join(source, "UnityPlayer.dll")))
		}
	}))
	absent(t, dest)
	entries, err := os.ReadDir(parent)
	must(t, err)
	if len(entries) != 1 {
		t.Fatal("left staging files after failure")
	}
	rejected(t, Clone(source, dest, func(done, total int64) {
		if done == 0 {
			write(t, filepath.Join(dest, "file"), "keep")
		}
	}))
	check(t, filepath.Join(dest, "file"), "keep")
	absent(t, filepath.Join(dest, "GameData"))
}

func TestCloneDoesNotFollowLinks(t *testing.T) {
	root := game(t)
	outside := t.TempDir()
	write(t, filepath.Join(outside, "secret"), "secret")
	dest := filepath.Join(t.TempDir(), "copy")
	alias := filepath.Join(t.TempDir(), "redirect")
	link(t, outside, alias)
	rejected(t, Clone(root, filepath.Join(alias, "copy"), nil))
	absent(t, filepath.Join(outside, "copy"))
	link(t, outside, filepath.Join(root, "GameData/Squad/linked"))
	rejected(t, Clone(root, dest, nil))
	absent(t, dest)
}

func TestSnapshotRoundTripAndUndo(t *testing.T) {
	root := game(t)
	snapshots(t, root, 0)
	absent(t, archive(root))
	rejected(t, Backup(root, nil))
	files := map[string]string{
		campaign: "original", "Mun Base ☾/quicksave.sfs": "orbit",
		"Mun Base ☾/Ships/VAB/Rocket.craft": "vessel", "Other/Backup/recover.sfs": "second",
		"training/persistent.sfs": "tutorial", "scenarios/persistent.sfs": "scenario",
		"Mods/data.json": "{}", "Thumbs/empty": "",
	}
	var size int64
	for name, data := range files {
		write(t, filepath.Join(saves(root), name), data)
		size += int64(len(data))
	}
	empty := filepath.Join(saves(root), "Other/Ships/SPH")
	must(t, os.MkdirAll(empty, 0700))
	before := time.Now().Add(-time.Second)
	must(t, Backup(root, progress(t)))
	first := snapshots(t, root, 1)[0]
	if first.Created.Before(before) || first.Created.After(time.Now().Add(time.Second)) || first.Size != size || first.Saves != 2 || first.Variant != "stock" || !validID(first.ID) {
		t.Fatalf("bad metadata %+v", first)
	}
	write(t, filepath.Join(saves(root), campaign), "newer")
	write(t, filepath.Join(saves(root), "Extra/persistent.sfs"), "another")
	must(t, os.Remove(filepath.Join(saves(root), "Mods/data.json")))
	must(t, os.Remove(empty))
	must(t, Restore(root, first.ID, progress(t)))
	for name, data := range files {
		check(t, filepath.Join(saves(root), name), data)
	}
	if _, err := os.ReadDir(empty); err != nil {
		t.Fatal(err)
	}
	absent(t, filepath.Join(saves(root), "Extra"))
	undo := snapshots(t, root, 2)[0]
	if undo.ID == first.ID || undo.Saves != 3 {
		t.Fatal("missing pre-restore snapshot")
	}
	must(t, Restore(root, undo.ID, progress(t)))
	check(t, filepath.Join(saves(root), campaign), "newer")
	check(t, filepath.Join(saves(root), "Extra/persistent.sfs"), "another")
	absent(t, filepath.Join(saves(root), "Mods/data.json"))
	check(t, filepath.Join(root, "GameData/Squad/Parts/command.cfg"), "GameData/Squad/Parts/command.cfg")
}

func TestCanRecoverMissingSaves(t *testing.T) {
	root := game(t)
	write(t, filepath.Join(saves(root), campaign), "original")
	must(t, Backup(root, nil))
	id := snapshots(t, root, 1)[0].ID
	must(t, os.Rename(saves(root), filepath.Join(root, "lost")))
	must(t, Restore(root, id, progress(t)))
	check(t, filepath.Join(saves(root), campaign), "original")
	snapshots(t, root, 1)
}

func TestRestoreRejectsCorruption(t *testing.T) {
	for _, kind := range []string{"same size", "missing", "extra", "metadata", "link", "missing tree"} {
		t.Run(kind, func(t *testing.T) {
			root := game(t)
			live := filepath.Join(saves(root), campaign)
			write(t, live, "first")
			must(t, Backup(root, nil))
			id := snapshots(t, root, 1)[0].ID
			dir := filepath.Join(archive(root), id)
			victim := filepath.Join(saves(dir), campaign)
			write(t, live, "newer")
			switch kind {
			case "same size":
				write(t, victim, "other")
			case "missing":
				must(t, os.Remove(victim))
			case "extra":
				write(t, filepath.Join(saves(dir), "untracked"), "added")
			case "metadata":
				write(t, filepath.Join(dir, "snapshot.json"), "{}")
			case "link":
				external := filepath.Join(t.TempDir(), "other")
				write(t, external, "first")
				must(t, os.Remove(victim))
				link(t, external, victim)
			case "missing tree":
				must(t, os.Rename(saves(dir), filepath.Join(dir, "old")))
			}
			rejected(t, Restore(root, id, nil))
			check(t, live, "newer")
			if kind == "metadata" || kind == "missing tree" {
				snapshots(t, root, 0)
			}
		})
	}
}

func TestUnsafePaths(t *testing.T) {
	root := game(t)
	write(t, filepath.Join(saves(root), campaign), "live")
	must(t, Backup(root, nil))
	id := snapshots(t, root, 1)[0].ID
	for _, bad := range []string{"", ".", "..", "../" + id, id + "/../" + id, strings.Repeat("z", 64), filepath.Join(archive(root), id)} {
		rejected(t, Restore(root, bad, nil))
	}
	dangling := filepath.Join(archive(root), strings.Repeat("0", 64))
	link(t, filepath.Join(archive(root), id), dangling)
	rejected(t, Restore(root, filepath.Base(dangling), nil))
	snapshots(t, root, 1)
	link(t, t.TempDir(), filepath.Join(saves(root), "redirect"))
	rejected(t, Backup(root, nil))
	rejected(t, Restore(root, id, nil))
	check(t, filepath.Join(saves(root), campaign), "live")
}

func TestBackupRejectsLinkedManagerFolder(t *testing.T) {
	root := game(t)
	outside := t.TempDir()
	write(t, filepath.Join(saves(root), campaign), "live")
	link(t, outside, filepath.Join(root, "FarboundManager"))
	rejected(t, Backup(root, nil))
	absent(t, filepath.Join(outside, "Snapshots"))
}

func TestEditionCompatibility(t *testing.T) {
	root := game(t)
	live := filepath.Join(saves(root), campaign)
	fb := filepath.Join(root, "GameData/Farbound")
	editions := []string{"stock", "core", "unknown", "full"}
	var previous []string
	for i, want := range editions {
		switch want {
		case "core":
			write(t, filepath.Join(fb, "Plugins/Farbound.dll"), "plugin")
		case "unknown":
			write(t, filepath.Join(fb, "Systems/Oriven.cfg"), "planet")
		case "full":
			write(t, filepath.Join(fb, "Systems/Caldris.cfg"), "planet")
		}
		write(t, live, want)
		must(t, Backup(root, nil))
		s := snapshots(t, root, i+1)[0]
		if s.Variant != want {
			t.Fatalf("expected %s got %s", want, s.Variant)
		}
		write(t, live, "keep")
		for _, id := range previous {
			rejected(t, Restore(root, id, nil))
		}
		if want == "unknown" {
			rejected(t, Restore(root, s.ID, nil))
		}
		check(t, live, "keep")
		previous = append(previous, s.ID)
	}
	must(t, Restore(root, previous[3], nil))
	check(t, live, "full")
}

func TestSaveChangesAbortBeforePublishing(t *testing.T) {
	root := game(t)
	live := filepath.Join(saves(root), campaign)
	write(t, live, "current")
	change := func(done, total int64) {
		if done == total {
			write(t, filepath.Join(saves(root), "new/file"), "new")
		}
	}
	rejected(t, Backup(root, change))
	snapshots(t, root, 0)
	check(t, live, "current")
	must(t, os.Remove(filepath.Join(saves(root), "new/file")))
	must(t, Backup(root, nil))
	write(t, live, "updated")
	rejected(t, Restore(root, snapshots(t, root, 1)[0].ID, change))
	snapshots(t, root, 1)
	check(t, live, "updated")
	check(t, filepath.Join(saves(root), "new/file"), "new")
}

func TestRestoreRollbackAfterPublicationFailure(t *testing.T) {
	root := game(t)
	live := filepath.Join(saves(root), campaign)
	write(t, live, "first")
	must(t, Backup(root, nil))
	id := snapshots(t, root, 1)[0].ID
	write(t, live, "preserve me")

	// Move only the temporary output after all its files have closed. This
	// forces the last rename to fail after the original saves were archived.
	err := Restore(root, id, func(done, total int64) {
		if done != total {
			return
		}
		entries, err := os.ReadDir(archive(root))
		must(t, err)
		for _, entry := range entries {
			if strings.HasPrefix(entry.Name(), ".restore-") {
				must(t, os.Rename(filepath.Join(archive(root), entry.Name()), filepath.Join(root, "moved")))
				return
			}
		}
		t.Fatal("restore staging directory missing")
	})
	if err == nil || !strings.Contains(err.Error(), "rolled back") {
		t.Fatalf("expected rollback, got %v", err)
	}
	check(t, live, "preserve me")
	snapshots(t, root, 1)
}

func TestRestoreRejectsConcurrentEditionChange(t *testing.T) {
	root := game(t)
	live := filepath.Join(saves(root), campaign)
	write(t, live, "first")
	must(t, Backup(root, nil))
	id := snapshots(t, root, 1)[0].ID
	write(t, live, "second")
	rejected(t, Restore(root, id, func(done, total int64) {
		if done == total {
			write(t, filepath.Join(root, "GameData/Farbound/Plugins/Farbound.dll"), "installed")
		}
	}))
	check(t, live, "second")
	snapshots(t, root, 1)
}
