package addons

import (
	"archive/zip"
	"bytes"
	"context"
	"crypto/sha256"
	"encoding/hex"
	"errors"
	"fmt"
	"io"
	"net/http"
	"os"
	"path/filepath"
	"slices"
	"strings"
	"testing"
)

func put(t *testing.T, root, rel, content string) {
	t.Helper()
	file := filepath.Join(root, filepath.FromSlash(rel))
	if err := os.MkdirAll(filepath.Dir(file), 0700); err != nil {
		t.Fatal(err)
	}
	if err := os.WriteFile(file, []byte(content), 0600); err != nil {
		t.Fatal(err)
	}
}

func game(t *testing.T) string {
	t.Helper()
	root := t.TempDir()
	put(t, root, "GameData/Squad/settings.cfg", "unchanged")
	return root
}

func checkFile(t *testing.T, root, rel, want string) {
	t.Helper()
	got, err := os.ReadFile(filepath.Join(root, filepath.FromSlash(rel)))
	if err != nil || string(got) != want {
		t.Fatalf("%s = %q, %v, want %q", rel, got, err, want)
	}
}

func mustBeAbsent(t *testing.T, root, rel string) {
	t.Helper()
	if _, err := os.Lstat(filepath.Join(root, filepath.FromSlash(rel))); !os.IsNotExist(err) {
		t.Fatalf("%s should be absent, got %v", rel, err)
	}
}

func byID(t *testing.T, rows []Addon, id string) Addon {
	t.Helper()
	for _, row := range rows {
		if row.ID == id {
			return row
		}
	}
	t.Fatalf("no row for %s", id)
	return Addon{}
}

func TestSelections(t *testing.T) {
	root := game(t)
	for _, tc := range []struct {
		variant string
		weather bool
		count   int
	}{{"core", false, 1}, {"full", false, 5}, {"full", true, 6}} {
		rows := Scan(root, tc.variant, tc.weather)
		if len(rows) != 7 {
			t.Fatalf("expected seven catalog entries, got %d", len(rows))
		}
		count := 0
		for _, row := range rows {
			if row.Required {
				count++
			}
			if row.State != "missing" || row.CanInstall != row.Required {
				t.Fatalf("unexpected clean state %+v", row)
			}
			if row.ID == "LunaMultiplayer" && (row.CanInstall || row.DownloadBytes != 0) {
				t.Fatal("unexpected multiplayer download")
			}
			if row.ID == "EnvironmentalVisualEnhancements" && row.Required != tc.weather {
				t.Fatalf("unexpected cloud selection %+v", row)
			}
		}
		if count != tc.count {
			t.Fatalf("expected %d, got %d", tc.count, count)
		}
	}
	for _, row := range Scan("", "full", true) {
		if row.State != "missing" || row.CanInstall {
			t.Fatalf("empty root installable: %+v", row)
		}
	}
	for _, p := range catalog {
		if p.id == "LunaMultiplayer" {
			continue
		}
		digest, err := hex.DecodeString(p.digest)
		if err != nil || len(digest) != sha256.Size || p.size <= 0 || !strings.HasPrefix(p.download, strings.Replace(p.page, "/tag/", "/download/", 1)+"/") {
			t.Fatalf("incomplete pinned release %s", p.id)
		}
	}
	if Install(root, "core", true, nil) == nil || Install(root, "invalid", false, nil) == nil || Install("", "full", false, nil) == nil {
		t.Fatal("accepted invalid selection")
	}
}

func TestConflictDetection(t *testing.T) {
	cases := []struct {
		id    string
		files map[string]string
	}{
		{"ModuleManager", map[string]string{"ModuleManager.4.2.2.dll": "old"}},
		{"ModuleManager", map[string]string{"ModuleManager.dll": "a", "Other/ModuleManager.4.2.3.dll": "b"}},
		{"ModuleManager", map[string]string{"Mod/ModuleManager.4.2.3.dll": "nested"}},
		{"Harmony2", map[string]string{"000_Harmony/0Harmony.dll": "old", "000_Harmony/Harmony.version": `{"VERSION":{"MAJOR":1,"MINOR":9}}`}},
		{"Harmony2", map[string]string{"Other/0Harmony.dll": "bundled"}},
		{"Kopernicus", map[string]string{"Kopernicus/Plugins/Kopernicus.dll": ""}},
		{"Kopernicus", map[string]string{"Kopernicus/obsolete.cfg": "config"}},
		{"KSPTextureLoader", map[string]string{"KSPTextureLoader/Plugins/KSPTextureLoader.dll": "old", "KSPTextureLoader/KSPTextureLoader.version": `{"VERSION":"1.0.9"}`}},
		{"EnvironmentalVisualEnhancements", map[string]string{"StockVolumetricClouds/file.cfg": "clouds"}},
		{"EnvironmentalVisualEnhancements", map[string]string{"EnvironmentalVisualEnhancements/Plugins/EVEManager.dll": "old", "EnvironmentalVisualEnhancements/EnvironmentalVisualEnhancements.version": `{"NAME":"Legacy EVE"}`}},
	}
	for _, tc := range cases {
		t.Run(tc.id, func(t *testing.T) {
			root := game(t)
			for name, content := range tc.files {
				put(t, root, "GameData/"+name, content)
			}
			rows := Scan(root, "full", true)
			row := byID(t, rows, tc.id)
			if row.State != "conflict" || row.CanInstall {
				t.Fatalf("missed conflict: %+v", row)
			}
			if _, err := plan(rows, catalog); err == nil {
				t.Fatal("allowed a conflicting batch")
			}
		})
	}
}

