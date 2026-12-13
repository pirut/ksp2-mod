# Settlements and freight

## First shift

1. Install ModuleManager with Farbound. In Utility, pick the **Farbound Hearth** and add a crew cabin with at least one crew member. In career the Hearth and Courier use Advanced Construction. A Hearth weighs 8.5 t with its standard 50 kits.
2. Land on solid ground away from the pad, or establish an orbit with periapsis above the atmosphere. Return to normal flight speed. Open Farbound, enter a site name and choose **Establish site**.
3. The crew commissions the Hearth. Ten kits go into setup and the remaining 40 move to local storage. Leave the Hearth in place. The commissioning crew can leave. Its two permanent residents work in the settlement simulation and do not enter the astronaut roster.
4. Under **Facilities**, spend 30 kits on a shipyard and 10 on a greenhouse. Surface sites mine automatically. For an orbital station, fly in ore or kits before the initial stock runs out.
5. To test an orbital supply chain, establish a second site in orbit. Bring a **Farbound Courier** to the surface site, choose **Store ore**, wait until the site has 100 ore and load a sealed tonne under **Routes**. Fly the pod to the station, choose **Local** if another site is selected, then deliver it. Switch the surface site to **Balanced** to replenish dispatch fuel.

A surface ship must land within 2 km. In orbit, dock or approach within 250 m and 2 m/s relative speed. Use normal speed for physical transfers. The arrows let you manage facilities and route schedules remotely. A lost Hearth stops work and dispatches. Moving a surface Hearth over 2 km from its original coordinates or leaving the original world's orbit suspends the site until it returns.

## Build on site

Open **Colonies → Plan**. Select a tool below the grid, then click a tile next to HQ. The top of a surface map points north. For a quick start, place a **Pad** east of HQ, a **Solar** panel west and a **Link** north. Spend 37 kits on **Build changes**. The pad activates a [shipyard](Shipyard.md) and marks a permanent release position. In orbit, choose **Dock**. The four power units in HQ alone can run a single pad.

Every block needs an unbroken path through edges to HQ. Bridge spaces with links. Power is a design budget averaged over each shift, independent of the host vessel’s electricity. A negative budget blocks construction. Erase a block and put it elsewhere before committing to move it for free. Removing it outright returns half its original price rounded down. Connect a replacement before removing a bridge. Housing and storage safeguards protect existing residents and goods. **Undo** walks through edits. **Reset draft** discards unbuilt changes. Build before switching sites or reloading.

| Block | Kits | Power | Effect |
| --- | ---: | ---: | --- |
| Link | 1 | 0 | Road on the surface or a corridor in orbit |
| Solar | 6 | +6 | Continuous output with storage |
| Turbine | 4 | +4 | Surface with an atmosphere |
| Thermal | 12 | +12 | Surface geothermal plant |
| Quarters | 10 | −2 | Four beds |
| Garden | 8 | −2 | Four meals per shift |
| Nursery | 12 | −2 | One additional recruit per first or research unlock |
| Silo | 8 | −1 | 120 kits, 1,200 ore and 1,200 fuel of additional capacity |
| Refinery | 18 | −4 | One more processing line and advanced fuel conversion |
| Bore | 14 | −3 | One additional surface extraction line |
| Scanner | 12 | −2 | Increase extraction across the site by 25% |
| Pad or Dock | 30 | −4 | Local assembly and release |

The plan covers 9 by 7 positions at 14 m spacing. It supports one scanner, one nursery and one launch control. On approach, the shelter and connected structures appear as a single rendered mesh. They have no collision, mass or independent crew seats. Keep real vessels clear of their footprints. On steep terrain the visual foundations can float or clip. Physical parts, crew transfers and joint loads use the [base assembly system](Architecture.md).

## Production

A shift lasts six hours of game time. All sites use the same shift boundary. On returning to flight after time warp or a scene change, Farbound resolves missing shifts in batches of up to 512 per frame. When a shift makes no change, the simulation skips identical shifts until the next eligible shipment or mining return. It reads both loaded vessels and unloaded part snapshots. Presence is checked at reconciliation time. The simulation cannot reconstruct a temporary move that began and ended between those checks.

| Stock | Mass per unit | Initial capacity | Use |
| --- | ---: | ---: | --- |
| Ore | 10 kg | 1,200 | Feed a foundry, export to tanks or send to orbit |
| Kits | 100 kg | 120 | Install facilities and build vessels |
| Fuel | 10 kg | 1,200 | Refill vessels and pay delivery costs |

