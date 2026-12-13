#!/usr/bin/env python3
"""Summarize one KSP.log from a Farbound diagnostic run without echoing private log text."""
import argparse
from collections import Counter
import json
from pathlib import Path
import re

PARTS = set("""farboundSparControl farboundSparTail FBCadence FBPulseVault
farboundSparWing FarboundHearth FarboundCourier FBKite FBTern FBVault3 FBVault16
FBRook FBHydrogen16 FBHydrogen72 FBSieve FBBloom FBQuartz FBPrism FBCoda FBLeaf FBGrove
FBDuplex FBClimb FBIngot FBWisp FBQuarters FBServiceDrum FBGenerator FBHarvester
FBAssembly FBSpine FBPier FBMooring FBArc""".split())
RESOURCES = set("""FarboundKits FarboundManifest FarboundPellets FarboundHydrogen
FarboundMethane FarboundHelium FarboundMetal FarboundCartridge FarboundPulseCell""".split())
INSTRUMENTS = set("fbDaybreak fbSounding fbKnock fbLoom fbStrainer fbFirefly fbPatina fbHarp fbRuler".split())
EXPERIMENTS = set("""fbRadiantFlux fbWaveTrain fbEchoDelay fbGravityRipple fbAerosols
fbDustTrail fbWeathering fbPlasmaNoise fbParallax""".split())
WORLDS = set("Oriven Silex Nerine Spindle Caldris Orisca Pelago Ravel Kest Ferrune Mysa Tirin Cairndel".split())
MODS = {"ModuleManager", "Kopernicus", "EVEManager", "LmpClient", "Kerbalism"}
SCENES = {"SPACECENTER", "EDITOR", "FLIGHT"}
MARKER = re.compile(r"^\s*(?:\[LOG(?:\s+[^\]]*)?\]\s*)?\[FarboundSmoke\]\s+(.*?)\s*$")
SEVERITY = re.compile(r"^\s*\[(LOG|WRN|ERR|EXC|ERROR|EXCEPTION)\b", re.I)
RELATED = re.compile(r"Farbound|\b(?:" + "|".join(sorted(PARTS | INSTRUMENTS | EXPERIMENTS | WORLDS)) + r")\b", re.I)
LOADER_ERROR = re.compile(
    r"failed to load|cannot load|could not load|exception loading|not found|missing (?:part|assembly|resource)"
    r"|failed to compile|cannot compile|errors? (?:found|related)|fatal error|error (?:loading|compiling|processing)"
    r"|could not find|cannot find|failed to resolve", re.I)
VERSION = re.compile(r"[0-9]+(?:\.[0-9]+){1,3}")
REASONS = set("""missing duplicate density prefab module experiment storage propellant mode antenna plant
gravity orbit home star identity atmosphere ocean terrain biomes mass seats""".split())


