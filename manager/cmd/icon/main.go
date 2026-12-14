// Command icon renders Farbound's mark and writes a Windows x64 COFF resource.
// Run from the manager directory before go build. No resource compiler needed.
package main

import (
	"bytes"
	"debug/pe"
	"encoding/binary"
	"image"
	"image/color"
	"image/png"
	"math"
	"os"
)

const output = "launcher_windows_amd64.syso"

var sizes = []int{16, 20, 24, 32, 40, 48, 64, 96, 128, 256}

// Coordinates are in a 256-unit square. Turn the frame so the paper rocket
// points northeast and give each half of the folded sheet its own shade.
func sample(x, y, stroke float64) uint32 {
	x -= 128
	y -= 128
	dx, dy := max(0, math.Abs(x)-69), max(0, math.Abs(y)-69)
	if dx*dx+dy*dy > 54*54 {
		return 0
	}
	const dark = 0x101822
	ink := uint32(dark)
	if dx*dx+dy*dy > 52*52 {
		ink = 0x283944
	}

	// An oblique orbit with a brighter near arc.
	u, v := 0.8660254*x-0.5*y, 0.5*x+0.8660254*y
	dist := u*u/(116*116) + v*v/(75*75)
	if math.Abs(dist-1) < stroke {
		t := (1 + v/80) / 2
		ink = uint32(15+88*t)<<16 | uint32(103+130*t)<<8 | uint32(107+98*t)
	}
	a, b := (x-y)*math.Sqrt2/2, (x+y)*math.Sqrt2/2
	w := math.Abs(b)
	if a >= -91 && a <= -37-w/3 && w < (a+91)*.27 {
		return 0x93ffe4
	}
	if a <= 92-w*2.57 && a >= -20-w*.4 {
		if b > 0 && a <= 46-w*1.68 {
			return 0x0f676b
		}
		return 0x68edd0
	}
	return ink
}

func render(size int) []byte {
	img := image.NewNRGBA(image.Rect(0, 0, size, size))
	const aa = 8
	step := 256 / float64(size*aa)
	// Widen the orbital stroke at small sizes so it survives taskbar scaling.
	stroke := math.Max(.085, 2.65/float64(size))
	for y := range size {
		for x := range size {
			var r, g, b, n int
			for j := range aa {
				for i := range aa {
					rgb := sample((float64(x*aa+i)+.5)*step, (float64(y*aa+j)+.5)*step, stroke)
					if rgb != 0 {
						r += int(rgb >> 16)
						g += int(rgb >> 8 & 255)
						b += int(rgb & 255)
						n++
					}
				}
			}
			if n > 0 {
				img.SetNRGBA(x, y, color.NRGBA{uint8(r / n), uint8(g / n), uint8(b / n), uint8((255*n + aa*aa/2) / (aa * aa))})
			}
		}
	}
	var buf bytes.Buffer
	if err := png.Encode(&buf, img); err != nil {
		panic(err)
	}
	return buf.Bytes()
}

var le = binary.LittleEndian

func artwork() [][]byte {
	// GRPICONDIR has a six-byte header and one 14-byte record per RT_ICON.
	group := make([]byte, 6+14*len(sizes))
	le.PutUint16(group[2:], 1)
	le.PutUint16(group[4:], uint16(len(sizes)))
	var payloads [][]byte
	for i, size := range sizes {
		data := render(size)
		record := group[6+14*i:]
		record[0], record[1] = byte(size), byte(size) // 0 denotes 256 px
		le.PutUint16(record[4:], 1)
		le.PutUint16(record[6:], 32)
		le.PutUint32(record[8:], uint32(len(data)))
		le.PutUint16(record[12:], uint16(i+1))
		payloads = append(payloads, data)
	}
	return append(payloads, group)
}

func resources(payloads [][]byte) ([]byte, []pe.Reloc) {
	// Resource directories have a 16-byte header and 8-byte entries. The
	// three levels are resource type, numeric ID and language (neutral).
	const directory = 1 << 31
	var data []byte
	table := func(n int) int {
		pos := len(data)
		data = append(data, make([]byte, 16+n*8)...)
		le.PutUint16(data[pos+14:], uint16(n))
		return pos
	}
	entry := func(pos, index, id, target int) {
		offset := pos + 16 + index*8
		le.PutUint32(data[offset:], uint32(id))
		le.PutUint32(data[offset+4:], uint32(target))
	}
	root := table(2)
	icons := table(len(payloads) - 1)
	group := table(1)
	entry(root, 0, 3, directory|icons)  // RT_ICON
	entry(root, 1, 14, directory|group) // RT_GROUP_ICON
	languages := make([]int, len(payloads))
	for i := range payloads {
		languages[i] = table(1)
		if i == len(payloads)-1 {
			entry(group, 0, 1, directory|languages[i])
		} else {
			entry(icons, i, i+1, directory|languages[i])
		}
	}
	start := len(data)
	data = append(data, make([]byte, len(payloads)*16)...)
	var relocs []pe.Reloc
	for i, payload := range payloads {
		desc := start + i*16
		entry(languages[i], 0, 0, desc)
		le.PutUint32(data[desc:], uint32(len(data)))
		le.PutUint32(data[desc+4:], uint32(len(payload)))
		// IMAGE_REL_AMD64_ADDR32NB adds the final section RVA to this offset.
		relocs = append(relocs, pe.Reloc{VirtualAddress: uint32(desc), Type: 3})
		data = append(data, payload...)
		for len(data)%4 != 0 {
			data = append(data, 0)
		}
	}
	return data, relocs
}

func object() []byte {
	data, rels := resources(artwork())
	name := [8]byte{'.', 'r', 's', 'r', 'c'}
	section := pe.SectionHeader32{
		Name:                name,
		PointerToRawData:    uint32(binary.Size(pe.FileHeader{}) + binary.Size(pe.SectionHeader32{})),
		SizeOfRawData:       uint32(len(data)),
		NumberOfRelocations: uint16(len(rels)),
		Characteristics:     pe.IMAGE_SCN_CNT_INITIALIZED_DATA | pe.IMAGE_SCN_MEM_READ | 0x00300000, // align 4
	}
	section.PointerToRelocations = section.PointerToRawData + section.SizeOfRawData
	file := pe.FileHeader{Machine: pe.IMAGE_FILE_MACHINE_AMD64, NumberOfSections: 1,
		PointerToSymbolTable: section.PointerToRelocations + uint32(binary.Size(rels)), NumberOfSymbols: 2}
	symbol := pe.COFFSymbol{Name: name, SectionNumber: 1, StorageClass: 3, NumberOfAuxSymbols: 1}
	aux := pe.COFFSymbolAuxFormat5{Size: section.SizeOfRawData, NumRelocs: section.NumberOfRelocations, SecNum: 1}
	var buf bytes.Buffer
	for _, record := range []any{file, section, data, rels, symbol, aux, uint32(4)} { // empty string table
		if err := binary.Write(&buf, le, record); err != nil {
			panic(err)
		}
	}
	return buf.Bytes()
}

func main() {
	if err := os.WriteFile(output, object(), 0644); err != nil {
		panic(err)
	}
}
