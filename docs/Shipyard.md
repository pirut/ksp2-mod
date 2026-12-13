# Build and launch away from home

A shipyard turns a colony's construction kits into a fresh vessel. It can fabricate over several deliveries and release the ship either on a level surface or on a nearby point in the same orbit. This feature creates physical vessels in your current save. Test it in a disposable game and quicksave before release.

## First launch

1. Build a small probe in the VAB. Add a probe core, antenna, battery, solar panels, a small tank and a compatible engine. For a surface deployment, add landing legs or a wide base and make sure it can stand unsupported. Remove launch clamps.
2. Click the teal orbital symbol or press **Ctrl + Shift + B**. Under **Shipyard**, file the current design. This creates an independent copy in the current save. Editing the original has no effect on this copy. Up to eight plans are retained.
3. In flight, commission a [Hearth](Settlements.md) and construct the shipyard upgrade. Bring the active craft to a stop on the ground within 2 km, or dock or fly in formation in orbit within 250 m at under 2 m/s relative velocity. Return to 1×.
4. Select the design and fabricate kits. Each tonne of wet mass needs ten kits, rounded up. The line takes 90 game seconds per kit. Keep supplying the yard if the design exceeds storage capacity. Work continues on the clock as you fly other missions. Fabricated kits stay with this site and can serve another design.
5. Quicksave. On a surface choose a direction from your active vessel. Check visually for obstructions. In orbit leave room ahead of you. Prepare and confirm release. Switch to the new vessel using the normal KSP controls. Fuel and other tank contents come from the filed design and count toward its mass. Crew must board separately.

In career and science modes, research and purchase requirements still apply. Under Luna, the settlement manager handles release. Use the same parts and patches as when you filed the design. Missing parts, mass changes and invalid connections can require refiling. Remove a filed copy in the editor to free its slot.

## Set a permanent launch direction

At a surface site, open **Colonies → Plan**. Select **Pad** and click a tile on the side of HQ you want to launch from. Connect it to HQ, then build. The tower marks a bearing from the original colony location. A circle of ground markings indicates the release area 165 m from the center. Choose **Colony pad** in **Shipyard** to use that fixed position even when the active ship moves. Cardinal buttons still use the current vessel. The pad is a marked patch of terrain. It cannot flatten a slope or support a vehicle in midair.

Choose clear ground and a ship with a bounding diagonal of at most 60 m for that pad. For larger craft, choose a free direction. To relocate the pad, erase its control and place another in the same draft. Recheck the new direction before confirming a release. In orbit, **Dock** unlocks the same fabrication service, with an orbital release ahead of the active craft.

## Limits and checks

The first version assembles an entire connected craft. It supports up to 1,200 parts and an 800 m bounding diagonal. Practical limits depend on the machine. Checks sample terrain, ocean level and vessel positions. They cannot guarantee clearance from terrain detail, scenery, deployed mechanisms or every collider. Position, orientation, staging, control, save persistence and interactions with third-party modules need live testing.

With a small probe, check a flat site, a slope, a blocked direction and a circular orbit above 100 km. Confirm that a denied release retains the kit balance, success consumes it once and the new vessel survives switching, staging and reloading. Check SPH orientation with a rover. Repeat in an inclined orbit and verify the ship does not drift back into the yard. Compare the original editor craft after returning to the VAB.
