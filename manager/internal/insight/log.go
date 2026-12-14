// Package insight reads local installation health and diagnostics without
// retaining save titles, pilot names, file contents or free-form log messages.
package insight

import (
	"bufio"
	"bytes"
	"fmt"
	"io"
	"regexp"
	"slices"
	"strings"
)

// Evidence describes one diagnostic run. Passed means that the expected
// observations were recorded. The ordered reload sequence is a separate check.
type Evidence struct {
	State       string   `json:"state"`
	Version     string   `json:"version"`
	Game        string   `json:"game"`
	Summary     string   `json:"summary"`
	Issues      []string `json:"issues"`
	Parts       int      `json:"parts"`
	Bodies      int      `json:"bodies"`
	Flights     int      `json:"flights"`
	Reload      bool     `json:"reload"`
	Full        bool     `json:"full"`
	Experiments int      `json:"experiments"`
	Resources   int      `json:"resources"`
	OtherErrors int      `json:"otherErrors"`
	Crossings   int      `json:"crossings"`
	Catalog     bool     `json:"catalog"`
	Center      bool     `json:"center"`
	Editor      bool     `json:"editor"`
	Flight      bool     `json:"flight"`
	LogTime     int64    `json:"logTime"`
}

// Protocol 1 in src/Diagnostics/FarboundSmoke.cs. The parity test checks
// these IDs against the independent CLI verifier in tools/diagnostics.
var (
	parts = strings.Fields(`farboundSparControl farboundSparTail FBCadence FBPulseVault
        farboundSparWing FarboundHearth FarboundCourier FBKite FBTern FBVault3 FBVault16
        FBRook FBHydrogen16 FBHydrogen72 FBSieve FBBloom FBQuartz FBPrism FBCoda FBLeaf FBGrove
        FBDuplex FBClimb FBIngot FBWisp FBQuarters FBServiceDrum FBGenerator FBHarvester
        FBAssembly FBSpine FBPier FBMooring FBArc`)
	instruments = strings.Fields("fbDaybreak fbSounding fbKnock fbLoom fbStrainer fbFirefly fbPatina fbHarp fbRuler")
	experiments = strings.Fields("fbRadiantFlux fbWaveTrain fbEchoDelay fbGravityRipple fbAerosols fbDustTrail fbWeathering fbPlasmaNoise fbParallax")
	resources   = strings.Fields("FarboundKits FarboundManifest FarboundPellets FarboundHydrogen FarboundMethane FarboundHelium FarboundMetal FarboundCartridge FarboundPulseCell")
	worlds      = strings.Fields("Oriven Silex Nerine Spindle Caldris Orisca Pelago Ravel Kest Ferrune Mysa Tirin Cairndel")
	modules     = strings.Fields("ModuleManager Kopernicus EVEManager LmpClient Kerbalism")
	reasons     = strings.Fields(`missing duplicate density prefab module experiment storage propellant mode antenna plant
        gravity orbit home star identity atmosphere ocean terrain biomes mass seats`)

	marker   = regexp.MustCompile(`^\s*(?:\[LOG(?:\s+[^\]]*)?\]\s*)?\[FarboundSmoke\]\s+(.*?)\s*$`)
	severity = regexp.MustCompile(`(?i)^\s*\[(LOG|WRN|ERR|EXC|ERROR|EXCEPTION)\b`)
	related  = regexp.MustCompile(`(?i)Farbound|\b(?:` + strings.Join([]string{
		strings.Join(parts, "|"), strings.Join(instruments, "|"), strings.Join(experiments, "|"), strings.Join(worlds, "|"),
	}, "|") + `)\b`)
	loaderErrors = []string{
		"failed to load", "cannot load", "could not load", "exception loading", "not found",
		"missing part", "missing assembly", "missing resource", "failed to compile", "cannot compile",
		"errors found", "error found", "errors related", "error related", "fatal error",
		"error loading", "error compiling", "error processing", "could not find", "cannot find", "failed to resolve",
	}
	zeroErrors = regexp.MustCompile(`(?i)\b0 errors? (?:found|related)`)
	version    = regexp.MustCompile(`^[0-9]{1,10}(?:\.[0-9]{1,10}){1,3}$`)
)

const (
	logLimit  = 64 << 20
	maxIssues = 16
)

type session struct {
	Evidence
	mods             map[string]string
	found            map[string]bool
	systems, science string
	saved, loaded    bool
}

type logCheck struct {
	session
	starts               int
	marked, pendingError bool
	failures, gaps       []string
}

func appendIssue(items []string, text string) []string {
	if len(items) < maxIssues {
		for _, item := range items {
			if item == text {
				return items
			}
		}
		return append(items, text)
	}
	return items
}

