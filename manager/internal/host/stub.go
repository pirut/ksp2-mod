//go:build !windows

package host

import (
	"errors"
	"fmt"
	"os"
)

// Non-Windows builds support headless file tests only.
var errPlatform = errors.New("This action requires Windows.")

func reparsePoint(os.FileInfo) bool     { return false }
func Discover() []string                { return []string{} }
func Running() (bool, error)            { return false, nil }
func Acquire() (func(), error)          { return func() {}, nil }
func PickFolder(string) (string, error) { return "", errPlatform }
func Launch(string, bool) error         { return errPlatform }
func Reveal(string) error               { return errPlatform }
func OpenUI(string) error               { return errPlatform }
func Alert(text string)                 { fmt.Fprintln(os.Stderr, text) }
func localDrive(string) bool            { return true }
