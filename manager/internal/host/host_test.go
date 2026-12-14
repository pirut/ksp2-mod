package host

import (
	"os"
	"path/filepath"
	"runtime"
	"slices"
	"strconv"
	"testing"
)

func write(t *testing.T, file, data string) {
	t.Helper()
	if err := os.MkdirAll(filepath.Dir(file), 0700); err != nil {
		t.Fatal(err)
	}
	if err := os.WriteFile(file, []byte(data), 0600); err != nil {
		t.Fatal(err)
	}
}

func fixture(t *testing.T, root string) {
	t.Helper()
	if err := os.MkdirAll(filepath.Join(root, "GameData", "Squad"), 0700); err != nil {
		t.Fatal(err)
	}
	write(t, filepath.Join(root, gameExecutable), "fixture")
	write(t, filepath.Join(root, "KSP_x64_Data", "Managed", "Assembly-CSharp.dll"), "fixture")
}

func TestVersion(t *testing.T) {
	for _, tc := range []struct {
		name, build64, legacy, readme, want string
		reject                              bool
	}{
		{"unknown", "", "", "", "", false},
		{"modern", "\uFEFFbuild id = 03190\r\n", "build id = 03187", "Version 1.12.4", "1.12.5", false},
		{"legacy", "ignored", "Build ID=3190", "", "1.12.5", false},
		{"readme", "", "", "\uFEFFKerbal Space Program\r\nVersion 1.12.5.3190\r\n", "1.12.5", false},
		{"invalid marker", "build id = x", "", "version: 1.12.5", "1.12.5", false},
		{"future build", "build id = 9999", "build id = 3190", "", "", false},
		{"older build", "build id = 03187", "", "Version 1.12.5", "", true},
		{"older readme", "", "", "Version 1.10.0", "1.10.0", true},
		{"future readme", "", "", "Version 1.12.6", "1.12.6", true},
	} {
		t.Run(tc.name, func(t *testing.T) {
			root := t.TempDir()
			fixture(t, root)
			for file, data := range map[string]string{"buildID64.txt": tc.build64, "buildID.txt": tc.legacy, "readme.txt": tc.readme} {
				if data != "" {
					write(t, filepath.Join(root, file), data)
				}
			}
			version, err := Validate(root)
			if version != tc.want || (err != nil) != tc.reject {
				t.Fatalf("Validate = (%q, %v)", version, err)
			}
		})
	}
}

func TestRejectPartialGame(t *testing.T) {
	for _, name := range []string{gameExecutable, "GameData/Squad", "KSP_x64_Data/Managed/Assembly-CSharp.dll"} {
		t.Run(name, func(t *testing.T) {
			root := t.TempDir()
			fixture(t, root)
			path := filepath.Join(root, name)
			if err := os.Remove(path); err != nil {
				t.Fatal(err)
			}
			if _, err := Validate(root); err == nil {
				t.Fatal("missing game component accepted")
			}
			if name == "GameData/Squad" {
				write(t, path, "file")
			} else if err := os.Mkdir(path, 0700); err != nil {
				t.Fatal(err)
			}
			if _, err := Validate(root); err == nil {
				t.Fatal("incorrect file type accepted")
			}
		})
	}
}

func TestRejectLinks(t *testing.T) {
	for _, name := range []string{"ancestor", ".", gameExecutable, "GameData", "GameData/Squad", "KSP_x64_Data/Managed", "KSP_x64_Data/Managed/Assembly-CSharp.dll", "buildID64.txt", "readme.txt"} {
		t.Run(name, func(t *testing.T) {
			base := t.TempDir()
			root := filepath.Join(base, "parent", "Game")
			fixture(t, root)
			write(t, filepath.Join(root, "buildID64.txt"), "unrecognized")
			write(t, filepath.Join(root, "readme.txt"), "Version 1.12.5")
			path := filepath.Join(root, name)
			if name == "ancestor" {
				path = filepath.Dir(root)
			}
			dest := filepath.Join(base, "actual")
			if err := os.Rename(path, dest); err != nil {
				t.Fatal(err)
			}
			if err := os.Symlink(dest, path); err != nil {
				if runtime.GOOS == "windows" {
					t.Skipf("Windows symlinks unavailable (%v)", err)
				}
				t.Fatal(err)
			}
			if _, err := Validate(root); err == nil {
				t.Fatal("linked path accepted")
			}
		})
	}
}

