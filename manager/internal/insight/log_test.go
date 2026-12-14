package insight

import (
	"encoding/json"
	"errors"
	"io"
	"os"
	"regexp"
	"slices"
	"strings"
	"testing"
	"testing/iotest"
)

// Read the reference checker's data declarations only. A new ID must be
// reflected in both parsers before a Windows manager release is built.
func TestProtocolParity(t *testing.T) {
	data, err := os.ReadFile("../../../tools/diagnostics/ksp_log.py")
	if err != nil {
		t.Fatal(err)
	}
	for key, names := range map[string][]string{"PARTS": parts, "RESOURCES": resources, "INSTRUMENTS": instruments, "EXPERIMENTS": experiments, "WORLDS": worlds, "REASONS": reasons, "MODS": modules} {
		m := regexp.MustCompile(`(?m)^\s*` + key + ` = (?:set\(["\s]+([^"]+)|\{([^}]+)\})`).FindSubmatch(data)
		if m == nil {
			t.Fatalf("Check the CLI declaration of %s", key)
		}
		reference := regexp.MustCompile(`\w+`).FindAllString(string(m[1])+string(m[2]), -1)
		actual := slices.Clone(names)
		slices.Sort(reference)
		slices.Sort(actual)
		if !slices.Equal(reference, actual) {
			t.Fatalf("%s mismatch. CLI %v, manager %v", key, reference, actual)
		}
	}
}

const prefix = "[LOG 10:07:01.357] [FarboundSmoke] "

func runLog(full, kerbalism bool) string {
	var b strings.Builder
	add := func(event string) { b.WriteString(prefix + event + "\r\n") }
	add("begin 1 1.12.5 0.2.0.0")
	add("mod ModuleManager 4.2.3.0")
	if full {
		add("mod Kopernicus 1.12.5.0")
	} else {
		add("mod Kopernicus absent")
	}
	if kerbalism {
		add("mod Kerbalism 3.0.0.0")
	} else {
		add("mod Kerbalism absent")
	}
	add("mod EVEManager absent")
	add("mod LmpClient absent")
	checks := func(kind string, names []string) {
		for _, n := range names {
			add(kind + " " + n + " ok")
		}
	}
	checks("resource", resources)
	checks("part", parts)
	if kerbalism {
		add("instruments omitted")
	} else {
		add("instruments detected")
		checks("part", instruments)
		checks("experiment", experiments)
	}
	checks("body", []string{"Sun", "Kerbin"})
	if full {
		add("systems detected")
		add("part farboundLongwave ok")
		checks("body", worlds)
	} else {
		add("systems absent")
	}
	add("catalog end")
	add("scene SPACECENTER")
	add("scene EDITOR")
	add("scene FLIGHT")
	add("flight active Kerbin")
	return b.String()
}

func TestPassedAndOrderedReload(t *testing.T) {
	for _, tc := range []struct {
		full, kerbalism            bool
		parts, experiments, bodies int
	}{{false, false, 43, 9, 2}, {true, false, 44, 9, 15}, {true, true, 35, 0, 15}, {false, true, 34, 0, 2}} {
		log := "\uFEFF" + runLog(tc.full, tc.kerbalism)
		ev := Analyze(strings.NewReader(log), tc.full)
		if ev.State != "passed" || ev.Game != "1.12.5" || ev.Version != "0.2.0.0" || ev.Full != tc.full || !ev.Catalog || !ev.Center || !ev.Editor || !ev.Flight || ev.Parts != tc.parts || ev.Experiments != tc.experiments || ev.Resources != 9 || ev.Bodies != tc.bodies || ev.Reload || ev.Flights != 1 || len(ev.Issues) > 0 {
			t.Fatalf("%+v", ev)
		}
		log += prefix + "state loaded\n[FarboundSmoke] state saved\n" + prefix + "flight active other\n" + prefix + "state loaded\n"
		if Analyze(strings.NewReader(log), tc.full).Reload {
			t.Fatal("unordered reload accepted")
		}
		ev = Analyze(strings.NewReader(log+prefix+"flight active Kerbin\n"+prefix+"crossing Kerbin other"), tc.full)
		if !ev.Reload || ev.Flights != 3 || ev.Crossings != 1 || ev.State != "passed" {
			t.Fatalf("%+v", ev)
		}
	}
}

