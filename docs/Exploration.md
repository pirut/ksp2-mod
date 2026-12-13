# Exploration and flight school

Choose **Science** for a campaign without budgets, **Career** to keep contracts and funds, or **Sandbox** to fly with all parts unlocked. Click the Farbound toolbar button or press **Ctrl+Shift+B**, then select **Explore**. The same five pages are available from the space center, editor, tracking station and flight.

## Your first flight

1. At the space center, open **Flight school → Lessons → Start practice flight**. This watches a real flight in your save. It takes no control of the craft.
2. In an empty VAB, open the same lesson. Use **Pick up** to select each available stock part and place it yourself. The diagram checks the pod's attachment nodes. Stack an Mk16 parachute above a crewed Mk1 Command Pod and an RT-5 Flea below it. Put the motor in the first stage to fire and the chute in its own later stage. Confirm a pilot is aboard.
3. On the launch pad, wait for **Pod ready**. Enable stability assist if available, launch vertically and climb at least 1,000 m above the pad. The practice indicator tracks the actual pod through staging.
4. On descent, wait for the parachute to display **Safe**, then fire its stage. Land or splash down with the same crewed pod, slow below 2 m/s and wait for **Flight school complete**. Recover the vessel.
5. Open **Missions**. In Science or Career, select **Debrief** to submit the pending science to R&D. Practice itself has no repeatable payout. The regular campaign counts any eligible milestones reached during the flight.

The assembly guide calls the stock part picker. It leaves the existing design, staging, crew assignment and launch decision to you. If a replacement part pack changes a part name or node, build the stack manually. The flight tracker accepts other crew pods with a parachute.

**Recover Vessel** keeps the results of a successful landing at home. **Revert to Vehicle Assembly** returns to the prelaunch design and rolls back this flight's results. **Revert to Launch** restores the vessel at the launch site. Reverting may be unavailable under your difficulty settings or after switching vessels. Returning to the space center normally leaves a surviving vessel in the save.

A flight that falls short can try again. If you lost the tracked pod, stop practice and restart it before launching another. Reverting to a save made before activation also reverts the lesson. Practice needs a command module and a stock-compatible parachute module.

**Follow my flight** selects advice for the current situation. The arrows let you browse nine lessons from construction through interstellar planning. The orbit lesson estimates a prograde circularization burn at apoapsis. It assumes a two-body orbit and an instantaneous burn above the air. The pilot still has to allow for finite burn time, terrain and changes of sphere of influence.

## Orbit, docking and aircraft

These exercises have no access to your flight controls or the real vessel's fuel. The real flight can continue while the panel is open. Practise from the space center or pause the game first.

- In **Lessons**, choose **Close your orbit**. The gold mark is 100 km above a spherical Kerbin. Move the speed slider from 2,050 to about 2,246 m/s and watch the opposite end of the orbit rise through the ground and atmosphere. Above circular speed, the burn point becomes the low point. The marker follows Kepler's equation around the ideal ellipse. Animation time is compressed and the trajectory ignores drag, terrain and other bodies. The numerical readout beneath the lesson uses your actual vessel if available.
- In **Docking**, select a straight or drifting final approach. Each click changes closing speed or drift by 0.1 m/s, or heading by 5 degrees. Only **Coast** moves the craft. The gold marker projects five seconds ahead or to contact, whichever comes first. The exercise uses two-dimensional motion relative to a fixed port. Translational controls act in that frame. The model omits attitude inertia, orbital drift, magnets and propellant consumption.
- To solve **Straight approach**, click **Brake**, **Nose down** and **Slide up** once each. Coast for ten seconds, then click **Slide down** once. Coast thirty more seconds. This should capture at 0.3 m/s. Try the drifting approach next. The lesson explains the result if you miss, strike too fast or leave the approach corridor.
- In **Aircraft**, select **Show level trim**, then choose the 45-degree bank. At a fixed angle of attack and airspeed some lift now turns the aircraft. Increase the angle to 3.5 degrees and throttle to 33% to restore balance. **Try a stall** lowers the airspeed and sets the angle beyond the model's 14-degree stall threshold. Lower the angle before trying to hold altitude again.
- The wing exercise uses a 3,700 kg trainer with 20 square metres of wing, sea-level density of 1.225 kg/m³ and 12 kN of available thrust. It computes lift and drag from dynamic pressure with a simplified lift curve. Adjust the controls until vertical lift matches weight within 5% and thrust matches drag within 300 N. These are instantaneous forces for a teaching example. In flight, use the editor's centre-of-lift and mass markers and test the actual design.

## Landing simulator

Open **Explore → Flight school → Landing** for a self-contained powered descent exercise. You can do this from the space center without launching anything. If you are already flying, open the window and pause KSP yourself before practicing. The training clock can run while game time is stopped. Some pause menus may cover the controls. If that happens, use the trainer from the space center.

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