Surface yield starts at eight ore per shift from crushed rock, with a bonus based on local stock Ore abundance at founding. A drill adds another extraction line. Processing consumes up to 12 ore plus six per active resident per line each shift. A foundry adds a line and unlocks pellet refining. Every 12.5 ore makes one kit or ten fuel. Balanced mode splits throughput and diverts the spare capacity when one output fills. Store ore stops processing. A depot adds the original capacity to each bin.

A new research project can draw recruits after returning to flight. A new surface or orbital site on a world attracts a recruit to each active settlement. First observed landings and stable orbits off the home world do the same. Every shift a new resident can move in if a bed is free and either the gardens feed everyone or eight shifts of meals are in reserve. A habitat adds four beds. A greenhouse adds four meals each shift. Low supplies temporarily idle workers. The starting garden always feeds two. Facilities have three levels except the single shipyard.

## Physical sections

Attach physical sections and a power source to the Hearth in the editor or by docking. Farbound reads both loaded vessels and their off-screen part snapshots. A powered section adds its facility level, subject to the same caps as permanent upgrades. An asterisk marks a physical contribution in **Facilities**. If multiple Hearths dock, only the active site with the lowest persistent core ID receives the combined bonus.

Removing quarters or depots can put a site over capacity. Excess workers rest and deposits stop at the smaller limit. Existing residents and goods survive a save and reload. Reattach sections, add permanent facilities or withdraw stored goods to restore normal operation.

## Prove a mining circuit

1. On a separate surface vehicle, fit an Ore drill, enough electricity and cooling, and at least 100 free units of unlocked Ore storage. Empty all Ore tanks. Stop within 2 km of the surface Hearth and open **Colonies → Routes → Record mining trip**.
2. Drive or fly at least 2.5 km from the site to a seam with stock Ore. Stop, select the original site with the arrows and **Mark seam** before starting extraction.
3. Stay within 75 m of the seam. With the drill enabled and the measured load up by at least 100 units, choose **Confirm extraction and return**. Stop the drill, return to HQ and unload. If the stores are full, make space and unload the balance.
4. The settlement repeats the trip every whole number of shifts needed for the entire demonstration, rounded up. Each delivery uses five fuel and adds 100 ore. Insufficient space or fuel delays delivery. Pause, resume or forget the circuit under **Routes**.

Keep the same drill on the vehicle for the whole demonstration. Farbound checks the rig, elapsed time, location, activation, inventory change and actual unload. It cannot distinguish the source of every unit added by other mods. Future trips use the settlement workforce and leave the original craft alone. A site can run one circuit plus its Courier services.

## Supply chain

The Courier carries up to 20 loose kits and a separate **sealed tonne** of 10 kits, 100 ore or 100 fuel. Load that tonne from site stores and physically fly the same pod. Returning the pod to the origin refunds the shipment if there is room. A lost pod takes its freight with it.

A delivery authorizes one repeating service per direction and commodity. The first flight's elapsed time, rounded up to whole shifts with a minimum of one, sets each leg. Repeats are simulated shipments. Each draws the same payload from real site stocks and pays five fuel per round trip, plus five for a ground-to-orbit change and ten for a change of world. Dispatch waits for fuel, cargo and receiving space. A full destination holds inbound cargo. Pausing finishes an existing shipment. A paused, empty route can be removed.

Under **Transfer**, deposits and withdrawals use unlocked vessel resources. A fuel unit supplies two LiquidFuel or Oxidizer, 2.5 MonoPropellant, 100 units of Farbound hydrogen, two fusion pellets or five plasma cells. Pellet and cell refills require a foundry or refinery. Cell transfers credit whole units per unlocked tank. Farbound charges only what tanks accept. Actual site inventory, upgrade levels and additional residents are abstracted away from the anchor vessel's mass and geometry. A sealed demonstration shipment and loose vessel resources have physical mass.

## Verification

Run `dotnet run --project tests/Settlements` to exercise production, growth, hostile save values, trial flights, route scheduling, district edits, a mining run with a partially unloaded tonne, legacy saves and round-trip serialization. The fast-forward tests compare 100 seeded networks to a shift-by-shift reference and check that 2,000 idle stations can pass one million shifts in one update. These are algorithm checks, not measurements of in-game frame rate. The tests use a small key/value tree in place of the game save API.

For a live acceptance pass, use a disposable save. Repeat the first shift above, dock and undock the station, switch away and time-warp at the space center, then quicksave while a delivery is in transit. Load twice. Compare inventory, route state, remaining travel time and tank mass. Recover the origin Hearth and check that new dispatches stop. This live pass still requires KSP.
