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
| Spine | Passive | Reinforced span for outboard sections |
| Pier | Passive | Ground support plate used in the stability estimate |
| Mooring | Passive | A docking connection compatible with the standard stock Clamp-O-Tron |

The dedicated section power budget is separate from the vessel's Electric Charge and the industrial plant system. A Beacon provides a constant settlement rating. It does not replenish the ship's battery. When power runs short the allocation order is housing, food, surface extraction, processing and shipyard. Passive depots remain available. The inventory counts the powered attachments before permanent facilities are included. A site can receive up to three levels of each facility and one shipyard in total.

Only parts on the same KSP vessel as the registered Hearth contribute. Nearby independent craft do not count. The settlement scan checks both loaded parts and saved vessel snapshots. If multiple registered Hearths share a craft, one eligible site receives the physical bonuses. A broken joint, undocking or the loss of a generator can remove services.

## Structural checks

Gold marks the estimated center of mass in the top view. The teal outline connects the exposed support edges. The calculator weights all parts and resources on the current craft, including the launcher if still attached. Each Pier contributes an assumed 1.2 m square inside its plate. The displayed slope reserve accounts for the height of the center of mass above the lowest Pier. A negative result suggests a tipping risk.

The estimate assumes level, fully supported plates and ignores other landing gear. Stock KSP handles gravity, terrain contact, collision damage, joint loads and the motion of orbital assemblies. The tool is advisory. It does not pin a craft to the terrain or simulate soil, structural deformation or distant physics outside KSP's loaded range.

## Verification

Run `dotnet run --project tests/Architecture` using .NET 10. The tests cover power allocation, orbital restrictions, level caps, duplicate supports, load shifts, slope margins and tall structures. For a live check, save and reload a drum assignment, dock and undock the example branch, switch vessels and compare settlement bonuses after each change. Test uneven ground in a separate sandbox save.
