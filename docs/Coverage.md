# Farbound coverage and flight checks

Use this table to see how the expansion compares with the [public record](Promises.md). Each row refers to the matching ID in that document. The evidence includes studio plans, shipped features, early examples, exclusions and publishing details. Adding these rows together cannot tell you a percentage of a game completed.

**Verification level** • This is a source review. The proposed checks below still need a running copy of KSP 1.12.5, with two clients for shared flight. Numerical tests and build checks cannot establish whether a part appears, a save loads, an orbit stays stable or a multiplayer session stays synchronized. Start with the [live catalog check](Verification.md), then use a disposable save and back it up before testing releases from a shipyard or changing planet packs.

| State | Meaning |
| --- | --- |
| Code | Farbound provides an original implementation for the behavior described in the check. In-game verification is pending. |
| Partial | Some of the feature is available, or the implementation makes a material simplification. |
| Optional | The relevant behavior depends on another mod beyond the base install. The row identifies limits even when installed. |
| Stock | An existing KSP 1 feature addresses some or all of this need. Farbound leaves it to the host game. |
| Gap | The relevant feature is absent in this build. |
| Outside | The item is a publishing decision, product-level commitment, exclusion or speculative idea outside the implementation target. |

The **Source** column opens the relevant C# file or part configuration in this repository. “Host” means the [original game](https://store.steampowered.com/app/220200/kerbal-space-program/). ModuleManager is assumed for part patches. The optional systems use Kopernicus, cloud layers use EVE Redux and shared play uses Luna Multiplayer. Run `python3 tools/coverage.py` to check the ID mapping and local source links.

## Editor and launch options

| ID | State | Source | Behavior to check or remaining limit |
| --- | --- | --- | --- |
| BUILD-01 | Partial | [Design], [Instruments], [Fusion] | In Sandbox, search for Farbound parts alongside existing pods, wheels and cargo. The expansion adds a focused catalog. |
| BUILD-02 | Stock | Host | Open the console in the VAB and spaceplane hangar. They remain separate construction spaces. |
| BUILD-03 | Partial | [Design], [Bench], [Cards] | File a set of assemblies, change the active craft, position the cards and prepare a launch. Recovery copies, diagrams and part counts can be checked before loading. KSP edits one physical assembly at a time. |
| BUILD-04 | Partial | [Cards], [Design] | Hand off to the stock re-root tool, choose another launch card and check symmetry and staging when it loads. The stock editor owns attachment and launch. |
| BUILD-05 | Code | [Draft], [Design] | Cycle the six orthographic views, select a part, focus on it, zoom and fit the whole craft. Dimensions are estimates. |
| BUILD-06 | Stock | Host | Use the editor search and part category filters. Existing sorting rules apply. |
| BUILD-07 | Code | [Spar], [Controls], [Design] | Mirror a Spar wing and use adjustable elevons and stabilators. Change shape, deploy the surfaces, reload and verify lift, collision and movement. |
| BUILD-08 | Partial | [Paint], [Identity], [Design] | Choose an agency name, a two-color scheme and a mission flag. Restore the original after reload. Shader support varies by part. |
| BUILD-09 | Stock | Host | Test a cluster using available attachment points and adapters. No general engine mounting rewrite. |
| BUILD-10 | Code | [Trip], [Drive] | Set a parking orbit, plan a multi-stop route, toggle the return and compare the budget to the craft. Check phase estimates against the flight map. Stellar crossings have a separate planner. |
| BUILD-11 | Code | [Stages], [Guidance] | Compare stage estimates in vacuum, sea-level air and a custom atmosphere. Change altitude and throttle, then verify active engine endurance and limiting propellant in flight. |
| BUILD-12 | Stock | Host | Use the available pads and runways. The home complex does not gain a dedicated boat dock or the announced layout. |
| BUILD-13 | Code | [Connections], [Draft], [Nodes] | Enable assembly feedback in Studio. Compare stack and surface cues. Inspect free and occupied nodes and choose a compatible part to place. |
| BUILD-14 | Partial | [Nodes], [Draft], [Design] | Check wet and dry balance, thrust alignment and suggested attachments for an open node. Verify the match in the editor. Advice is limited to selected checks. |

