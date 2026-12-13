"""Synthetic parser tests. These are deliberately not a live KSP session."""
from pathlib import Path
import json
import re
import subprocess
import sys
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools" / "diagnostics"))
import ksp_log as log


def run_log(*, worlds=False, kerbalism=False, scenes=True):
    lines = ["begin 1 1.12.5 0.2.0.0", "mod ModuleManager 4.2.3.0",
             "mod Kopernicus " + ("1.12.5.0" if worlds else "absent"),
             "mod Kerbalism " + ("3.0.0.0" if kerbalism else "absent"),
             "mod EVEManager absent", "mod LmpClient absent"]
    lines += [f"resource {name} ok" for name in sorted(log.RESOURCES)]
    lines += [f"part {name} ok" for name in sorted(log.PARTS)]
    lines += ["instruments omitted" if kerbalism else "instruments detected"]
    if not kerbalism:
        lines += [f"part {name} ok" for name in sorted(log.INSTRUMENTS)]
        lines += [f"experiment {name} ok" for name in sorted(log.EXPERIMENTS)]
    lines += ["body Sun ok", "body Kerbin ok", "systems " + ("detected" if worlds else "absent")]
    if worlds:
        lines += ["part farboundLongwave ok"] + [f"body {name} ok" for name in sorted(log.WORLDS)]
    lines.append("catalog end")
    if scenes:
        lines += ["scene SPACECENTER", "scene EDITOR", "scene FLIGHT", "flight active Kerbin"]
    return ["[LOG 10:07:01.357] [FarboundSmoke] " + item for item in lines]


