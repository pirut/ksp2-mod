//go:build !windows

package addons

import (
	"fmt"
	"io/fs"
	"os"
)

func linked(info fs.FileInfo) bool { return info.Mode()&fs.ModeSymlink != 0 }

// Portable fallback for headless tests. The desktop app uses MoveFile on Windows.
func moveNew(old, new string) error {
	if _, err := os.Lstat(new); !os.IsNotExist(err) {
		if err != nil {
			return err
		}
		return fmt.Errorf("destination already exists: %s", new)
	}
	return os.Rename(old, new)
}