## Flying and learning

| ID | State | Source | Behavior to check or remaining limit |
| --- | --- | --- | --- |
| FLY-01 | Stock | Host | Orbit the home world and encounter a moon. The original planetary system and flight model remain in use. |
| FLY-02 | Partial | [HUD], [Flight] | Pin telemetry, dock the readout at either edge and hide it with F2. The stock navigation display remains underneath. |
| FLY-03 | Code | [HUD] | Enable map guides. Check the atmospheric boundary and the predicted sphere crossing against the actual transition. |
| FLY-04 | Partial | [Guidance], [HUD] | Compare the powered segment and cutoff to a manually flown vacuum burn. Prediction is restricted to the current patch and a fixed thrust vector. |
| FLY-05 | Partial | [Pilot], [Pulse] | Arm a short burn, enter standard warp and interrupt it. Test continuous and pulsed operation. The pilot is limited to active packed vessels with supported engines. |
| FLY-06 | Code | [Tactical], [Batch] | Pause through Flight → Systems in single player, queue resource and action group changes and compare discard with apply. Verify resuming outside the panel discards the draft. |
| FLY-07 | Code | [Flight], [HUD], [Audio] | Start, skip and restart the countdown. Check optional chimes and supported SAS modes. The pilot controls staging. |
| FLY-08 | Code | [Director], [Shots] | Switch to chase view, mark a path, play it back and request local stills. Verify camera restoration after a vessel change. |
| FLY-09 | Code | [Flight], [Tactical], [Tanks] | Find a buried tank, inspect its locks, view grouped resources and open its stock action window. Plan a balanced transfer while paused. |
| FLY-10 | Stock | Host | Compare a shielded and exposed re-entry. KSP supplies thermal physics and destruction. Farbound displays the hottest part. |
| FLY-11 | Stock | Host | Use stock struts and joint settings for a tall launcher. No global joint stiffness changes. |
| FLY-12 | Stock | Host | Splash down and test buoyancy. Surface science can run on water, but launch infrastructure is unchanged. |
| FLY-13 | Stock | Host | Test chute staging, re-entry and recovery in a local save. Parachute safety, autosaves and maneuver-node restrictions stay with KSP. |
| FLY-14 | Stock | Host | Review an unsuccessful flight and use the host debug menu in a throwaway save. |
| FLY-15 | Stock | Host | Enter the internal view of a supported crewed cockpit. |
| FLY-16 | Stock | Host | Scenery collision and building damage remain governed by stock objects and game settings. |
| LEARN-01 | Partial | [Explore], [Classroom], [Simulator] | Watch the orbital lesson. Practise a descent, docking approach and banked flight. Farbound uses its own models and instructions. |
| LEARN-02 | Partial | [Simulator] | Start a Minmus descent in Flight school, take control and retry. Practice runs in an isolated model. Check whether the stock pause overlay allows in-flight interaction. The Space Center also hosts the trainer. |
| LEARN-03 | Partial | [Explore], [Starter] | Follow the one-part-at-a-time starter vehicle guide in the VAB. Verify attachments and staging, then fly and recover the pod. Assembly uses KSP placement. |
| LEARN-04 | Code | [Classroom], [Simulator], [Explore] | Fly both approach courses, provoke a stall and practise a precision descent. Check feedback after errors and success. |
| LEARN-05 | Partial | [Explore], [Flight] | Compare feedback for inadequate braking thrust and missing survey power. Stock revert and recovery dialogs are unchanged. |
| LEARN-06 | Partial | [HUD], [Explore] | Read the countdown without sound and open objectives in the editor. The rest of KSP's fonts, tags and maneuver controls are unchanged. |

## Science and discovery

