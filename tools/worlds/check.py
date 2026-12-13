#!/usr/bin/env python3
"""Offline integrity and orbital checks for a built Farbound Systems folder."""
import argparse
from collections import defaultdict
from itertools import combinations
from math import inf, sqrt
from pathlib import Path
import struct
import zlib

SYSTEMS = Path(__file__).resolve().parents[2] / "GameData/Farbound/Systems"
STARS = {"Oriven": 18_400_000_000_000, "Caldris": 42_600_000_000_000}
SURFACES = {"Nerine", "Silex", "Spindle", "Orisca", "Ravel", "Kest",
            "Ferrune", "Cairndel", "Mysa", "Tirin"}
RINGED = {"Pelago", "Cairndel"}
BODIES = set(STARS) | SURFACES | {"Pelago"}
WATER = {"SoundingDeep", "TurquoiseShelf"}
LANDMARKS = {
    "Silex": "TripletVents", "Nerine": "HarborCrescent", "Spindle": "NineSteps",
    "Orisca": "CompassPan", "Ravel": "FrostStar", "Kest": "TwinChimneys",
    "Ferrune": "AnvilSteps", "Cairndel": "MirrorFan", "Mysa": "BrokenLoom", "Tirin": "PearlGates",
}
SITE_CENTERS = {"Ferrune": (18, 56), "Cairndel": (-35, -66), "Mysa": (-12, 117), "Tirin": (24, -134)}
WEATHER = "EVE_CLOUDS:NEEDS[Kopernicus,EnvironmentalVisualEnhancements,!StockVolumetricClouds]"


def require(ok, reason):
    if not ok:
        raise ValueError(reason)


class Node:
    def __init__(self, title):
        self.title = title
        self.values = {}
        self.children = defaultdict(list)
        self.keys = []

    def one(self, name):
        nodes = self.children.get(name, [])
        require(len(nodes) == 1, f"{self.title}: expected one {name}, found {len(nodes)}")
        return nodes[0]


def parse(path):
    # A small, strict subset for the layout used here. No patch execution.
    root = Node(str(path))
    stack = [root]
    pending = None
    for line_no, raw in enumerate(path.read_text(encoding="utf8").splitlines(), start=1):
        line = raw.partition("//")[0].strip()
        where = f"{path.name} line {line_no}"
        if not line:
            continue
        if pending:
            require(line == "{", f"{where}: expected opening brace after {pending}")
            node = Node(pending)
            stack[-1].children[pending].append(node)
            stack.append(node)
            pending = None
        elif line == "}":
            require(len(stack) > 1, f"{where}: extra closing brace")
            stack.pop()
        elif "=" in line:
            k, v = (x.strip() for x in line.split("=", 1))
            require(len(stack) > 1 and k and v, f"{where}: incomplete property")
            if k == "key":
                stack[-1].keys.append(tuple(map(float, v.split())))
            else:
                require(k not in stack[-1].values, f"{where}: duplicate {k}")
                stack[-1].values[k] = v
        else:
            require("{" not in line and "}" not in line, f"{where}: malformed node")
            pending = line
    require(len(stack) == 1 and not pending and root.children, f"{path}: incomplete config")
    for title in root.children:
        require(":NEEDS[Kopernicus]" in title or title == WEATHER, f"{path}: unguarded {title}")
    return root


def pixels(path, channels, height=512):
    # Verify every chunk, including the decoded dimensions and filter bytes.
    data = path.read_bytes()
    require(data.startswith(b"\x89PNG\r\n\x1a\n"), f"{path}: invalid PNG")
    pos = 8
    chunks = {}
    for expected in (b"IHDR", b"IDAT", b"IEND"):
        length, name = struct.unpack_from(">I4s", data, pos)
        require(name == expected, f"{path}: wrong chunk {name!r}")
        start = pos + 8
        end = start + length
        crc = struct.unpack_from(">I", data, end)[0]
        require(crc == zlib.crc32(data[pos+4:end]), f"{path}: invalid CRC")
        chunks[name] = data[start:end]
        pos = end + 4
    require(pos == len(data), f"{path}: trailing data")
    header = struct.unpack(">IIBBBBB", chunks[b"IHDR"])
    require(header == (1024, height, 8, {1: 0, 3: 2, 4: 6}[channels], 0, 0, 0),
            f"{path}: unexpected format {header}")
    raw = zlib.decompress(chunks[b"IDAT"])
    stride = 1 + 1024 * channels
    require(len(raw) == stride * height and not any(raw[::stride]), f"{path}: invalid rows")
    return b"".join(raw[i+1:i+stride] for i in range(0, len(raw), stride))


