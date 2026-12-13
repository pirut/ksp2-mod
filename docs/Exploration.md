# Exploration and flight school

Choose **Science** for a campaign without budgets, **Career** to keep contracts and funds, or **Sandbox** to fly with all parts unlocked. Click the Farbound toolbar button or press **Ctrl+Shift+B**, then select **Explore**. The same four pages are available from the space center, editor, tracking station and flight.

## Your first flight

1. At the space center, open **Flight school → Start practice flight**. This watches a real flight in your save. It takes no control of the craft.
2. In the VAB, stack an Mk16 parachute above a crewed Mk1 Command Pod and an RT-5 Flea below it. Put the motor in the first stage to fire and the chute in its own later stage. Confirm a pilot is aboard.
3. On the launch pad, wait for **Pod ready**. Enable stability assist if available, launch vertically and climb at least 1,000 m above the pad. The practice indicator tracks the actual pod through staging.
4. On descent, wait for the parachute to display **Safe**, then fire its stage. Land or splash down with the same crewed pod, slow below 2 m/s and wait for **Flight school complete**. Recover the vessel.
5. Open **Missions**. In Science or Career, select **Debrief** to submit the pending science to R&D. Practice itself has no repeatable payout. The regular campaign counts any eligible milestones reached during the flight.

A flight that falls short can try again. If you lost the tracked pod, stop practice and restart it before launching another. Reverting to a save made before activation also reverts the lesson. Practice needs a command module and a stock-compatible parachute module.

**Follow my flight** selects advice for the current situation. The arrows let you browse nine lessons from construction through interstellar planning. The orbit lesson estimates a prograde circularization burn at apoapsis. It assumes a two-body orbit and an instantaneous burn above the air. The pilot still has to allow for finite burn time, terrain and changes of sphere of influence.

## Landing simulator

Open **Explore → Flight school → Landing simulator** for a self-contained powered descent exercise. You can do this from the space center without launching anything. If you are already flying, open the window and pause KSP yourself before practicing. The training clock can run while game time is stopped. Some pause menus may cover the controls. If that happens, use the trainer from the space center.

The simulator has its own craft, clock and fuel. Its controls leave your vessel, science balance, save, game pause state and warp setting alone. **Pause sim** stops only the exercise. For a safe pause during a live flight, use the game's pause control.

| Course | Starting altitude | Initial motion | What to practice |
| --- | ---: | --- | --- |
| Minmus | 65 m | 7 m/s down | Brake without bouncing upward in low gravity. |
| Mun | 118 m | 12 m/s down and 3.5 m/s right | Tilt left to arrest drift, then level out. |
| Tylo | 140 m | 22 m/s down and 3 m/s left | Balance late braking with a short fuel reserve. |

1. Select a course and choose **Show me** to watch an assisted approach. **Take over** gives you the controls at any point. Only solo landings count toward the session's best remaining fuel.
2. Choose **Retry** for a fresh attempt. Set power and tilt, then use **Fly at 1/2x** for continuous practice or **Step 0.5 s** to advance one interval. Positive tilt pushes right. **Hover** sets the thrust needed to balance gravity at the current mass when level. It does not cancel existing speed. **Level** zeroes the tilt.
3. Watch the ground track, drift and orange braking cue. That cue estimates how much vertical distance full upright thrust would need to remove your current downward speed. Leave margin for any tilt and check the fuel gauge.
4. Land on the green bar at no more than 2.5 m/s down, 1.5 m/s sideways and 8 degrees of tilt. The simulator explains missed approaches and hard impacts.

**Try this on Minmus.** Start from Retry, leave thrust off and step ten times. Select Full and step six more times. Select Hover and step until touchdown. The craft should land near 2 m/s with roughly 4.1 kg left. On the next attempt, see how changing the braking time by half a second changes the result.

