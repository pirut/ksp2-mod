package main

import (
	"bytes"
	"encoding/json"
	"net/http"
	"net/http/httptest"
	"os"
	"path/filepath"
	"strings"
	"sync"
	"testing"
	"time"
)

// Exercise the app's real embedded releases and HTTP handler in memory. All
// game, save, profile and mod files in these tests live in temporary folders.
// Never call discovery, process launch, shell integration or addon downloads.
type testWindow struct {
	*server
	handler http.Handler
}

func openWindow(t *testing.T, file string) testWindow {
	t.Helper()
	if file == "" {
		file = filepath.Join(t.TempDir(), "config", "profiles.json")
	}
	s, err := newServer(file)
	if err != nil {
		t.Fatal(err)
	}
	s.address = "127.0.0.1:44444"
	return testWindow{s, s.handler()}
}

func (w testWindow) request(body string) *http.Request {
	r := httptest.NewRequest("POST", "http://"+w.address+"/api", strings.NewReader(body))
	r.Header.Set("Origin", "http://"+w.address)
	r.Header.Set("Content-Type", "application/json")
	r.Header.Set("X-Farbound-Session", w.token)
	return r
}

func (w testWindow) send(t *testing.T, r *http.Request, want int) *httptest.ResponseRecorder {
	t.Helper()
	out := httptest.NewRecorder()
	w.handler.ServeHTTP(out, r)
	if out.Code != want {
		t.Fatalf("%s %s returned %d, expected %d: %s", r.Method, r.URL.Path, out.Code, want, out.Body)
	}
	return out
}

func (w testWindow) call(t *testing.T, c command, want int, result any) {
	t.Helper()
	body, err := json.Marshal(c)
	if err != nil {
		t.Fatal(err)
	}
	out := w.send(t, w.request(string(body)), want)
	if err := json.Unmarshal(out.Body.Bytes(), result); err != nil {
		t.Fatalf("%s response: %v", c.Action, err)
	}
}

func (w testWindow) view(t *testing.T, c command) overview {
	t.Helper()
	var v overview
	w.call(t, c, http.StatusOK, &v)
	if v.RootError != "" || v.SnapshotError != "" {
		t.Fatalf("%s: root=%q snapshots=%q", c.Action, v.RootError, v.SnapshotError)
	}
	return v
}

func (w testWindow) reject(t *testing.T, c command, part string) {
	t.Helper()
	var reply struct{ Error string }
	w.call(t, c, http.StatusBadRequest, &reply)
	if reply.Error == "" || !strings.Contains(reply.Error, part) {
		t.Fatalf("%s: expected an error containing %q, got %q", c.Action, part, reply.Error)
	}
}

func TestAPISessionAndRequestValidation(t *testing.T) {
	w := openWindow(t, "")
	v := w.view(t, command{Action: "state"})
	if v.Manager != build || v.Release != release || v.Active != "" || len(v.Profiles) != 0 || v.Ready || w.token == "" {
		t.Fatal("unexpected initial session")
	}
	index := w.send(t, httptest.NewRequest("GET", "http://"+w.address+"/", nil), 200)
	if index.Header().Get("Cache-Control") != "no-store" || !strings.Contains(index.Header().Get("Content-Security-Policy"), "frame-ancestors 'none'") || strings.Contains(index.Body.String(), w.token) {
		t.Fatal("window must not be cached, framed or contain the session token")
	}
	w.send(t, httptest.NewRequest("GET", "http://"+w.address+"/bundle/core.zip", nil), 404)
	for name, mutate := range map[string]func(*http.Request){
		"missing token":    func(r *http.Request) { r.Header.Del("X-Farbound-Session") },
		"wrong token":      func(r *http.Request) { r.Header.Set("X-Farbound-Session", newID()) },
		"wrong host":       func(r *http.Request) { r.Host = "example.invalid" },
		"wrong origin":     func(r *http.Request) { r.Header.Set("Origin", "http://example.invalid") },
		"wrong method":     func(r *http.Request) { r.Method = "GET" },
		"wrong media type": func(r *http.Request) { r.Header.Set("Content-Type", "text/plain") },
	} {
		t.Run(name, func(t *testing.T) {
			r := w.request(`{"action":"quit"}`)
			mutate(r)
			w.send(t, r, 403)
		})
	}
	for _, body := range []string{
		`{"action":`, `{"action":"quit","unrecognized":0}`, `{"action":"quit"}{}`,
		`{"action":false}`, `{"action":"quit","name":"` + strings.Repeat("x", 16384) + `"}`,
	} {
		out := w.send(t, w.request(body), 400)
		if !strings.Contains(out.Body.String(), "Invalid request") {
			t.Fatalf("unexpected JSON error: %s", out.Body)
		}
	}
	select {
	case <-w.stop:
		t.Fatal("rejected command stopped the manager")
	default:
	}
	w.send(t, w.request(`{"action":"quit"}`), 200)
	select {
	case <-w.stop:
	default:
		t.Fatal("authorized quit did not stop the session")
	}
}