| ID | State | Source | Behavior to check or remaining limit |
| --- | --- | --- | --- |
| SCI-01 | Partial | [Research], [Campaign], [Settlement] | Unlock research, establish a site and reload both. Campaign and industry share progression through grants and recruits, layered on the selected KSP mode. |
| SCI-02 | Code | [Campaign], [Log] | Debrief a completed mission in Science or Career and verify one award. Repeat in Sandbox and confirm progress without research credit. |
| SCI-03 | Code | [Research], [ResearchUI] | Inspect two branches across four tiers. Earn points, unlock a field project and verify effects on a fresh survey. Stock part progression remains available. |
| SCI-04 | Code | [Log], [Explore], [Research] | Review 11 primary, 30 side, four distant and eight operations goals. Confirm each reward applies once. Distant goals require the full pack. |
| SCI-05 | Code | [CampaignHUD], [Explore] | Pin a partly complete objective and move the strip in flight. Complete the mission, then reload and inspect its archived state. |
| SCI-06 | Code | [Instruments] | Find nine original instruments and test their situation limits on land, water, in flight and in space. Kerbalism disables the instrument patch. |
| SCI-07 | Code | [Explore], [Campaign] | Enable field prompts, collect a survey without a link and inspect the carrier inventory. Check that an archived subject stops prompting. |
| SCI-08 | Code | [Log], [Campaign] | Reconnect to upload a survey. Transfer a core while docked, return the correct carrier home and verify a single award. |
| SCI-09 | Partial | [Explore], [Log] | Run an available EVA experiment and compare two biome surveys. EVA animation remains stock. |
| SCI-10 | Code | [Atlas], [Explore], [Log] | Visit the practice site on Kerbin. Map a second world from orbit, follow the bearing and archive one field investigation. Compare the reward for a distant survey. |
| SCI-11 | Code | [Log], [Campaign] | Complete missions out of order in a Science save. Revisit a completed subject and verify it grants no extra bonus. Career retains funds. |
| SCI-12 | Code | [Atlas], [Geology], [Log] | Check seven home-system field sites and ten more with Kopernicus. Visit a new distant site and compare its surface report with the orbital survey. |
| SCI-13 | Partial | [Instruments], [ResearchUI], [CampaignHUD] | Track a discovered asteroid with two telescope observations. Object discovery itself belongs to KSP. |

## Settlements and shipyards

| ID | State | Source | Behavior to check or remaining limit |
| --- | --- | --- | --- |
| COL-01 | Code | [Sites], [Hearth], [Yard] | Land a crewed Hearth on a moon, commission it, collect ore and build a shipyard. |
| COL-02 | Code | [Settlement], [Economy] | Found an orbital site above the atmosphere. Check incoming freight after switching away. Leaving its original orbiting body suspends work. |
| COL-03 | Partial | [Hearth], [District] | Bring a crew and 50 kits. Commission the site, check the shelter expands and 40 kits remain. The shelter is visual and the payload part stays fixed. |
| COL-04 | Partial | [Plan], [District], [Architecture] | Place connected pads, generators and habitats in flight. Move them without repurchasing and verify save persistence. The 9 × 7 editor uses separate controls and its structures have no colliders. |
| COL-05 | Partial | [Base], [Architecture], [Settlement] | Move a tall tower's support plates and compare tipping margins. Undock a branch and check service loss. Only physical parts experience stock joint loads and collisions. |
| COL-06 | Code | [Sections], [Base], [Settlement] | Power Quarters, a Greenhouse and a Foundry with one Beacon. Add an Assembly Hub and check that a second Beacon restores yard service. |
| COL-07 | Code | [Economy], [Plan], [CampaignHUD] | Build a nursery. Unlock a new project, check for an additional recruit and fill a spare bed during the next shift. Residents remain simulated. |
| COL-08 | Code | [Economy], [Sites] | Let a surface site mine and process ore through multiple shifts. Refuel a nearby vessel and check the inventory debit. Orbital sites require imports. |
| COL-09 | Code | [Plan], [Yard], [Release] | Place launch control east of HQ, fabricate a rover and choose the marked site 165 m away. Verify failure on steep or occupied terrain and retry on level ground. |
| COL-10 | Partial | [Yard], [Release], [Kits] | Bank kits over several deliveries and release a probe ahead of an orbital yard. Reload its orbit. Ships are capped at 1,200 parts and an 800 m diagonal. No animated drydock. |
| COL-11 | Partial | [Arc] | Deploy the centrifuge in clear orbit. Confirm rotation and loss of room capacity when power is interrupted. The rotating ring is visual. Only the backbone collides. |
| COL-12 | Partial | [District], [Plan], [Sections] | Join blocks by road, install a deep scanner, and compare atmospheric and geothermal power. There is no dedicated runway or physical orbital launch clamp. |
| COL-13 | Partial | [Base], [Plan], [Economy] | Compare physical sections with the 63-tile plan including HQ. Districts extend the three-level limit of the original services, within finite space and power. |