func (c *logCheck) fail(message string) { c.failures = appendIssue(c.failures, message) }
func (c *logCheck) gap(message string)  { c.gaps = appendIssue(c.gaps, message) }

// Analyze accepts a single KSP.log, optionally requiring both star systems.
// It never combines observations across launches. If multiple diagnostic
// starts exist, the counts are for the latest one and the file cannot pass.
func Analyze(reader io.Reader, expectFull bool) Evidence {
	c := logCheck{}
	if reader != nil {
		input := &io.LimitedReader{R: reader, N: logLimit + 1}
		lines := bufio.NewScanner(input)
		lines.Buffer(make([]byte, 64<<10), 1<<20)
		for lines.Scan() {
			c.line(bytes.TrimPrefix(lines.Bytes(), []byte("\uFEFF")))
		}
		if lines.Err() != nil || input.N == 0 {
			c.gap("The log could not be read completely. Run a fresh diagnostic session.")
		}
	}
	if c.marked {
		if c.starts != 1 || !c.Catalog {
			c.gap("Use one fresh KSP.log with a complete diagnostic catalog.")
		}
		if c.Catalog {
			c.validate(expectFull)
			if !c.Center {
				c.gap("Visit the Space Center.")
			}
			if !c.Editor {
				c.gap("Visit the vehicle editor.")
			}
			if !c.Flight {
				c.gap("Enter the flight scene.")
			}
			if c.Flights == 0 {
				c.gap("Wait for a vessel to load in flight.")
			}
		}
	}
	c.Issues = append([]string{}, c.failures...)
	for _, issue := range c.gaps {
		c.Issues = appendIssue(c.Issues, issue)
	}
	switch {
	case len(c.failures) > 0:
		c.State, c.Summary = "failed", "Farbound reported a problem. Review the issues and run diagnostics again."
	case len(c.gaps) > 0:
		c.State, c.Summary = "incomplete", "Some diagnostic observations are missing or inconsistent."
	case !c.marked:
		c.State, c.Summary = "none", "No Farbound diagnostics found in KSP.log."
	default:
		c.State, c.Summary = "passed", "The catalog, Space Center, editor and active flight were observed."
	}
	return c.Evidence
}

func (c *logCheck) line(line []byte) {
	if bytes.Contains(line, []byte("[FarboundSmoke]")) {
		if m := marker.FindSubmatch(line); m != nil {
			c.pendingError = false
			c.marked = true
			if len(m[1]) > 256 {
				c.gap("Unrecognized diagnostic record.")
				return
			}
			c.event(strings.Fields(string(m[1])))
			return
		}
	}
	if bytes.HasPrefix(line, []byte("[LOG ")) {
		c.pendingError = false
	} else if m := severity.FindSubmatch(line); m != nil {
		level := strings.ToUpper(string(m[1]))
		c.pendingError = level != "WRN" && level != "LOG"
		if c.pendingError {
			c.OtherErrors++
		}
	}
	// A stack trace can identify the responsible assembly several lines
	// after an exception. Stop attributing frames at the next log header.
	if c.pendingError && related.Match(line) {
		c.pendingError = false
		c.OtherErrors--
		c.fail("KSP logged a Farbound error or exception.")
	} else if loaderFailure(line) && !zeroErrors.Match(line) && related.Match(line) {
		c.fail("KSP logged a Farbound loading or patch error.")
	}
}

// Most KSP logs contain thousands of normal texture and part messages.
// Check literals before running the larger attribution regex.
func loaderFailure(line []byte) bool {
	// The scanner owns this temporary buffer. Lowercase the ASCII terms
	// in place after the case-sensitive protocol checks have completed.
	for i, ch := range line {
		if ch >= 'A' && ch <= 'Z' {
			line[i] = ch + ('a' - 'A')
		}
	}
	for _, term := range loaderErrors {
		if bytes.Contains(line, []byte(term)) {
			return true
		}
	}
	return false
}

func (c *logCheck) event(fields []string) {
	if len(fields) == 0 {
		c.gap("Empty diagnostic record.")
		return
	}
	action := fields[0]
	switch action {
	case "begin":
		c.starts++
		c.session = session{mods: make(map[string]string), found: make(map[string]bool), Evidence: Evidence{OtherErrors: c.OtherErrors}}
		if len(fields) != 4 || fields[1] != "1" || !version.MatchString(fields[2]) || !version.MatchString(fields[3]) {
			c.gap("Unsupported diagnostic header.")
			return
		}
		c.Game, c.Version = fields[2], fields[3]
		if c.Game != "1.12.5" {
			c.fail("This release requires KSP 1.12.5.")
		}
	case "fault":
		c.fail("The diagnostic plugin raised an exception.")
	default:
		valid := false
		if c.Version != "" {
			if c.Catalog {
				valid = c.lifecycle(fields)
			} else {
				valid = c.catalogEvent(fields)
			}
		}
		if !valid {
			c.gap("Unexpected diagnostic record or order.")
		}
	}
}

