# Physical settlement assembly

Build a base in the stock VAB or SPH, launch it and add branches later with normal docking. **Farbound → Shipyard → Base assembly** adds a section inventory, a service configuration editor and a surface stability check. The stock editor handles placement, translation, rotation, symmetry and attachment nodes.

## Build a starter base

1. Search **Farbound** in the part list. Start with a command source, a Hearth and a crewed Quarters module. Add your own flight power, control, landing equipment and launch stages.
2. Attach a Beacon Generator and a Service Drum. In **Drums**, choose **Greenhouse**. You can also cycle the drum duty through its editor action menu. Symmetry partners take the same assignment. The choice is saved with the craft and fixed for that flight.
3. Select **Surface design** or **Orbital design**. In **Sections** check demand and available power. A second drum set to Foundry brings this example to exactly 6 MW on one generator.
4. For a surface base, place Pier plates under widely spaced Spines. Use **Stability** to check the final deployed stack before adding its launcher. For a station, leave a free Mooring port for expansion.
5. Fly the connected craft, land off the pad or reach a stable orbit and commission its Hearth through **Colonies**. The physical sections supplement permanent facilities. The Hearth still needs the crew and kits listed in [Settlements](Settlements.md).
6. Send an Assembly Hub and another Beacon to the settlement on a separate vessel. Dock them to the base using compatible ports. Check that **Colonies** reports a shipyard. Undocking this branch removes that benefit unless a permanent yard exists.

## What each attachment provides

| Part or assignment | Section power | Benefit |
| --- | ---: | --- |
| Beacon Generator | Supplies 6 MW | Powers the settlement sections and carries a separate 4,000 EC battery |
| Quarters | 1 MW | Four settlement beds and a physical four-seat cabin |
| Service Drum, Greenhouse | 2 MW | Four meals per shift |
| Harvester | 2 MW | Extra surface extraction line. Its stock drill can separately use vessel electricity |
| Service Drum, Foundry | 3 MW | Extra processing line and pellet refining |
| Service Drum, Depot | Passive | Extra settlement freight capacity |
| Assembly Hub | 4 MW | Shipyard access and multiple attachment nodes |
| Arc Orbital Centrifuge | 3 MW | In stable orbit, up to eight resident beds and four daily meals |
| Spine | Passive | Reinforced span for outboard sections |
| Pier | Passive | Ground support plate used in the stability estimate |
| Mooring | Passive | A docking connection compatible with the standard stock Clamp-O-Tron |

The dedicated section power budget is separate from the vessel's Electric Charge and the industrial plant system. A Beacon provides a constant settlement rating. It does not replenish the ship's battery. When power runs short the allocation order is housing, food, surface extraction, processing, shipyard and finally the Arc. Passive depots remain available. The inventory counts the powered attachments before permanent facilities are included. A site can receive up to three levels of each facility and one shipyard in total.

Only parts on the same KSP vessel as the registered Hearth contribute. Nearby independent craft do not count. The settlement scan checks both loaded parts and saved vessel snapshots. If multiple registered Hearths share a craft, one eligible site receives the physical bonuses. A broken joint, undocking or the loss of a generator can remove services.

## Deploy a rotating habitat

1. In **Utility**, add a **Farbound Arc Orbital Centrifuge** to a 2.5 m stack. Leave a clear disk **16.4 m across and 1.8 m tall** centered on the hub, perpendicular to the stack. Route docking approaches and moving solar panels well away from it.
2. Choose **Shipyard → Base assembly → Orbital design → Arc → Preview ring**. Inspect the rotating geometry from both sides and move obstructing parts. The preview does not persist. The folded hub always launches stowed.
3. Connect to a Hearth and reach a stable orbit with periapsis above the atmosphere. Leave at least 3 MW of spare Beacon capacity after the other sections. At 1× take control and select **Deploy ring** in the Arc panel or **Deploy / stow Arc** on the part.
4. At nominal speed the ring turns at 4 rpm. A registered orbital site gains two habitat levels and one greenhouse level within the usual caps. The rotor provides settlement services. It does not add stock crew slots or apply artificial gravity to the ship.
5. Stow before docking or atmospheric flight. Losing power stops rotation and removes the bonus until power returns. If two deployed rings dock, both stop until one is stowed. A newly obstructed ring can auto-stow when the vessel is unpacked.

The clearance check uses attached part bounds. It can be conservative and cannot anticipate visiting ships or later movement of deployables. Only the stock hub has physical colliders. Farbound builds the moving mesh at runtime and limits visual speed under warp. The deployed setting survives saves. Unloaded stations calculate the same power and capacity rules from saved modules.

## Structural checks

Gold marks the estimated center of mass in the top view. The teal outline connects the exposed support edges. The calculator weights all parts and resources on the current craft, including the launcher if still attached. Each Pier contributes an assumed 1.2 m square inside its plate. The displayed slope reserve accounts for the height of the center of mass above the lowest Pier. A negative result suggests a tipping risk.

The estimate assumes level, fully supported plates and ignores other landing gear. Stock KSP handles gravity, terrain contact, collision damage, joint loads and the motion of orbital assemblies. The tool is advisory. It does not pin a craft to the terrain or simulate soil, structural deformation or distant physics outside KSP's loaded range.

## Verification

Run `dotnet run --project tests/Architecture` using .NET 10. The tests cover power allocation, orbital restrictions, level caps, duplicate supports, load shifts, slope margins, tall structures, rotor geometry and the deployment envelope. For a live check, save and reload a drum assignment, dock and undock the example branch, switch vessels and compare settlement bonuses after each change. Preview an obstructed Arc, clear it and launch. Check deployment, stowage, spin-down and power recovery through a save and reload. Test uneven ground in a separate sandbox save.