func TestManagedAndExisting(t *testing.T) {
	root := game(t)
	put(t, root, "GameData/modulemanager.4.2.3.dll", "existing")
	put(t, root, "GameData/Utils/ModuleManagerWatchdog.dll", "unrelated")
	put(t, root, "GameData/Kopernicus/Plugins/Kopernicus.dll", "plugin")
	put(t, root, "GameData/Kopernicus/Plugins/Kopernicus.version", `{"VERSION":"1.12.1.240"}`)
	put(t, root, "GameData/LunaMultiplayer/Plugins/LmpClient.dll", "client")
	put(t, root, "CKAN/registry.json", "{}")
	rows := Scan(root, "full", true)
	for _, row := range rows {
		if row.CanInstall {
			t.Fatalf("managed target offered for install: %+v", row)
		}
		switch row.ID {
		case "ModuleManager", "Kopernicus", "LunaMultiplayer":
			if row.State != "ready" {
				t.Fatalf("not recognized: %+v", row)
			}
		default:
			if !strings.Contains(row.Note, "CKAN") {
				t.Fatalf("missing guidance: %+v", row)
			}
		}
	}
	if err := Install(root, "core", false, nil); err != nil {
		t.Fatalf("all requirements already present: %v", err)
	}
	if err := Install(root, "full", true, nil); err == nil || !strings.Contains(err.Error(), "CKAN") {
		t.Fatalf("managed install accepted: %v", err)
	}
}

type transport func(*http.Request) (*http.Response, error)

func (f transport) RoundTrip(req *http.Request) (*http.Response, error) { return f(req) }

func makeZip(t *testing.T, files map[string]string) []byte {
	t.Helper()
	var out bytes.Buffer
	z := zip.NewWriter(&out)
	for path, body := range files {
		f, err := z.Create(path)
		if err != nil {
			t.Fatal(err)
		}
		if _, err = f.Write([]byte(body)); err != nil {
			t.Fatal(err)
		}
	}
	if err := z.Close(); err != nil {
		t.Fatal(err)
	}
	return out.Bytes()
}

func pin(p *release, body []byte) {
	p.size = int64(len(body))
	p.digest = fmt.Sprintf("%x", sha256.Sum256(body))
}

// Layout fixtures use harmless stand-ins. The manager must not load them.
func archives(t *testing.T) ([]release, map[string][]byte) {
	t.Helper()
	files := map[string]map[string]string{
		"ModuleManager":                   {"ModuleManager.4.3.0.dll": "manager", "LICENSE": "skip"},
		"ModularFlightIntegrator":         {"ModularFlightIntegrator/ModularFlightIntegrator.dll": "integrator", "ModularFlightIntegrator/ModularFlightIntegrator.version": `{"VERSION":{"MAJOR":1,"MINOR":3}}`},
		"Harmony2":                        {"GameData/000_Harmony/0Harmony.dll": "harmony", "GameData/000_Harmony/HarmonyInstallChecker.dll": "checker", "GameData/000_Harmony/Harmony.version": `{"VERSION":{"MAJOR":2,"MINOR":2,"PATCH":1,"BUILD":0}}`},
		"KSPTextureLoader":                {"GameData/KSPTextureLoader/Plugins/KSPTextureLoader.dll": "loader", "GameData/KSPTextureLoader/Plugins/KSPTextureLoader.Burst.dll": "burst", "GameData/KSPTextureLoader/KSPTextureLoader.version": `{"VERSION":"1.0.47"}`},
		"Kopernicus":                      {"GameData/Kopernicus/Plugins/Kopernicus.dll": "worlds", "GameData/Kopernicus/Plugins/Kopernicus.version": `{"VERSION":"1.12.1.257"}`, "GameData/Kopernicus/Config/00Version.cfg": "config", "GameData/000_Harmony/0Harmony.dll": "ignore", "GameData/ModuleManager.3.0.0.dll": "ignore", "GameData/Squad/settings.cfg": "ignore", "Extras/script.cmd": "ignore"},
		"EnvironmentalVisualEnhancements": {"EVE/GameData/EnvironmentalVisualEnhancements/Plugins/EVEManager.dll": "clouds", "EVE/GameData/EnvironmentalVisualEnhancements/EnvironmentalVisualEnhancements.version": `{"NAME":"Environmental Visual Enhancements - Redux","VERSION":{"MAJOR":1,"MINOR":11,"PATCH":7,"BUILD":1}}`},
	}
	pins := slices.Clone(catalog)
	bodies := map[string][]byte{}
	for i, p := range pins {
		if p.download == "" {
			continue
		}
		body := makeZip(t, files[p.id])
		pin(&pins[i], body)
		bodies[p.download] = body
	}
	return pins, bodies
}

