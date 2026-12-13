# Farbound Workshop

Open **Design** in the Vehicle Assembly Building or Spaceplane Hangar. You can also open the Workshop from a part’s right-click menu. In flight, Design shows live stage performance.

## Shape a wing and its controls

1. Start a spaceplane and fit a pair of **SP-4 Spar Adjustable Wings** from Aerodynamics. The SP-4 and **SP-2 Spar Adjustable Elevon** unlock at Aviation. The **SP-3 Spar Adjustable Stabilator** unlocks at Advanced Aerodynamics.
2. Right-click a Spar and choose **Shape wing in Workshop**. For a fixed wing, try **Glider** or **Delta**. Adjust the span, both chords, tip setback and thickness. A negative setback sweeps the wing forward.
3. The preview shows a leading edge at the top, the centroid in amber and the rotation axis of a moving surface in white. Check lift, cost and mass, then apply to the entire attached symmetry set. **Revert draft** restores the installed shape.
4. Mount an SP-2 along a trailing edge. Its hinge stays straight as you vary the two chords. Try **Aileron** for roll, **Elevon** for roll and pitch, or **Flap** for deploy-only operation. Use KSP’s right-click menu for authority and deployment and its action groups to assign a deploy key.
5. Mount paired SP-3s at their roots to steer in pitch. For a rudder, rotate a tail vertically with the stock tool and choose **Rudder**. Presets set the shape and steering axes. You still control the mounting orientation. Check steering response, center of lift and center of mass before takeoff.

Shape surfaces before attaching other parts. Existing attachments keep their positions after a resize, so inspect for gaps and clipping. A Spar uses an installed KSP part for its catalog icon and mounting frame. Farbound creates the flight mesh and convex collision hull. The SP-2 and SP-3 use the stock Elevon1 pivot and control-surface module.

Planform area in m² divided by 3.5 sets the lift coefficient. Mass, pressure and lift centers use the planform centroid. Increasing thickness adds mass and cost. Moving surfaces also pay for an actuator. With default dimensions the SP-4 has 7 m² of area and weighs 0.2 t, the SP-2 weighs 0.0516 t and the SP-3 weighs 0.12 t. External aerodynamic overhauls may change lift or disable steering controls.

## Paint and agency identity

Right-click an attached part and choose **Paint in Workshop**. Pick a swatch, tune the RGB sliders and choose one part, its symmetry set, a part type or the whole craft. Press **Apply tint**. Select a Spar to paint its stripes independently of the body. **Restore original** clears the selected color channel. Paint values travel with each craft and save.

In **Agency colors and mission flag**, enter an agency name using letters, digits, spaces, underscores or hyphens. Assign the current brush separately to the body and stripe colors. Choose **Pick flag** to open KSP’s flag selector, then **Use ship flag** to keep it in this scheme. Apply the scheme to the craft in one operation. Save a named workspace with a pinned card to keep the scheme. Loading into an empty bench restores it. Appending cards preserves the existing scheme. The name identifies the workspace’s agency within Farbound.

ModuleManager extends paint to compatible catalog parts. Remove the optional `Workshop/Finish.cfg` patch to limit paint to the Spar family. Other parts receive a multiplicative tint on opaque mesh shaders exposing Unity’s `_Color` property. Dark surfaces stay dark. Particle effects, transparent shaders and custom recoloring systems may not respond. Stock flags require their original textures.

## Inspect attachment points and balance

Choose **Design → Views** for an orthographic projection of the attached craft. Switch between the six hangar axes. Click a visible part to mark it in amber, choose **Focus part** and zoom. **Root** selects the anchor. **Fit craft** restores the full view. Paint and shape actions appear on compatible selections.

