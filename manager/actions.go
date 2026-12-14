package main

import (
	"errors"
	"fmt"
	"path/filepath"
	"strings"
	"time"

	"farbound.local/manager/internal/addons"
	"farbound.local/manager/internal/deploy"
	"farbound.local/manager/internal/host"
	"farbound.local/manager/internal/insight"
	"farbound.local/manager/internal/library"
)

type command struct {
	Action      string   `json:"action"`
	ID          string   `json:"id"`
	Root        string   `json:"root"`
	Parent      string   `json:"parent"`
	Name        string   `json:"name"`
	Edition     string   `json:"edition"`
	Clouds      bool     `json:"clouds"`
	Plugins     []string `json:"plugins"`
	Download    bool     `json:"download"`
	Smoke       bool     `json:"smoke"`
	Snapshot    string   `json:"snapshot"`
	Milestones  int      `json:"milestones"`
	Acknowledge bool     `json:"acknowledge"`
}
type overview struct {
	Manager       string             `json:"manager"`
	Release       string             `json:"release"`
	Profiles      []profile          `json:"profiles"`
	Active        string             `json:"active"`
	RootError     string             `json:"rootError"`
	Version       string             `json:"version"`
	Running       bool               `json:"running"`
	RunningError  string             `json:"runningError"`
	Package       deploy.Status      `json:"pack"`
	Addons        []addons.Addon     `json:"addons"`
	Report        insight.Report     `json:"report"`
	Backups       []library.Snapshot `json:"snapshots"`
	SnapshotError string             `json:"snapshotError"`
	SaveGuard     string             `json:"saveGuard"`
	Stale         bool               `json:"stale"`
	Ready         bool               `json:"ready"`
}

func blockedDeps(items []addons.Addon, allowInstall bool) error {
	for _, m := range items {
		if !m.Required || m.State == "ready" {
			continue
		}
		if allowInstall && m.CanInstall && m.State == "missing" {
			continue
		}
		return fmt.Errorf("Check %s before continuing. %s", m.Name, m.Note)
	}
	return nil
}

// The selected edition can change while Farbound is disabled. Only the
// archived installation tells us which worlds its saves were made with.
func disabledEdition(status deploy.Status) string {
	if status.Installed || !status.Backup {
		return ""
	}
	if !status.BackupVerified || !validEdition(status.BackupVariant) {
		return "unknown"
	}
	return status.BackupVariant
}

func guard(status deploy.Status, r insight.Report, desired string) string {
	previous := status.Variant
	if !status.Installed {
		previous = "core"
		if status.Backup {
			previous = disabledEdition(status)
		}
		if !status.Backup && r.FarboundSaves > 0 {
			previous = "unknown"
		}
	}
	if r.SavesIncomplete {
		return "Some saves could not be inspected. Check folder access before changing this installation."
	}
	if r.Saves == 0 && r.FarboundSaves == 0 {
		return ""
	}
	if previous != desired {
		return "This folder has saves for a different or unknown set of worlds. Create a clean copy for this edition."
	}
	return ""
}

func (s *server) scan() overview {
	view := overview{Manager: build, Release: release, Profiles: s.config.Profiles, Active: s.config.Active}
	p := s.config.find(view.Active)
	if p == nil {
		view.Addons = addons.Scan("", "full", false)
		return view
	}
	root := p.Root
	version, err := host.Validate(root)
	view.Version = version
	if err != nil {
		view.RootError = err.Error()
		view.Addons = addons.Scan("", p.Edition, p.Clouds)
		return view
	}
	view.Running, err = host.Running()
	if err != nil {
		view.RunningError = err.Error()
	}
	view.Package, err = s.engine.Inspect(root)
	if err != nil {
		view.RootError = err.Error()
		return view
	}
	view.Addons = addons.Scan(root, p.Edition, p.Clouds)
	view.Report = insight.Scan(root)
	view.Backups, err = library.Snapshots(root)
	if err != nil {
		view.SnapshotError = err.Error()
	}
	view.SaveGuard = guard(view.Package, view.Report, p.Edition)
	ev := view.Report.Evidence
	view.Stale = ev.State != "none" && (ev.LogTime < p.Updated.Unix() || !view.Package.Installed ||
		ev.Full != (view.Package.Variant == "full") ||
		(ev.Version != "" && strings.TrimSuffix(ev.Version, ".0") != release && ev.Version != release))
	view.Ready = view.Package.Installed && view.Package.Verified && view.Package.Variant == p.Edition &&
		view.Package.Weather == p.Clouds && blockedDeps(view.Addons, false) == nil
	return view
}

func requireStopped() error {
	running, err := host.Running()
	if err != nil {
		return fmt.Errorf("Could not check the running game. %w", err)
	}
	if running {
		return errors.New("Close KSP before making changes.")
	}
	return nil
}