func mock(t *testing.T, bodies map[string][]byte) *http.Client {
	t.Helper()
	return &http.Client{CheckRedirect: githubRedirect, Transport: transport(func(req *http.Request) (*http.Response, error) {
		data, ok := bodies[req.URL.String()]
		if !ok || req.Method != "GET" {
			t.Fatalf("unexpected request %s %s", req.Method, req.URL)
		}
		return &http.Response{StatusCode: 200, Body: io.NopCloser(bytes.NewReader(data)), Request: req}, nil
	})}
}

func install(root, variant string, weather bool, pins []release, client *http.Client, publish move) error {
	var ids []string
	for _, a := range scan(root, variant, weather, pins) {
		if a.Required && a.State == "missing" {
			ids = append(ids, a.ID)
		}
	}
	return installChecked(root, variant, weather, pins, client, publish, ids)
}

func TestRefuseUnapprovedDownload(t *testing.T) {
	root := game(t)
	pins, _ := archives(t)
	if err := installChecked(root, "full", false, pins, mock(t, nil), moveNew, []string{"ModuleManager"}); err == nil {
		t.Fatal("approved a changed dependency list")
	}
}

func TestInstallFullAndPreserve(t *testing.T) {
	root := game(t)
	put(t, root, "GameData/ModuleManager.4.2.3.dll", "local")
	pins, bodies := archives(t)
	delete(bodies, pins[0].download)
	if err := install(root, "full", true, pins, mock(t, bodies), moveNew); err != nil {
		t.Fatal(err)
	}
	for _, row := range Scan(root, "full", true) {
		if row.Required && (row.State != "ready" || row.Detected == "") {
			t.Fatalf("failed scan %+v", row)
		}
	}
	checkFile(t, root, "GameData/Squad/settings.cfg", "unchanged")
	checkFile(t, root, "GameData/ModuleManager.4.2.3.dll", "local")
	checkFile(t, root, "GameData/Kopernicus/Config/00Version.cfg", "config")
	checkFile(t, root, "GameData/000_Harmony/0Harmony.dll", "harmony")
	checkFile(t, root, "GameData/EnvironmentalVisualEnhancements/Plugins/EVEManager.dll", "clouds")
	mustBeAbsent(t, root, "GameData/ModuleManager.3.0.0.dll")
	mustBeAbsent(t, root, "GameData/ModuleManager.4.3.0.dll")
	mustBeAbsent(t, root, "GameData/LunaMultiplayer")
	mustBeAbsent(t, root, "Extras")
	if err := install(root, "full", true, pins, mock(t, nil), moveNew); err != nil {
		t.Fatalf("repeat installation: %v", err)
	}
}

func TestRollbackPreservesNewAndExistingFiles(t *testing.T) {
	root := game(t)
	pins, bodies := archives(t)
	count := 0
	publish := func(src, dst string) error {
		count++
		if count == 4 {
			put(t, root, "GameData/KSPTextureLoader/README.md", "local")
		}
		return moveNew(src, dst)
	}
	if err := install(root, "full", false, pins, mock(t, bodies), publish); err == nil || count != 4 {
		t.Fatalf("expected target collision, got %v at %d", err, count)
	}
	for _, i := range []int{0, 1, 2, 4, 5} {
		mustBeAbsent(t, root, "GameData/"+pins[i].target)
	}
	checkFile(t, root, "GameData/KSPTextureLoader/README.md", "local")
	checkFile(t, root, "GameData/Squad/settings.cfg", "unchanged")
	if matches, _ := filepath.Glob(filepath.Join(root, ".farbound-dependencies-*")); len(matches) != 0 {
		t.Fatal("staging directory leaked")
	}
}