def inspect(lines, *, systems=False, catalog_only=False, reload_cycle=False, strict=False):
    """Fail closed when evidence is missing, conflicted, malformed or split across starts."""
    failures, gaps = [], []
    events, found, mods = Counter(), {}, {}
    begins = ends = unrelated = 0
    phase = 0
    scenes = set()
    scopes = {}
    version = plugin = None
    error_record = None
    flight_seen = saved = loaded = cycle = False

    for n, text in enumerate(lines, 1):
        match = MARKER.match(text)
        severity = SEVERITY.match(text)
        if severity or match:
            error_record = None
        if match is None:
            # An exception header frequently does not mention the responsible
            # assembly until a later, indented stack frame.
            if severity and severity[1].upper() in {"ERR", "EXC", "ERROR", "EXCEPTION"}:
                error_record = n
                unrelated += 1
            if RELATED.search(text):
                if error_record is not None:
                    failures.append(f"Line {error_record}: Farbound error or exception")
                    unrelated -= 1
                    error_record = None
                elif LOADER_ERROR.search(text) and not re.search(r"\b0 errors? (?:found|related)", text, re.I):
                    failures.append(f"Line {n}: Farbound loader or patch error")
            continue

        fields = match[1].split()
        action = fields[0] if fields else ""
        if action == "begin":
            begins += 1
            if len(fields) != 4 or fields[1] != "1" or not all(VERSION.fullmatch(x) for x in fields[2:]):
                gaps.append(f"Line {n}: unsupported diagnostic header")
                continue
            version, plugin = fields[2:]
            if version != "1.12.5":
                failures.append(f"Line {n}: unsupported KSP version {version}")
            phase = 1
        elif action == "fault":
            failures.append(f"Line {n}: diagnostic exception")
        elif phase == 1 and action == "mod" and len(fields) == 3 and fields[1] in MODS:
            _, name, value = fields
            if name in mods or (value != "absent" and not VERSION.fullmatch(value)):
                gaps.append(f"Line {n}: invalid module evidence for {name}")
            else:
                mods[name] = value
        elif phase == 1 and action in {"instruments", "systems"} and len(fields) == 2:
            choices = {"detected", "absent" if action == "systems" else "omitted"}
            if action in scopes or fields[1] not in choices:
                gaps.append(f"Line {n}: invalid {action} scope")
            else:
                scopes[action] = fields[1]
        elif phase == 1 and action in {"part", "resource", "body", "experiment"} and len(fields) == 3:
            _, name, status = fields
            key = (action, name)
            if key in found:
                gaps.append(f"Line {n}: duplicate {action} check")
            if status != "ok":
                label = name if name in PARTS | INSTRUMENTS | RESOURCES | WORLDS | EXPERIMENTS | {"Sun", "Kerbin", "farboundLongwave"} else "unknown"
                reason = status if status in REASONS else "unknown"
                failures.append(f"Line {n}: {action} {label} ({reason})")
            found[key] = status
        elif phase == 1 and fields == ["catalog", "end"]:
            ends += 1
            phase = 2
        elif phase == 2 and action == "scene" and len(fields) == 2:
            if fields[1] in SCENES | {"MAINMENU", "TRACKSTATION"}:
                scenes.add(fields[1])
        elif phase == 2 and fields == ["state", "saved"]:
            events["saves"] += 1
            saved |= flight_seen
        elif phase == 2 and fields == ["state", "loaded"]:
            events["loads"] += 1
            loaded |= saved
        elif phase == 2 and fields == ["flight", "waiting"]:
            events["timeouts"] += 1
        elif phase == 2 and len(fields) == 3 and fields[:2] == ["flight", "active"] and fields[2] in WORLDS | {"other", "Kerbin", "Sun"}:
            flight_seen = True
            cycle |= loaded
            events["active_flights"] += 1
        elif phase == 2 and action == "crossing" and len(fields) == 3:
            events["sphere_changes"] += 1
        else:
            gaps.append(f"Line {n}: unexpected diagnostic record or order")

    if begins != 1 or ends != 1:
        gaps.append("Need exactly one complete catalog in a fresh KSP.log")
    if phase == 2:
        for mod in sorted(MODS - mods.keys()):
            gaps.append(f"Missing assembly observation for {mod}")
        if mods.get("ModuleManager") == "absent":
            failures.append("ModuleManager assembly absent")
        if "systems" not in scopes or "instruments" not in scopes:
            gaps.append("Missing optional content scope")
        expected = {"part": set(PARTS), "resource": RESOURCES, "body": {"Sun", "Kerbin"}, "experiment": set()}
        if scopes.get("instruments") == "omitted":
            if mods.get("Kerbalism", "absent") == "absent":
                failures.append("Instruments omitted without Kerbalism")
        else:
            expected["part"].update(INSTRUMENTS)
            expected["experiment"] = EXPERIMENTS
        if systems and scopes.get("systems") == "absent":
            failures.append("Requested star systems absent")
        if scopes.get("systems") == "detected":
            if mods.get("Kopernicus") == "absent":
                failures.append("Worlds detected without Kopernicus")
            expected["body"].update(WORLDS)
            expected["part"].add("farboundLongwave")
        names = {(kind, key) for kind, keys in expected.items() for key in keys}
        for kind, name in sorted(names - found.keys()):
            gaps.append(f"Missing {kind} evidence for {name}")
        if found.keys() - names:
            gaps.append("Unexpected catalog records for this scope")
        if not catalog_only:
            for scene in sorted(SCENES - scenes):
                gaps.append(f"No scene event for {scene}")
            if not flight_seen:
                gaps.append("No loaded active vessel observed")
        if reload_cycle and not cycle:
            gaps.append("No ordered active flight, save, load and subsequent active flight")
    if strict and unrelated:
        failures.append(f"{unrelated} other error/exception records require inspection")
    return {
        "status": "failure" if failures else "incomplete" if gaps else "evidence-complete",
        "scope": "catalog" if catalog_only else "catalog-and-scenes",
        "ksp": version, "plugin": plugin, "mods": mods, "content": scopes,
        "observations": dict(Counter(k[0] for k, v in found.items() if v == "ok")),
        "scenes": sorted(scenes), "events": dict(events), "reload_sequence": cycle,
        "other_errors": unrelated, "failures": failures, "missing": gaps
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("path", type=Path, help="Path to the single KSP.log to inspect")
    parser.add_argument("--systems", action="store_true", help="Require both Farbound systems and their relay")
    scope = parser.add_mutually_exclusive_group()
    scope.add_argument("--catalog-only", action="store_true", help="Only require main-menu catalog evidence")
    scope.add_argument("--reload-cycle", action="store_true", help="Also require flight, save, load and another flight")
    parser.add_argument("--strict", action="store_true", help="Treat even unattributed KSP errors as failures")
    parser.add_argument("--json", action="store_true", help="Output machine-readable findings")
    args = parser.parse_args()
    try:
        with args.path.open(encoding="utf-8-sig", errors="replace") as f:
            result = inspect(f, systems=args.systems, catalog_only=args.catalog_only,
                             reload_cycle=args.reload_cycle, strict=args.strict)
    except OSError as e:
        parser.error(f"Cannot read the specified log ({e.strerror})")
    if args.json:
        print(json.dumps(result, indent=2, sort_keys=True))
    else:
        print(result["status"].upper(), result["scope"])
        if result["ksp"]:
            print("KSP", result["ksp"], "Farbound", result["plugin"])
        for label in ("mods", "content", "observations", "events"):
            if result[label]:
                print(label, ", ".join(f"{k}={v}" for k, v in sorted(result[label].items())))
        print("Scenes observed", ", ".join(result["scenes"]) or "none")
        for issue in result["failures"] + result["missing"]:
            print("-", issue)
        if result["other_errors"]:
            print("Other KSP error records needing review", result["other_errors"])
        print("This checks logged observations only. Gameplay, visuals and persistence require manual review.")
    return {"failure": 1, "incomplete": 2, "evidence-complete": 0}[result["status"]]


if __name__ == "__main__":
    raise SystemExit(main())