## Resources and transport

| ID | State | Source | Behavior to check or remaining limit |
| --- | --- | --- | --- |
| RES-01 | Code | [Economy], [Production], [Ore] | Compare drill yield at two different Ore abundances. With Kopernicus, look for richer ground on Spindle. |
| RES-02 | Partial | [Production], [Materials], [Industry] | Use Ore for hydrogen, add helium-3 in Quartz and use the resulting pellets to press plasma cells. The 14 recipes use their own mix of materials. |
| RES-03 | Partial | [Industry], [Economy], [Yard] | Press a construction kit, transfer to a Hearth and spend it at a yard. The stock Career economy continues to apply. |
| RES-04 | Code | [Mine], [Rig], [Economy] | Start with a separate drill and empty Ore tanks, mark a seam 2.5 km away, mine 100 units and return. Unload in two passes. Verify the circuit repeats for five fuel per load. |
| RES-05 | Code | [Economy], [Sites] | Prove two directed routes through an orbital depot and watch both deliveries. Each direction and commodity needs a separate demonstration. |
| RES-06 | Code | [Economy], [Settlement] | Time the first delivery and compare the scheduled leg in six-hour shifts. Fill the destination, pause the route and reload. No launch windows or visible repeat flights. |
| RES-07 | Partial | [Plant], [Production], [Economy] | Set two tank priority offsets, lock another, then switch away and advance time. Check high-priority feed and low-priority refill. The industrial bus spans a vessel regardless of crossfeed topology. |
| RES-08 | Code | [Production], [Fuels], [Materials] | Produce methane and oxidizer, monopropellant, xenon, helium-3 and metallic hydrogen. Verify supply and storage limits for each process. |
| RES-09 | Code | [Production], [Fuels] | Attempt to fill an Ingot at home from unused starting tanks. Import off-world helium-3, supply hydrogen, run Quartz and test a Wisp. |
| RES-10 | Code | [Plant], [Production] | Compare xenon or hydrogen scooping on the home world and above and below 1 kPa on another world. |

## Propulsion, power and heat

| ID | State | Source | Behavior to check or remaining limit |
| --- | --- | --- | --- |
| TECH-01 | Code | [Powertrain], [Fuels] | Compare a hydrogen Rook and a methane Climb in the editor and in vacuum. Check each engine against its matching tanks. |
| TECH-02 | Partial | [Fusion], [Sections], [Yard] | Unlock a pellet drive, assemble a larger craft and compare wet mass against the yard budget. Available structures have fixed sizes. |
| TECH-03 | Partial | [Fusion], [Drive], [Pilot] | Compare Kite and Tern acceleration, endurance and propellant debit. These engines approximate fusion performance through game parameters. |
| TECH-04 | Partial | [Pulse], [Cells] | Fly the fictional Cadence plasma drive. Set a rhythm and count complete cell pulses during standard warp. It models discrete propulsion with different technology. |
| TECH-05 | Partial | [Fuels], [Production] | Supply the Wisp from an Ingot and compare it with the host's ion engine. There is no additional electric drive. |
| TECH-06 | Code | [Production], [Industry] | Run Prism on cartridges. Switch Coda between helium and pellet fusion and check generation and heat. Both fusion modes share a generator. |
| TECH-07 | Partial | [Plant], [Production] | Compare processor output in sun, shade, atmosphere and water. The industrial thermal loop is separate from stock engine heating and exhaust damage. |
| TECH-08 | Partial | [Industry], [Plant] | Compare a Leaf with a Grove in the planner. Switch away and verify heat catch-up. Radiators have two fixed sizes. Unloaded vessels lack shade bonuses. |
| TECH-09 | Code | [Powertrain], [Industry] | Switch the Rook between hydrogen and oxidizer-assisted modes, then check tank draw. Industrial panels provide a separate cooling budget. |