The campaign includes **11 primary missions, 30 side missions, 8 operations and 4 additional interstellar goals**. Fly them in any order. Each completed mission moves to **Completed** and pays once in that save. Changing vessels does not reset the campaign. Some objectives require the player to fly the relevant vessel while the condition is true. The observer checks the active command vessel about every 0.4 real seconds. Brief encounters can be missed at high warp.

| Route | What to do |
| --- | --- |
| First ascent | Pass 1 km above sea level, reach space, orbit above the atmosphere and archive a home orbital mosaic. |
| Lunar campaign | Reach one of the home planet's moons, touch down and return a physical core. |
| Planetary campaign | Enter the home star's sphere of influence, orbit another planet or its moon, archive a surface or ocean survey there and bring back a core. |
| Interstellar campaign | Reach another star, orbit one of its worlds, land and return survey data. See the [flight atlas](Worlds.md) for the optional systems. |
| Side missions | Fly specific orbits, rendezvous, carry a laboratory, drive a rover, visit distant seas, compare biomes, operate relays, submit experiments and complete multi-world collections. |

In **Atlas**, browse the installed bodies, follow the links to their moons, view archived surveys and select a flight target. The catalog follows the game's parent-body links, so compatible planet packs can add destinations. The home world and its moons come from the current game. A system without another star hides the interstellar route. The two missions requiring science submissions are hidden in Sandbox. Unusual system replacements may lack locations needed by some challenges.

**Pin** any available goal to put a small draggable status window below the flight altimeter. It stays visible when the main window closes. Progress updates from the active vessel and archive. For example, a core return shows the carrier ID and an orbital objective shows periapsis. Goals without a numerical measure show the next task. The pin survives scene changes and reloads, hides with the game UI or tactical planning and clears on completion. Use **Unpin** under Missions to remove it early.

**Operations** connects the campaign to your other work. Flight school exercises are free practice. Completing their corresponding missions requires real flight.

| Mission | Completion condition |
| --- | --- |
| Survey run | Fly a lifting surface at home above 200 m terrain height and at least 60 m/s in atmosphere with vertical speed within 2 m/s of level. |
| Join the dots | Dock two ports in orbit while flying one of the vessels. |
| A point that moves | Complete a pair of telescope readings. |
| Meet the traveller | Come within 2 km of a paired object at under 20 m/s relative speed. |
| First shift | Bring a surface settlement online. |
| Night watch | Bring an orbital settlement online. |
| Open for assembly | Operate an online settlement with a shipyard. |
| Regular service | Complete a delivery on an automated route. |

## Field research

Open **Research** to preview all eight projects. Completing a mission, archiving a new subject or completing a pair of telescope readings each earns one field point. Points derive from the saved log, so existing expeditions count. This optional path works in all three game modes alongside stock R&D. Unlocks are permanent in the save. Each later tier requires one project from the previous tier and the listed milestone.

| Tier | Milestone | Project | Cost | Effect |
| --- | --- | --- | ---: | --- |
| I | None | Pulse sampler | 1 | Standard surveys cost 5 EC. |
| I | None | Calibration tables | 2 | Air, ground and water reports gain 2 science. |
| II | Orbit home | Lightweight corer | 3 | Cores cost 6 EC and site investigations cost 7 EC. |
| II | Orbit home | Long exposure | 3 | Telescope readings cost 9 EC and orbital mosaics gain 2 science. |
| III | Archive a survey away from home | Pilot foundry | 4 | Deliver 18 construction kits once. |
| III | Archive a survey away from home | Petrology lab | 5 | Core and site reports gain 6 science. |
| IV | Map four bodies, orbit another planet or reach another star | Depot reserve | 6 | Deliver 200 propellant units once. |
| IV | Same milestone | Deep survey network | 7 | Locate sites before orbit and gain 4 science on distant-system reports. |

The game adds bonuses when archiving new subjects after the location multiplier, then applies the game's science gain setting at debrief. Earlier reports retain their original values. The deep survey bonus can combine with another bonus.

Once a settlement is online in flight, each researched project triggers one recruitment event for the online sites. Projects unlocked at the space center wait for this opportunity. To claim goods, control a vessel at normal time within an online settlement's service area. Review the destination in the project card and select **Deliver once**. A shipment waits until the entire load fits. Only a Luna room manager can claim goods or trigger shared recruitment.

## Telescope

