# Farbound flight atlas

**First expedition** — Aim for Oriven, then capture at Nerine. Its small moon Spindle is an excellent place to establish a depot. The Pewter Flats are broad and relatively level, gravity is 0.053 g, and the local Ore distribution favors mining. Scout in daylight before committing a loaded tanker. The terrain has small-scale relief that is invisible from high orbit.

## Install the optional systems

Use a separate KSP 1.12.5 install and a fresh save for the first flight. Keep a backup of any saves you plan to use. Changes to a planetary system can invalidate vessel orbits and contracts.

1. Install [Kopernicus](https://github.com/Kopernicus/Kopernicus/releases) for KSP 1.12.5 with its matching dependencies. CKAN can resolve them. For a manual install, check the [dependency list](https://github.com/Kopernicus/Kopernicus#readme) for your release, including ModuleManager, ModularFlightIntegrator, HarmonyKSP and KSPTextureLoader.
2. Use the built Farbound package. Confirm that `GameData/Farbound/Systems/PluginData/` contains 27 PNG files and a separate optional Weather folder. Developers using source can build these maps with the command below.
3. Start KSP and open the Tracking Station. Find Oriven and Caldris by cycling focus. Each has its own satellites. The first load can take longer while Kopernicus builds meshes.
4. Check the editor for the **Longwave LR-60 Deep-Space Relay**. In career or science mode, research Large Probes (`largeUnmanned`).

Every config in this folder requires Kopernicus. For a stock planetary system, leave Kopernicus out or omit the entire `Systems` directory **before starting that save**. Keep the same pack installed for the life of a save. Body-replacement mods, altered stock templates, realism conversions, CommNet overhauls and alternative gravity models have not been tested together with these systems.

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
| Silex | Oriven | 4.2 Gm | 260 km | 0.35 g | Airless. Pick the dark floor of the Glass Basin for an easier approach, then sample ejecta high on the Crown Rim. |
| Nerine | Oriven | 9.1 Gm | 500 km | 0.82 g | Oxygen-bearing air and an ocean. Look for amber beaches between the turquoise shelf and the steep interior. A seaplane can sample both sides of the coast. |
| Spindle | Nerine | 9.6 Mm | 66 km | 0.053 g | Airless and tidally locked. The equatorial ridge separates two fields of flats. Avoid high thrust at touchdown. |

## Caldris

| Body | Parent | Semimajor axis | Radius | Surface gravity | Landing plan |
| --- | --- | ---: | ---: | ---: | --- |
| Orisca | Caldris | 22.6 Gm | 320 km | 0.31 g | Thin air. Bring powered landing capability. The rift is lower than its steep shoulders, with ice caps at both ends. |
| Pelago | Caldris | 46.5 Gm | 4,500 km | 0.87 g at datum | Gas giant. Fly a probe through the upper atmosphere. The rings extend from 1.48 to 2.90 planetary radii and are visual only. |
| Ravel | Pelago | 22.9 Mm | 175 km | 0.13 g | Airless and tidally locked. Follow the Rose Ridge to the dark fractures, then compare the two samples. |
| Kest | Pelago | 72 Mm | 45 km | 0.032 g | Airless. Approach this retrograde moon on a matching plane to limit capture cost. Bright crater rims surround Ore-rich country. |

## Geological surveys

The six solid bodies each have six original biomes, including one small geological site. Find it in a low polar orbit, run the gravity scan as you pass overhead, then land for an EVA report and a surface sample. Look for the magenta patch on a biome map. The latitude bands below are search hints from the generated terrain. The exact in-game positions still need a flight check.

| Site | Search near | Landmark |
| --- | --- | --- |
| Triplet Vents on Silex | 28° S | Three dark pits inside raised mineral rims |
| Harbor Crescent on Nerine | 17° N | A curved island enclosing a sheltered lagoon. Aim for the land, away from the gap. |
| Nine Steps on Spindle | 22° N | Concentric terraces rising out of the flats |
| Compass Pan on Orisca | 28° S | A nearly white salt bed within a darker circular bluff |
| Frost Star on Ravel | 43° S | Six rays of fresh ice around an impact scar |
| Twin Chimneys on Kest | 27° N | Orange peaks rising from a common dark base |

The 81 science results include a surface sample for each biome, geology reports for the six sites, orbital and surface crew reports, and atmospheric readings. The two Nerine water biomes require a splashdown. Stock science returns use each world's own multipliers. Stock scanners and drills use per-save Ore distributions. The LR-60 helps with transmission, but landing and returning samples can still earn more science.

| Body | Ore abundance range before local variation |
| --- | ---: |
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

The C model samples noise, impacts, plate fractures, ridges and shelf elevations on a sphere. The build script encodes the numerical fields as 1024 × 512 color, normal, height and biome maps plus a radial ring profile. Kopernicus adds fine relief near the surface. The base atmosphere and ocean on Nerine come from the player's Laythe template. Orisca and Pelago inherit the atmospheric profiles of Duna and Jool. No game data is needed to generate the maps.

`build.py` runs `check.py` automatically. To inspect a built copy without compiling, use the following command with the path to its Systems folder.

```sh
python3 tools/worlds/check.py --out GameData/Farbound/Systems
```

The checker verifies config structure, dependency guards, orbital clearance, light falloff, orbital science thresholds, map integrity and channel layout, all biome colors, landmark footprints, the Nerine coastline, stock sample keys, Ore rules, weather references and the level-3 antenna link budget. It cannot execute ModuleManager, Kopernicus, EVE or KSP.

### In-game acceptance checks

These checks still require a live KSP install.

- In a fresh save, confirm the stock system survives with the pack absent. With the pack present, inspect KSP.log and the Kopernicus logs for loading errors and confirm nine new bodies, including both stars.
- In a sandbox test craft, use the debug orbit tool above each world. Compare the map and close-up terrain through descent. Check both a landing and splashdown on Nerine, atmosphere transitions on Orisca and Pelago, and the retrograde encounter at Kest.
- Verify solar tracking, thermal behavior and radio visibility near both stars. The Kopernicus team records possible interstellar heat and map-zoom anomalies among its [known caveats](https://github.com/Kopernicus/Kopernicus/blob/master/BandC.md).
- In a science or career save, recover a crew report, collect samples from two different biomes, run an Ore survey and operate a drill on a Spindle flat. Check that a quicksave and reload preserve body, location, crew and science.
- With EVE enabled, check the two moving decks above Nerine and the single layer on each of Orisca and Pelago. Verify correct lighting by the local star and inspect the horizon from the ground. Repeat after disabling the active Weather folder.
- Verify the actual interstellar transfer under warp, both sphere transitions and capture. An orbit-tool placement alone cannot establish that the full crossing works.

### Implementation references

The [Kopernicus syntax guide](https://kopernicuswiki.org/Syntax/Body) documents [stock templates](https://kopernicuswiki.org/Syntax/Template), [orbital elements](https://kopernicuswiki.org/Syntax/Orbit), [biomes](https://kopernicuswiki.org/Syntax/Properties/Biomes), [science multipliers](https://kopernicuswiki.org/Syntax/Properties/ScienceValues), [height maps](https://kopernicuswiki.org/Syntax/PQSMods/VertexHeightMap), [stellar lighting](https://kopernicuswiki.org/Syntax/ScaledVersion/Light) and [rings](https://kopernicuswiki.org/Syntax/Rings). Also see the KSP community notes on [science results](https://forum.kerbalspaceprogram.com/topic/223892-how-do-i-do-custom-science-reports-in-kopernicus/) and [stock resource scanning](https://github-wiki-see.page/m/KSPModStewards/SCANsat/wiki/Stock-Resource-Scanning).

The opt-in layers use the [EVE cloud schema](https://github.com/rbray89/EnvironmentalVisualEnhancements/blob/master/ContentConfigs/GameData/BoulderCo/Atmosphere/clouds.cfg) and KSP's [texture lookup outside PluginData](https://forum.kerbalspaceprogram.com/topic/149733-18-environmentalvisualenhancements-180-2/page/8/). See the [CommNet calculator](https://mattadee-uk.github.io/commnet-calculator/) for the link budget.