The exercise uses a two-dimensional tangent plane, rounded stock surface gravity and radius, inverse-square gravity with altitude, a 1,000 kg dry mass and a constant 280 s specific impulse. It accounts for fuel consumption, changing acceleration and impact within a physics step. The ground is level and attitude changes are instantaneous. The simulator omits terrain collisions above the pad, atmospheric forces and real vessel control lag. It is a teaching model.

## Campaign

The campaign includes **11 primary missions, 30 side missions and 4 additional interstellar goals**. Fly them in any order. Each completed mission moves to **Completed** and pays once in that save. Changing vessels does not reset the campaign. Some objectives require the player to fly the relevant vessel while the condition is true. The observer checks the active command vessel about every 0.4 real seconds. Brief encounters can be missed at high warp.

| Route | What to do |
| --- | --- |
| First ascent | Pass 1 km above sea level, reach space, orbit above the atmosphere and archive a home orbital mosaic. |
| Lunar campaign | Reach one of the home planet's moons, touch down and return a physical core. |
| Planetary campaign | Enter the home star's sphere of influence, orbit another planet or its moon, archive a surface or ocean survey there and bring back a core. |
| Interstellar campaign | Reach another star, orbit one of its worlds, land and return survey data. See the [flight atlas](Worlds.md) for the optional systems. |
| Side missions | Fly specific orbits, rendezvous, carry a laboratory, drive a rover, visit distant seas, compare biomes, operate relays, submit experiments and complete multi-world collections. |

In **Atlas**, browse the installed bodies, follow the links to their moons, view archived surveys and select a flight target. The catalog follows the game's parent-body links, so compatible planet packs can add destinations. The home world and its moons come from the current game. A system without another star hides the interstellar route. The two missions requiring science submissions are hidden in Sandbox. Unusual system replacements may lack locations needed by some challenges.

## Find a field site

Thirteen field investigations add a reason to plan a precision landing. Open **Atlas** and choose Kerbin for a nearby practice destination. The other twelve locations unlock after you collect an orbital mosaic of that body. An offline copy works on the vessel carrying it. Archiving the mosaic makes the location visible to every flight in the save.

