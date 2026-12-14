package host

import (
	"fmt"
	"os"
	"path/filepath"
	"runtime"
	"sync"
	"syscall"
	"unsafe"
)

// Resolve optional libraries from System32, independent of the selected game
// directory or the folder into which the manager was unpacked.
func systemDLL(name string) func() (*syscall.LazyDLL, error) {
	return sync.OnceValues(func() (*syscall.LazyDLL, error) {
		var dir [32768]uint16
		n, _, err := kernel.NewProc("GetSystemDirectoryW").Call(uintptr(unsafe.Pointer(&dir[0])), uintptr(len(dir)))
		if n == 0 || n >= uintptr(len(dir)) {
			return nil, fmt.Errorf("Cannot locate the Windows system directory (%w).", err)
		}
		dll := syscall.NewLazyDLL(filepath.Join(syscall.UTF16ToString(dir[:n]), name))
		return dll, dll.Load()
	})
}

var (
	ole32   = systemDLL("ole32.dll")
	shell32 = systemDLL("shell32.dll")
	user32  = systemDLL("user32.dll")
)

func Alert(text string) {
	body, err := syscall.UTF16PtrFromString(text)
	user, loadErr := user32()
	if err != nil || loadErr != nil {
		fmt.Fprintln(os.Stderr, text)
		return
	}
	title, _ := syscall.UTF16PtrFromString("Farbound Manager")
	user.NewProc("MessageBoxW").Call(0, uintptr(unsafe.Pointer(body)), uintptr(unsafe.Pointer(title)), 0x10)
}

// Shell extensions and the file dialog must run in a single-threaded COM
// apartment. Balance successful initialization on exactly the same thread.
func apartment() (*syscall.LazyDLL, func(), error) {
	ole, err := ole32()
	if err != nil {
		return nil, nil, err
	}
	runtime.LockOSThread()
	hr, _, _ := ole.NewProc("CoInitializeEx").Call(0, 2|4) // STA, disable OLE 1 DDE
	if int32(hr) < 0 {
		runtime.UnlockOSThread()
		return nil, nil, fmt.Errorf("Cannot initialize the Windows shell (0x%08X).", uint32(hr))
	}
	return ole, func() { ole.NewProc("CoUninitialize").Call(); runtime.UnlockOSThread() }, nil
}

func shellOpen(target string) error {
	file, err := syscall.UTF16PtrFromString(target)
	if err != nil {
		return err
	}
	shell, err := shell32()
	if err != nil {
		return err
	}
	_, done, err := apartment()
	if err != nil {
		return err
	}
	defer done()
	verb, _ := syscall.UTF16PtrFromString("open")
	result, _, _ := shell.NewProc("ShellExecuteW").Call(0, uintptr(unsafe.Pointer(verb)), uintptr(unsafe.Pointer(file)), 0, 0, 1)
	if result <= 32 {
		return fmt.Errorf("Windows could not open the requested location (shell code %d).", result)
	}
	return nil
}

// Win32 COM interfaces from shobjidl_core.h. Only the needed vtable prefix
// is declared, with unused method slots left in place for the native ABI.
type fileDialog struct {
	methods *struct {
		_                      [2]uintptr // IUnknown
		release, show          uintptr
		_                      [5]uintptr // IFileDialog
		setOptions, getOptions uintptr
		_                      [6]uintptr
		setTitle               uintptr
		_                      [2]uintptr
		getResult              uintptr
	}
}
type shellItem struct {
	methods *struct {
		_              [2]uintptr
		release        uintptr
		_              [2]uintptr
		getDisplayName uintptr
	}
}

func pickerError(hr uintptr) error {
	return fmt.Errorf("Windows folder selection failed (0x%08X).", uint32(hr))
}

// PickFolder shows the native File Open dialog in folder selection mode.
// Cancel returns an empty path without an error or an implicit selection.
func PickFolder(title string) (string, error) {
	caption, err := syscall.UTF16PtrFromString(title)
	if err != nil {
		return "", err
	}
	ole, done, err := apartment()
	if err != nil {
		return "", err
	}
	defer done()
	class := syscall.GUID{Data1: 0xdc1c5a9c, Data2: 0xe88a, Data3: 0x4dde, Data4: [8]byte{0xa5, 0xa1, 0x60, 0xf8, 0x2a, 0x20, 0xae, 0xf7}}
	iid := syscall.GUID{Data1: 0xd57c7288, Data2: 0xd4ad, Data3: 0x4768, Data4: [8]byte{0xbe, 0x02, 0x9d, 0x96, 0x95, 0x32, 0xd9, 0x60}}
	var dialog *fileDialog
	hr, _, _ := ole.NewProc("CoCreateInstance").Call(uintptr(unsafe.Pointer(&class)), 0, 1, uintptr(unsafe.Pointer(&iid)), uintptr(unsafe.Pointer(&dialog)))
	if int32(hr) < 0 || dialog == nil {
		return "", pickerError(hr)
	}
	defer syscall.SyscallN(dialog.methods.release, uintptr(unsafe.Pointer(dialog)))

	var opts uint32
	hr, _, _ = syscall.SyscallN(dialog.methods.getOptions, uintptr(unsafe.Pointer(dialog)), uintptr(unsafe.Pointer(&opts)))
	if int32(hr) < 0 {
		return "", pickerError(hr)
	}
	// FOS_NOCHANGEDIR, PICKFOLDERS, FORCEFILESYSTEM, PATHMUSTEXIST, DONTADDTORECENT.
	opts |= 0x08 | 0x20 | 0x40 | 0x800 | 0x02000000
	hr, _, _ = syscall.SyscallN(dialog.methods.setOptions, uintptr(unsafe.Pointer(dialog)), uintptr(opts))
	if int32(hr) < 0 {
		return "", pickerError(hr)
	}
	hr, _, _ = syscall.SyscallN(dialog.methods.setTitle, uintptr(unsafe.Pointer(dialog)), uintptr(unsafe.Pointer(caption)))
	if int32(hr) < 0 {
		return "", pickerError(hr)
	}
	hr, _, _ = syscall.SyscallN(dialog.methods.show, uintptr(unsafe.Pointer(dialog)), 0)
	if uint32(hr) == 0x800704c7 {
		return "", nil
	} // HRESULT_FROM_WIN32(ERROR_CANCELLED)
	if int32(hr) < 0 {
		return "", pickerError(hr)
	}

	var item *shellItem
	hr, _, _ = syscall.SyscallN(dialog.methods.getResult, uintptr(unsafe.Pointer(dialog)), uintptr(unsafe.Pointer(&item)))
	if int32(hr) < 0 || item == nil {
		return "", pickerError(hr)
	}
	defer syscall.SyscallN(item.methods.release, uintptr(unsafe.Pointer(item)))
	var path *uint16
	const fileSystemPath = 0x80058000 // SIGDN_FILESYSPATH
	hr, _, _ = syscall.SyscallN(item.methods.getDisplayName, uintptr(unsafe.Pointer(item)), fileSystemPath, uintptr(unsafe.Pointer(&path)))
	if int32(hr) < 0 || path == nil {
		return "", pickerError(hr)
	}
	defer ole.NewProc("CoTaskMemFree").Call(uintptr(unsafe.Pointer(path)))
	n, _, _ := kernel.NewProc("lstrlenW").Call(uintptr(unsafe.Pointer(path)))
	return syscall.UTF16ToString(unsafe.Slice(path, n)), nil
}
