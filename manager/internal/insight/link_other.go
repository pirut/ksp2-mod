//go:build !windows

package insight

import "io/fs"

func reparse(fs.FileInfo) bool { return false }