func putFixture(t *testing.T, root, rel, body string) {
	t.Helper()
	name := filepath.Join(root, rel)
	if err := os.MkdirAll(filepath.Dir(name), 0700); err != nil {
		t.Fatal(err)
	}
	if err := os.WriteFile(name, []byte(body), 0600); err != nil {
		t.Fatal(err)
	}
}

func checkFixture(t *testing.T, root, rel, want string) {
	t.Helper()
	got, err := os.ReadFile(filepath.Join(root, rel))
	if err != nil || string(got) != want {
		t.Fatalf("wrong contents of %q: %q, %v", rel, got, err)
	}
}

func absent(t *testing.T, root, rel string) {
	t.Helper()
	if _, err := os.Lstat(filepath.Join(root, rel)); !os.IsNotExist(err) {
		t.Fatalf("%s should be absent: %v", rel, err)
	}
}

const (
	moduleDLL = "GameData/ModuleManager.4.3.0.dll"
	campaign  = "saves/Orbital Survey/persistent.sfs"
)

func gameFixture(t *testing.T) string {
	t.Helper()
	root := filepath.Join(t.TempDir(), "Kerbal Space Program")
	for _, name := range []string{"KSP_x64.exe", "KSP_x64_Data/Managed/Assembly-CSharp.dll", "UnityPlayer.dll", "GameData/Squad/Parts/stock.cfg"} {
		putFixture(t, root, name, "stock")
	}
	putFixture(t, root, "buildID64.txt", "build id = 3190")
	return root
}

