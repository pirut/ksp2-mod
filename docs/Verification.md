# Verify a Farbound build in KSP 1.12.5

**Live acceptance is pending.** The assembly can compile against reference DLLs without loading a ship, running a KSP scene or executing a ModuleManager patch. The diagnostic below reads the game's live data on demand. Its log checker distinguishes missing evidence from an observed failure.

## Check from the game

At the Space Center, press **Ctrl + Shift + B → Home → Check installation**. Select **Check Core** or **Check Full** to match the archive you extracted. This reads the live catalog without launching a flight, changing your save or requiring a diagnostic flag. The two stock reference bodies are the Sun and Kerbin. The full check adds the thirteen new bodies for fifteen in all. Resolve missing dependencies before opening saves with modded craft. A passing result still leaves flight, rendering, physics, network play and persistence to check.

## Optional log and reload check

1. Use a separate, clean KSP 1.12.5 installation with ModuleManager, the built Farbound package and a disposable save. For a second run, install the [optional worlds](Worlds.md) and Kopernicus dependencies **before** creating a separate save.
2. Add `-farbound-smoke` to the game's launch options. Alternatively, create `GameData/FarboundDiagnostics.cfg` with the short config below. Use either activation method.
3. Start KSP and wait for the main menu. Create or load the test save, visit the Space Center and enter the VAB. Build a small controllable vehicle with a powered pod and a Farbound part. Launch, wait for normal flight controls, quicksave, then reload that save. Verify that the craft, inventory and selected configuration look the same. Quit normally.
4. Preserve that run's `KSP.log` from the KSP install root before starting the game again. In the repository root run the matching command below. Logs can include account paths, save names and other private data. The checker reads locally and reports categories and line numbers without echoing original log text.
5. Remove the launch option or test config to return to normal play. No diagnostic record is written to the save.

```cfg
FARBOUND_DIAGNOSTICS
{
    enabled = true
}
```

A normal flight and reload check uses the first command. Use the second when both new star systems should be installed. The third checks a startup-only run.

```sh
python3 tools/diagnostics/ksp_log.py "/path/to/KSP.log" --reload-cycle
python3 tools/diagnostics/ksp_log.py "/path/to/KSP.log" --systems --reload-cycle
python3 tools/diagnostics/ksp_log.py "/path/to/KSP.log" --catalog-only
```

Add `--json` for structured output or `--strict` to treat even unattributed game errors and exceptions as failures. The default expects the Space Center, editor and flight scenes and at least one loaded active vessel. Only `--reload-cycle` also requires the sequence of an active flight, a save event, a load event and a subsequent active flight. KSP can fire these events during routine transitions. Compare the actual before and after state manually.

| Exit code | Meaning | Follow-up |
| ---: | --- | --- |
| 0 | The requested log evidence is complete. | Review any unattributed errors and perform the gameplay checks below. |
| 1 | The checker found a failure, such as a broken prefab, missing requested worlds or a Farbound exception. | Inspect the indicated lines and nearby context, fix the cause and repeat in a fresh process. |
| 2 | The log is incomplete, ambiguous, unreadable or the invocation is invalid. | Check activation, run exactly one session in a fresh log and complete the requested scenes. |

## What gets checked

The optional observer starts at the main menu. It reads the part catalog, module names, selected propellants, storage, experiment IDs, resource definitions, celestial hierarchy, stellar distances, terrain and biome metadata. It observes scene, save, load, vessel readiness and active-vessel sphere changes. It does not issue game commands, create craft, spend resources, change saves or contact a server. Assembly detection for optional mods does not invoke their APIs.

- A standard catalog has 43 Farbound parts, nine resource definitions and nine experiment definitions. A loaded Kerbalism assembly can suppress the nine stock science instruments and their experiments. The report marks that scope as omitted.
- The stock reference checks cover the Sun and Kerbin. With either a Farbound star-system body or the Longwave part detected, all thirteen extra bodies, Kopernicus and the relay are required. Always use `--systems` for a world-pack run so a wholly missing pack cannot be mistaken for the stock setup.
- A module version only confirms that an assembly was seen. It cannot establish EVE rendering, multiplayer traffic or a successful transfer.
- A missing part can indicate an absent stock template, an unapplied patch or a plugin conflict. Check the earlier PartLoader messages and search the local ModuleManager configuration cache for the reported internal name. For world issues also inspect Kopernicus logs. Do not open the original save if a body failed to load.
- Game errors unrelated by name to Farbound, its parts or its bodies are counted separately. The checker recognizes common loader messages and multiline stack traces. It cannot classify every third-party log format. A crash can truncate the file.

## Gameplay checks to record separately

Record the KSP version, plugin build, dependency versions, test conditions, observed state and any discrepancies for each run. Keep the original saves and logs private.

| Check | Evidence needed |
| --- | --- |
| [Design](Workshop.md) and [base sections](Architecture.md) | Change a wing and its finish, mirror it, reload the design, test lift and collision. Attach and remove powered sections and verify the displayed capacity changes. Preview the Arc in the editor, launch stowed, deploy in orbit and verify its rotation, clearance check and power loss behavior after a save cycle. |
| [Flight](Flight.md), [Studio](Ambience.md) and [exploration](Exploration.md) | Check the toolbar, scene switches, staging, a controlled landing, experiment transmission, recovery and campaign progress after reload. Check that closing the window restores input. |
| [Industry](Industry.md) and [settlements](Settlements.md) | Found a crewed site, start a process, then remove power. Compare production, heat and storage through time warp, unloading and reloading. Physically deliver one Courier load and check a scheduled delivery through a save cycle. |
| [Shipyard](Shipyard.md) | Build a small craft from local stock, inspect clearance before deployment, switch vessels and reload. Confirm exactly one new craft and one deduction. Test insufficient resources too. |
| [Drives](Propulsion.md) and [worlds](Worlds.md) | Compare propellant use with the burn estimate. Test an early cutoff, a sphere transition, braking and capture at a new star. Check an actual landing, a Nerine splashdown, a gravity scan and a landmark sample. |
| Optional cloud layers | Verify that the Weather folder is dormant until enabled. With EVE active, inspect local illumination, cloud motion and transitions on all three atmospheric worlds. |
| [Multiplayer](Multiplayer.md) | Use two independent clients and matching mod versions. Compare owner and guest actions, clock differences, station state, disconnects and rejoining. A single client with a loaded network assembly gives no evidence of synchronization. |

## Developer checks

Run `python3 -m unittest discover -s tests/Diagnostics -p 'test_*.py'` for the synthetic log tests. They check config coverage, optional worlds and Kerbalism scopes, malformed records, duplicate runs, missing scenes, loader errors, stack traces, reload ordering, privacy and exit codes. The tests use fabricated inputs and cannot establish game compatibility.
