package addons

import (
	"io/fs"
	"syscall"
)

func linked(info fs.FileInfo) bool {
	data, ok := info.Sys().(*syscall.Win32FileAttributeData)
	return !ok || data.FileAttributes&syscall.FILE_ATTRIBUTE_REPARSE_POINT != 0
}

// MoveFile refuses an existing destination, including an empty directory.
// os.Rename can replace a file on Windows.
func moveNew(old, new string) error {
	src, err := syscall.UTF16PtrFromString(old)
	if err != nil {
		return err
	}
	dst, err := syscall.UTF16PtrFromString(new)
	if err != nil {
		return err
	}
	return syscall.MoveFile(src, dst)
}