func TestBadArchiveCancelsBatch(t *testing.T) {
	for _, tc := range []string{"hash", "size", "invalid zip", "wrong layout", "traversal", "script", "case collision"} {
		t.Run(tc, func(t *testing.T) {
			root := game(t)
			pins, bodies := archives(t)
			target := &pins[4]
			switch tc {
			case "hash":
				bodies[target.download][0] ^= 1
			case "size":
				bodies[target.download] = append(bodies[target.download], 0)
			default:
				files := map[string]string{"GameData/Kopernicus/Plugins/Kopernicus.dll": "plugin"}
				switch tc {
				case "wrong layout":
					files = map[string]string{"GameData/Kopernicus/Config/00Version.cfg": "config"}
				case "traversal":
					files["GameData/Kopernicus/../../../escape"] = "skip"
				case "script":
					files["GameData/Kopernicus/Plugins/start.Ps1"] = "skip"
				case "case collision":
					files["GameData/Kopernicus/Plugins/KOPERNICUS.dll"] = "skip"
				}
				body := makeZip(t, files)
				if tc == "invalid zip" {
					body = []byte("broken")
				}
				pin(target, body)
				bodies[target.download] = body
			}
			if err := install(root, "full", false, pins, mock(t, bodies), moveNew); err == nil {
				t.Fatal("bad archive accepted")
			}
			for _, p := range pins {
				mustBeAbsent(t, root, "GameData/"+p.target)
			}
			mustBeAbsent(t, root, "escape")
		})
	}
}

func TestRedirectAndNameGuards(t *testing.T) {
	for _, url := range []string{"http://github.com/file", "https://github.com:443/x", "https://user@github.com/x", "https://release-assets.githubusercontent.com.invalid/x"} {
		req, _ := http.NewRequest("GET", url, nil)
		if githubRedirect(req, nil) == nil {
			t.Fatalf("accepted %s", url)
		}
	}
	req, _ := http.NewRequest("GET", "https://release-assets.githubusercontent.com/file", nil)
	if githubRedirect(req, nil) != nil {
		t.Fatal("rejected official host")
	}
	for _, name := range []string{"../x", "C:/foo", "/x", `x\..\y`, "GameData/Kopernicus/CON.dll", "GameData/Kopernicus/trick.dll:stream", "foo./a", "x /a", "x//a"} {
		if _, err := memberPath(name, catalog[4]); err == nil {
			t.Fatalf("accepted %q", name)
		}
	}
	client := &http.Client{Transport: transport(func(req *http.Request) (*http.Response, error) {
		return nil, errors.New("url signed-credential")
	})}
	if _, err := download(context.Background(), client, catalog[0]); err == nil || strings.Contains(err.Error(), "signed-credential") {
		t.Fatalf("leaked redirect details: %v", err)
	}
}

func TestLinkedDestination(t *testing.T) {
	root := game(t)
	other := t.TempDir()
	if err := os.Symlink(other, filepath.Join(root, "GameData", "Kopernicus")); err != nil {
		t.Skip(err)
	}
	if _, err := plan(Scan(root, "full", false), catalog); err == nil {
		t.Fatal("linked destination was accepted")
	}
}

func TestInstallationChangesDuringDownload(t *testing.T) {
	for _, rel := range []string{"CKAN/registry.json", "GameData/ModuleManager.4.2.3.dll"} {
		t.Run(filepath.Base(rel), func(t *testing.T) {
			root := game(t)
			pins, bodies := archives(t)
			c := mock(t, bodies)
			previous := c.Transport
			c.Transport = transport(func(req *http.Request) (*http.Response, error) {
				put(t, root, rel, "installed by someone else")
				return previous.RoundTrip(req)
			})
			if err := install(root, "core", false, pins, c, moveNew); err == nil {
				t.Fatal("installed into changed instance")
			}
			checkFile(t, root, rel, "installed by someone else")
			mustBeAbsent(t, root, "GameData/ModuleManager.4.3.0.dll")
		})
	}
}

func TestCoreInstallRequestsOnlyModuleManager(t *testing.T) {
	root := game(t)
	pins, bodies := archives(t)
	client := mock(t, map[string][]byte{pins[0].download: bodies[pins[0].download]})
	if err := install(root, "core", false, pins, client, moveNew); err != nil {
		t.Fatal(err)
	}
	checkFile(t, root, "GameData/ModuleManager.4.3.0.dll", "manager")
	mustBeAbsent(t, root, "GameData/LICENSE")
	for _, p := range pins[1:] {
		mustBeAbsent(t, root, "GameData/"+p.target)
	}
}
