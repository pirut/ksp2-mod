package insight

import (
	"os"
	"path/filepath"
	"strings"
	"testing"
	"time"
)

func fixture(t *testing.T, root, rel, data string) string {
	t.Helper()
	name := filepath.Join(root, rel)
	if err := os.MkdirAll(filepath.Dir(name), 0755); err != nil {
		t.Fatal(err)
	}
	if err := os.WriteFile(name, []byte(data), 0644); err != nil {
		t.Fatal(err)
	}
	return name
}

func TestLocalInventory(t *testing.T) {
	root := t.TempDir()
	for name, data := range map[string]string{
		"GameData/Squad/Flags/flag.png":                       "",
		"GameData/SquadExpansion/MakingHistory/example.cfg":   "",
		"GameData/ModuleManager.4.2.3.dll":                    "",
		"GameData/ModuleManager.ConfigCache":                  "",
		"GameData/Farbound/Systems/Oriven.cfg":                "",
		"GameData/Farbound/Plugins/Farbound.dll":              "",
		"GameData/Kopernicus/Plugins/Kopernicus.DLL":          "",
		"GameData/Kopernicus/Kopernicus.version":              "\uFEFF" + `{"NAME":"JaneSecret","VERSION":{"MAJOR":1,"MINOR":12,"PATCH":5,"BUILD":120}}`,
		"GameData/Physics/Physics.version":                    `{"version":"1.2.3"}`,
		"GameData/BadMetadata/BadMetadata.version":            `{"version":"JaneSecret"}`,
		"saves/training/persistent.sfs":                       "",
		"saves/Scenarios/persistent.sfs":                      "",
		"saves/JaneSecret/persistent.sfs":                     "GAME\n{\n  SCENARIO\n  {\n    name = FarboundExpeditionScenario\n  }\n}\n",
		"saves/JaneSecret/quicksave.sfs":                      "name = FarboundFlightDeck",
		"saves/BackupOnly/Backup/persistent (2026_09_04).sfs": "name = SettlementScenario",
		"saves/Another/quicksave.SFS":                         "part = FBKite_1234567",
		"saves/Stock/persistent.sfs":                          "name = Farbound\nname = JaneSecret\n",
		"saves/Empty/Ships/VAB/Ship.craft":                    "part = FBKite_1234567",
	} {
		fixture(t, root, name, data)
	}
	fixture(t, root, "KSP.log", "[LOG] Opened save JaneSecret\n"+runLog(true, false))
	r := Scan(root)
	safeJSON(t, r)
	if r.Saves != 4 || r.FarboundSaves != 3 || r.SavesIncomplete || len(r.Warnings) > 0 {
		t.Fatalf("bad save counts or warnings %+v", r)
	}
	if r.Evidence.State != "passed" || !r.Evidence.Full || r.Evidence.LogTime <= 0 {
		t.Fatalf("%+v", r.Evidence)
	}
	mods := map[string]Mod{}
	for _, mod := range r.Mods {
		mods[mod.Name] = mod
	}
	if len(mods) != 7 || !mods["Squad"].Stock || !mods["SquadExpansion"].Stock || mods["Farbound"].Stock || mods["Farbound"].DLLs != 1 || mods["Kopernicus"].Version != "1.12.5.120" || mods["Physics"].Version != "1.2.3" || mods["ModuleManager"].Version != "4.2.3" || mods["ModuleManager"].Path != "ModuleManager.4.2.3.dll" {
		t.Fatalf("bad inventory %+v", mods)
	}
	fixture(t, root, "KSP.log", runLog(false, false))
	if ev := Scan(root).Evidence; ev.State != "failed" {
		t.Fatalf("expected installed worlds %+v", ev)
	}
}

func TestMissingAndStaleLog(t *testing.T) {
	root := t.TempDir()
	fixture(t, root, "GameData/Farbound/Plugins/Farbound.dll", "")
	r := Scan(root)
	if r.Evidence.State != "none" || r.SavesIncomplete || r.Saves != 0 || len(r.Warnings) > 0 {
		t.Fatalf("blank game %+v", r)
	}
	fixture(t, root, "GameData/Farbound/Systems/Cache/Kest.bin", "")
	path := fixture(t, root, "KSP.log", runLog(false, false))
	if ev := Scan(root).Evidence; ev.State != "passed" {
		t.Fatalf("leftover cache changed scope %+v", ev)
	}
	then := time.Now().Add(-time.Hour)
	if err := os.Chtimes(path, then, then); err != nil {
		t.Fatal(err)
	}
	r = Scan(root)
	if r.Evidence.State != "incomplete" || len(r.Warnings) == 0 {
		t.Fatalf("accepted old results %+v", r)
	}
}

func TestWarnings(t *testing.T) {
	root := t.TempDir()
	for _, name := range []string{
		"ModuleManager.4.2.3.dll", "Extras/ModuleManager.4.0.0.dll",
		"Farbound/Plugins/Farbound.dll", "Copy/GameData/Plugins/Farbound.dll",
		"Physics/ksp_plugin_adapter.dll", "Kerbalism/Kerbalism.dll",
	} {
		fixture(t, root, "GameData/"+name, "")
	}
	fixture(t, root, "KSP.log", "[ERR] JaneSecret\n")
	fixture(t, root, "saves/JaneSecret/persistent.sfs", strings.Repeat("a", 1<<20+1))
	r := Scan(root)
	safeJSON(t, r)
	if r.Saves != 1 || !r.SavesIncomplete || r.Evidence.OtherErrors != 1 {
		t.Fatalf("%+v", r)
	}
	warnings := strings.Join(r.Warnings, "\n")
	for _, text := range []string{"ModuleManager", "Farbound DLL", "binary gravity", "Kerbalism", "nested GameData", "additional errors", "save scan"} {
		if !strings.Contains(warnings, text) {
			t.Errorf("warning %s missing in %s", text, warnings)
		}
	}
}

func TestLinksSkipped(t *testing.T) {
	root, other := t.TempDir(), t.TempDir()
	fixture(t, root, "GameData/Squad/Stock.cfg", "")
	fixture(t, root, "saves/JaneSecret/notes.txt", "")
	log := fixture(t, other, "KSP.log", runLog(true, false))
	save := fixture(t, other, "persistent.sfs", "name = FarboundFlightDeck")
	fixture(t, other, "Farbound.dll", "")
	for rel, target := range map[string]string{"GameData/Linked": other, "saves/JaneSecret/persistent.sfs": save, "KSP.log": log} {
		if err := os.Symlink(target, filepath.Join(root, rel)); err != nil {
			t.Skipf("test needs symlink support: %v", err)
		}
	}
	r := Scan(root)
	safeJSON(t, r)
	if r.Evidence.State != "incomplete" || r.Evidence.Game != "" || !r.SavesIncomplete || r.Saves != 0 || len(r.Mods) != 1 || !r.Mods[0].Stock {
		t.Fatalf("link followed or ignored without warning %+v", r)
	}
}

func TestScanLimits(t *testing.T) {
	root := t.TempDir()
	fixture(t, root, "saves/Game/persistent.sfs", "name = FarboundFlightDeck")
	r, err := os.OpenRoot(root)
	if err != nil {
		t.Fatal(err)
	}
	defer r.Close()
	for _, s := range []scanner{{root: r, entries: 10, saveBytes: 3}, {root: r, entries: 1, saveBytes: 1024}} {
		s.scanSaves()
		if !s.SavesIncomplete || s.FarboundSaves > 0 {
			t.Fatalf("failed to flag partial scan %+v", s.Report)
		}
	}
}