## Interstellar navigation and destinations

| ID | State | Source | Behavior to check or remaining limit |
| --- | --- | --- | --- |
| STAR-01 | Optional | [Systems], [Caldris] | With Kopernicus, find three systems including the home system. The two new stars follow compressed circular paths around the Sun. |
| STAR-02 | Optional | [Drive], [Fusion], [Yard] | Fabricate a Tern vessel with braking reserves, leave home orbit and select a new star. A full crossing still needs a live test. |
| STAR-03 | Code | [Drive], [Pilot] | Arm a departure, enter standard warp, coast across the sphere boundary and re-arm. Check the arrival alert, then brake manually. No automatic flip. |
| STAR-04 | Partial | [Navigation], [Drive] | Compare the lead direction against the target's current position. Recheck after a major burn. The navigator assumes straight coasting and relies on KSP for local precision. |
| STAR-05 | Optional | [Systems], [Atlas], [RelayDish], [Ore] | Detach a lander at Nerine, inspect a new site, extract material and try a Longwave relay transmission. Probe motion and CommNet need flight testing. |
| STAR-06 | Optional | [Systems], [Caldris] | Compare polar and equatorial heating on iron-rich Ferrune. Check Cairndel's rings and landing margins under high gravity. |
| STAR-07 | Optional | [Systems], [Pair] | Inspect Mysa and Tirin, a close landable pair. KSP's map represents them as a primary and companion. |
| STAR-08 | Partial | [Pair], [Gravity], [BinaryMath] | Simulate a Tirin flyby and inspect the equilibrium point. Opt-in dual gravity affects only the active, unpacked vessel at 1× above the altitude guard. Map and warp remain patched conics. |
| STAR-09 | Optional | [Systems], [Caldris], [Geology] | Compare the ocean, craters, thin air, giant planet and retrograde moon. All eleven planets and moons have original geography and names. |
| STAR-10 | Partial | [Systems], [Caldris] | Check that the original planets retain their host orbits. Orbital inclinations vary. No new axial tilt simulation. |

## Shared play

Read the [multiplayer setup](Multiplayer.md) before connecting. Test on a private, disposable Luna universe with matching add-ons. Use one settlement manager for the whole server. Publishing includes saved designs and progress. Room codes are visible to connected clients.

| ID | State | Source | Behavior to check or remaining limit |
| --- | --- | --- | --- |
| MP-01 | Optional | [Friends], [Room] | Have one pilot orbit and another land a crew on the same body in a co-op round. Guest campaign progress stays separate. |
| MP-02 | Optional | [Agency], [Book], [Room] | Try a shared charter, an alliance and a race. Compare agency scores and trade credits after rejoining the same Luna session. |
| MP-03 | Partial | [Agency], [Book] | Choose one of four headquarters locations and commission a nearby Hearth. Check an unlocked pad in the stock editor. These build on KSP launch sites without adding four copies of the space center. |
| MP-04 | Optional | [Relay], [Friends] | Meet in the same Luna subspace. Verify the presence of both vessels. Live controls, encounters and any collision behavior depend on Luna and KSP. |
| MP-05 | Optional | [Agency], [Friends], [Relay] | Assign a site operator, quote a trade, decline once and deliver a loaded Courier through Luna. Check the price, ownership and seal after transfer. |
| MP-06 | Optional | [Share], [Relay] | After a manager backup, reconnect and examine saved routes. There is no real-time merge of multiple settlement inventories. Live rounds expire on disconnect. |
| MP-07 | Optional | [Relay], [Room] | Advance time separately and resynchronize through Luna before handoff. Farbound has no independent time reconciliation. Latency can affect scoring. |