func (s *server) execute(c command) (any, error) {
	switch c.Action {
	case "state":
		return s.scan(), nil
	case "discover":
		return host.Discover(), nil
	case "pick":
		title := "Choose the KSP folder that contains KSP_x64.exe"
		if c.Parent != "" {
			title = "Choose a parent folder for the new game copy"
		}
		return host.PickFolder(title)
	case "quit":
		s.stopOnce.Do(func() { close(s.stop) })
		return true, nil
	case "connect":
		if err := s.connect(c.Root, c.Name, c.Edition, c.Clouds); err != nil {
			return nil, err
		}
		return s.scan(), nil
	case "select", "rename", "forget", "guide", "configure":
		if err := s.change(c); err != nil {
			return nil, err
		}
		return s.scan(), nil
	case "clone":
		if !validName(c.Name) || !filepath.IsAbs(c.Parent) || !validEdition(c.Edition) {
			return nil, errors.New("Choose a destination parent and a new folder name.")
		}
		if err := requireStopped(); err != nil {
			return nil, err
		}
		if _, err := host.Validate(c.Root); err != nil {
			return nil, err
		}
		destination := filepath.Join(c.Parent, c.Name)
		if err := library.Clone(c.Root, destination, s.task("Copying clean game files")); err != nil {
			return nil, err
		}
		if err := s.connect(destination, c.Name, c.Edition, c.Clouds); err != nil {
			return nil, err
		}
		return s.scan(), nil
	}
	p := s.config.find(c.ID)
	if p == nil || p.ID != s.config.Active {
		return nil, errors.New("The selected profile changed. Refresh before continuing.")
	}
	version, err := host.Validate(p.Root)
	if err != nil {
		return nil, err
	}
	if c.Action == "reveal" {
		return true, host.Reveal(p.Root)
	}
	if err := requireStopped(); err != nil {
		return nil, err
	}
	if c.Action == "backup" || c.Action == "restoreSaves" {
		if c.Action == "restoreSaves" && !c.Acknowledge {
			return nil, errors.New("Confirm the save restore before continuing.")
		}
		status, err := s.engine.Inspect(p.Root)
		if err != nil {
			return nil, err
		}
		disabled := disabledEdition(status)
		if c.Action == "backup" {
			err = library.BackupWithDisabledEdition(p.Root, disabled, s.task("Backing up saves"))
		} else if disabled != "" {
			return nil, errors.New("Farbound is disabled. Restore or reinstall the matching edition before restoring saves.")
		} else {
			err = library.Restore(p.Root, c.Snapshot, s.task("Restoring saves"))
		}
		if err != nil {
			return nil, err
		}
		return s.scan(), nil
	}
	if version == "" && !c.Acknowledge {
		return nil, errors.New("Confirm this folder contains KSP 1.12.5 first.")
	}
	if c.Edition != p.Edition || c.Clouds != p.Clouds {
		return nil, errors.New("Setup changed. Review your selected edition again.")
	}
	current := s.scan()
	if current.RootError != "" {
		return nil, errors.New(current.RootError)
	}
	if current.Running || current.RunningError != "" {
		return nil, errors.New("Make sure KSP has stopped before continuing.")
	}
	if c.Action == "launch" {
		if !current.Ready {
			return nil, errors.New("Check the package and required mods before launching.")
		}
		if err := host.Launch(p.Root, c.Smoke); err != nil {
			return nil, err
		}
		return true, nil
	}
	if !c.Acknowledge {
		return nil, errors.New("Confirm the requested changes first.")
	}
	target, weather := p.Edition, p.Clouds
	switch c.Action {
	case "restore":
		if !current.Package.Backup || !current.Package.BackupVerified {
			return nil, errors.New("No verified rollback is available.")
		}
		target, weather = current.Package.BackupVariant, current.Package.BackupWeather
		if !validEdition(target) {
			return nil, errors.New("This backup has an unknown planet pack. Inspect it before restoring.")
		}
		if msg := guard(current.Package, current.Report, target); msg != "" {
			return nil, errors.New(msg)
		}
	case "disable":
		if !current.Package.Installed {
			return nil, errors.New("No Farbound installation was found.")
		}
		if current.Report.SavesIncomplete {
			return nil, errors.New("A save folder could not be read.")
		}
	case "install", "dependencies":
		if current.SaveGuard != "" {
			return nil, errors.New(current.SaveGuard)
		}
		if err := blockedDeps(current.Addons, c.Download); err != nil {
			return nil, err
		}
	default:
		return nil, errors.New("Unknown manager action.")
	}
	if current.Report.Saves > 0 && c.Action != "dependencies" {
		if err := library.BackupWithDisabledEdition(p.Root, disabledEdition(current.Package), s.task("Protecting your saves")); err != nil {
			return nil, fmt.Errorf("Changes stopped before installation. %w", err)
		}
	}
	if (c.Action == "install" || c.Action == "dependencies") && c.Download && blockedDeps(current.Addons, false) != nil {
		s.task("Downloading and checking dependencies")
		if err := addons.Install(p.Root, target, weather, c.Plugins); err != nil {
			return nil, err
		}
		if err := blockedDeps(addons.Scan(p.Root, target, weather), false); err != nil {
			return nil, err
		}
	}
	if err := requireStopped(); err != nil {
		return nil, err
	}
	if _, err := host.Validate(p.Root); err != nil {
		return nil, err
	}
	s.task("Checking Farbound files")
	switch c.Action {
	case "install":
		err = s.engine.Install(p.Root, target, weather)
	case "disable":
		err = s.engine.Disable(p.Root)
	case "restore":
		err = s.engine.Restore(p.Root)
	}
	if err != nil {
		return nil, err
	}
	next := s.config.clone()
	q := next.find(c.ID)
	q.Edition, q.Clouds, q.Updated = target, weather, time.Now().UTC()
	if err := s.save(next); err != nil {
		return nil, fmt.Errorf("File changes finished. Refresh the profile to rescan. %w", err)
	}
	return s.scan(), nil
}
