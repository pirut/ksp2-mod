package host

import (
	"os"
	"os/exec"
	"path/filepath"
	"strings"
	"testing"
	"time"
)

// Run alone on Windows CI. The temporary child has the game's filename so
// parallel installation tests would (correctly) see a running game.
func TestNativeLaunch(t *testing.T) {
	if os.Getenv("FARBOUND_TEST_LAUNCH") != "1" {
		t.Skip("Run in isolation on a Windows test machine")
	}
	if running, err := Running(); err != nil || running {
		t.Fatalf("Expected no running game. %v", err)
	}
	unlock, err := Acquire()
	if err != nil {
		t.Fatal(err)
	}
	defer unlock()
	if again, err := Acquire(); err == nil {
		again()
		t.Fatal("Second manager instance accepted")
	}
	dir := filepath.Join(t.TempDir(), "Test Profile")
	// Unlike the file-only fixtures, leave KSP_x64.exe absent for the linker.
	write(t, filepath.Join(dir, "GameData", "Squad", "stock.cfg"), "fixture")
	write(t, filepath.Join(dir, "KSP_x64_Data", "Managed", "Assembly-CSharp.dll"), "fixture")
	expectedDir, err := os.Stat(dir)
	if err != nil {
		t.Fatal(err)
	}
	src := filepath.Join(dir, "probe.go")
	write(t, src, `package main

import (
 "os"
 "strings"
 "time"
)
func main() {
 dir,_:=os.Getwd()
 data:=dir+"|"+strings.Join(os.Args[1:],",")
 if os.WriteFile("launch.txt",[]byte(data),0600)!=nil{os.Exit(1)}
 for i:=0;i<200;i++{
  if _,err:=os.Stat("done");err==nil{return}
  time.Sleep(50*time.Millisecond)
 }
}
`)
	if output, err := exec.Command("go", "build", "-o", filepath.Join(dir, gameExecutable), src).CombinedOutput(); err != nil {
		t.Fatalf("%s %v", output, err)
	}
	for _, smoke := range []bool{false, true} {
		probe := filepath.Join(dir, "launch.txt")
		done := filepath.Join(dir, "done")
		if err := Launch(dir, smoke); err != nil {
			t.Fatal(err)
		}
		until := time.Now().Add(12 * time.Second)
		var data []byte
		for time.Now().Before(until) {
			data, _ = os.ReadFile(probe)
			if len(data) > 0 {
				break
			}
			time.Sleep(50 * time.Millisecond)
		}
		// The runner may use both a long path and an 8.3 alias for its temporary folder.
		cwd, args, reported := strings.Cut(string(data), "|")
		actualDir, statErr := os.Stat(cwd)
		wantArgs := ""
		if smoke {
			wantArgs = "-farbound-smoke"
		}
		if !reported || statErr != nil || !os.SameFile(actualDir, expectedDir) || args != wantArgs {
			t.Errorf("Child reported %q, wanted directory %q with arguments %q", data, dir, wantArgs)
		}
		if running, err := Running(); err != nil || !running {
			t.Errorf("Process not found. %v", err)
		}
		if err := Launch(dir, false); err == nil {
			t.Error("Allowed a second launch")
		}
		write(t, done, "exit")
		until = time.Now().Add(13 * time.Second)
		for {
			running, err := Running()
			if err != nil || time.Now().After(until) {
				t.Fatalf("Test process did not exit cleanly. %v", err)
			}
			if !running {
				break
			}
			time.Sleep(75 * time.Millisecond)
		}
		if err := os.Remove(done); err != nil {
			t.Fatal(err)
		}
		if err := os.Remove(probe); err != nil {
			t.Fatal(err)
		}
	}
}
