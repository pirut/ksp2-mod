// Package deploy installs the two bundled Farbound editions. It never extracts
// the setup script, readme or other files outside the mod's own game directory.
package deploy

import (
	"archive/zip"
	"bytes"
	"crypto/sha256"
	"encoding/hex"
	"errors"
	"fmt"
	"io"
	"io/fs"
	"path"
	"regexp"
	"strings"
)

const (
	payloadPrefix   = "GameData/Farbound/"
	plugin          = "Plugins/Farbound.dll"
	parts           = "Settlements/SettlementParts.cfg"
	cloudSource     = "Systems/PluginData/Weather/"
	cloudTarget     = "Systems/Weather/"
	maxFileBytes    = 32 << 20
	maxArchiveBytes = 256 << 20
)

type entry struct {
	digest string
	file   *zip.File
}
type catalog map[string]entry

// The caller retains the two trusted, read-only embedded buffers.
type Engine struct {
	core, full, clouds catalog
	version            string
}

// The archive path never comes from a web request. Validate it even when
// reading the hash manifest, and only allow runtime assets shipped by Farbound.
var assetPath = regexp.MustCompile("^(?:(?:Architecture|Exploration|Industry|Propulsion|Settlements|Workshop|Systems)/[A-Za-z0-9_-]+[.]cfg|Systems/PluginData/(?:[A-Za-z0-9_-]+[.]png|Weather/(?:Clouds[.]cfg|[A-Za-z0-9_-]+[.]png)))$")
var deviceName = regexp.MustCompile("(?i)^(?:aux|con|nul|prn|com[0-9]|lpt[0-9])[.]")
var assemblyVersion = regexp.MustCompile("(?s)\\x01\\x00.([0-9]{1,5}[.][0-9]{1,5}[.][0-9]{1,5})[.]0\\x00\\x00")

// Read the informational file version from the managed assembly's metadata.
// This is a label only. We establish integrity using full content hashes.
func versionOf(dll []byte) string {
	marker := assemblyVersion.FindSubmatch(dll)
	if marker == nil || int(marker[0][2]) != len(marker[1])+2 {
		return ""
	}
	return string(marker[1])
}

func New(core, full []byte) (*Engine, error) {
	base, version, err := readCatalog(core)
	if err != nil {
		return nil, fmt.Errorf("core package: %w", err)
	}
	all, fv, err := readCatalog(full)
	if err != nil {
		return nil, fmt.Errorf("full package: %w", err)
	}
	if fv != version {
		return nil, errors.New("Farbound editions have different versions")
	}
	for name, asset := range base {
		if strings.HasPrefix(name, "Systems/") || all[name].digest != asset.digest {
			return nil, fmt.Errorf("editions disagree on %s", name)
		}
	}
	enabled := make(catalog, len(all))
	for name, asset := range all {
		if _, ok := base[name]; !ok && !strings.HasPrefix(name, "Systems/") {
			return nil, fmt.Errorf("missing core file %s", name)
		}
		enabled[name] = asset
		if rest, ok := strings.CutPrefix(name, cloudSource); ok {
			enabled[cloudTarget+rest] = asset
		}
	}
	for _, name := range []string{"Systems/Oriven.cfg", "Systems/Caldris.cfg", cloudSource + "Clouds.cfg"} {
		if _, ok := all[name]; !ok {
			return nil, fmt.Errorf("missing full edition file %s", name)
		}
	}
	return &Engine{base, all, enabled, version}, nil
}

func (e *Engine) files(variant string, weather bool) catalog {
	switch {
	case variant == "core" && !weather:
		return e.core
	case variant == "full" && weather:
		return e.clouds
	case variant == "full":
		return e.full
	default:
		return nil
	}
}

func readCatalog(src []byte) (catalog, string, error) {
	z, err := zip.NewReader(bytes.NewReader(src), int64(len(src)))
	if err != nil {
		return nil, "", err
	}
	files := make(map[string]*zip.File)
	seen := map[string]bool{}
	var manifest *zip.File
	var total uint64
	for _, f := range z.File {
		name := strings.TrimSuffix(f.Name, "/")
		key := strings.ToLower(name)
		if !fs.ValidPath(name) || strings.ContainsAny(name, "\\:\x00") || seen[key] {
			return nil, "", errors.New("invalid or duplicate ZIP path")
		}
		seen[key] = true
		if f.FileInfo().IsDir() {
			continue
		}
		if !f.Mode().IsRegular() {
			return nil, "", errors.New("non-regular ZIP entry")
		}
		if f.Name == "Farbound.sha256" {
			manifest = f
			continue
		}
		rel, inside := strings.CutPrefix(name, payloadPrefix)
		if !inside {
			if strings.HasPrefix(key, "gamedata/") {
				return nil, "", errors.New("unexpected file in GameData")
			}
			continue
		}
		if (rel != plugin && !assetPath.MatchString(rel)) || deviceName.MatchString(path.Base(rel)) {
			return nil, "", fmt.Errorf("unsupported payload path %q", name)
		}
		if f.UncompressedSize64 == 0 || f.UncompressedSize64 > maxFileBytes || len(files) >= 2048 {
			return nil, "", errors.New("invalid payload size")
		}
		total += f.UncompressedSize64
		if total > maxArchiveBytes {
			return nil, "", errors.New("payload is too large")
		}
		files[rel] = f
	}
	if manifest == nil || manifest.UncompressedSize64 > 1<<20 || files[plugin] == nil || files[parts] == nil {
		return nil, "", errors.New("missing manifest or required Farbound files")
	}
	raw, err := unpack(manifest)
	if err != nil {
		return nil, "", err
	}
	result := catalog{}
	var version string
	for _, line := range strings.Split(strings.TrimSuffix(string(raw), "\n"), "\n") {
		digest, name, ok := strings.Cut(strings.TrimSuffix(line, "\r"), "  ")
		f := files[name]
		if !ok || len(digest) != 64 || f == nil || result[name].file != nil {
			return nil, "", errors.New("manifest entry missing, invalid or repeated")
		}
		data, err := unpack(f)
		if err != nil {
			return nil, "", err
		}
		h := sha256.Sum256(data)
		if hex.EncodeToString(h[:]) != digest {
			return nil, "", fmt.Errorf("bundled checksum failed for %s", name)
		}
		if name == plugin {
			if !bytes.HasPrefix(data, []byte("MZ")) {
				return nil, "", errors.New("missing Farbound assembly header")
			}
			version = versionOf(data)
			if version == "" {
				return nil, "", errors.New("missing Farbound assembly version")
			}
		}
		result[name] = entry{digest, f}
	}
	if len(result) != len(files) {
		return nil, "", errors.New("unlisted files in payload")
	}
	return result, version, nil
}

func unpack(f *zip.File) ([]byte, error) {
	r, err := f.Open()
	if err != nil {
		return nil, err
	}
	defer r.Close()
	data, err := io.ReadAll(io.LimitReader(r, int64(f.UncompressedSize64)+1))
	if err != nil {
		return nil, err
	}
	if uint64(len(data)) != f.UncompressedSize64 {
		return nil, errors.New("ZIP length mismatch")
	}
	return data, nil
}