def check_maps(folder, name, body, used):
    def plane(config_path, kind, channels, height=512):
        file = f"{name}_{kind}.png"
        require(config_path == f"Farbound/Systems/PluginData/{file}", f"{name}: {config_path}")
        used.add(file)
        return pixels(folder / "PluginData" / file, channels, height)

    material = body.one("ScaledVersion").one("Material").values
    color = plane(material["texture"], "Color", 3)
    normal = plane(material["normals"], "Normal", 4)
    require(max(color) - min(color) > 80, f"{name}: empty color map")
    require(min(normal[0::4]) == min(normal[2::4]) == 255, f"{name}: bad normal packing")
    if name in RINGED:
        ring = body.one("Rings").one("Ring").values
        dust = plane(ring["texture"], "Rings", 4, 4)[3::4]
        require(max(dust) > 150 and min(dust) == 0, f"{name}: rings have no visible structure")
        require(1000 < float(ring["innerRadius"]) < float(ring["outerRadius"]), f"{name}: ring radii")
    if name == "Pelago":
        return set()
    props = body.one("Properties")
    require(body.one("Template").values["removeAllPQSMods"] == "true", f"{name}: stock terrain")
    mods = body.one("PQS").one("Mods")
    require(mods.one("VertexColorMap").values["map"] == material["texture"], f"{name}: PQS color")
    relief = mods.one("VertexHeightMap").values
    h = plane(relief["map"], "Height", 1)
    require(max(h) - min(h) > 85 and len(set(normal[3::4])) > 20, f"{name}: flat terrain")
    offset, scale = float(relief["offset"]), float(relief["deformity"])
    local = float(mods.one("VertexSimplexHeight").values["deformity"])
    require(offset + scale + local < float(props.one("ScienceValues").values["spaceAltitudeThreshold"]),
            f"{name}: terrain reaches orbital science threshold")
    biome = plane(props.values["biomeMap"], "Biomes", 3)
    entries = props.one("Biomes").children["Biome"]
    colors = {bytes.fromhex(e.values["color"][1:]): e.values["name"] for e in entries}
    require(len(entries) == len(colors) == len(set(colors.values())) == 6, f"{name}: biome collisions")
    site_color = bytes.fromhex("f25bce")
    require(colors[site_color] == LANDMARKS[name] and 100 < biome.count(site_color) < 2000,
            f"{name}: lost landmark or implausible footprint")
    if name in SITE_CENTERS:
        lat, lon = SITE_CENTERS[name]
        x, y = int((180 + lon) * 1024 / 360), round((90 - lat) * 511 / 180)
        require(all(biome[3*k:3*k+3] == site_color
                    for k in (x + dx + 1024*(y+dy) for dx in (-1, 0, 1) for dy in (-1, 0, 1))),
                f"{name}: site center and relief disagree")
    actual = {biome[k:k+3] for k in range(0, len(biome), 3)}
    require(actual == colors.keys(), f"{name}: mismatched biome map and legend")
    if name == "Nerine":
        sea = {c for c, label in colors.items() if label in WATER}
        require(len(sea) == 2 and offset < 0 < offset+scale, "Nerine has no coast")
        require(all((biome[3*i:3*i+3] in sea) == (offset + scale*v/255 < 0)
                    for i, v in enumerate(h)), "Nerine ocean and land maps disagree")
    else:
        require(offset >= local and min(h) >= 0, f"{name}: terrain may intersect sea level")
    return set(colors.values())