## Visuals and audio

| ID | State | Source | Behavior to check or remaining limit |
| --- | --- | --- | --- |
| AV-01 | Optional | [Systems], [Caldris] | Descend toward a geological site. Custom surfaces cover ten additional solid worlds, while the original system keeps its terrain. |
| AV-02 | Optional | [Clouds], [Systems] | Activate the [optional weather folder](Worlds.md). Compare the two moving layers on Nerine against its atmosphere. No general scattering overhaul. |
| AV-03 | Partial | [Reflection], [Effects] | In exterior view, enable reflected light and compare opposite sides of a low orbit. One nearby reflector lights the craft. This leaves global lighting and terrain rendering unchanged. |
| AV-04 | Stock | Host | Watch atmospheric entry effects and heat values during a descent. Thresholds remain under KSP control. |
| AV-05 | Partial | [Trails], [Clouds] | Compare atmospheric wakes and engine plumes through ascent and vacuum. EVE Redux supplies optional cloud layers. No replacement for the entire rendering pipeline. |
| AV-06 | Stock | Host | Compare existing crew appearances and run an EVA report. No new crew models, accessories or sample animations. |
| AV-07 | Partial | [Audio], [Effects], [Score] | Enable engine rumble and captions, throttle up, stage and cut thrust. Sound is synthesized from thrust and air density. No real launch recordings are included. |
| AV-08 | Partial | [Audio], [Effects], [Connections] | Compare stack and surface clicks, then wind and exhaust during ascent and in vacuum. Stock ambience remains audible. |
| AV-09 | Code | [Audio], [Score] | Enable the adaptive score and compare ascent, orbit and arrival at a different body. Music is original, synthesized in real time and off by default. |
| AV-10 | Optional | [Devices], [LED] | On Windows x64 with a supported Logitech driver, opt in and change flight phases. Verify lighting restoration when disabled or leaving the scene. |

## Modding and performance

| ID | State | Source | Behavior to check or remaining limit |
| --- | --- | --- | --- |
| MOD-01 | Stock | Host | Check the installed KSP 1 add-ons against this build in a separate save. Their compatibility is specific to each installation. |
| MOD-02 | Partial | [Extensions], [Info], [Settlement] | Register a panel and inspect a read-only snapshot of site state. Dispose the handle and recheck after a scene change. This interface is scoped to Farbound. |
| MOD-03 | Code | [Base], [Architecture], [Style] | Register a physical greenhouse via a FARBOUND_SECTION config. Compare loaded and packed bonuses. Try a duplicate mapping and verify native roles are protected. |
| MOD-04 | Code | [Extensions], [Style] | Build the sample panel in the interface guide and check navigation, text focus, registration and disposal. |
| MOD-05 | Outside | — | This expansion runs in KSP 1. It has no KSP 2 save or mod importer. |
| MOD-06 | Partial | [Economy], [District], [Scale] | Compare long warps against a shift-by-shift reference. A district adds one mesh without introducing rigid bodies per block. Stock joint physics and large-save frame rates remain outside this optimization. |
| MOD-07 | Partial | [Pilot], [Plant] | Compare packed burns and unloaded production with ordinary flight. These scoped calculations leave terrain memory, graphics and KSP physics detail unchanged. |

## Distribution and platform commitments

