#!/usr/bin/env python3
"""Build the numerical Kopernicus maps, then validate the complete Systems folder."""
import argparse
import os
from pathlib import Path
import shutil
import struct
import subprocess
import sys
import tempfile
import zlib

HERE = Path(__file__).resolve().parent
SYSTEMS = HERE.parents[1] / "GameData/Farbound/Systems"
WORLDS = ("Silex", "Nerine", "Spindle", "Orisca", "Ravel", "Kest", "Pelago",
          "Ferrune", "Cairndel", "Mysa", "Tirin")
WIDTH, HEIGHT = 1024, 512


def chunk(name, data):
    return struct.pack(">I", len(data)) + name + data + struct.pack(">I", zlib.crc32(name + data))


def png(path, data, depth, rows=HEIGHT):
    # Raw rows, no lossy compression, palette conversion, gamma or auto-rotation.
    stride = WIDTH * depth
    if len(data) != rows * stride:
        raise ValueError(f"Wrong plane size for {path.name}")
    data = b"".join(b"\x00" + data[y:y + stride] for y in range(0, len(data), stride))
    header = struct.pack(">IIBBBBB", WIDTH, rows, 8, {1: 0, 3: 2, 4: 6}[depth], 0, 0, 0)
    path.write_bytes(
        b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header)
        + chunk(b"IDAT", zlib.compress(data, 6)) + chunk(b"IEND", b"")
    )


def compile_model(work):
    exe = work / ("terrain.exe" if os.name == "nt" else "terrain")
    cc = os.getenv("CC") or next((p for p in ("cc", "clang", "gcc", "cl") if shutil.which(p)), None)
    if not cc:
        raise SystemExit("World generation needs a C compiler (cc, clang, gcc, or Visual Studio cl).")
    src = str(HERE / "terrain.c")
    if Path(cc).stem.lower() == "cl":
        command = [cc, "/nologo", "/O2", "/std:c11", src, "/Fe:" + str(exe)]
    else:
        command = [cc, "-std=c99", "-O2", src, "-lm", "-o", str(exe)]
    subprocess.run(command, check=True, cwd=work)
    return exe


def generate(model, out):
    out.mkdir(parents=True, exist_ok=True)
    for world in WORLDS:
        data = subprocess.check_output([str(model), world])
        planes = [("Color", 3), ("Normal", 4)]
        if world != "Pelago":
            planes += [("Height", 1), ("Biomes", 3)]
        for name, channels in planes:
            end = WIDTH * HEIGHT * channels
            png(out / f"{world}_{name}.png", data[:end], channels)
            data = data[end:]
        if data:
            raise ValueError(f"Unexpected data at end of {world} maps")
    for world, model_key in (("Pelago", "Rings"), ("Cairndel", "CairndelRings")):
        png(out / f"{world}_Rings.png", subprocess.check_output([str(model), model_key]) * 4, 4, 4)

    # KSP skips PluginData. Players activate the entire Weather folder together
    # so EVE's texture references are live only when those assets are requested.
    weather = out / "Weather"
    weather.mkdir()
    shutil.copyfile(HERE / "Clouds.cfg", weather / "Clouds.cfg")
    data = subprocess.check_output([str(model), "Weather"])
    size = WIDTH * HEIGHT * 4
    for i, name in enumerate(("TradeWinds", "IceStream", "Dust", "HighJets", "Filaments", "Eddies")):
        png(weather / f"{name}.png", data[i*size:(i+1)*size], 4)



def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out", type=Path, default=SYSTEMS, help="Systems folder containing the .cfg files")
    out = parser.parse_args().out.resolve()
    with tempfile.TemporaryDirectory(prefix="farbound-worlds-") as tmp:
        work = Path(tmp)
        generate(compile_model(work), work / "PluginData")
        shutil.copytree(work / "PluginData", out / "PluginData", dirs_exist_ok=True)
    subprocess.run([sys.executable, str(HERE / "check.py"), "--out", str(out)], check=True)


if __name__ == "__main__":
    main()