- **Connections** marks the root with an amber box, open stack nodes in cyan, connected nodes in green and surface joints in pink. Cycle the selected part’s open sockets and surface option. The white box marks the selected stack socket. While holding a part, amber boxes mark compatible stack targets.
- Enter a part name or category such as `Engine` to narrow the matches. **Place** hands an available candidate to KSP’s placement tool. For stack placement, the list uses the same node size and checks both attachment rules. For a surface mount, both parts must support that joint. **Refresh** after an unlock or variant change. Check clearance, fuel flow and actual variant dimensions during placement. The comparison uses catalog defaults.
- **Balance** marks approximate loaded and dry centers of mass, shows the starting stage’s thrust axis and estimates its distance from the loaded center. A large offset can produce torque. The estimate drains all resources together and ignores crew, lift and gimbal corrections. Use stock markers to check the finished craft.
- **Clean** hides the overlay. The viewport has an independent camera. Its axis-aligned renderer bounds can exceed the physical hull.

## Work with multiple assemblies

1. In Parts mode with the Place tool selected, choose **Bench → Pin current assembly**. Add up to six connected designs. The cards show diagrams of part positions and connections. Amber dots identify roots. Click a card to inspect its mass, part count and root. KSP edits one active craft at a time.
2. Give the workspace its own name and choose **Save workspace**. Files stay under `Ships/Farbound-workspaces` in the current save. Reusing a name creates a numbered revision. Cycle workspace names and choose **Add cards** to append a saved set. This leaves the active craft alone.
3. Choose **Place copy** to attach a pinned assembly to the current design. The root needs a free catalog connector and the receiving craft must allow that connection type. Use **Re-root tool** to change the active design’s anchor in the stock editor. Pin it again or click **Update from active** and confirm to replace a card. Enable symmetry in KSP before attaching a copy. Check the result, clearances and staging.
4. Click a card and select **Choose for launch**. An asterisk marks the selected assembly. The first card is the initial choice. Saving a workspace records this choice. Loading cards into a bench with an existing choice keeps that choice.
5. In the original editor facility, use **Prepare launch choice in editor → Back up and load**. This saves a workspace revision, writes a dated **Recovery** workspace for a nonempty active craft, verifies a separate prepared `.craft` file and passes it to KSP. Review crew, staging, launch site and cost before using KSP’s **Launch**. KSP’s ordinary Save button continues to store the active craft separately.

To recover the previous assembly, choose the dated **Recovery** entry with **Add cards**, select the recovered card and prepare it for launch. Make room by unpinning a card if all six slots are full. Unsaved changes to a card stay on this editor bench until you save the workspace. Crew assignments, loose parts and editor undo history are outside the snapshots.

## Size a launcher and inspect its stages

In **Bench** choose **Use as payload** to enter a pinned mass, or enter extra tonnes in **Payload**. An attached payload already counts in KSP’s stage masses. Enter zero extra tonnes once it is attached. Specify a delta-v goal in m/s.

**Vacuum** and **Sea level** use stock delta-v and burn times. Their TWR column always uses stock sea-level gravity and thrust. **Local conditions** lets you choose a body, altitude above sea level in kilometres and throttle. The table reports each stage’s projected delta-v, initial local thrust-to-weight ratio and burn seconds. The bars compare delta-v and turn amber below a TWR of one. Expand the engine line to inspect thrust and effective specific impulse. In flight, **Design** reports KSP’s live stage delta-v, TWR and burn times for current conditions.

The local estimate holds all stages at the chosen conditions. It reads the installed body’s atmospheric pressure and computes gravity as `μ / (radius + altitude)²`. Each active rocket engine’s vacuum thrust is scaled by the ratio of local and vacuum pressure-curve samples and the selected throttle. Locked motors retain their rated thrust setting. Farbound weights specific impulse by mass flow, scales KSP’s delta-v by the ratio of effective exhaust speeds and scales burn duration inversely with total mass flow. It assumes the stock fuel sequence and engine mix remain fixed. Air-breathing, speed-dependent, independently throttled or unsupported engine curves can leave a stage without an estimate. The panel then omits aggregate payload claims.

