package main

import (
	"net/http"
	"os"
	"path/filepath"
	"testing"
)

// The ordinary suite runs offline. Only explicit opt-in enables this extra
// check of the actual publisher ZIPs in a new temporary directory. It never
// loads third-party code. The test runner deletes all downloaded files.
func TestPublisherArchives(t *testing.T) {
	if os.Getenv("FARBOUND_CHECK_PUBLISHERS") != "1" {
		t.Skip("Set FARBOUND_CHECK_PUBLISHERS=1 to verify the pinned GitHub releases.")
	}
	w, root := openWindow(t, ""), gameFixture(t)
	v := w.view(t, command{Action: "connect", Root: root, Name: "Publisher test", Edition: "full", Clouds: true})
	install := command{Action: "install", ID: v.Active, Edition: "full", Clouds: true, Acknowledge: true, Download: true}
	for _, row := range v.Addons {
		if row.Required {
			install.Plugins = append(install.Plugins, row.ID)
		}
	}
	if len(install.Plugins) != 6 {
		t.Fatalf("expected 6 missing dependencies, got %v", install.Plugins)
	}
	// Confirming only the main plugin cannot authorize the remaining downloads.
	partial := install
	partial.Plugins = install.Plugins[:1]
	w.reject(t, partial, "dependency list")
	w.call(t, install, http.StatusOK, &v)
	if !v.Ready || !v.Package.Verified || !v.Package.Weather {
		t.Fatal("full setup not ready")
	}
	for _, a := range v.Addons {
		if a.Required {
			t.Log(a.Name, a.Version, a.Note)
			if a.State != "ready" {
				t.Fatal("missing release", a.Name)
			}
		}
	}
	if _, err := os.Stat(filepath.Join(root, "GameData", "Farbound", "Systems", "Weather", "Clouds.cfg")); err != nil {
		t.Fatal(err)
	}
}
