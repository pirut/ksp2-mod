"""Prepare compile-only assemblies. Never copy these into the plugin archive."""
from hashlib import sha256
from io import BytesIO
from pathlib import Path
from urllib.request import urlopen
from zipfile import ZipFile
import sys

ROOT = Path(__file__).resolve().parents[1]
CACHE = ROOT / '.build' / 'refs'
URL = 'https://raw.githubusercontent.com/KSPModdingLibs/KSPLibs/main/KSP-1.12.5.zip'
SHA = '144a73888645e4ec62af9cc0354d96a3b175bd694f2f463e5699ca391259b033'

def prepare(archive=None):
    if archive:
        data = Path(archive).read_bytes()
    else:
        with urlopen(URL, timeout=90) as response:
            data = response.read(16 * 1024 * 1024)
    if sha256(data).hexdigest() != SHA:
        raise SystemExit('Unexpected KSP reference archive. Verify the source and checksum.')
    CACHE.mkdir(parents=True, exist_ok=True)
    with ZipFile(BytesIO(data)) as z:
        for name in z.namelist():
            p = Path(name)
            if p.parent.as_posix() == 'KSP_x64_Data/Managed' and p.suffix == '.dll':
                (CACHE / p.name).write_bytes(z.read(name))
    print('Prepared KSP 1.12.5 references.')

if __name__ == '__main__':
    prepare(*sys.argv[1:])