For extra inert payload *p*, each stage’s delta-v is multiplied by `ln((start + p) / (end + p)) / ln(start / end)`. The inverse calculation estimates the mass that meets your goal. The payload stays aboard throughout. Actual launch capacity also depends on thrust, atmospheric changes, gravity losses, control and trajectory.

## Plan a trip

Open **Design → Trip** in the VAB or spaceplane hangar. You can plan before placing the first part.

1. Click a body name to replace it. Set each circular parking orbit in kilometres above sea level. Pick **+ Stop** for another destination. **Return to origin** adds a leg from the last stop back to the first unless you already closed the route.
2. Select **Surface** for a launch, landing or intermediate visit. Up and Down are editable allowances in m/s. Only departures from the surface count ascent and only arrivals at the surface count descent. Click **Estimate** to recalculate the allowances after changing altitude.
3. On atmospheric landings, **Direct atmospheric entry** skips the powered capture burn and keeps the descent allowance. Check that the ship can survive entry and slow down. The planner does not simulate heating, parachutes or drag.
4. Add a start delay and any time spent at intermediate stops. A day is 21,600 game seconds. Adjust the reserve percentage. Compare the result with KSP's vacuum stages or choose **Use budget in Payload** to size a launcher for the trip.
5. Check the burn and coast figures for every leg. For two nearly circular bodies around the same parent, the planner also estimates a departure time in universal seconds and whether the destination should lead or trail the starting body. Time at earlier stops shifts subsequent estimates.

**Example.** From an 80 km Kerbin orbit to a 10 km Mun orbit, allow about 856 m/s for departure and 311 m/s for powered capture. The coast takes about 7.4 hours. Add the separate surface allowances to land. For a trip from the Mun to Ike the planner includes parking at Kerbin and Duna. Choose explicit intermediate stops if you want different parking altitudes.

**Assumptions.** The planner reads the installed system's masses, radii and orbital elements. It estimates a circular, coplanar Hohmann transfer, then converts excess speeds to local parking-orbit burns using the energy equation. It assumes impulsive burns and no refuelling. It cannot predict thrust losses, plane changes, terrain clearance, aerobraking or gravity assists. It omits fixed windows for parent–moon routes, where the spacecraft's parking phase matters, and for inclinations over 10° or eccentricities of 0.15 or higher. Use **Drives** to cross between stars.

At stock Kerbin's 80 km orbit, the default ascent allowance is 3,400 m/s and the descent allowance is 150 m/s with parachutes. Other defaults use an ideal surface-to-orbit transfer plus a rough 10% margin, raised to 40% for atmospheric launches. Replace them with flight data, especially on dense-atmosphere worlds. The stage comparison uses vacuum figures throughout, so check launch thrust and atmospheric performance independently.

## Verification

Run `dotnet run --project tests/Workshop` from the repository root with .NET 10. The tests cover 243 fixed-wing and 54 moving-surface geometries, hinge alignment, hull topology and volume, catalog mass and lift, attachment compatibility, saved selections, pressure and throttle effects, payload limits and trip estimates.

A live KSP 1.12.5 test is still needed. Use a test save for these checks.

1. Mirror each Spar type, change shapes and inspect lift markers. Change axes, adjust authority and test deployment. Paint two colors, set a flag, undo, save, reload and launch. Inspect control direction, gaps and collider warnings.
2. Save two pinned assemblies with the second chosen for launch. Reopen the editor and load the workspace. Check the launch mark, attach a copy with symmetry, prepare a launch and restore the prior design from Recovery. Confirm locked and incompatible parts stay unavailable.
3. Check all six views, node colors, successful stock attachment, part suggestions and balance while changing fuel. Verify the main editor camera stays independent.
4. Compare an ordinary rocket at zero additional payload against KSP’s vacuum and sea-level tables. Try local Kerbin at 0 and 80 km, then a lower throttle with a solid booster. Compare flight readings after separation.