def check_orbits(bodies):
    radius = {"Sun": 261_600_000}
    mu = {"Sun": 1.17233e18}
    sphere = {"Sun": inf}
    bands = defaultdict(list)
    for name, body in bodies.items():
        props = body.one("Properties")
        require(props.values["isHomeWorld"] == "false" and name == props.values["displayName"],
                f"{name}: invalid identity")
        radius[name] = float(props.values["radius"])
        mu[name] = 9.80665 * float(props.values["geeASL"]) * radius[name]**2
        require(mu[name] > 0 and radius[name] > 0, f"{name}: invalid gravity or radius")
        warp = list(map(float, props.values["timewarpAltitudeLimits"].split()))
        require(len(warp) == 8 and sorted(warp) == warp and warp[0] == 0, f"{name}: warp limits")
        values = props.one("ScienceValues").values
        require((float(values["landedDataValue"]) > 0) == (name in SURFACES), f"{name}: science")
    for name, body in bodies.items():
        orbit, props = body.one("Orbit").values, body.one("Properties").values
        parent = orbit["referenceBody"]
        a, e = float(orbit["semiMajorAxis"]), float(orbit["eccentricity"])
        require(parent in radius and parent != name and a > 0 and 0 <= e < 1, f"{name}: invalid orbit")
        if name in STARS:
            require(parent == "Sun" and e == 0 and STARS[name] == a, f"{name}: flight plan mismatch")
            light = body.one("ScaledVersion").one("Light")
            for curve in ("IntensityCurve", "ScaledIntensityCurve", "IVAIntensityCurve"):
                keys = light.one(curve).keys
                factor = 6000 if curve == "ScaledIntensityCurve" else 1
                require(len(keys) >= 3 and keys[0][0] == 0 and keys[-1][1] == 0
                        and all(j[0] > i[0] and 0 <= j[1] <= i[1] for i, j in zip(keys, keys[1:]))
                        and keys[-1][0]*factor < float(props["sphereOfInfluence"]), f"{name}: {curve}")
        else:
            require(parent != "Sun", f"{name}: orphan planet")
        sphere[name] = float(props.get("sphereOfInfluence", a * (mu[name]/mu[parent])**.4))
        threshold = float(body.one("Properties").one("ScienceValues").values["spaceAltitudeThreshold"])
        require(radius[name] + threshold < sphere[name], f"{name}: unusable SOI")
        bands[parent].append((a*(1-e)-sphere[name], a*(1+e)+sphere[name], name))
    for parent, children in bands.items():
        edge = radius[parent]
        if parent in RINGED:
            ring = bodies[parent].one("Rings").one("Ring").values
            edge *= float(ring["outerRadius"])/1000
        for peri, apo, name in children:
            require(peri > edge and apo < sphere[parent], f"{name}: crosses parent limits")
        for a, b in combinations(sorted(children), 2):
            require(a[1] < b[0], f"Crossing SOIs {a[2]} and {b[2]}")

    additions = {
        "Ferrune": ("Oriven", 1_550_000_000, 295_000, .76),
        "Cairndel": ("Caldris", 14_600_000_000, 905_000, 2.08),
        "Mysa": ("Oriven", 20_800_000_000, 232_000, .21),
        "Tirin": ("Mysa", 1_780_000, 176_000, .145),
    }
    for name, (parent, axis, r, gee) in additions.items():
        orbit = bodies[name].one("Orbit").values
        require((orbit["referenceBody"], float(orbit["semiMajorAxis"]), radius[name],
                 float(bodies[name].one("Properties").values["geeASL"])) == (parent, axis, r, gee),
                f"{name}: revised system and flight planner disagree")
        require(bodies[name].one("ScaledVersion").values["type"] == "Vacuum", f"{name}: expected airless")
    # The mass-weighted balance point must be in space. Tirin needs a bounded
    # patched-conic sphere with room for both a low and a high science orbit.
    orbit = bodies["Tirin"].one("Orbit").values
    d = float(orbit["semiMajorAxis"])
    center = d * mu["Tirin"] / (mu["Mysa"] + mu["Tirin"])
    require(float(orbit["eccentricity"]) == float(orbit["inclination"]) == 0 and
            bodies["Tirin"].one("Properties").values["tidallyLocked"] == "true" and
            radius["Mysa"] < center < d - sphere["Tirin"] and sphere["Tirin"] == 670_000 and
            3*d < sphere["Mysa"], "Mysa and Tirin must form a close circular pair")
    heat = bodies["Ferrune"].one("HazardousBody").one("Instance")
    altitude, latitude = heat.one("AltitudeCurve").keys, heat.one("LatitudeCurve").keys
    require(float(heat.values["ambientTemp"]) == 1040 and heat.values["sumTemp"] == "false" and
            [k[:2] for k in altitude] == [(0, 1), (6500, .98), (15000, .5), (50000, 0)] and
            [k[:2] for k in latitude] == [(-90, .44), (-65, .65), (-25, .96), (0, 1),
                                          (25, .96), (65, .65), (90, .44)],
            "Ferrune must be hotter at the equator and have a safe orbital survey altitude")


def check_weather(folder):
    dormant = folder / "PluginData" / "Weather"
    config = parse(dormant / "Clouds.cfg").one(WEATHER)
    expected = {"Nerine": (5500, 50000), "Orisca": (9200, 50000), "Pelago": (0, 200000)}
    layers, textures = [], set()
    for layer in config.children["OBJECT"]:
        body = layer.values["body"]
        lo, hi = expected[body]
        require(lo < float(layer.values["altitude"]) < hi, f"{body}: incorrect layer altitude")
        layer.one("layer2D").one("macroCloudMaterial")
        settings = layer.one("settings").values
        layers.append(body)
        for prop in ("_MainTex", "_UVNoiseTex", "_DetailTex"):
            value = settings[prop]
            require(value.startswith("Farbound/Systems/Weather/") and "." not in value,
                    f"{body}: invalid EVE texture reference")
            textures.add(value.split("/")[-1] + ".png")
    require(sorted(layers) == ["Nerine", "Nerine", "Orisca", "Pelago"], "Cloud layer coverage")
    require(textures == {p.name for p in dormant.glob("*.png")} and len(textures) == 6,
            "Missing or unused weather maps")
    for file in textures:
        rgba = pixels(dormant / file, 4)
        coverage = rgba[1::4] if file == "Eddies.png" else rgba[3::4]
        require(max(coverage) - min(coverage) > 100, f"{file}: no cloud variation")