func TestAPIProfilesAndCleanClone(t *testing.T) {
	w, root := openWindow(t, ""), gameFixture(t)
	putFixture(t, root, moduleDLL, "plugin")
	putFixture(t, root, campaign, "save")
	connect := command{Action: "connect", Root: root, Name: "Main game", Edition: "core"}
	v := w.view(t, connect)
	id := v.Active
	if id == "" || v.Version != "1.12.5" || len(v.Profiles) != 1 || v.Profiles[0].Root != root || v.Report.Saves != 1 {
		t.Fatal("did not select the fixture")
	}
	if v = w.view(t, connect); v.Active != id || len(v.Profiles) != 1 {
		t.Fatal("duplicate profile created")
	}
	w.reject(t, command{Action: "rename", ID: id, Name: "../invalid"}, "name")
	w.reject(t, command{Action: "configure", ID: id, Edition: "core", Clouds: true}, "cloud")
	w.reject(t, command{Action: "guide", ID: id, Milestones: 65536}, "checklist")
	w.view(t, command{Action: "rename", ID: id, Name: "Home"})
	w.view(t, command{Action: "guide", ID: id, Milestones: 5})
	w.view(t, command{Action: "configure", ID: id, Edition: "full", Clouds: true})
	reopened := openWindow(t, w.file)
	v = reopened.view(t, command{Action: "state"})
	if reopened.token == w.token || v.Active != id || len(v.Profiles) != 1 {
		t.Fatal("session or profile did not survive reopening correctly")
	}
	p := v.Profiles[0]
	if p.Name != "Home" || p.Milestones != 5 || p.Edition != "full" || !p.Clouds {
		t.Fatal(p)
	}
	reopened.send(t, w.request(`{"action":"state"}`), 403)
	w = reopened

	parent := t.TempDir()
	clone := command{Action: "clone", Root: root, Parent: parent, Name: "Exploration", Edition: "full"}
	v = w.view(t, clone)
	copyID := v.Active
	dest := filepath.Join(parent, clone.Name)
	if copyID == id || copyID == "" || len(v.Profiles) != 2 || v.Profiles[1].Root != dest || v.Report.Saves != 0 || v.SaveGuard != "" {
		t.Fatal("clone did not create a clean active profile")
	}
	checkFixture(t, dest, "GameData/Squad/Parts/stock.cfg", "stock")
	absent(t, dest, moduleDLL)
	absent(t, dest, campaign)
	w.reject(t, clone, "")
	w.reject(t, command{Action: "backup", ID: id}, "profile changed")
	if v = w.view(t, command{Action: "select", ID: id}); v.Active != id {
		t.Fatal("selection did not change")
	}
	if v = w.view(t, command{Action: "forget", ID: id}); v.Active != copyID || len(v.Profiles) != 1 {
		t.Fatal("wrong profile after removing active selection")
	}
	if v = w.view(t, command{Action: "forget", ID: copyID}); v.Active != "" || len(v.Profiles) != 0 {
		t.Fatal("profiles were not cleared")
	}
	checkFixture(t, root, campaign, "save")
	checkFixture(t, root, moduleDLL, "plugin")
	checkFixture(t, dest, "KSP_x64.exe", "stock")
}

func TestAPISettingsFailurePreservesProfiles(t *testing.T) {
	w, root := openWindow(t, ""), gameFixture(t)
	v := w.view(t, command{Action: "connect", Root: root, Name: "Original", Edition: "core"})
	file := w.file
	// A directory is a deterministic invalid file destination, even as root.
	w.file = t.TempDir()
	w.reject(t, command{Action: "rename", ID: v.Active, Name: "Unsaved"}, "")
	if v = w.view(t, command{Action: "state"}); v.Profiles[0].Name != "Original" {
		t.Fatal("failed write changed the in-memory profile")
	}
	cfg, err := readSettings(file)
	if err != nil || cfg.Profiles[0].Name != "Original" {
		t.Fatal("failed write changed the saved profile", err)
	}
	putFixture(t, filepath.Dir(file), filepath.Base(file), "{")
	if _, err := readSettings(file); err == nil {
		t.Fatal("malformed profile list accepted")
	}
	checkFixture(t, filepath.Dir(file), filepath.Base(file), "{")
}

