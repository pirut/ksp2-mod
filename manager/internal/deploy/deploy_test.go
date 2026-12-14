package deploy

import (
	"archive/zip"
	"bytes"
	"crypto/sha256"
	"fmt"
	"io"
	"os"
	"path/filepath"
	"slices"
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

func write(t *testing.T, p, data string) {
	t.Helper()
	must(t, os.MkdirAll(filepath.Dir(p), 0755))
	must(t, os.WriteFile(p, []byte(data), 0644))
}

func checkFile(t *testing.T, path, expected string) {
	t.Helper()
	b, err := os.ReadFile(path)
	must(t, err)
	if string(b) != expected {
		t.Fatalf("unexpected contents for %q", path)
	}
}

func missing(t *testing.T, path string) {
	t.Helper()
	if _, err := os.Lstat(path); !os.IsNotExist(err) {
		t.Fatalf("%s must be absent, got %v", path, err)
	}
}

func game(t *testing.T) string {
	t.Helper()
	root := t.TempDir()
	stock := filepath.Join(root, "GameData", "Squad", "stock.cfg")
	save := filepath.Join(root, "saves", "Test", "persistent.sfs")
	write(t, stock, "stock")
	write(t, save, "save")
	t.Cleanup(func() {
		checkFile(t, stock, "stock")
		checkFile(t, save, "save")
	})
	return root
}

const fixtureDLL = "MZstub\x01\x00\x070.2.0.0\x00\x00"

func fixtureZip(t *testing.T, full bool, extra, defect string) []byte {
	t.Helper()
	var archive bytes.Buffer
	w := zip.NewWriter(&archive)
	files := map[string]string{plugin: fixtureDLL, parts: "parts"}
	if full {
		files["Systems/Oriven.cfg"] = "one"
		files["Systems/Caldris.cfg"] = "two"
		files[cloudSource+"Clouds.cfg"] = "clouds"
		files[cloudSource+"Dust.png"] = "dust"
	}
	if extra != "" {
		files[extra] = "unknown"
	}
	var manifest strings.Builder
	for name, data := range files {
		head := zip.FileHeader{Name: payloadPrefix + name}
		if name == parts && defect == "symlink" {
			head.SetMode(os.ModeSymlink | 0777)
		}
		out, err := w.CreateHeader(&head)
		must(t, err)
		_, err = io.WriteString(out, data)
		must(t, err)
		if name == parts {
			switch defect {
			case "digest":
				data = "invalid"
			case "unlisted":
				continue
			}
		}
		fmt.Fprintf(&manifest, "%x  %s\n", sha256.Sum256([]byte(data)), name)
	}
	for name, data := range map[string]string{"Farbound.sha256": manifest.String(), "Install-Farbound.ps1": "never extract this"} {
		out, err := w.Create(name)
		must(t, err)
		_, err = io.WriteString(out, data)
		must(t, err)
	}
	must(t, w.Close())
	return archive.Bytes()
}

func fixture(t *testing.T) *Engine {
	t.Helper()
	e, err := New(fixtureZip(t, false, "", ""), fixtureZip(t, true, "", ""))
	must(t, err)
	return e
}

func inspect(t *testing.T, e *Engine, root string) Status {
	t.Helper()
	s, err := e.Inspect(root)
	must(t, err)
	return s
}

func latest(t *testing.T, root string) archive {
	t.Helper()
	p, err := layout(root)
	must(t, err)
	a, n, err := p.latest()
	must(t, err)
	if n == 0 {
		t.Fatal("expected backup")
	}
	return a
}

func TestManageEditions(t *testing.T) {
	root, e := game(t), fixture(t)
	if s := inspect(t, e, root); s.Installed || s.Verified || s.Backup || s.Changed == nil {
		t.Fatal(s)
	}
	if e.Install(root, "core", true) == nil || e.Install(root, "other", false) == nil {
		t.Fatal("invalid options")
	}
	missing(t, filepath.Join(root, "FarboundManager"))
	must(t, e.Install(root, "core", false))
	must(t, e.Install(root, "core", false))
	if s := inspect(t, e, root); !s.Installed || !s.Verified || s.Backup || s.Variant != "core" || s.Version != "0.2.0" || s.Weather {
		t.Fatal(s)
	}
	must(t, e.Install(root, "full", true))
	if s := inspect(t, e, root); !s.Verified || !s.Weather || s.Variant != "full" || !s.Backup || !s.BackupVerified || s.BackupVariant != "core" || s.BackupVersion != "0.2.0" || s.BackupCount != 1 || s.BackupWeather {
		t.Fatal(s)
	}
	p, err := layout(root)
	must(t, err)
	missing(t, filepath.Join(root, "Install-Farbound.ps1"))
	for _, prefix := range []string{cloudSource, cloudTarget} {
		checkFile(t, filepath.Join(p.target, prefix, "Clouds.cfg"), "clouds")
		checkFile(t, filepath.Join(p.target, prefix, "Dust.png"), "dust")
	}
	must(t, e.Install(root, "full", false))
	missing(t, filepath.Join(p.target, cloudTarget))
	if s := inspect(t, e, root); s.Weather || !s.Verified || !s.BackupWeather || s.BackupCount != 2 {
		t.Fatal(s)
	}
	must(t, e.Disable(root))
	if s := inspect(t, e, root); s.Installed || s.Verified || !s.BackupVerified || s.BackupVariant != "full" || s.BackupWeather || s.BackupCount != 3 {
		t.Fatal(s)
	}
	missing(t, p.target)
	must(t, e.Restore(root))
	if s := inspect(t, e, root); !s.Verified || s.Weather || s.BackupCount != 2 || !s.BackupWeather {
		t.Fatal(s)
	}
	must(t, e.Restore(root))
	if s := inspect(t, e, root); !s.Verified || !s.Weather || s.BackupCount != 2 || s.BackupWeather {
		t.Fatal(s)
	}
}

func TestRepairAndRestoreUserContent(t *testing.T) {
	root, e := game(t), fixture(t)
	p, err := layout(root)
	must(t, err)
	must(t, e.Install(root, "full", false))
	write(t, filepath.Join(p.target, "Systems/Cache/Oriven.bin"), "generated")
	if s := inspect(t, e, root); !s.Verified {
		t.Fatal(s)
	}
	write(t, filepath.Join(p.target, "personal.txt"), "user")
	write(t, filepath.Join(p.target, plugin), strings.Replace(fixtureDLL, "0.2.0", "0.1.0", 1))
	must(t, os.Remove(filepath.Join(p.target, parts)))
	if s := inspect(t, e, root); s.Verified || s.Version != "0.1.0" || !slices.Equal(s.Changed, []string{plugin, parts, "personal.txt"}) {
		t.Fatal(s)
	}
	must(t, e.Install(root, "full", false))
	if s := inspect(t, e, root); !s.Verified || !s.BackupVerified || s.BackupVersion != "0.1.0" {
		t.Fatal(s)
	}
	missing(t, filepath.Join(p.target, "personal.txt"))
	checkFile(t, filepath.Join(latest(t, root).payload(), "personal.txt"), "user")
	must(t, e.Restore(root))
	checkFile(t, filepath.Join(p.target, "personal.txt"), "user")
	if s := inspect(t, e, root); s.Verified || s.Version != "0.1.0" || !s.BackupVerified || s.BackupVersion != "0.2.0" {
		t.Fatal(s)
	}
}

func TestRefusesChangedBackup(t *testing.T) {
	root, e := game(t), fixture(t)
	must(t, e.Install(root, "core", false))
	must(t, e.Install(root, "full", false))
	b := latest(t, root)
	write(t, filepath.Join(b.payload(), parts), "edited")
	if e.Restore(root) == nil {
		t.Fatal("changed backup accepted")
	}
	if s := inspect(t, e, root); !s.Verified || !s.Backup || s.BackupVerified || s.Variant != "full" {
		t.Fatal(s)
	}
	checkFile(t, filepath.Join(b.payload(), parts), "edited")
}

func TestInterruptedSwitch(t *testing.T) {
	root, e := game(t), fixture(t)
	p, err := layout(root)
	must(t, err)
	must(t, e.Install(root, "core", false))
	active, err := e.inspectDirectory(p.target)
	must(t, err)
	if err := e.replace(p, active, filepath.Join(p.store, "missing")); err == nil {
		t.Fatal("accepted nonexistent stage")
	}
	if s := inspect(t, e, root); !s.Verified || s.Backup {
		t.Fatal(s)
	}
	// Simulate process death after moving the active folder, before activation.
	_, err = p.archiveCurrent(active.digest)
	must(t, err)
	if s := inspect(t, e, root); s.Installed || !s.BackupVerified || s.BackupVariant != "core" {
		t.Fatal(s)
	}
	missing(t, p.target)
	must(t, e.Restore(root))
	if s := inspect(t, e, root); !s.Verified || s.Backup {
		t.Fatal(s)
	}
}

func TestConcurrentEditDoesNotLoseChanges(t *testing.T) {
	root, e := game(t), fixture(t)
	must(t, e.Install(root, "core", false))
	p, err := layout(root)
	must(t, err)
	active, err := e.inspectDirectory(p.target)
	must(t, err)
	write(t, filepath.Join(p.target, parts), "updated during switch")
	if err := e.replace(p, active, ""); err == nil {
		t.Fatal("disabled while files were changing")
	}
	checkFile(t, filepath.Join(p.target, parts), "updated during switch")
	if s := inspect(t, e, root); !s.Installed || s.Backup || s.Verified {
		t.Fatal(s)
	}
}

func TestRefusesUnrelatedContentAndLockContention(t *testing.T) {
	root, e := game(t), fixture(t)
	p, err := layout(root)
	must(t, err)
	must(t, ensureDirectory(p.store))
	lock, err := acquire(filepath.Join(p.store, "deploy.lock"))
	must(t, err)
	if e.Install(root, "core", false) == nil {
		t.Fatal("simultaneous installation allowed")
	}
	must(t, lock.Close())
	missing(t, p.target)
	write(t, filepath.Join(p.target, "belongs-to-another-mod.txt"), "unrelated")
	if e.Disable(root) == nil || e.Install(root, "core", false) == nil {
		t.Fatal("unrelated directory accepted")
	}
	checkFile(t, filepath.Join(p.target, "belongs-to-another-mod.txt"), "unrelated")
}

func TestRefusesLinkedDirectories(t *testing.T) {
	e := fixture(t)
	for _, name := range []string{"GameData/Farbound", "GameData/Farbound/Plugins", "FarboundManager", "FarboundManager/Backups", "FarboundManager/Backups/" + time.Now().UTC().Format(backupFormat)} {
		t.Run(name, func(t *testing.T) {
			root := game(t)
			external := t.TempDir()
			write(t, filepath.Join(external, "keep"), "keep")
			linked := filepath.Join(root, name)
			must(t, os.MkdirAll(filepath.Dir(linked), 0755))
			if err := os.Symlink(external, linked); err != nil {
				t.Skip(err)
			}
			if _, err := e.Inspect(root); err == nil {
				t.Fatal("inspected a link")
			}
			if e.Restore(root) == nil || e.Disable(root) == nil {
				t.Fatal("accepted a link")
			}
			checkFile(t, filepath.Join(external, "keep"), "keep")
		})
	}
}

func TestRejectsUnexpectedArchiveEntries(t *testing.T) {
	for _, name := range []string{"../Other/asset.cfg", "Systems/../Outside.cfg", "Systems/CON.cfg", "Systems/Bad.exe", "Plugins/Other.dll", "Systems/oriven.cfg", "Systems\\escape.cfg", "Systems/Bad:file.cfg"} {
		if _, _, err := readCatalog(fixtureZip(t, true, name, "")); err == nil {
			t.Errorf("accepted %s", name)
		}
	}
	for _, defect := range []string{"digest", "unlisted", "symlink"} {
		if _, _, err := readCatalog(fixtureZip(t, true, "", defect)); err == nil {
			t.Errorf("accepted %s", defect)
		}
	}
}

func TestDistPackages(t *testing.T) {
	read := func(edition string) []byte {
		b, err := os.ReadFile(filepath.Join("..", "..", "..", "dist", "Farbound-0.2.0-"+edition+".zip"))
		if os.IsNotExist(err) {
			t.Skip("build the 0.2.0 packages to run the archive integration test")
		}
		must(t, err)
		return b
	}
	e, err := New(read("core"), read("full"))
	must(t, err)
	root := game(t)
	must(t, e.Install(root, "core", false))
	must(t, e.Install(root, "full", true))
	if s := inspect(t, e, root); !s.Verified || s.Version != "0.2.0" || !s.Weather || !s.BackupVerified || s.BackupVariant != "core" {
		t.Fatal(s)
	}
	must(t, e.Restore(root))
	if s := inspect(t, e, root); !s.Verified || s.Version != "0.2.0" || s.Variant != "core" || !s.BackupWeather || !s.BackupVerified {
		t.Fatal(s)
	}
}