class SmokeLogTests(unittest.TestCase):
    def test_runtime_catalog_tracks_configs(self):
        root = ROOT / "GameData" / "Farbound"
        content = "\n".join(p.read_text(encoding="utf-8") for p in root.rglob("*.cfg")
                            if "PluginData" not in p.parts)
        parts = set(re.findall(r"^(?:\+PART\[.*|PART)\s*\{\s*[@%]?name = (\w+)", content, re.M))
        resources = set(re.findall(r"^RESOURCE_DEFINITION\s*\{\s*name = (\w+)", content, re.M))
        bodies = set(re.findall(r"^    Body\s*\{\s*name = (\w+)", content, re.M))
        experiments = set(re.findall(r"^EXPERIMENT_DEFINITION.*\s*\{\s*id = (\w+)", content, re.M))
        self.assertEqual(parts, log.PARTS | log.INSTRUMENTS | {"farboundLongwave"})
        self.assertEqual(resources, log.RESOURCES)
        self.assertEqual(bodies, log.WORLDS)
        self.assertEqual(experiments, log.EXPERIMENTS)
        runtime = (ROOT / "src/Diagnostics/FarboundSmoke.cs").read_text(encoding="utf-8")
        for name in parts | bodies | experiments | resources:
            self.assertIn('"' + name + '"', runtime)

    def test_core(self):
        report = log.inspect(run_log())
        self.assertEqual(report["status"], "evidence-complete")
        self.assertEqual(report["observations"]["body"], 2)
        self.assertEqual(report["observations"]["part"], len(log.PARTS | log.INSTRUMENTS))
        self.assertEqual(report["events"]["active_flights"], 1)

    def test_worlds_required_only_on_request_or_partial_detection(self):
        self.assertEqual(log.inspect(run_log(), systems=True)["status"], "failure")
        lines = run_log(worlds=True)
        report = log.inspect(lines, systems=True)
        self.assertEqual(report["status"], "evidence-complete")
        self.assertEqual(report["observations"]["body"], len(log.WORLDS) + 2)
        self.assertEqual(log.inspect([line for line in lines if "body Kest" not in line])["status"], "incomplete")
        self.assertEqual(log.inspect([line.replace("Ravel ok", "Ravel biomes") for line in lines])["status"], "failure")

    def test_kerbalism_requires_assembly_evidence(self):
        lines = run_log(kerbalism=True)
        self.assertEqual(log.inspect(lines)["status"], "evidence-complete")
        report = log.inspect([s.replace("Kerbalism 3.0.0.0", "Kerbalism absent") for s in lines])
        self.assertEqual(report["status"], "failure")

    def test_menu_catalog_does_not_prove_flight(self):
        lines = run_log(scenes=False)
        self.assertEqual(log.inspect(lines)["status"], "incomplete")
        self.assertEqual(log.inspect(lines, catalog_only=True)["status"], "evidence-complete")
        self.assertEqual(log.inspect(lines[:-1], catalog_only=True)["status"], "incomplete")
        self.assertEqual(log.inspect([s.replace("flight active Kerbin", "flight waiting")
                                      for s in run_log()])["status"], "incomplete")

    def test_reload_requires_correct_order(self):
        lines = run_log()
        for marker in ("state loaded", "state saved", "flight active Kerbin", "state loaded"):
            lines.append("[FarboundSmoke] " + marker)
            self.assertEqual(log.inspect(lines, reload_cycle=True)["status"], "incomplete")
        lines.append("[FarboundSmoke] flight active other")
        self.assertEqual(log.inspect(lines, reload_cycle=True)["status"], "evidence-complete")

    def test_no_markers_or_merged_sessions(self):
        for lines in ([], ["Loading assembly Farbound.dll"], run_log() + run_log(),
                      run_log() + ["[FarboundSmoke] begin 1 1.12.5 0.2.0.0"]):
            self.assertEqual(log.inspect(lines)["status"], "incomplete")

    def test_duplicate_suspicious_or_unknown_records(self):
        lines = run_log()
        for extra in ("part FBSieve ok", "part Surprise ok", "unknown statement", "mod Kerbalism absent"):
            test = lines[:3] + ["[FarboundSmoke] " + extra] + lines[3:]
            self.assertEqual(log.inspect(test)["status"], "incomplete")

    def test_bad_component_and_incompatible_versions(self):
        for old, new in (("FBKite ok", "FBKite propellant"), ("FarboundManifest ok", "FarboundManifest missing"),
                         ("1.12.5", "1.10.1"), ("4.2.3.0", "absent"), ("fbRuler ok", "fbRuler experiment")):
            report = log.inspect([s.replace(old, new) for s in run_log()])
            self.assertEqual(report["status"], "failure")
        self.assertEqual(log.inspect(run_log() + ["[FarboundSmoke] fault catalog Exception"])["status"], "failure")

    def test_pre_startup_errors_and_multiline_stack(self):
        for lines in (["[ERR 12:00] Error compiling Part FBSpine"],
                      ["[WRN 12:03] Could not load assembly Farbound"],
                      ["[LOG 12:00] 2 errors related to GameData/Farbound/Workshop"],
                      ["[EXC 11:30:22.20] NullReferenceException: bad address", "   Unity.SomeThing.Go()",
                       "   Farbound.FarboundWindow.Start()"]):
            report = log.inspect(lines + run_log())
            self.assertEqual(report["status"], "failure")
            self.assertEqual(report["other_errors"], 0)
        self.assertEqual(log.inspect(["[ERR 12:00] Cannot load Farbound.dll"])["status"], "failure")

    def test_unrelated_errors_require_review(self):
        lines = ["[ERR 18:00] Unknown unrelated part", "[LOG 18:00] Registering Farbound",
                 "[LOG 18:00] 0 errors related to Farbound"] + run_log()
        report = log.inspect(lines)
        self.assertEqual(report["status"], "evidence-complete")
        self.assertEqual(report["other_errors"], 1)
        self.assertEqual(log.inspect(lines, strict=True)["status"], "failure")

    def test_cli_status_and_redaction(self):
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "KSP.log"
            secret = "private-account-0001"
            for code, lines in ((0, run_log()), (1, ["[ERR 00:00] Farbound failed " + secret]), (2, [])):
                path.write_bytes(b"\xef\xbb\xbf" + "\n".join(lines + ["[LOG 00:00] " + secret]).encode())
                p = subprocess.run([sys.executable, log.__file__, str(path), "--json"],
                                   capture_output=True, text=True)
                self.assertEqual(p.returncode, code, p.stdout)
                self.assertNotIn(secret, p.stdout + p.stderr)
                self.assertIn("status", json.loads(p.stdout))


if __name__ == "__main__":
    unittest.main()