- **Kerbin, Mun, Minmus, Duna, Eve, Laythe and Eeloo** have virtual research zones. Fly inside the posted ground radius and land or splash down. There is no structure to look for.
- **Silex, Nerine, Spindle, Orisca, Ravel and Kest** use the [six mapped geological sites](Worlds.md#geological-surveys). Choose **Locate on biome map** to verify a waypoint against the installed map. If the lookup fails, a dry landing anywhere inside the named biome still counts. Harbor Crescent's waypoint aims at land on the western arm of the crescent.
- Read **Surface range** as the distance from the point directly under your craft, measured along a spherical surface. The bearing is the initial course clockwise from true north. It changes as you move. Exactly at the target or its antipode there is no unique bearing.
- Open **Field lab → Investigate site** after landing. The investigation spends 10 EC, follows the survey transmission rules and adds a field note in Atlas once archived. Each destination poses a question about the local environment, from how far a rover can see on the Mun to how trapped gas can keep a stone afloat on Nerine.

## Collect and deliver research

**Field lab** can take readings from any controllable craft with a command pod or probe core. Return to normal time before collecting. Enable **Alert me to new field survey opportunities** in Missions for optional prompts when entering an unarchived situation or biome.

| Reading | Where to collect | Cost | Base science |
| --- | --- | ---: | ---: |
| Surface profile or water column | Land or splash down. Each biome is a separate subject. | 8 EC | 3 |
| Lower or upper air profile | Fly below or above half the atmosphere's height. Each biome and height band is separate. | 8 EC | 3 |
| Orbital mosaic | Fly a closed orbit around a world with periapsis above the atmosphere. | 8 EC | 3 |
| Transit spectrum | Fly in space outside a stable planetary orbit, or around a star. | 8 EC | 3 |
| Field investigation | Land in the indicated zone or geological biome. | 10 EC | 7 |
| Surface core | Land on dry ground away from home. One core per world earns credit. | 12 EC | 10 |

Report values multiply by 1 at home, 2 on a home moon, 3 elsewhere in the home system and 6 in another system. The game's science gain setting scales the pending points at debrief. Each archived subject pays once. Multiple spacecraft may carry backups.

- Survey data uploads when the active craft has a CommNet path home. With CommNet disabled, the link is considered available. Landing at home also archives outstanding data.
- A core always needs its carrier back on the home surface. Wait for the archive message before recovery. A recovery event also checks the recovered parts of landed or splashed home vessels.
- Each sealed report is attached to a specific command part's flight ID. Dock with a return vehicle, choose its pod in **Field lab** and select **Move all sealed reports and cores** before undocking. Verify the destination ID in the onboard list. Destroying or discarding the carrier leaves those unarchived results behind. Another craft can repeat the study.
- **Onboard instruments** lists enabled experiment actions exposed by the vessel or EVA suit. These open the game's usual science flow with its existing storage, transmission, recovery and reset rules. The separate **Debrief** button submits Farbound field reports and mission bonuses only.

In a Luna Multiplayer room, only the manager can submit shared science. Guest observations stay local and may be replaced by the manager's published scenario. Fly the research mission as the manager to retain it in the shared log.

## Instrument catalog

With ModuleManager, search the editor for **Farbound**. These nine experiments use stock instrument housings at load time. Each is a separate part with its own mass, tech requirement and experiment. The part templates must still have their stock science modules when the patch runs. The patch skips Kerbalism because its experiment system replaces the stock one.

| Instrument | Mass (t) | Situation | Transmission fraction |
| --- | ---: | --- | ---: |
| FB-01 Daybreak radiometer | 0.012 | Surface, water or atmospheric flight | 90% |
| FB-02 Sounding tide gauge | 0.035 | Splashed | 100% |
| FB-03 Knock echo probe | 0.048 | Dry ground | 75% |
| FB-04 Loom gravity comparator | 0.087 | Low space, per biome | 80% |
| FB-05 Strainer aerosol sampler | 0.135 | Atmospheric flight | 45% |
| FB-06 Firefly dust collector | 0.140 | Low or high space | 40% |
| FB-07 Patina exposure cabinet | 0.420 | All stock science situations | 35% |
| FB-08 Harp plasma receiver | 0.180 | High space | 90% |
| FB-09 Ruler astrometry camera | 0.820 | High space | 100% |

## Verification

Run `dotnet run --project tests/Exploration` from the repository root with .NET 10. This exercises the campaign, practice, charge checks, archive deduplication, transfer and recovery conditions, save round trips and instrument definitions. It checks coached and unassisted landings on all three courses, impact speed, drift, tilt, fuel loss and retry boundaries. It also checks site eligibility, power costs, bearings at the date line, polar coordinates, mirrored biome maps and one-time rewards. After building the optional terrain, run `python3 tests/Exploration/check_sites.py` to verify all six geological pins against the generated biome pixels. These tests do not simulate Unity or apply ModuleManager patches.

For an in-game check, run the Minmus step exercise from the space center. Repeat with a disposable flight paused, verify real altitude, fuel and warp stay unchanged and confirm the live flight resumes normally. Start a disposable Science save and fly the practice lesson. Verify that debrief increments R&D once and that a quicksave and reload preserves the balance. In Sandbox, check all nine parts in the editor. In Science, run the radiometer on the launch pad, recover its data and check Peer review. Take a probe out of contact, store an orbital mosaic, restore the link and confirm it arrives once. Dock two pods, transfer a lunar core, undock and confirm only the receiving part earns credit on its return. With the optional systems installed, verify a second star is selectable and its interstellar missions appear. Fly over Nerine, collect a mosaic, locate Harbor Crescent, land in its biome and confirm the investigation unlocks its field note exactly once.

This build uses the stock tech tree, science dialog and facilities. The guided first flight watches a real vessel, while the landing simulator runs independently in the panel. New facility scenes, custom EVA animations and a replacement R&D tree are outside this module.