1. Track an asteroid or comet in the stock Tracking Station. A valid target is a space object with known state vectors. Discovery and tracking use the stock game.
2. Fly the stock SENTINEL or Farbound's FB-09 Ruler in a closed orbit above the atmosphere. Maintain a home link. Open **Field lab → Telescope**, choose an object and take a first reading. Each costs 18 EC before upgrades. Intervening bodies block the sightline.
3. Wait at least 600 seconds of game time. Return to normal speed and observe the same object again. The plates give its initial and final ranges and the mean change in metres per second. This includes your own motion. A negative change means the distance shrank.
4. Each completed pair earns 10 base science, one field point and eligibility for the approach mission. The first pair also completes a mission. The log holds eight distinct targets. Discard an unfinished first reading to free its slot. Completed pairs stay archived. If a target vanishes before the next reading, choose another object.
5. For a flyby, select **Target** in the telescope view. Plan to match velocity before the encounter. The proximity check uses the same object's identity, a shared sphere of influence, loaded vessels and their actual relative speed. It works with any active command vessel.

## Find a field site

Seventeen field investigations add a reason to plan a precision landing. Open **Atlas** and choose Kerbin for a nearby practice destination. The other sixteen locations unlock after you collect an orbital mosaic of that body or research Deep survey network. An offline copy works on the vessel carrying it. Archiving the mosaic makes the location visible to every flight in the save.

- **Kerbin, Mun, Minmus, Duna, Eve, Laythe and Eeloo** have virtual research zones. Fly inside the posted ground radius and land or splash down. There is no structure to look for.
- **Silex, Nerine, Spindle, Orisca, Ravel, Kest, Ferrune, Cairndel, Mysa and Tirin** use the [ten mapped geological sites](Worlds.md#geological-surveys). Choose **Locate on biome map** to verify a waypoint against the installed map. If the lookup fails, a dry landing anywhere inside the named biome still counts. Harbor Crescent's waypoint aims at land on the western arm of the crescent.
- Read **Surface range** as the distance from the point directly under your craft, measured along a spherical surface. The bearing is the initial course clockwise from true north. It changes as you move. Exactly at the target or its antipode there is no unique bearing.
- Open **Field lab → Surveys → Investigate site** after landing. The investigation spends 10 EC before upgrades, follows the survey transmission rules and adds a field note in Atlas once archived. Each destination poses a question about the local environment, from how far a rover can see on the Mun to how trapped gas can keep a stone afloat on Nerine.

## Collect and deliver research

**Field lab → Surveys** can take readings from any controllable craft with a command pod or probe core. Return to normal time before collecting. The table gives costs and values before research upgrades. Enable **Alert me to new field survey opportunities** in Missions for optional prompts when entering an unarchived situation or biome.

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
- **Onboard instruments** lists enabled experiment actions exposed by the vessel or EVA suit. These open the game's usual science flow with its existing storage, transmission, recovery and reset rules. The separate **Debrief** button submits Farbound field reports, telescope pairs and mission bonuses.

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

Run `dotnet run --project tests/Exploration` from the repository root with .NET 10. This exercises the four research tiers, one-time shipments, mission pinning, plate timing, occlusion, both docking approaches, aircraft trim and stall, orbital geometry, campaign, practice, charge checks, archive deduplication, transfer and recovery conditions, save round trips and instrument definitions. It checks coached and unassisted landings on all three courses, impact speed, drift, tilt, fuel loss and retry boundaries. It also checks site eligibility, power costs, bearings at the date line, polar coordinates, mirrored biome maps and one-time rewards. After building the optional terrain, run `python3 tests/Exploration/check_sites.py` to verify all ten geological pins against the generated biome pixels. These tests do not simulate Unity or apply ModuleManager patches.

For an in-game check, run the Minmus step exercise from the space center. Repeat with a disposable flight paused, verify real altitude, fuel and warp stay unchanged and confirm the live flight resumes normally. Start a disposable Science save and fly the practice lesson. Verify that debrief increments R&D once and that a quicksave and reload preserves the balance. In Sandbox, check all nine parts in the editor. In Science, run the radiometer on the launch pad, recover its data and check Peer review. Take a probe out of contact, store an orbital mosaic, restore the link and confirm it arrives once. Dock two pods, transfer a lunar core, undock and confirm only the receiving part earns credit on its return. With the optional systems installed, verify a second star is selectable and its interstellar missions appear. Fly over Nerine, collect a mosaic, locate Harbor Crescent, land in its biome and confirm the investigation unlocks its field note exactly once.

Additional in-game checks should cover the VAB picker and chute staging warning, the draggable pin while closing the panel and toggling tactical planning, both telescope parts against a tracked object and a blocked sightline, docking and a normal and full settlement depot. Reload after a grant and confirm no duplicate transfer. In a Luna room, verify a guest cannot spend another pilot's charge, claim shared cargo or submit shared research.

This build uses the stock tech tree, science dialog and facilities. The guided first flight watches a real vessel. The orbit, aircraft, docking and landing exercises run independently in the panel. New facility scenes, custom EVA animations and a replacement R&D tree are outside this module.
