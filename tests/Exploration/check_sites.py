"""Check authored waypoint coordinates against generated biome maps after tools/worlds/build.py."""
from pathlib import Path
import re
import sys

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools/worlds"))
from check import LANDMARKS, pixels

catalog = (ROOT / "src/Exploration/FieldSite.cs").read_text()
locations = re.findall(r'new FieldSite\("(\w+)", "[^"]+", "(\w+)", ([-.\d]+), ([-.\d]+), 0,', catalog)
if len(locations) != 10 or {body: biome for body, biome, _, _ in locations} != LANDMARKS:
    raise SystemExit("Waypoint definitions do not match the geological catalog.")
for body, biome, lat, lon in locations:
    data = pixels(ROOT / f"GameData/Farbound/Systems/PluginData/{body}_Biomes.png", 3)
    x = int((float(lon) + 180) / 360 * 1024)
    y = round((90 - float(lat)) / 180 * 511)
    for row in range(y - 1, y + 2):
        for col in range(x - 1, x + 2):
            index = (row * 1024 + col) * 3
            if data[index:index+3] != bytes.fromhex("f25bce"):
                raise SystemExit(f"{body} {biome} is too close to a boundary at {(col, row)}")
    print(f"{body}   {biome}   waypoint inside site")
