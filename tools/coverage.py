#!/usr/bin/env python3
"""Check evidence-to-implementation links without implying gameplay parity."""
from collections import Counter
from pathlib import Path
import re
import sys


ROOT = Path(__file__).resolve().parents[1]
STATES = ("Code", "Partial", "Optional", "Stock", "Gap", "Outside")
KEY = re.compile(r"[A-Z]+-[0-9]{2}")
LINK = re.compile(r"\[(\w+)\]")
DEFINITION = re.compile(r"^\[(\w+)\]: (\S+)$", re.M)


def records(text):
    active = False
    for index, line in enumerate(text.splitlines(), 1):
        if not line.startswith("|"):
            active = False
            continue
        cells = [cell.strip() for cell in line.strip("|").split("|")]
        if cells[0] == "ID":
            active = True
            continue
        if KEY.fullmatch(cells[0]):
            if len(cells) != 4 or not all(cells):
                raise ValueError(f"Broken row at line {index} ({cells[0]})")
            yield cells
        elif active and cells[0] != "---":
            raise ValueError(f"Invalid ID at line {index} ({cells[0]})")


def validate(evidence, matrix):
    evidence_rows = list(records(evidence))
    ledger = Counter(row[0] for row in evidence_rows)
    rows = list(records(matrix))
    mapped = Counter(row[0] for row in rows)
    if not ledger:
        raise ValueError("No evidence IDs")
    for key in sorted(set(ledger) | set(mapped)):
        if ledger[key] != 1 or mapped[key] != 1:
            raise ValueError(f"{key} occurs {ledger[key]} times in Promises and {mapped[key]} times in Coverage")

    # Offline only. This checks citation wiring, not live availability or content.
    sources = {}
    for name, url in DEFINITION.findall(evidence):
        if name in sources or not url.startswith("https://"):
            raise ValueError(f"Duplicate or invalid evidence source [{name}]")
        sources[name] = url
    for key, _, _, links in evidence_rows:
        citations = LINK.findall(links)
        if not citations or any(name not in sources for name in citations):
            raise ValueError(f"{key} needs valid evidence sources")

    targets = {}
    for alias, path in DEFINITION.findall(matrix):
        if alias in targets:
            raise ValueError(f"Duplicate source definition [{alias}]")
        resolved = (ROOT / "docs" / path).resolve()
        if ROOT not in resolved.parents or not resolved.is_file():
            raise ValueError(f"Missing local source [{alias}] at {path}")
        targets[alias] = path

    counts = Counter()
    for key, state, links, check in rows:
        if state not in STATES:
            raise ValueError(f"{key} has unknown state {state}")
        if len(check) < 20:
            raise ValueError(f"{key} needs a concrete test or boundary")
        aliases = LINK.findall(links)
        for alias in aliases:
            if alias not in targets:
                raise ValueError(f"{key} references undefined source [{alias}]")
        if state in ("Code", "Partial", "Optional") and not any(
                (targets[a].startswith(("../src/", "../GameData/")) or
                 targets[a] == "../tools/worlds/Clouds.cfg") for a in aliases):
            raise ValueError(f"{key} needs a source or game configuration")
        counts[state] += 1
    return counts


if __name__ == "__main__":
    try:
        totals = validate(*((ROOT / "docs" / filename).read_text(encoding="utf-8")
                            for filename in ("Promises.md", "Coverage.md")))
    except (OSError, ValueError) as exc:
        sys.exit(f"Coverage check failed. {exc}")
    print(f"{sum(totals.values())} unique evidence rows mapped. " +
          ", ".join(f"{state} {totals[state]}" for state in STATES) + ".")
