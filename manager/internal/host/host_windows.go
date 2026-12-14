package host

import (
	"errors"
	"fmt"
	"os"
	"os/exec"
	"path/filepath"
	"strings"
	"sync"
	"syscall"
	"unsafe"
)

var kernel = syscall.NewLazyDLL("kernel32.dll")

func localDrive(path string) bool {
	name, err := syscall.UTF16PtrFromString(filepath.VolumeName(path) + "\\")
	if err != nil {
		return false
	}
	kind, _, _ := kernel.NewProc("GetDriveTypeW").Call(uintptr(unsafe.Pointer(name)))
	// Local removable storage, fixed disks and RAM disks.
	return kind == 2 || kind == 3 || kind == 6
}

func reparsePoint(info os.FileInfo) bool {
	attrs, ok := info.Sys().(*syscall.Win32FileAttributeData)
	return !ok || attrs.FileAttributes&syscall.FILE_ATTRIBUTE_REPARSE_POINT != 0
}

// Acquire keeps a named object alive until release or process exit. It uses
// the existence of the object, so there is no thread-affine mutex ownership.
func Acquire() (func(), error) {
	name, _ := syscall.UTF16PtrFromString("Local\\Farbound.ModManager")
	h, _, err := kernel.NewProc("CreateMutexW").Call(0, 0, uintptr(unsafe.Pointer(name)))
	if h == 0 {
		return nil, fmt.Errorf("Cannot obtain the manager lock (%w).", err)
	}
	closeHandle := sync.OnceFunc(func() { _ = syscall.CloseHandle(syscall.Handle(h)) })
	if errors.Is(err, syscall.ERROR_ALREADY_EXISTS) {
		closeHandle()
		return nil, errors.New("Farbound Manager is already open. Choose Exit manager there, or wait up to four minutes after closing its window.")
	}
	return closeHandle, nil
}

// Running enumerates names only. A failed snapshot or interrupted enumeration
// must never be interpreted as permission to change game files.
func Running() (bool, error) {
	snap, err := syscall.CreateToolhelp32Snapshot(syscall.TH32CS_SNAPPROCESS, 0)
	if err != nil {
		return false, err
	}
	defer syscall.CloseHandle(snap)
	var entry syscall.ProcessEntry32
	entry.Size = uint32(unsafe.Sizeof(entry))
	if err := syscall.Process32First(snap, &entry); err != nil {
		return false, err
	}
	for {
		if strings.EqualFold(syscall.UTF16ToString(entry.ExeFile[:]), gameExecutable) {
			return true, nil
		}
		err = syscall.Process32Next(snap, &entry)
		if errors.Is(err, syscall.ERROR_NO_MORE_FILES) {
			return false, nil
		}
		if err != nil {
			return false, err
		}
	}
}

// Launch starts the selected installation directly, with its own working
// directory and without passing any user-controlled command arguments.
func Launch(root string, smoke bool) error {
	if _, err := Validate(root); err != nil {
		return err
	}
	if running, err := Running(); err != nil {
		return fmt.Errorf("Unable to check whether KSP is running (%w).", err)
	} else if running {
		return errors.New("Close KSP before launching another copy.")
	}
	return start(filepath.Join(root, gameExecutable), launchArgs(smoke)...)
}

func start(binary string, args ...string) error {
	cmd := exec.Command(binary, args...)
	cmd.Dir = filepath.Dir(binary)
	if err := cmd.Start(); err != nil {
		return err
	}
	return cmd.Process.Release()
}

// OpenUI prefers an app window without managing browser processes or
// changing the user's browser settings. Fall back to the default handler.
func OpenUI(raw string) error {
	if !validUI(raw) {
		return errors.New("Invalid local manager URL.")
	}
	for _, candidate := range []string{"Microsoft/Edge/Application/msedge.exe", "Google/Chrome/Application/chrome.exe"} {
		for _, base := range []string{"ProgramFiles(x86)", "ProgramFiles", "LOCALAPPDATA"} {
			root := os.Getenv(base)
			if !localPath(root) {
				continue
			}
			binary := filepath.Join(root, candidate)
			if ValidateFolder(filepath.Dir(binary)) != nil || plainItem(binary, false) != nil {
				continue
			}
			if start(binary, "--app="+raw, "--window-size=1220,820") == nil {
				return nil
			}
		}
	}
	return shellOpen(raw)
}

func Reveal(dir string) error {
	if err := ValidateFolder(dir); err != nil {
		return err
	}
	return shellOpen(filepath.Clean(dir))
}

// regString performs a bounded, read-only lookup. Missing or malformed entries
// simply leave the well-known install locations and manual picker available.
func regString(hive syscall.Handle, key, value string, view uint32) string {
	path, _ := syscall.UTF16PtrFromString(key)
	name, _ := syscall.UTF16PtrFromString(value)
	var handle syscall.Handle
	if syscall.RegOpenKeyEx(hive, path, 0, syscall.KEY_QUERY_VALUE|view, &handle) != nil {
		return ""
	}
	defer syscall.RegCloseKey(handle)
	var data [32768]uint16
	var kind uint32
	size := uint32(unsafe.Sizeof(data))
	if syscall.RegQueryValueEx(handle, name, nil, &kind, (*byte)(unsafe.Pointer(&data[0])), &size) != nil || kind != syscall.REG_SZ || size%2 != 0 || size > uint32(unsafe.Sizeof(data)) {
		return ""
	}
	return syscall.UTF16ToString(data[:size/2])
}

// Discover reads Steam's library records and probes known folders only.
// Manual selection is always available for copies elsewhere.
func Discover() []string {
	const valve = "Software\\Valve\\Steam"
	steam := []string{
		regString(syscall.HKEY_CURRENT_USER, valve, "SteamPath", 0),
		regString(syscall.HKEY_LOCAL_MACHINE, valve, "InstallPath", syscall.KEY_WOW64_32KEY),
		regString(syscall.HKEY_LOCAL_MACHINE, valve, "InstallPath", syscall.KEY_WOW64_64KEY),
	}
	var common []string
	if exe, err := os.Executable(); err == nil {
		common = append(common, filepath.Dir(exe))
	}
	for _, key := range []string{"ProgramFiles(x86)", "ProgramFiles", "USERPROFILE", "SystemDrive"} {
		dir := os.Getenv(key)
		if key == "SystemDrive" {
			dir += "\\"
		}
		if !localPath(dir) {
			continue
		}
		steam = append(steam, filepath.Join(dir, "Steam"), filepath.Join(dir, "SteamLibrary"))
		for _, path := range []string{steamGame, "Games/" + steamGame, "GOG Games/" + steamGame, "GOG Galaxy/Games/" + steamGame, "Epic Games/KerbalSpaceProgram", "Epic Games/KerbalSpaceProgram/English", "Epic Games/" + steamGame} {
			common = append(common, filepath.Join(dir, path))
		}
	}
	return findGames(steam, common)
}