func TestRejectUnsafeNames(t *testing.T) {
	parent := t.TempDir()
	invalid := []string{"", ".", "../game", "relative/game", parent + "/../game", parent + "\x00"}
	if runtime.GOOS == "windows" {
		invalid = append(invalid, "\\\\server\\share", "\\\\?\\C:\\game", "\\\\.\\C:\\game", "C:game", "C:\\foo:ads", "C:\\game.\\data", "C:\\game \\data", "C:\\aux\\game", "C:\\..\\game")
	}
	for _, name := range invalid {
		if localPath(name) {
			t.Errorf("accepted unsafe path %q", name)
		}
	}
}

func TestSteamDiscovery(t *testing.T) {
	root := t.TempDir()
	steam := filepath.Join(root, "Steam")
	modern := filepath.Join(root, "Games é")
	legacy := filepath.Join(root, "Library 2")
	missing := filepath.Join(root, "Missing")
	extra := filepath.Join(root, "Portable game")
	old := filepath.Join(root, "Wrong version")
	game := func(dir, name string) string { return filepath.Join(dir, "steamapps", "common", name) }
	standard := game(steam, steamGame)
	custom := game(modern, "Custom KSP folder")
	older := game(legacy, steamGame)
	outside := filepath.Join(legacy, "steamapps", "outside")
	for _, dir := range []string{standard, custom, older, extra, old, outside} {
		fixture(t, dir)
	}
	write(t, filepath.Join(old, "buildID64.txt"), "build id = 03187")
	write(t, filepath.Join(steam, "steamapps", "libraryfolders.vdf"),
		"\uFEFF\"libraryfolders\"\r\n{\r\n\t\"1\"\r\n\t{\r\n\t\t\"path\"\t\t"+strconv.Quote(modern)+"\r\n\t\t\"apps\"\r\n\t\t{\r\n\t\t\t\"220200\" \"1\"\r\n\t\t}\r\n\t}\r\n\t\"path\" "+strconv.Quote(missing)+"\r\n}\r\n")
	write(t, filepath.Join(steam, "config", "libraryfolders.vdf"), "\"1\" "+strconv.Quote(legacy)+"\n")
	write(t, filepath.Join(modern, "steamapps", "appmanifest_220200.acf"), "  \"installdir\" \"Custom KSP folder\"\n")
	write(t, filepath.Join(legacy, "steamapps", "appmanifest_220200.acf"), "\"installdir\" \"../outside\"\n")
	got := findGames([]string{steam, steam, "", missing}, []string{extra, old, extra, standard})
	if want := []string{standard, custom, older, extra}; !slices.Equal(got, want) {
		t.Fatalf("found %q, want %q", got, want)
	}
}

func TestShellInputs(t *testing.T) {
	for _, raw := range []string{"http://127.0.0.1:45455/#token", "http://localhost:34567/", "http://[::1]:80/"} {
		if !validUI(raw) {
			t.Errorf("rejected manager URL %q", raw)
		}
	}
	for _, raw := range []string{"", "file:///", "http://127.0.0.1/", "http://127.0.0.1:0/", "http://localhost:65536/", "http://other:1234/", "http://user@localhost:83/", "http://localhost:1234/\" --other", "http://localhost:12/\\test", "https://localhost:443/"} {
		if validUI(raw) {
			t.Errorf("accepted external or malformed URL %q", raw)
		}
	}
	if len(launchArgs(false)) != 0 || !slices.Equal(launchArgs(true), []string{"-farbound-smoke"}) {
		t.Fatal("unexpected game arguments")
	}
}