func TestAPIInstallProtectAndRestore(t *testing.T) {
	w, root := openWindow(t, ""), gameFixture(t)
	putFixture(t, root, campaign, "original stock save")
	v := w.view(t, command{Action: "connect", Root: root, Edition: "core"})
	id := v.Active
	install := command{Action: "install", ID: id, Edition: "core"}
	w.reject(t, install, "Confirm")
	install.Acknowledge = true
	w.reject(t, install, "ModuleManager")
	absent(t, root, "GameData/Farbound")
	putFixture(t, root, moduleDLL, "fake module manager")
	v = w.view(t, install)
	if !v.Ready || !v.Package.Verified || v.Package.Variant != "core" || v.Package.Version != release || v.Package.Weather || v.Profiles[0].Updated.IsZero() {
		t.Fatal("Core is not ready", v.Package)
	}
	if len(v.Backups) != 1 || v.Backups[0].Variant != "stock" {
		t.Fatal("missing automatic pre-install save backup", v.Backups)
	}
	stock := v.Backups[0].ID
	plugin, err := os.ReadFile(filepath.Join(root, "GameData/Farbound/Plugins/Farbound.dll"))
	if err != nil || !bytes.HasPrefix(plugin, []byte("MZ")) {
		t.Fatal("missing embedded plugin", err)
	}
	absent(t, root, "GameData/Farbound/Systems")

	duplicate := "GameData/AnotherMod/ModuleManager.4.2.3.dll"
	putFixture(t, root, duplicate, "duplicate plugin")
	v = w.view(t, command{Action: "state"})
	if v.Ready || !v.Package.Verified {
		t.Fatal("duplicate dependency must block launch independently of the package hash")
	}
	w.reject(t, install, "Multiple plugin copies")
	if err := os.Remove(filepath.Join(root, duplicate)); err != nil {
		t.Fatal(err)
	}

	save := "GAME\n{\n name = FarboundExpeditionScenario\n}\n"
	putFixture(t, root, campaign, save)
	v = w.view(t, command{Action: "configure", ID: id, Edition: "full"})
	if v.SaveGuard == "" || v.Ready || v.Report.FarboundSaves != 1 {
		t.Fatal("world change was not blocked")
	}
	w.reject(t, install, "Setup changed")
	full := install
	full.Edition = "full"
	w.reject(t, full, v.SaveGuard)
	v = w.view(t, command{Action: "configure", ID: id, Edition: "core"})
	if !v.Ready || v.SaveGuard != "" || len(v.Backups) != 1 {
		t.Fatal("blocked switch affected the active game")
	}

	v = w.view(t, command{Action: "backup", ID: id})
	if len(v.Backups) != 2 || v.Backups[0].Variant != "core" {
		t.Fatal(v.Backups)
	}
	restore := command{Action: "restoreSaves", ID: id, Snapshot: v.Backups[0].ID}
	putFixture(t, root, campaign, "later flight")
	w.reject(t, restore, "Confirm")
	w.reject(t, command{Action: "restoreSaves", ID: id, Snapshot: stock, Acknowledge: true}, "same Farbound edition")
	checkFixture(t, root, campaign, "later flight")
	restore.Acknowledge = true
	v = w.view(t, restore)
	if len(v.Backups) != 3 {
		t.Fatal("missing pre-restore snapshot", v.Backups)
	}
	checkFixture(t, root, campaign, save)

	v = w.view(t, command{Action: "disable", ID: id, Edition: "core", Acknowledge: true})
	if v.Ready || v.Package.Installed || !v.Package.BackupVerified || v.Package.BackupVariant != "core" || len(v.Backups) != 4 {
		t.Fatal("expected a disabled package and both backups")
	}
	absent(t, root, "GameData/Farbound")
	v = w.view(t, command{Action: "configure", ID: id, Edition: "full"})
	if v.SaveGuard == "" {
		t.Fatal("disabling Farbound bypassed the save guard")
	}
	w.reject(t, full, v.SaveGuard)
	w.reject(t, command{Action: "restoreSaves", ID: id, Snapshot: stock, Acknowledge: true}, "Farbound is disabled")
	w.reject(t, restore, "Farbound is disabled")
	checkFixture(t, root, campaign, save)
	v = w.view(t, command{Action: "restore", ID: id, Edition: "full", Acknowledge: true})
	if !v.Ready || v.Package.Variant != "core" || v.Profiles[0].Edition != "core" || v.Package.Backup ||
		len(v.Backups) != 5 || v.Backups[0].Variant != "core" {
		t.Fatal("rollback must restore the original package and switch the selected edition")
	}
	checkFixture(t, root, campaign, save)
	checkFixture(t, root, moduleDLL, "fake module manager")
}

