package addons

import (
	"archive/zip"
	"bytes"
	"context"
	"crypto/sha256"
	"errors"
	"fmt"
	"io"
	"io/fs"
	"net/http"
	"os"
	"path"
	"path/filepath"
	"strings"
)

func githubRedirect(req *http.Request, via []*http.Request) error {
	u := req.URL
	if len(via) < 5 && u.Scheme == "https" && u.User == nil {
		switch u.Host {
		case "github.com", "release-assets.githubusercontent.com", "objects.githubusercontent.com", "github-releases.githubusercontent.com":
			return nil
		}
	}
	return errors.New("unexpected download redirect")
}

func download(ctx context.Context, c *http.Client, p release) ([]byte, error) {
	req, err := http.NewRequestWithContext(ctx, http.MethodGet, p.download, nil)
	if err != nil || req.URL.Scheme != "https" || req.URL.Host != "github.com" || req.URL.User != nil || p.size <= 0 || p.size > 8<<20 {
		return nil, errors.New("invalid release pin")
	}
	req.Header.Set("User-Agent", "Farbound-Manager")
	resp, err := c.Do(req)
	if err != nil {
		// Redirects can include ephemeral credentials. Keep them out of the UI.
		return nil, errors.New("download failed. Check your network or use the linked release")
	}
	defer resp.Body.Close()
	if resp.StatusCode != http.StatusOK {
		return nil, fmt.Errorf("GitHub returned HTTP %d", resp.StatusCode)
	}
	body, err := io.ReadAll(io.LimitReader(resp.Body, p.size+1))
	if err != nil || int64(len(body)) != p.size {
		return nil, errors.New("download size mismatch")
	}
	if fmt.Sprintf("%x", sha256.Sum256(body)) != p.digest {
		return nil, errors.New("SHA-256 mismatch. The release may have changed")
	}
	return body, nil
}

// Match only the CKAN install target. In particular, bundled copies of other
// projects in the Kopernicus archive never get installed from that archive.
func memberPath(name string, p release) (string, error) {
	if !fs.ValidPath(name) || strings.ContainsAny(name, `\:<>"|?*`) {
		return "", errors.New("invalid archive path")
	}
	parts := strings.Split(name, "/")
	for _, s := range parts {
		if s == "." || strings.HasSuffix(s, ".") || strings.HasSuffix(s, " ") {
			return "", errors.New("invalid archive path")
		}
		base, _, _ := strings.Cut(s, ".")
		upper := strings.ToUpper(base)
		switch upper {
		case "CON", "AUX", "PRN", "NUL", "CONIN$", "CONOUT$":
			return "", errors.New("reserved archive name")
		}
		if len(upper) == 4 && (strings.HasPrefix(upper, "COM") || strings.HasPrefix(upper, "LPT")) && upper[3] >= '0' && upper[3] <= '9' {
			return "", errors.New("reserved archive name")
		}
	}
	if _, err := filepath.Localize(name); err != nil {
		return "", err
	}
	if p.id == "ModuleManager" {
		if strings.EqualFold(path.Base(name), p.target) {
			return p.target, nil
		}
		return "", nil
	}
	for i, part := range parts {
		if strings.EqualFold(part, "GameData") {
			parts = parts[i+1:]
			break
		}
	}
	if len(parts) < 2 || !strings.EqualFold(parts[0], p.target) {
		return "", nil
	}
	switch strings.ToLower(path.Ext(name)) {
	case ".exe", ".com", ".bat", ".cmd", ".ps1", ".psm1", ".vbs", ".vbe", ".wsf", ".wsh", ".js", ".jse", ".scr", ".pif", ".msi", ".hta", ".lnk", ".url", ".sh":
		return "", errors.New("unexpected program or script in plugin folder")
	}
	parts[0] = p.target
	return strings.Join(parts, "/"), nil
}

func unpack(data []byte, stage *os.Root, p release) error {
	z, err := zip.NewReader(bytes.NewReader(data), int64(len(data)))
	if err != nil {
		return err
	}
	if len(z.File) > 2048 {
		return errors.New("too many archive members")
	}
	var total uint64
	seen := map[string]bool{}
	for _, file := range z.File {
		name, err := memberPath(strings.TrimSuffix(file.Name, "/"), p)
		if err != nil {
			return err
		}
		if file.Mode()&fs.ModeSymlink != 0 {
			return errors.New("linked archive member")
		}
		if name == "" || file.FileInfo().IsDir() {
			continue
		}
		if !file.Mode().IsRegular() {
			return errors.New("special archive member")
		}
		if file.UncompressedSize64 > 32<<20-total {
			return errors.New("oversized archive member")
		}
		total += file.UncompressedSize64
		key := strings.ToLower(name)
		if seen[key] {
			return errors.New("duplicate archive member")
		}
		seen[key] = true
		if err := writeMember(stage, name, file); err != nil {
			return err
		}
	}
	if len(seen) == 0 {
		return errors.New("expected plugin not found in this archive")
	}
	return nil
}

func writeMember(stage *os.Root, name string, z *zip.File) error {
	local := filepath.FromSlash(name)
	// os.Root in Go 1.24 has Mkdir but no MkdirAll. Never follow links
	// supplied by a zip member or write outside the staging tree.
	for i, c := range name {
		if c == '/' {
			dir := filepath.FromSlash(name[:i])
			if err := stage.Mkdir(dir, 0700); err != nil && !os.IsExist(err) {
				return err
			}
			if entry, err := stage.Lstat(dir); err != nil || linked(entry) || !entry.IsDir() {
				return errors.New("invalid staging directory")
			}
		}
	}
	in, err := z.Open()
	if err != nil {
		return err
	}
	defer in.Close()
	out, err := stage.OpenFile(local, os.O_WRONLY|os.O_CREATE|os.O_EXCL, 0600)
	if err != nil {
		return err
	}
	n, err := io.Copy(out, io.LimitReader(in, int64(z.UncompressedSize64)+1))
	closeErr := out.Close()
	if err != nil {
		return err
	}
	if uint64(n) != z.UncompressedSize64 {
		return io.ErrUnexpectedEOF
	}
	return closeErr
}