func (c *logCheck) catalogEvent(f []string) bool {
	switch f[0] {
	case "mod":
		if len(f) != 3 || !slices.Contains(modules, f[1]) {
			return false
		}
		if c.mods[f[1]] != "" || (f[2] != "absent" && !version.MatchString(f[2])) {
			c.gap("Invalid assembly evidence for " + f[1] + ".")
		} else {
			c.mods[f[1]] = f[2]
		}
	case "systems":
		if len(f) != 2 || c.systems != "" || (f[1] != "absent" && f[1] != "detected") {
			return false
		}
		c.systems = f[1]
		c.Full = c.systems == "detected"
	case "instruments":
		if len(f) != 2 || c.science != "" || (f[1] != "omitted" && f[1] != "detected") {
			return false
		}
		c.science = f[1]
	case "part", "experiment", "resource", "body":
		if len(f) != 3 {
			return false
		}
		c.checkItem(f[0], f[1], f[2])
	case "catalog":
		if len(f) != 2 || f[1] != "end" {
			return false
		}
		c.Catalog = true
	default:
		return false
	}
	return true
}

func knownBody(s string) bool { return s == "Sun" || s == "Kerbin" || slices.Contains(worlds, s) }

func (c *logCheck) checkItem(kind, name, status string) {
	var count *int
	switch {
	case kind == "part" && (slices.Contains(parts, name) || slices.Contains(instruments, name) || name == "farboundLongwave"):
		count = &c.Parts
	case kind == "body" && knownBody(name):
		count = &c.Bodies
	case kind == "resource" && slices.Contains(resources, name):
		count = &c.Resources
	case kind == "experiment" && slices.Contains(experiments, name):
		count = &c.Experiments
	default:
		c.gap("Unexpected diagnostic catalog entry.")
		name = "unknown"
	}
	if status != "ok" {
		if !slices.Contains(reasons, status) {
			status = "unknown"
		}
		c.fail(fmt.Sprintf("%s %s (%s)", kind, name, status))
	}
	if count == nil {
		return
	}
	key := kind + " " + name
	if c.found[key] {
		c.gap("Duplicate " + key + " check.")
		return
	}
	c.found[key] = true
	if status == "ok" {
		*count++
	}
}

func (c *logCheck) lifecycle(f []string) bool {
	switch {
	case f[0] == "scene" && len(f) == 2:
		switch f[1] {
		case "SPACECENTER":
			c.Center = true
		case "EDITOR":
			c.Editor = true
		case "FLIGHT":
			c.Flight = true
		}
	case f[0] == "state" && len(f) == 2 && f[1] == "saved":
		c.saved = c.Flights > 0
	case f[0] == "state" && len(f) == 2 && f[1] == "loaded":
		c.loaded = c.saved
	case f[0] == "flight" && len(f) == 2 && f[1] == "waiting":
		// A later active flight can still satisfy the check.
	case f[0] == "flight" && len(f) == 3 && f[1] == "active" && (knownBody(f[2]) || f[2] == "other"):
		c.Flights++
		c.Reload = c.loaded
	case f[0] == "crossing" && len(f) == 3:
		c.Crossings++
	default:
		return false
	}
	return true
}

func (c *logCheck) validate(expectFull bool) {
	for _, name := range modules {
		if c.mods[name] == "" {
			c.gap("No assembly observation for " + name + ".")
		}
	}
	if c.mods["ModuleManager"] == "absent" {
		c.fail("ModuleManager did not load.")
	}
	if c.systems == "" || c.science == "" {
		c.gap("Missing optional content scope.")
	}
	if expectFull && c.systems == "absent" {
		c.fail("The installed star systems did not load.")
	}
	if c.Full && c.mods["Kopernicus"] == "absent" {
		c.fail("Worlds detected without Kopernicus.")
	}
	if c.science == "omitted" && (c.mods["Kerbalism"] == "" || c.mods["Kerbalism"] == "absent") {
		c.fail("Science instruments were omitted without Kerbalism.")
	}
	expected := 0
	require := func(kind string, names []string) {
		for _, name := range names {
			expected++
			key := kind + " " + name
			if !c.found[key] {
				c.gap("Missing " + key + " check.")
			}
		}
	}
	require("part", parts)
	require("resource", resources)
	require("body", []string{"Sun", "Kerbin"})
	if c.science != "omitted" {
		require("part", instruments)
		require("experiment", experiments)
	}
	if c.Full {
		require("body", worlds)
		require("part", []string{"farboundLongwave"})
	}
	if len(c.found) > expected {
		c.gap("Unexpected checks for the observed content.")
	}
}