def check(folder):
    bodies = {}
    for star in STARS:
        root = parse(folder / f"{star}.cfg")
        node = root.one("@Kopernicus:NEEDS[Kopernicus]:AFTER[Kopernicus]")
        require(list(node.children) == ["Body"], f"{star}: unexpected patch")
        for body in node.children["Body"]:
            name = body.values["name"]
            require(name not in bodies and body.values["identifier"] == "Farbound/" + name,
                    f"{name}: body collision")
            bodies[name] = body
    require(bodies.keys() == BODIES, "Missing or unexpected celestial bodies")
    check_orbits(bodies)
    check_weather(folder)
    used = set()
    biomes = {name: check_maps(folder, name, bodies[name], used) for name in sorted(BODIES-STARS.keys())}
    require({f.name for f in (folder/"PluginData").glob("*.png")} == used, "Unused maps")
    require(len(used) == 44, "Expected 44 distinct core maps")
    resources = parse(folder / "Resources.cfg").children
    worlds = resources["PLANETARY_RESOURCE:NEEDS[Kopernicus]"]
    require(len(worlds) == len(BODIES) and {r.values["PlanetName"] for r in worlds} == BODIES,
            "Incomplete Ore coverage")
    for res in worlds:
        name = res.values["PlanetName"]
        d = res.one("Distribution").values
        lo, hi = float(d["MinAbundance"]), float(d["MaxAbundance"])
        if name == "Ferrune":
            require((lo, hi) == (14, 24), "Ferrune is missing its high Ore abundance")
        require(res.values["ResourceName"] == "Ore" and res.values["ResourceType"] == "0"
                and 0 <= lo <= hi <= 100 and (lo > 0) == (name in SURFACES)
                and int(d["PresenceChance"]) == (100 if name in SURFACES else 0), f"{name}: Ore")
    excluded = resources["BIOME_RESOURCE:NEEDS[Kopernicus]"]
    require({(r.values["PlanetName"], r.values["BiomeName"]) for r in excluded}
            == {("Nerine", b) for b in WATER}, "Ore exclusions")
    reports = parse(folder / "Reports.cfg")

    def results(experiment):
        return reports.one(f"@EXPERIMENT_DEFINITION:HAS[#id[{experiment}]]:NEEDS[Kopernicus]").one("@RESULTS").values

    samples = results("surfaceSample")
    expected = {name + ("SrfSplashed" if b in WATER else "SrfLanded") + b
                for name in SURFACES for b in biomes[name]}
    require(samples.keys() == expected, "Missing or orphaned biome sample reports")
    crew = results("crewReport")
    require(all(name + situation in crew for name in bodies for situation in ("InSpaceLow", "InSpaceHigh")),
            "Incomplete orbital reports")
    require(all(name + "SrfLanded" in crew for name in SURFACES), "Incomplete landing reports")
    count = len(samples) + len(crew) + len(results("atmosphereAnalysis"))
    for experiment, situation in (("gravityScan", "InSpaceLow"), ("evaReport", "SrfLanded")):
        entries = results(experiment)
        require(entries.keys() == {name + situation + site for name, site in LANDMARKS.items()},
                f"{experiment}: orphan landmark reports")
        count += len(entries)
    require(count == 125, "Expected 125 distinct stock reports")
    part = parse(folder / "Longwave.cfg").one("+PART[RelayAntenna100]:NEEDS[Kopernicus]")
    tx = part.one("@MODULE[ModuleDataTransmitter]").values
    reach = sqrt(float(tx["%antennaPower"]) * 250e9)
    require(tx["%antennaType"] == "RELAY" and reach == 60e12 and reach > max(STARS.values()) + 100e9,
            "LR-60 range")
    print(f"Farbound systems OK: {len(bodies)} bodies, {len(used)} core + 6 optional maps, {len(samples)} biomes,"
          f" {count} reports, {reach/1e12:g} Tm relay at level 3.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out", type=Path, default=SYSTEMS)
    check(parser.parse_args().out)