func TestAPIDisabledFullSnapshotAndReinstall(t *testing.T) {
	w, root := openWindow(t, ""), gameFixture(t)
	for _, file := range []string{
		moduleDLL,
		"GameData/000_Harmony/0Harmony.dll",
		"GameData/ModularFlightIntegrator/ModularFlightIntegrator.dll",
		"GameData/KSPTextureLoader/KSPTextureLoader.dll",
		"GameData/Kopernicus/Kopernicus.dll",
	} {
		putFixture(t, root, file, "fixture")
	}
	v := w.view(t, command{Action: "connect", Root: root, Edition: "full"})
	id := v.Active
	install := command{Action: "install", ID: id, Edition: "full", Acknowledge: true}
	if v = w.view(t, install); !v.Ready || v.Package.Variant != "full" {
		t.Fatal("Full installation failed", v.Package)
	}
	const flight = "referenceBody = Nerine"
	putFixture(t, root, campaign, flight)
	v = w.view(t, command{Action: "disable", ID: id, Edition: "full", Acknowledge: true})
	if v.Package.Installed || v.Package.BackupVariant != "full" || len(v.Backups) != 1 || v.Backups[0].Variant != "full" {
		t.Fatal("missing protective Full snapshot before disabling", v.Backups)
	}
	// Changing the desired edition must not relabel existing flight data.
	w.view(t, command{Action: "configure", ID: id, Edition: "core"})
	v = w.view(t, command{Action: "backup", ID: id})
	if len(v.Backups) != 2 || v.Backups[0].Variant != "full" || v.SaveGuard == "" {
		t.Fatal("disabled save lost its worlds", v.Backups)
	}
	restore := command{Action: "restoreSaves", ID: id, Snapshot: v.Backups[0].ID, Acknowledge: true}
	w.reject(t, restore, "Farbound is disabled")
	putFixture(t, root, campaign, "later flight")
	w.view(t, command{Action: "configure", ID: id, Edition: "full"})
	v = w.view(t, install)
	if !v.Ready || len(v.Backups) != 3 || v.Backups[0].Variant != "full" {
		t.Fatal("missing protective Full snapshot before reinstall", v.Backups)
	}
	w.view(t, restore)
	checkFixture(t, root, campaign, flight)
}

// Pause a real request at response time, while the command lock is still
// held. No timer or particular filesystem speed is needed for the overlap.
type pausedResponse struct {
	*httptest.ResponseRecorder
	once             sync.Once
	waiting, release chan struct{}
}

func (p *pausedResponse) Write(b []byte) (int, error) {
	p.once.Do(func() { close(p.waiting); <-p.release })
	return p.ResponseRecorder.Write(b)
}

func TestAPIProgressDuringExclusiveOperation(t *testing.T) {
	w, root := openWindow(t, ""), gameFixture(t)
	const save = "flight"
	putFixture(t, root, campaign, save)
	v := w.view(t, command{Action: "connect", Root: root, Edition: "core"})
	body, err := json.Marshal(command{Action: "backup", ID: v.Active})
	if err != nil {
		t.Fatal(err)
	}
	r := w.request(string(body))
	out := &pausedResponse{ResponseRecorder: httptest.NewRecorder(), waiting: make(chan struct{}), release: make(chan struct{})}
	finish := sync.OnceFunc(func() { close(out.release) })
	defer finish()
	timeout := time.AfterFunc(10*time.Second, finish)
	defer timeout.Stop()
	done := make(chan struct{})
	go func() { defer close(done); w.handler.ServeHTTP(out, r) }()
	select {
	case <-out.waiting:
	case <-time.After(10 * time.Second):
		t.Fatal("backup did not respond")
	}
	var step progress
	w.call(t, command{Action: "progress"}, 200, &step)
	if step.Task == "" || step.Done != int64(len(save)) || step.Total != step.Done {
		t.Fatal("progress unavailable during backup", step)
	}
	w.reject(t, command{Action: "forget", ID: v.Active}, "in progress")
	finish()
	<-done
	if out.Code != 200 {
		t.Fatalf("backup failed: %s", out.Body)
	}
	w.call(t, command{Action: "progress"}, 200, &step)
	if step != (progress{}) {
		t.Fatal("progress did not reset", step)
	}
	if v = w.view(t, command{Action: "state"}); v.Active == "" || len(v.Backups) != 1 {
		t.Fatal("concurrent mutation ran while busy")
	}
	// A pristine game with no disabled package still accepts stock saves.
	putFixture(t, root, campaign, "changed")
	w.view(t, command{Action: "restoreSaves", ID: v.Active, Snapshot: v.Backups[0].ID, Acknowledge: true})
	checkFixture(t, root, campaign, save)
}
