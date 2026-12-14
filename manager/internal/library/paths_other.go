//go:build !windows

package library

import "io/fs"

func reparse(fs.FileInfo) bool { return false }
