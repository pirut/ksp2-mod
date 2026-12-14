"""Verify both Farbound game packages, test the manager and build its Windows ZIP."""
import argparse
from hashlib import sha256
import os
from pathlib import Path
import re
import struct
import subprocess
import tempfile
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo

ROOT = Path(__file__).resolve().parents[1]
APP = ROOT / "manager"
DIST = ROOT / "dist"
RELEASE = re.search(r"<Version>([0-9.]+)</Version>", (ROOT / "Farbound.csproj").read_text()).group(1)
VERSION = re.search(r'const build = "([0-9.]+)"', (APP / "main.go").read_text()).group(1)
TARGET = f"Farbound-Manager-{VERSION}-win-x64.zip"
PROGRAM = "Farbound Manager.exe"


def run(*args, env=None):
    subprocess.run(args, cwd=APP, env=env, check=True)


def prepare():
    manifest = (DIST / "SHA256SUMS").read_text().splitlines()
    folder = APP / "bundle"
    folder.mkdir(exist_ok=True)
    for item in ("core", "full"):
        archive = DIST / f"Farbound-{RELEASE}-{item}.zip"
        data = archive.read_bytes()
        if f"{sha256(data).hexdigest()}  {archive.name}" not in manifest:
            raise SystemExit(f"{archive.name} failed verification. Run tools/package.py first.")
        (folder / (item + ".zip")).write_bytes(data)
    run("go", "run", "./cmd/art")
    run("go", "run", "./cmd/icon")
    run("go", "vet", "./...")
    run("go", "test", "-count=1", "./...")


def check_exe(data):
    offset = struct.unpack_from("<I", data, 60)[0]
    if data[:2] != b"MZ" or data[offset:offset+6] != b"PE\0\0\x64\x86":
        raise SystemExit("Expected an x64 Windows executable")
    if struct.unpack_from("<H", data, offset+24+68)[0] != 2 or b".rsrc\0" not in data[:4096]:
        raise SystemExit("Expected a Windows GUI application with icon resources")
    for item in ("core", "full"):
        if (APP / "bundle" / (item + ".zip")).read_bytes() not in data:
            raise SystemExit(f"Missing or altered {item} payload")
    if str(ROOT).encode() in data:
        raise SystemExit("Local build path embedded in output")


def package():
    windows = dict(os.environ, GOOS="windows", GOARCH="amd64", CGO_ENABLED="0")
    with tempfile.TemporaryDirectory() as work:
        exe = Path(work) / PROGRAM
        run("go", "vet", "./...", env=windows)
        run("go", "build", "-trimpath", "-buildvcs=false",
            "-ldflags", f"-s -w -H=windowsgui -X main.release={RELEASE}",
            "-o", exe, ".", env=windows)
        binary = exe.read_bytes()
    check_exe(binary)
    start = (APP / "START-HERE.txt").read_text(encoding="utf8").replace("\n", "\r\n").encode("utf8")
    contents = {PROGRAM: binary, "START-HERE.txt": start, "Dependencies.md": (APP / "Dependencies.md").read_bytes()}
    output = DIST / TARGET
    with ZipFile(output, "w") as archive:
        for name, data in contents.items():
            z = ZipInfo(name, date_time=(2026, 12, 13, 0, 0, 0))
            z.create_system = 3
            z.external_attr = 0o100644 << 16
            archive.writestr(z, data, compress_type=ZIP_DEFLATED, compresslevel=7)
    with ZipFile(output) as archive:
        if archive.testzip() or archive.namelist() != list(contents):
            raise SystemExit("Manager archive integrity failure")
        for name, data in contents.items():
            if archive.read(name) != data:
                raise SystemExit(f"Archive mismatch for {name}")
    digest = sha256(output.read_bytes()).hexdigest()
    (DIST / (TARGET + ".sha256")).write_bytes(f"{digest}  {TARGET}\n".encode("ascii"))
    print(f"{TARGET}   {output.stat().st_size:,} bytes   SHA-256 {digest}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test-only", action="store_true", help="prepare embedded assets and test on this host")
    args = parser.parse_args()
    prepare()
    if not args.test_only:
        package()
