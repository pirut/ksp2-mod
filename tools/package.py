"""Build and check two stand-alone Farbound preview archives with reproducible metadata."""
import argparse
from hashlib import sha256
from pathlib import Path
import re
import sys
import subprocess
import shutil
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo

BASE = Path(__file__).resolve().parents[1]
DIR = BASE / "dist"
MOD = BASE / "GameData" / "Farbound"
DLL = BASE / "bin" / "Release" / "net472" / "Farbound.dll"
VERSION = re.search(r"<Version>([0-9.]+)</Version>", (BASE / "Farbound.csproj").read_text()).group(1)
PLUGIN = "GameData/Farbound/Plugins/Farbound.dll"

def archive(worlds):
    option = "full" if worlds else "core"
    output = DIR / f"Farbound-{VERSION}-{option}.zip"
    files = {"Install-Farbound.ps1": BASE / "tools/Install-Farbound.ps1", PLUGIN: DLL, "START-HERE.txt": BASE / "docs/Start-Windows.txt", "README.md": BASE / "README.md",
             "tools/diagnostics/ksp_log.py": BASE / "tools/diagnostics/ksp_log.py"}
    for doc in (BASE / "docs").glob("*.md"):
        files[doc.relative_to(BASE).as_posix()] = doc
    for cfg in MOD.glob("*/*.cfg"):
        if cfg.parent.name in {"Weather", "Cache", "PluginData", "Plugins"}: continue
        if cfg.parent.name == "Systems" and not worlds: continue
        files[cfg.relative_to(BASE).as_posix()] = cfg
    if worlds:
        maps = MOD / "Systems/PluginData"
        for path in [*maps.glob("*.png"), *maps.glob("Weather/*.png"), maps / "Weather/Clouds.cfg"]:
            files[path.relative_to(BASE).as_posix()] = path
    prefix = "GameData/Farbound/"
    manifest = "".join(
        f"{sha256(path.read_bytes()).hexdigest()}  {name[len(prefix):]}\n"
        for name, path in sorted(files.items()) if name.startswith(prefix) and path.is_file()
    )
    with ZipFile(output, "w", compression=ZIP_DEFLATED) as z:
        for name, path in sorted(files.items()):
            if not path.is_file() or path.is_symlink() or BASE not in path.resolve().parents:
                raise SystemExit(f"Unexpected source {path}")
            data = path.read_bytes()
            if not data: raise SystemExit(f"Empty source {path}")
            if name == "docs/Coverage.md":
                data = data.replace(b"]: ../", b"]: https://github.com/pirut/ksp2-mod/blob/main/")
            info = ZipInfo(name, date_time=(2026, 12, 13, 0, 0, 0))
            info.create_system = 3
            info.external_attr = 0o100644 << 16
            z.writestr(info, data, compress_type=ZIP_DEFLATED, compresslevel=7)
        info = ZipInfo("Farbound.sha256", date_time=(2026, 12, 13, 0, 0, 0))
        info.create_system = 3
        info.external_attr = 0o100644 << 16
        z.writestr(info, manifest.encode("ascii"), compress_type=ZIP_DEFLATED)
    with ZipFile(output) as z:
        paths = z.namelist()
        verified = set()
        for line in z.read("Farbound.sha256").decode("ascii").splitlines():
            digest, relative = line.split("  ", 1)
            if not re.fullmatch(r"(?:[A-Za-z0-9_-]+/)*[A-Za-z0-9_-]+\.(?:cfg|png|dll)", relative):
                raise SystemExit(f"Invalid game path {relative}")
            path = prefix + relative
            if path in verified or digest != sha256(z.read(path)).hexdigest():
                raise SystemExit(f"Manifest mismatch at {path}")
            verified.add(path)
        if verified != set(n for n in paths if n.startswith(prefix)):
            raise SystemExit("Some files are missing from the Windows installation manifest")
        if z.testzip() or len(paths) != len(set(n.casefold() for n in paths)):
            raise SystemExit("Archive integrity failure.")
        if [n for n in paths if n.lower().endswith('.dll')] != [PLUGIN] or z.read(PLUGIN)[:2] != b'MZ':
            raise SystemExit("Plugin missing or unexpected library in archive.")
        if len([n for n in paths if n.endswith('.png')]) != (50 if worlds else 0):
            raise SystemExit("Unexpected terrain map count.")
        if any('/Systems/' in n for n in paths) != worlds:
            raise SystemExit("Incorrect planetary setup.")
        for component in ("Settlements", "Industry", "Propulsion", "Workshop", "Architecture", "Exploration"):
            if not any(n.startswith(f"GameData/Farbound/{component}/") for n in paths):
                raise SystemExit(f"Missing {component} configs")
        print(f"{output.name}   {len(paths)} files   {output.stat().st_size:,} bytes")
    return f"{sha256(output.read_bytes()).hexdigest()}  {output.name}\n"

if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--checked", action="store_true", help="reuse freshly generated, tested build outputs")
    args = parser.parse_args()
    if not args.checked:
        subprocess.run([sys.executable, "tools/test.py"], cwd=BASE, check=True)
    if not DLL.exists() or any(p.stat().st_mtime > DLL.stat().st_mtime for p in (BASE/"src").rglob("*.cs")):
        raise SystemExit("No current Release plugin. Run python3 tools/package.py without --checked.")
    DIR.mkdir(exist_ok=True)
    hashes = archive(True) + archive(False)
    (DIR / 'SHA256SUMS').write_bytes(hashes.encode())
    print(hashes, end="")
    if shutil.which("pwsh"):
        subprocess.run([sys.executable, "tests/Windows/setup.py", VERSION], cwd=BASE, check=True)
