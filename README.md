# Farbound

**A KSP 1.12.5 expansion for building settlements and flying to other stars.** Establish an industrial outpost, prove a freight route with a flight, then use the supplies to build a ship in orbit. Where you land your first refinery changes what you can build next.

**0.2.0 preview** · [Farbound Manager](manager/README.md) · [Windows setup](#install-on-windows) · [First flight](docs/Exploration.md) · [What works and what remains](docs/Coverage.md) · [Source research](docs/Promises.md)

This is an early, unofficial mod. The combined plugin has compiled against the 1.12.5 API. Live launches, save compatibility, world loading, audio and multiplayer have yet to be verified. Use a fresh sandbox in a separate copy of KSP. Keep existing saves and installations untouched.

## What's new in 0.2

- Lay out a connected surface base or orbital dock in **Colonies → Plan**. Move installed modules, allocate power, place a launch control and let a nursery bring in more recruits.
- Prove an actual mining run by leaving with empty tanks, drilling at a remote seam and returning with the ore. The colony can repeat it when it has fuel and room.
- Fit a Cadence drive, make plasma cells, and compare a Tirin flyby with a slower transfer in **Drives → Binary navigation**. Live two-body gravity is experimental and off by default.
- Plan system changes while paused, adjust control surfaces, organize a common agency, advance through four research tiers and film an approach with Studio.

## Install on Windows

**Farbound Manager for Windows x64** bundles both editions. Download the [latest successful preview artifact](https://github.com/pirut/ksp2-mod/actions/workflows/check.yml), extract the manager ZIP outside KSP and start **Farbound Manager.exe**. Choose **Connect KSP → Make a clean copy**. Review missing plugins before installing, then use **Diagnostics → Run diagnostics** for your first flight. See the [manager guide](manager/README.md) for save backups, rollbacks and version checks.

### Manual setup

Use a **built ZIP**. The green Code button downloads source without a DLL or generated terrain. The package contains only Farbound. Install dependencies separately through [CKAN](https://github.com/KSP-CKAN/CKAN/releases) or their project pages.

| Choose one archive | Install alongside it | Contents |
| --- | --- | --- |
| **Farbound-0.2.0-full.zip** | [ModuleManager](https://github.com/sarbian/ModuleManager/releases) and [Kopernicus](https://github.com/Kopernicus/Kopernicus/releases) for 1.12.5 with all dependencies | Core plus two stars, eleven planets and moons, a long-range relay and optional cloud maps |
| **Farbound-0.2.0-core.zip** | ModuleManager | Original planetary system with 43 added parts, settlement industry, fabrication, research, audio, editor and flight tools |

1. Find the KSP folder containing `KSP_x64.exe`. In Steam, open the game's **Manage → Browse local files**. Copy the game folder to a separate test location and make that copy your CKAN instance. Install the dependencies for your chosen archive.
2. Extract the ZIP. Copy the **Farbound** folder from inside its **GameData** directory into the copy's **GameData**. Confirm that `GameData\Farbound\Plugins\Farbound.dll` exists. Do not nest two GameData folders or overwrite Squad.
3. Run the copy's `KSP_x64.exe` and create a new Sandbox save. Click the teal orbit icon or press **Ctrl + Shift + B**. Open **Home → Check installation** and choose your archive to scan loaded parts, resources, experiments and bodies. With the full build, confirm that Oriven and Caldris appear in the Tracking Station before playing.
4. For a short test, open **Explore → Flight school → Landing simulator**. Pick Minmus and try the guided descent. Then build a small stock rocket and take the [practice flight](docs/Exploration.md).
5. For a first colony, launch a crewed **Farbound Hearth**, land off the pad or establish a stable orbit, and select **Colonies → Establish site**. Your first 40 remaining kits can pay for a shipyard and greenhouse. File a small probe from **Shipyard** in the VAB to try a local build.

**Trying the previous preview?** Use another clean test copy and save. Move any old Farbound folder outside GameData before copying the new one. Never merge two versions. The settlement reader understands the prior format, but live migrations and switching planet packs are untested. Keep all multiplayer clients on the same build.

Optional additions include [Luna Multiplayer](docs/Multiplayer.md) for shared expeditions and [EVE Redux](docs/Worlds.md#optional-cloud-layers) for cloud layers. Leave both out for the first single-player check. If a dependency fails, exit before opening any save that relies on it. To remove Farbound, discard the separate test installation or remove only its Farbound folder and stop using saves containing its parts or worlds.

### Optional Windows file check

After copying, open PowerShell in the extracted ZIP folder. Point this command at your test copy.

```powershell
.\Install-Farbound.ps1 -KspRoot 'D:\Games\KSP Test'
```

The command checks the SHA-256 hash of each expected mod file, looks for a single ModuleManager DLL and checks for Kopernicus in the full build. It leaves the installation untouched. For a fresh test copy with dependencies already installed, add `-Install` to copy the files for you. Close KSP first. The helper refuses to replace an existing Farbound folder. It does not fetch dependencies, verify their versions, start KSP or access saves. If Windows blocks the script, use the manual steps above.

## Flight manual

| Where to start | What to try |
| --- | --- |
| [Design](docs/Workshop.md) | Shape wings and moving surfaces, apply a two-color finish, inspect attachment points, select a saved design and estimate burns by altitude. |
| [Explore](docs/Exploration.md) | Fly primary, secondary and operations missions. Investigate 17 sites with the full pack, track asteroids and recover physical samples. |
| [Flight](docs/Flight.md) and [Studio](docs/Ambience.md) | Inspect a finite burn, plan transfers while paused, capture a camera path or enable optional trails, score and instrument lighting. |
| [Colonies](docs/Settlements.md) and [Base assembly](docs/Architecture.md) | Connect habitat sections, commission a spinning ring, run a foundry and demonstrate a freight route. |
| [Shipyard](docs/Shipyard.md) and [Industry](docs/Industry.md) | Fabricate a vessel, refine new propellants and balance energy and cooling. |
| [Drives](docs/Propulsion.md) and [Worlds](docs/Worlds.md) | Plan braking, execute a long burn under standard warp and explore ten landable worlds. |
| [Friends](docs/Multiplayer.md) | Join a trusted Luna server with one designated settlement manager. Choose an agency base, form alliances and try trading freight. |

## Build and verify

Use the .NET 10 SDK, Python 3.9+ and a C compiler in PATH. On Windows use a Visual Studio Developer Command Prompt or Clang. The first command downloads stripped, checksum-verified [reference assemblies](https://github.com/KSPModdingLibs/KSPLibs). They are only used at compile time.

```sh
python3 tools/references.py
python3 tools/package.py
```

The second command builds the .NET Framework 4.7.2 plugin, runs the simulation and diagnostic tests, checks the feature ledger, regenerates the planetary maps, verifies the survey sites and creates both ZIPs and SHA256SUMS in `dist`. For a compile against a local game, run `dotnet build Farbound.csproj -c Release -p:KspManaged="/path/to/Managed"`.

[Runtime verification](docs/Verification.md) explains the optional log checks. [Extensions](docs/Extensions.md) shows how a plugin can register a panel. [Development goal](docs/Goal.md) and [coverage](docs/Coverage.md) track claims individually, including historical plans and features beyond this mod.

Farbound is independent of the creators and publishers of Kerbal Space Program. No proprietary game assemblies, models, audio or textures are distributed. Stock part references resolve through the player's installed game.