| ID | State | Source | Behavior to check or remaining limit |
| --- | --- | --- | --- |
| REL-01 | Outside | — | Historical platform changes and launch dates have no in-game equivalent. |
| REL-02 | Outside | — | Early Access storefront distribution pertains to a separate product. |
| REL-03 | Outside | — | This is a desktop KSP mod. No console build is included. |
| REL-04 | Outside | — | Desktop operating systems depend on KSP and compatible dependencies. There is no Steam Deck optimization or cross-platform certification. |
| REL-05 | Partial | [Console], [Audio] | Start a local save without Luna and open the console offline. The mod's labels and captions are in English only. |
| REL-06 | Stock | Host | Test existing axis bindings on the installed system. No new flight stick or throttle drivers are provided. |
| REL-07 | Outside | — | Pricing history has no corresponding mod behavior. |
| REL-08 | Outside | — | The mod has no store, paid in-game currency or control over publisher entitlements. |
| REL-09 | Outside | — | Historical feedback and publisher patch cadence are outside this release. |
| REL-10 | Outside | — | A game's 1.0 roadmap and publishing schedule cannot be delivered by this mod. |

## Explicit limits and unresolved ideas

| ID | State | Source | Behavior to check or remaining limit |
| --- | --- | --- | --- |
| LIMIT-01 | Outside | Host | Stock patched conics remain in use. A general many-body gravity solver was excluded from the reference design. |
| LIMIT-02 | Outside | [Pilot] | The pilot consumes propellant and advances game time. No faster-than-light travel or relativistic clocks. |
| LIMIT-03 | Outside | [Economy] | Run short of meals and inspect idle workers. This original productivity rule leaves flight crew survival alone. |
| LIMIT-04 | Outside | [Economy] | Inspect a repeated shipment in the route ledger. Scheduled runs update inventories without spawning traffic. |
| LIMIT-05 | Outside | [Clouds] | Clouds are cosmetic. Weather physics, seasons, wildlife, caves and freely shaped tanks or panels are outside this build. |
| LIMIT-06 | Outside | — | No additional robotics system or headset support. |
| LIMIT-07 | Outside | [Room] | Local room and pilot limits are implementation choices. No split screen, simultaneous cockpit controls or persistent public universe. |
| LIMIT-08 | Outside | Host | Existing parts and career systems come from the host installation and its expansions. |
| LIMIT-09 | Outside | — | No new first-person EVA, submarine equipment, wind tunnel, solar sails, separate soundtrack or unlimited systems. |
| LIMIT-10 | Outside | — | Lessons and missions can be tested individually. Learning outcomes and length of play are personal. |

