"""Exercise the optional setup script on extracted archives with disposable stand-ins."""
from hashlib import sha256
from pathlib import Path
import subprocess
import sys
import tempfile
import zipfile


def tree(root):
    return {f.relative_to(root): sha256(f.read_bytes()).digest() for f in root.rglob("*") if f.is_file()}


def check(archive, full):
    with tempfile.TemporaryDirectory(prefix="Farbound setup ") as scratch:
        root = Path(scratch)
        packet = root / "Extracted preview"
        game = root / "KSP [test] copy"
        mods = game / "GameData"
        target = mods / "Farbound"
        with zipfile.ZipFile(archive) as z:
            z.extractall(packet)
        (mods / "Squad").mkdir(parents=True)
        (game / "KSP_x64.exe").write_bytes(b"fixture")
        (game / "saves").mkdir()
        (game / "saves" / "canary").write_bytes(b"keep")
        (mods / "ModuleManager.4.2.3.dll").write_bytes(b"fixture")

        def run(install, expect):
            before = tree(game)
            cmd = ["pwsh", "-NonInteractive", "-NoProfile", "-File", str(packet / "Install-Farbound.ps1"),
                   "-KspRoot", str(game)]
            if install:
                cmd.append("-Install")
            proc = subprocess.run(cmd, capture_output=True, text=True, timeout=60)
            if (proc.returncode == 0) != expect:
                raise RuntimeError(f"Setup expected success={expect}: {proc.stdout} {proc.stderr}")
            if (not install or not expect) and tree(game) != before:
                raise RuntimeError("Unexpected change to fixture")
            if list(game.glob("Farbound-setup-*")):
                raise RuntimeError("Setup left staging files")

        if full:
            run(True, False)
            kop = mods / "Kopernicus" / "Plugins"
            kop.mkdir(parents=True)
            (kop / "Kopernicus.dll").write_bytes(b"fixture")
        else:
            manifest = packet / "Farbound.sha256"
            original = manifest.read_bytes()
            manifest.write_bytes(original + b"0" * 64 + b"  ../outside.cfg\n")
            run(True, False)
            manifest.write_bytes(original)
            plugin = packet / "GameData" / "Farbound" / "Plugins" / "Farbound.dll"
            content = plugin.read_bytes()
            plugin.write_bytes(b"damaged")
            run(True, False)
            plugin.write_bytes(content)
        run(True, True)
        if tree(target) != tree(packet / "GameData" / "Farbound"):
            raise RuntimeError("Installed contents differ")
        run(False, True)
        run(True, False)
        (target / "Plugins" / "Farbound.dll").write_bytes(b"corrupted")
        run(False, False)
        if (game / "saves" / "canary").read_bytes() != b"keep":
            raise RuntimeError("Changed save fixture")
        print("PowerShell installation and verification checks passed for " + archive.name)


if __name__ == "__main__":
    for variant in ("core", "full"):
        check(Path("dist") / f"Farbound-{sys.argv[1]}-{variant}.zip", variant == "full")