func TestIncompleteAndFailures(t *testing.T) {
	core, full := runLog(false, false), runLog(true, false)
	replace := func(s, from, to string) string { return strings.Replace(s, from, to, 1) }
	for _, tc := range []struct {
		name, log, want string
		expectFull      bool
	}{
		{"missing", "[LOG] Loading Farbound.dll", "none", false},
		{"unsupported", replace(core, "1.12.5", "1.11.4"), "failed", false},
		{"wrongProtocol", replace(core, "begin 1", "begin 2"), "incomplete", false},
		{"catalogOnly", strings.Split(core, prefix+"scene SPACECENTER")[0], "incomplete", false},
		{"mixedStarts", core + core, "incomplete", false},
		{"missingScene", replace(core, "scene EDITOR", "scene TRACKSTATION"), "incomplete", false},
		{"missingAssemblyObservation", replace(core, prefix+"mod EVEManager absent", ""), "incomplete", false},
		{"wrongModuleVersion", replace(core, "4.2.3.0", "JaneSecret"), "incomplete", false},
		{"missingFlight", replace(core, "flight active Kerbin", "flight waiting"), "incomplete", false},
		{"flightUnknown", replace(core, "flight active Kerbin", "flight active JaneSecret"), "incomplete", false},
		{"missingModuleManager", replace(core, "4.2.3.0", "absent"), "failed", false},
		{"missingKopernicus", replace(full, "1.12.5.0", "absent"), "failed", true},
		{"missingWorld", replace(full, prefix+"body Kest ok", ""), "incomplete", true},
		{"badWorld", replace(full, "Ravel ok", "Ravel biomes"), "failed", true},
		{"missingSystems", core, "failed", true},
		{"unexpectedExtra", replace(core, "catalog end", "part farboundLongwave ok\n"+prefix+"catalog end"), "incomplete", false},
		{"duplicatePart", replace(core, "catalog end", "part FBSieve ok\n"+prefix+"catalog end"), "incomplete", false},
		{"duplicateEnd", core + prefix + "catalog end", "incomplete", false},
		{"partCheck", replace(core, "FBKite ok", "FBKite propellant"), "failed", false},
		{"fault", core + prefix + "fault catalog JaneSecret", "failed", false},
		{"privateText", replace(core, "FBKite ok", "JaneSecret JaneSecret"), "failed", false},
		{"missingKerbalism", replace(runLog(false, true), "3.0.0.0", "absent"), "failed", false},
		{"loaderError", "[WRN] Cannot load Farbound.dll from JaneSecret\n" + core, "failed", false},
		{"zeroErrors", "[LOG] 0 errors related to GameData/Farbound\n" + core, "passed", false},
		{"stackTrace", "[EXC 12:08] NullReferenceException JaneSecret\nUnity.Method()\n Farbound.App.Init()\n" + core, "failed", false},
		{"errorNoMarkers", "[ERR 12:03] Part FBKite JaneSecret", "failed", false},
	} {
		t.Run(tc.name, func(t *testing.T) {
			ev := Analyze(strings.NewReader(tc.log), tc.expectFull)
			if ev.State != tc.want || ev.OtherErrors != 0 {
				t.Fatalf("want %s, got %+v", tc.want, ev)
			}
			if (tc.want == "failed" || tc.want == "incomplete") && len(ev.Issues) == 0 {
				t.Error("no instructions")
			}
			safeJSON(t, ev)
		})
	}
}

func TestMixedRunsAndReadErrors(t *testing.T) {
	core := runLog(false, false)
	ev := Analyze(strings.NewReader(core+prefix+"begin 1 1.12.5 0.3.0.0"), false)
	if ev.Version != "0.3.0.0" || ev.Parts != 0 || ev.Flights != 0 || ev.Catalog || ev.State != "incomplete" {
		t.Fatalf("mixed results: %+v", ev)
	}
	ev = Analyze(strings.NewReader("[ERR] Other exception\n[LOG] Loading Farbound\n"+core+"[EXCEPTION] Unrelated\n"), false)
	if ev.State != "passed" || ev.OtherErrors != 2 {
		t.Fatalf("%+v", ev)
	}
	for _, r := range []io.Reader{
		io.MultiReader(strings.NewReader(core), iotest.ErrReader(errors.New("JaneSecret"))),
		strings.NewReader(core + strings.Repeat("x", 1<<20+1)),
	} {
		ev = Analyze(r, false)
		if ev.State != "incomplete" {
			t.Fatalf("accepted truncated data %+v", ev)
		}
		safeJSON(t, ev)
	}
}

func safeJSON(t *testing.T, value any) {
	t.Helper()
	b, err := json.Marshal(value)
	if err != nil {
		t.Fatal(err)
	}
	if strings.Contains(string(b), "JaneSecret") {
		t.Errorf("private data escaped from report: %s", b)
	}
}

func BenchmarkAnalyze(b *testing.B) {
	sample := strings.Repeat("[LOG 10:37:00.550] Load(Texture) Squad/Parts/FuelTank/StockFuelTank/model\n", 14000) + runLog(true, false)
	b.SetBytes(int64(len(sample)))
	for b.Loop() {
		if Analyze(strings.NewReader(sample), true).State != "passed" {
			b.Fatal("unexpected result")
		}
	}
}