[Console]: ../src/Bridge/FarboundWindow.cs
[Design]: ../src/Workshop/WorkshopPanel.cs
[Bench]: ../src/Workshop/BenchFiles.cs
[Connections]: ../src/Ambience/AssemblyFeedback.cs
[Spar]: ../src/Workshop/FarboundWing.cs
[Paint]: ../src/Workshop/FarboundFinish.cs
[Flight]: ../src/Flight/FlightPanel.cs
[HUD]: ../src/Flight/FarboundFlightDeck.cs
[Guidance]: ../src/Flight/FlightGuidance.cs
[Drive]: ../src/Propulsion/DrivePanel.cs
[Pilot]: ../src/Propulsion/FarboundRailPilot.cs
[Powertrain]: ../GameData/Farbound/Propulsion/Hydrogen.cfg
[Fusion]: ../GameData/Farbound/Propulsion/Drives.cfg
[Explore]: ../src/Exploration/ExplorationPanel.cs
[Log]: ../src/Exploration/Expedition.cs
[Campaign]: ../src/Exploration/FarboundExpeditionScenario.cs
[Instruments]: ../GameData/Farbound/Exploration/Instruments.cfg
[Sites]: ../src/Settlements/SettlementPanel.cs
[Hearth]: ../GameData/Farbound/Settlements/SettlementParts.cfg
[Economy]: ../src/Settlements/SettlementNetwork.cs
[Settlement]: ../src/Settlements/SettlementScenario.cs
[Base]: ../src/Architecture/BaseLayout.cs
[Yard]: ../src/Bridge/YardPanel.cs
[Release]: ../src/Bridge/YardLaunch.cs
[Kits]: ../src/Bridge/YardMath.cs
[Production]: ../src/Industry/Production.cs
[Plant]: ../src/Industry/FarboundPlant.cs
[Industry]: ../src/Industry/IndustryPanel.cs
[Materials]: ../GameData/Farbound/Industry/Materials.cfg
[Fuels]: ../GameData/Farbound/Industry/Propellants.cfg
[Systems]: ../GameData/Farbound/Systems/Oriven.cfg
[Caldris]: ../GameData/Farbound/Systems/Caldris.cfg
[Clouds]: ../tools/worlds/Clouds.cfg
[Geology]: ../GameData/Farbound/Systems/Reports.cfg
[Ore]: ../GameData/Farbound/Systems/Resources.cfg
[Friends]: ../src/Multiplayer/MultiplayerPanel.cs
[Relay]: ../src/Multiplayer/LunaRelay.cs
[Room]: ../src/Multiplayer/MissionRoom.cs
[Score]: ../src/Ambience/FlightSound.cs
[Effects]: ../src/Ambience/FlightEffects.cs
[Reflection]: ../src/Ambience/ReflectedLight.cs
[Audio]: ../src/Ambience/AmbiencePanel.cs
[Architecture]: ../src/Architecture/BasePanel.cs
[Sections]: ../GameData/Farbound/Architecture/Sections.cfg
[Draft]: ../src/Workshop/DraftingView.cs
[Atlas]: ../src/Exploration/FieldSite.cs
[Share]: ../src/Multiplayer/ScenarioPublication.cs
[Navigation]: ../src/Propulsion/DriveMath.cs
[RelayDish]: ../GameData/Farbound/Systems/Longwave.cfg
[Trip]: ../src/Workshop/TripPanel.cs
[Simulator]: ../src/Exploration/LandingPanel.cs
[Arc]: ../src/Architecture/FarboundCentrifuge.cs
[Extensions]: ../src/Bridge/FarboundExtensions.cs
[Style]: ../docs/Extensions.md
[Cards]: ../src/Workshop/Bench.cs
[Controls]: ../GameData/Farbound/Workshop/SparControls.cfg
[Identity]: ../src/Workshop/Identity.cs
[Stages]: ../src/Workshop/StagePanel.cs
[Nodes]: ../src/Workshop/Connections.cs
[Pulse]: ../src/Propulsion/FarboundPulseDrive.cs
[Cells]: ../GameData/Farbound/Propulsion/Cadence.cfg
[Tactical]: ../src/Flight/FlightSystems.cs
[Batch]: ../src/Flight/SystemsPlan.cs
[Tanks]: ../src/Flight/VesselSystems.cs
[Director]: ../src/Ambience/FlightDirector.cs
[Shots]: ../src/Ambience/ShotPath.cs
[Classroom]: ../src/Exploration/FlightWorkshop.cs
[Starter]: ../src/Exploration/StarterStack.cs
[Research]: ../src/Exploration/Campaign.cs
[ResearchUI]: ../src/Exploration/CampaignPanel.cs
[CampaignHUD]: ../src/Exploration/CampaignFlight.cs
[District]: ../src/Settlements/DistrictView.cs
[Plan]: ../src/Settlements/SitePlan.cs
[Mine]: ../src/Settlements/MiningLoop.cs
[Rig]: ../src/Settlements/MiningPanel.cs
[Pair]: ../src/Worlds/BinaryPanel.cs
[Gravity]: ../src/Worlds/BinaryFlight.cs
[BinaryMath]: ../src/Worlds/BinaryMath.cs
[Agency]: ../src/Multiplayer/AgencyDesk.cs
[Book]: ../src/Multiplayer/AgencyBook.cs
[Trails]: ../src/Ambience/FlightTrails.cs
[Devices]: ../src/Ambience/FlightLighting.cs
[LED]: ../src/Ambience/LogitechLighting.cs
[Info]: ../src/Bridge/SiteInfo.cs
[Scale]: ../tests/Settlements/District.cs
