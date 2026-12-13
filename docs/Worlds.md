# Farbound flight atlas

**First expedition** — Aim for Oriven, then capture at Nerine. Its small moon Spindle is an excellent place to establish a depot. The Pewter Flats are broad and relatively level, gravity is 0.053 g, and the local Ore distribution favors mining. Scout in daylight before committing a loaded tanker. The terrain has small-scale relief that is invisible from high orbit.

## Install the optional systems

Use a separate KSP 1.12.5 install and a fresh save for the first flight. Keep a backup of any saves you plan to use. Changes to a planetary system can invalidate vessel orbits and contracts.

1. Install [Kopernicus](https://github.com/Kopernicus/Kopernicus/releases) for KSP 1.12.5 with its matching dependencies. CKAN can resolve them. For a manual install, check the [dependency list](https://github.com/Kopernicus/Kopernicus#readme) for your release, including ModuleManager, ModularFlightIntegrator, HarmonyKSP and KSPTextureLoader.
2. Use the built Farbound package. Confirm that `GameData/Farbound/Systems/PluginData/` contains 44 PNG files and a separate optional Weather folder. Developers using source can build these maps with the command below.
3. Start KSP and open the Tracking Station. Find Oriven and Caldris by cycling focus. Each has its own satellites. The first load can take longer while Kopernicus builds meshes.
4. Check the editor for the **Longwave LR-60 Deep-Space Relay**. In career or science mode, research Large Probes (`largeUnmanned`).

Every config in this folder requires Kopernicus. For a stock planetary system, leave Kopernicus out or omit the entire `Systems` directory **before starting that save**. Keep the same pack installed for the life of a save. The four additions in version 0.2 preserve all earlier body names, terrain seeds and maps. Test upgrades on a copy because changes to the list of bodies can still invalidate saved references. Body-replacement mods, altered stock templates, realism conversions, CommNet overhauls and alternative gravity models have not been tested together with these systems.

### Optional cloud layers

For moving cloud decks, install the free [EVE Redux 1.11.7.2](https://github.com/LGhassen/EnvironmentalVisualEnhancements/releases) plugin. With KSP closed, copy the whole `GameData/Farbound/Systems/PluginData/Weather` folder to `GameData/Farbound/Systems/Weather`. The active copy should contain `Clouds.cfg` alongside six PNGs. To switch it off, remove just that active copy. The original stays dormant in PluginData.

Nerine has low clouds at 6.1 km and a faster ice layer at 12.4 km. Dust crosses Orisca at 9.7 km. High jets move above Pelago at 142 km. These are animated two-dimensional layers. They leave the flight model alone. The config skips installations with `StockVolumetricClouds`. Farbound supplies its own textures and leaves home-system EVE configs untouched. The rings and solid terrain work independently of EVE.

## The crossing

The two stars follow circular orbits around the stock Sun. This preserves a single KSP reference tree and uses compressed distances suited to the Farbound drives. A terameter (Tm) is a trillion meters. The spheres of influence are intentionally bounded to keep the systems separate. Patched conics model one gravity source at a time.

| Target | Radius of solar orbit | Sphere of influence | Inclination | Time at 500 km/s |
| --- | ---: | ---: | ---: | ---: |
| Oriven | 18.4 Tm | 1.8 Tm | 4.5° | 426 Earth days |
| Caldris | 42.6 Tm | 3.8 Tm | 11.5° | 986 Earth days |

These times divide center-to-center distance by constant cruise speed. Real burns, braking, departure and target motion change the result. Plan for a second large burn before arrival. A direct approach aimed at the center can intersect the star. Recheck the actual trajectory after every major burn and every sphere transition. Carry independent power for the dark stretch between systems.

The LR-60 uses the stock RA-100 model and antenna module. It weighs 2.4 t and draws 48 EC for each 2 Mits sent every 0.8 s. Under normal CommNet settings with a level-3 Tracking Station, its theoretical range is `sqrt(1.44e16 × 250e9) = 60 Tm`. A level-2 station rated at 50 G only reaches 26.8 Tm. Plan for eclipses and relay coverage. Transmission needs a battery buffer in addition to sufficient average generation.

## Oriven

| Body | Parent | Semimajor axis | Radius | Surface gravity | Landing plan |
| --- | --- | ---: | ---: | ---: | --- |
| Ferrune | Oriven | 1.55 Gm | 295 km | 0.76 g | Hot metallic core. Survey the poles from 65 km before trying a short mining sortie near a sulfide seam. |
| Silex | Oriven | 4.2 Gm | 260 km | 0.35 g | Airless. Pick the dark floor of the Glass Basin for an easier approach, then sample ejecta high on the Crown Rim. |
| Nerine | Oriven | 9.1 Gm | 500 km | 0.82 g | Oxygen-bearing air and an ocean. Look for amber beaches between the turquoise shelf and the steep interior. A seaplane can sample both sides of the coast. |
| Spindle | Nerine | 9.6 Mm | 66 km | 0.053 g | Airless and tidally locked. The equatorial ridge separates two fields of flats. Avoid high thrust at touchdown. |
| Mysa | Oriven | 20.8 Gm | 232 km | 0.21 g | Airless. Follow the sandstone ridges to an offset fault and plan the 1,780 km crossing to Tirin. |
| Tirin | Mysa | 1.78 Mm | 176 km | 0.145 g | Airless and tidally locked. The low Snow Belt is easier to approach than the brilliant ice domes. |

**Ferrune thermal profile** — The Kopernicus heat field sets an ambient floor of 1,040 K at equatorial datum. Its altitude multiplier is 0.98 at 6.5 km, 0.5 at 15 km and zero at 50 km. The polar multiplier is 0.44. The local star can drive temperatures higher. The actual part temperature depends on the craft and exposure time. Test a shaded robotic lander with active cooling before risking a crew. Ore is the stock mineable resource for this metallic crust.

## Caldris

| Body | Parent | Semimajor axis | Radius | Surface gravity | Landing plan |
| --- | --- | ---: | ---: | ---: | --- |
| Cairndel | Caldris | 14.6 Gm | 905 km | 2.08 g | Airless, with a visual ring from 1.37 to 2.49 radii tilted 12°. Target a broad stretch of Slate Flats. |
| Orisca | Caldris | 22.6 Gm | 320 km | 0.31 g | Thin air. Bring powered landing capability. The rift is lower than its steep shoulders, with ice caps at both ends. |
| Pelago | Caldris | 46.5 Gm | 4,500 km | 0.87 g at datum | Gas giant. Fly a probe through the upper atmosphere. The rings extend from 1.48 to 2.90 planetary radii and are visual only. |
| Ravel | Pelago | 22.9 Mm | 175 km | 0.13 g | Airless and tidally locked. Follow the Rose Ridge to the dark fractures, then compare the two samples. |
| Kest | Pelago | 72 Mm | 45 km | 0.032 g | Airless. Approach this retrograde moon on a matching plane to limit capture cost. Bright crater rims surround Ore-rich country. |

**Cairndel landing margin** — Each tonne of mass needs about 20.4 kN of vertical thrust just to hover near datum. A 10 t lander with 200 kN cannot arrest its fall there. Check the engine at planned landing mass, then check the return stage separately. A circular orbit at 50 km already travels about 4.18 km/s.

## Fly the close pair

Open **Drives → Binary navigation**. The practice cases work without Kopernicus. Mysa appears in orange on the left, Tirin in blue on the right. The cross is L1, the unstable equilibrium between them. Tirin's dashed sphere of influence is a stock reference boundary, 670 km from its center. The trajectory uses both fields throughout.

1. Start **Flyby**. The initial state is an 80 km orbit on Mysa's far side. The preloaded trial impulse adds 30 m/s toward Tirin and 160 m/s opposite its direction of orbital motion. Press **Play**, or drag the marker along the cyan track.
2. Choose **SOI change**. The first Tirin entry occurs about 4 h 57 min after departure. Choose **Near Tirin** to see a flyby at about 75.6 km altitude after 5 h 34 min. These values use the ideal practice pair.
3. Choose **Coast from here** to begin a new leg at the marker. Adjust the X, Y and Z components of a trial burn and inspect the new closest approach. Z points out of the plotted plane. The altitude readouts use all three axes. The burn readout converts the trial impulse to prograde, radial-out and normal components at the start of the leg. The preset flyby begins with 160 m/s prograde and 30 m/s inward.
4. Try **L1 drift** with a 1 m/s push toward Tirin. Subtract 2 m/s on X and compare the departure toward Mysa. The equilibrium for the ideal pair is about 723.4 km from Tirin's center.
5. With both worlds installed, fly into the pair and choose **Sample ship** for a frozen state measured in flight. Re-sample after a burn or a period of coasting. The simulator cannot fire engines or change an orbit.

### Optional local gravity

**Off by default. Use an isolated test save.** In flight near Mysa or Tirin, scroll below the plot, select **Review local gravity for this craft**, check the vessel name and press **Enable on this vessel**. This control applies physical acceleration to the active craft. The plot's trial impulse stays in the simulator. A control at the top of the panel switches gravity off. The acceleration already experienced remains part of the trajectory.

Use normal 1× flight with a single loaded, unpacked craft under control. The mode requires a valid local orbit, more than 6 km altitude above each body's datum and a distance under 5,340 km from the balance point. It disengages on warp, pause, packing, loss of control, vessel changes, a changed root or part count, another unpacked vessel, an armed rail pilot or an unsafe reading. It never re-arms automatically. EVA, surface contact, packed vessels, background vessels and other systems retain stock gravity.

Use only one gravity implementation. Farbound checks for known Principia, LocalNBody, Sigma Binary, Luna Multiplayer and DarkMultiPlayer assembly names and refuses activation with those integrations. This check cannot detect every plugin or local modification. The optional gravity mode does not require an additional plugin beyond the systems pack. There is no live multiplayer support for this mode.

### Model and limits

KSP displays Mysa orbiting Oriven and Tirin orbiting Mysa. This hierarchy keeps the reference tree usable with ordinary patched conics. The mass-weighted balance point lies in space, about 506 km from Mysa's center. The simulator and optional local mode use a prescribed circular pair. They leave the planets on their Kopernicus tracks. Map trajectories, stock maneuver nodes and packed time warp still assume one gravity source at a time.

The ideal practice pair completes a mutual orbit in 37,914 seconds. A live sample uses the loaded orbital period and checks it against measured angular motion. Both a primary-only Kepler period and a mutual period are supported. The live force adds the other body's inverse-square field to the vessel, then subtracts the reference body's prescribed acceleration about the balance point. With a mutual Kepler period this equals the difference between the other body's pull at the craft and at the reference body's center. With a primary-only period the two planets follow a slower imposed circle. That approximation keeps the calculation consistent across a reference switch.

The same acceleration is applied once to each distinct active rigidbody via Unity physics. There is no internal tidal stress model. The planner integrates the three-dimensional rotating-frame equations, including centrifugal and Coriolis acceleration, with fourth-order Runge–Kutta steps. Each trace ends at one period, 8,192 steps, the 6 km guard, a speed of 10 km/s or the range limit. The trace ignores Oriven, terrain detail, thrust after the initial impulse and close-range effects of other craft. Never rely on it for touchdown.

## Geological surveys

The ten solid bodies each have six original biomes, including one small geological site. Find it in a low polar orbit, run the gravity scan as you pass overhead, then land for an EVA report and a surface sample. Look for the magenta patch on a biome map. The latitude bands below are search hints from the generated terrain. The exact in-game positions still need a flight check.

| Site | Search near | Landmark |
| --- | --- | --- |
| Anvil Steps on Ferrune | 18° N | Straight bronze terraces with bright iron ledges |
| Mirror Fan on Cairndel | 35° S | Fluted pale rock spreading downhill |
| Broken Loom on Mysa | 12° S | Sandstone ridges interrupted by a shifting fault |
| Pearl Gates on Tirin | 24° N | Twin arcs of white ice split by a blue trench |
| Triplet Vents on Silex | 28° S | Three dark pits inside raised mineral rims |
| Harbor Crescent on Nerine | 17° N | A curved island enclosing a sheltered lagoon. Aim for the land, away from the gap. |
| Nine Steps on Spindle | 22° N | Concentric terraces rising out of the flats |
| Compass Pan on Orisca | 28° S | A nearly white salt bed within a darker circular bluff |
| Frost Star on Ravel | 43° S | Six rays of fresh ice around an impact scar |
| Twin Chimneys on Kest | 27° N | Orange peaks rising from a common dark base |

The 125 science results include a surface sample for each biome, geology reports for the ten sites, orbital and surface crew reports, and atmospheric readings. The two Nerine water biomes require a splashdown. Stock science returns use each world's own multipliers. Stock scanners and drills use per-save Ore distributions. The LR-60 helps with transmission, but landing and returning samples can still earn more science.

| Body | Ore abundance range before local variation |
| --- | ---: |
| Ferrune | 14–24% |
| Cairndel | 6–16% |
| Mysa | 5–12% |
| Tirin | 3–9% |
| Silex | 4–13% |
| Nerine | 2–8% on land, 0% in ocean biomes |
| Spindle | 7–15% |
| Orisca | 3–11% |
| Ravel | 3–10% |
| Kest | 8–15% |

## Build and verification

From the repository root, run the following with Python 3.8+ and a C compiler in PATH. On Windows use a Visual Studio Developer Command Prompt with a C11-capable compiler or install Clang. Set `CC` to select a compiler executable. The Python code uses the standard library.

```sh
python3 tools/worlds/build.py
```

The C model samples noise, impacts, plate fractures, ridges and shelf elevations on a sphere. The build script encodes the numerical fields as 1024 × 512 color, normal, height and biome maps plus two radial ring profiles. Kopernicus adds fine relief near the surface. The base atmosphere and ocean on Nerine come from the player's Laythe template. Orisca and Pelago inherit the atmospheric profiles of Duna and Jool. No game data is needed to generate the maps.

`build.py` runs `check.py` automatically. To inspect a built copy without compiling, use the following command with the path to its Systems folder.

```sh
python3 tools/worlds/check.py --out GameData/Farbound/Systems
```

The checker verifies config structure, dependency guards, orbital clearance, pair separation, the thermal envelope, light falloff, orbital science thresholds, map integrity and channel layout, all biome colors, landmark footprints, the Nerine coastline, stock sample keys, Ore rules, weather references and the level-3 antenna link budget. It cannot execute ModuleManager, Kopernicus, EVE or KSP.

The simulation tests require the .NET 10 SDK. They check the catalog against the gravity constants and cover the equilibrium points, both host periods, acceleration and velocity continuity across the sphere boundary, trajectory errors, exclusion guards and the practice flyby.

```sh
dotnet run --project tests/Worlds -c Release
```

### In-game acceptance checks

These checks still require a live KSP install.

- In a fresh save, confirm the stock system survives with the pack absent. With the pack present, inspect KSP.log and the Kopernicus logs for loading errors and confirm 13 new bodies, including both stars.
- In a sandbox test craft, use the debug orbit tool above each world. Compare the map and close-up terrain through descent. Check both a landing and splashdown on Nerine, atmosphere transitions on Orisca and Pelago, and the retrograde encounter at Kest.
- Compare a descent at Ferrune's equator with a polar pass at matching altitudes. Check the temperature floor and sample Ore near a seam. At Cairndel inspect both ring edges, then use a craft with sufficient thrust to hover and land.
- With local gravity off, orbit both Mysa and Tirin in turn. Sample a flight and compare initial altitude with the altimeter. Change a trial impulse and verify that the real vessel stays on its original trajectory.
- In an isolated sandbox copy, enable local gravity at 1×. Record the displayed correction. Check the direction of drift against a fresh snapshot over short coasts around each body and through Tirin's sphere boundary. Verify unloading, switching vessels, advancing warp, returning to 1× and reloading all leave the mode disabled. Repeat with multiplayer installed and confirm activation is refused.
- Verify solar tracking, thermal behavior and radio visibility near both stars. The Kopernicus team records possible interstellar heat and map-zoom anomalies among its [known caveats](https://github.com/Kopernicus/Kopernicus/blob/master/BandC.md).
- In a science or career save, recover a crew report, collect samples from two different biomes, run an Ore survey and operate a drill on a Spindle flat. Check that a quicksave and reload preserve body, location, crew and science.
- With EVE enabled, check the two moving decks above Nerine and the single layer on each of Orisca and Pelago. Verify correct lighting by the local star and inspect the horizon from the ground. Repeat after disabling the active Weather folder.
- Verify the actual interstellar transfer under warp, both sphere transitions and capture. An orbit-tool placement alone cannot establish that the full crossing works.

### Implementation references

The [Kopernicus syntax guide](https://kopernicuswiki.org/Syntax/Body) documents [stock templates](https://kopernicuswiki.org/Syntax/Template), [orbital elements](https://kopernicuswiki.org/Syntax/Orbit), [biomes](https://kopernicuswiki.org/Syntax/Properties/Biomes), [science multipliers](https://kopernicuswiki.org/Syntax/Properties/ScienceValues), [height maps](https://kopernicuswiki.org/Syntax/PQSMods/VertexHeightMap), [stellar lighting](https://kopernicuswiki.org/Syntax/ScaledVersion/Light), [rings](https://kopernicuswiki.org/Syntax/Rings) and [ambient heating](https://kopernicuswiki.org/Syntax/HazardousBody). Also see the KSP community notes on [science results](https://forum.kerbalspaceprogram.com/topic/223892-how-do-i-do-custom-science-reports-in-kopernicus/) and [stock resource scanning](https://github-wiki-see.page/m/KSPModStewards/SCANsat/wiki/Stock-Resource-Scanning).

The opt-in layers use the [EVE cloud schema](https://github.com/rbray89/EnvironmentalVisualEnhancements/blob/master/ContentConfigs/GameData/BoulderCo/Atmosphere/clouds.cfg) and KSP's [texture lookup outside PluginData](https://forum.kerbalspaceprogram.com/topic/149733-18-environmentalvisualenhancements-180-2/page/8/). See the [CommNet calculator](https://mattadee-uk.github.io/commnet-calculator/) for the link budget.

The planner uses the [circular restricted three-body equations](https://orbital-mechanics.space/the-n-body-problem/equations-of-motion-cr3bp/) and Unity 2019.4 [mass-independent acceleration](https://docs.unity3d.com/2019.4/Documentation/ScriptReference/ForceMode.Acceleration.html). The alternative [Principia](https://github.com/mockingbirdnest/Principia) supplies system-wide dynamics. [LocalNBody](https://github.com/Hydr0gen1/KSP-LocalNBody-Gravity) describes a local differential-force approach. Farbound ships its own equations and no binaries from either project.
