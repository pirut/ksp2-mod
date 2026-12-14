//go:build windows

package library

import (
	"io/fs"
	"syscall"
)

// Junctions and some cloud reparse points are not reported as ModeSymlink.
func reparse(info fs.FileInfo) bool {
	data, ok := info.Sys().(*syscall.Win32FileAttributeData)
	return !ok || data.FileAttributes&syscall.FILE_ATTRIBUTE_REPARSE_POINT != 0
}
