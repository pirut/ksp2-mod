# Settlements and freight

## First shift

1. Install ModuleManager with Farbound. In Utility, pick the **Farbound Hearth** and add a crew cabin with at least one crew member. In career the Hearth and Courier use Advanced Construction. A Hearth weighs 8.5 t with its standard 50 kits.
2. Land on solid ground away from the pad, or establish an orbit with periapsis above the atmosphere. Return to normal flight speed. Open Farbound, enter a site name and choose **Establish site**.
3. The crew commissions the Hearth. Ten kits go into setup and the remaining 40 move to local storage. Leave the Hearth in place. The commissioning crew can leave. Its two permanent residents work in the settlement simulation and do not enter the astronaut roster.
4. Under **Facilities**, spend 30 kits on a shipyard and 10 on a greenhouse. Surface sites mine automatically. For an orbital station, fly in ore or kits before the initial stock runs out.
5. To test an orbital supply chain, establish a second site in orbit. Bring a **Farbound Courier** to the surface site, choose **Store ore**, wait until the site has 100 ore and load a sealed tonne under **Routes**. Fly the pod to the station, choose **Local** if another site is selected, then deliver it. Switch the surface site to **Balanced** to replenish dispatch fuel.

A surface ship must land within 2 km. In orbit, dock or approach within 250 m and 2 m/s relative speed. Use normal speed for physical transfers. The arrows let you manage facilities and route schedules remotely. A lost Hearth stops work and dispatches. Moving a surface Hearth over 2 km from its original coordinates or leaving the original world's orbit suspends the site until it returns.

## Production

A shift lasts six hours of game time. All sites use the same shift boundary. On returning to flight after time warp or a scene change, Farbound resolves missing shifts in batches of up to 512 per frame. It reads both loaded vessels and unloaded part snapshots. Presence is checked at reconciliation time. The simulation cannot reconstruct a temporary move that began and ended between those checks.

| Stock | Mass per unit | Initial capacity | Use |
| --- | ---: | ---: | --- |
| Ore | 10 kg | 1,200 | Feed a foundry, export to tanks or send to orbit |
| Kits | 100 kg | 120 | Install facilities and build vessels |
| Fuel | 10 kg | 1,200 | Refill vessels and pay delivery costs |

Surface yield starts at eight ore per shift from crushed rock, with a bonus based on local stock Ore abundance at founding. A drill adds another extraction line. Processing consumes up to 12 ore plus six per active resident per line each shift. A foundry adds a line and unlocks pellet refining. Every 12.5 ore makes one kit or ten fuel. Balanced mode splits throughput and diverts the spare capacity when one output fills. Store ore stops processing. A depot adds the original capacity to each bin.

A new surface or orbital site on a world attracts a recruit to each active settlement. First observed landings and stable orbits off the home world do the same. Every shift a new resident can move in if a bed is free and either the gardens feed everyone or eight shifts of meals are in reserve. A habitat adds four beds. A greenhouse adds four meals each shift. Low supplies temporarily idle workers. The starting garden always feeds two. Facilities have three levels except the single shipyard.

## Physical sections

Attach physical sections and a power source to the Hearth in the editor or by docking. Farbound reads both loaded vessels and their off-screen part snapshots. A powered section adds its facility level, subject to the same caps as permanent upgrades. An asterisk marks a physical contribution in **Facilities**. If multiple Hearths dock, only the active site with the lowest persistent core ID receives the combined bonus.

Removing quarters or depots can put a site over capacity. Excess workers rest and deposits stop at the smaller limit. Existing residents and goods survive a save and reload. Reattach sections, add permanent facilities or withdraw stored goods to restore normal operation.

## Supply chain

The Courier carries up to 20 loose kits and a separate **sealed tonne** of 10 kits, 100 ore or 100 fuel. Load that tonne from site stores and physically fly the same pod. Returning the pod to the origin refunds the shipment if there is room. A lost pod takes its freight with it.

A delivery authorizes one repeating service per direction and commodity. The first flight's elapsed time, rounded up to whole shifts with a minimum of one, sets each leg. Repeats are simulated shipments. Each draws the same payload from real site stocks and pays five fuel per round trip, plus five for a ground-to-orbit change and ten for a change of world. Dispatch waits for fuel, cargo and receiving space. A full destination holds inbound cargo. Pausing finishes an existing shipment. A paused, empty route can be removed.

Under **Transfer**, deposits and withdrawals use unlocked vessel resources. A fuel unit supplies two LiquidFuel or Oxidizer, 2.5 MonoPropellant, 100 units of Farbound hydrogen or two fusion pellets. Farbound charges only what tanks accept. Actual site inventory, upgrade levels and additional residents are abstracted away from the anchor vessel's mass and geometry. A sealed demonstration shipment and loose vessel resources have physical mass.

## Verification

Run `dotnet run --project tests/Settlements` to exercise production, growth, hostile save values, trial flights, route scheduling, 42,500 days of catch-up and round-trip serialization. The tests use a small key/value tree in place of the game save API.

For a live acceptance pass, use a disposable save. Repeat the first shift above, dock and undock the station, switch away and time-warp at the space center, then quicksave while a delivery is in transit. Load twice. Compare inventory, route state, remaining travel time and tank mass. Recover the origin Hearth and check that new dispatches stop. This live pass still requires KSP.
