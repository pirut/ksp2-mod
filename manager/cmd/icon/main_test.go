package main

import (
	"bytes"
	"debug/pe"
	"image/png"
	"os"
	"os/exec"
	"path/filepath"
	"testing"
)

// Link a minimal application without launching it, then follow the linked
// resource directory as Windows would. This tests relocation addends as well
// as the PNGs and the group icon's references to individual size variants.
func TestLinkedIcon(t *testing.T) {
	dir := t.TempDir()
	for file, content := range map[string][]byte{output: object(), "main.go": []byte("package main\nfunc main() {}\n")} {
		if err := os.WriteFile(filepath.Join(dir, file), content, 0600); err != nil {
			t.Fatal(err)
		}
	}
	cmd := exec.Command("go", "build", "-ldflags=-H=windowsgui -s -w", "-o", "shell.exe", ".")
	cmd.Dir = dir
	cmd.Env = append(os.Environ(), "GOOS=windows", "GOARCH=amd64", "GO111MODULE=off", "CGO_ENABLED=0", "GOWORK=off")
	if out, err := cmd.CombinedOutput(); err != nil {
		t.Fatalf("go build failed (%v) %s", err, out)
	}
	file, err := pe.Open(filepath.Join(dir, "shell.exe"))
	if err != nil {
		t.Fatal(err)
	}
	defer file.Close()
	section := file.Section(".rsrc")
	header := file.OptionalHeader.(*pe.OptionalHeader64)
	r := header.DataDirectory[pe.IMAGE_DIRECTORY_ENTRY_RESOURCE]
	if section == nil || r.VirtualAddress != section.VirtualAddress || r.Size != section.VirtualSize {
		t.Fatal("resource directory missing")
	}
	data, err := section.Data()
	if err != nil {
		t.Fatal(err)
	}
	lookup := func(offset, id uint32) uint32 {
		for i := uint16(0); i < le.Uint16(data[offset+14:]); i++ {
			e := data[offset+16+8*uint32(i):]
			if le.Uint32(e) == id {
				return le.Uint32(e[4:])
			}
		}
		t.Fatalf("resource ID %d missing", id)
		return 0
	}
	get := func(kind, id uint32) []byte {
		const subdir = 1 << 31
		typ := lookup(0, kind)
		name := lookup(typ&^subdir, id)
		leaf := lookup(name&^subdir, 0)
		if typ&subdir == 0 || name&subdir == 0 || leaf&subdir != 0 {
			t.Fatal("invalid directory type")
		}
		start := le.Uint32(data[leaf:]) - r.VirtualAddress
		end := start + le.Uint32(data[leaf+4:])
		if start%4 != 0 || end > r.Size {
			t.Fatal("invalid resource alignment or RVA")
		}
		return data[start:end]
	}
	group := get(14, 1)
	if le.Uint16(group[2:]) != 1 || int(le.Uint16(group[4:])) != len(sizes) {
		t.Fatal("wrong group format")
	}
	for i, size := range sizes {
		entry := group[6+14*i:]
		raw := get(3, uint32(le.Uint16(entry[12:])))
		if entry[0] != byte(size) || entry[1] != byte(size) || le.Uint16(entry[6:]) != 32 || int(le.Uint32(entry[8:])) != len(raw) {
			t.Fatalf("invalid %d px icon record", size)
		}
		img, err := png.Decode(bytes.NewReader(raw))
		if err != nil {
			t.Fatal(err)
		}
		if img.Bounds().Dx() != size || img.Bounds().Dy() != size {
			t.Fatalf("wrong PNG size %v", img.Bounds())
		}
		if _, _, _, a := img.At(0, 0).RGBA(); a != 0 {
			t.Fatal("opaque corners")
		}
	}
}
