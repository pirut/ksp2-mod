# Farbound Workshop

Open the Farbound window in the Vehicle Assembly Building or Spaceplane Hangar. Right-clicking an attached part can also bring it directly into the Workshop.

## Build a test aircraft

1. Start a spaceplane. Fit a matched pair of **SP-4 Spar Adjustable Wings** from Aerodynamics. In a career save, unlock Aviation first.
2. Right-click one and choose **Shape wing in Workshop**. Try **Glider** for long wings or **Delta** for a swept planform. Use the sliders for one-sided span, chord at each end, tip setback and maximum thickness. A negative setback sweeps the wing forward.
3. The preview shows one wing with the leading edge up, the fuselage at left and an amber dot at the planned area centroid. Check lift, cost and mass before applying. Changes affect every attached symmetry counterpart. **Revert draft** reloads the applied shape.
4. Turn on KSP's center-of-mass and center-of-lift markers. Add stock control surfaces after shaping the wings. Existing attachments stay in place if you resize a wing. Check for gaps.
5. Use **Paint in Workshop** on a part. Choose a swatch, tune the RGB sliders, pick a scope and press **Apply tint**. You can sample an existing tint or restore the original finish. One press records a single editor undo state.

The Spar uses a player-installed stock part as its catalog icon and attachment frame. Farbound builds the flight mesh and convex collision hull separately. It uses KSP's stock lifting-surface model. Planform area in m² divided by 3.5 sets the lift coefficient. Mass, pressure and lift centers use the planform centroid. Increasing thickness adds mass and cost. The default 4 m wing has an area of 7 m², a lift coefficient of 2, a mass of 0.2 t and a price of 1,130 funds. External aerodynamic overhauls may replace these calculations.

ModuleManager extends painting to compatible catalog parts. Remove the optional `Workshop/Finish.cfg` patch to limit paint to the Spar. A tint multiplies the original color, so black surfaces stay dark. Opaque mesh shaders exposing the Unity `_Color` property are supported. Particle effects, transparent shaders and custom recoloring systems may not respond. Shape and paint values travel in the craft and save files.

## Check alignment

Choose **Design → Views** for a live orthographic projection of the attached craft. Switch between the six hangar axes. Click a part in the projection to mark it in amber, choose **Focus part** and zoom in to inspect its neighbors. **Root** selects the root part. **Fit craft** returns to the whole vehicle. Paint and wing controls appear for compatible selections.

The viewport has its own camera, so the main editor keeps its perspective and controls. The measurement is an axis-aligned envelope of the visible renderers. Curved shapes, animations and hidden space inside a model can make it larger than the physical hull.

## Compare assemblies and size a launcher

Use **Bench → Pin current assembly** on a connected design. Build or load another design in the same editor scene. Choose **Place copy** to hand a pinned assembly to KSP's placement tool. For a payload, start with a root part that has a spare attachment node. Check symmetry and staging after placement. Each card is a snapshot. Keep editing the active craft as usual.

To keep a set of up to six cards, enter a workspace name and choose **Save workspace**. Files stay in the current save under `Ships/Farbound-workspaces`. Reusing a name creates another numbered revision. After reopening the editor, cycle through workspace names and choose **Add cards**. Loading appends to the bench and leaves the active craft alone. Unpin cards first if the new set needs more room. The regular KSP Save button still stores the active craft separately.

To estimate performance before attaching the payload, choose **Use as payload** on its pinned card. You can also enter an extra mass in tonnes on **Payload**. Enter a delta-v goal in m/s and choose vacuum or sea level. The table shows projected performance by powered stage. The thrust-to-weight column always reports sea-level values.

Farbound uses KSP's simulated stage masses and delta-v. For an extra inert payload *p*, each stage's delta-v is multiplied by `ln((start + p) / (end + p)) / ln(start / end)`. The calculator holds the engine mix, propellant and separation sequence fixed, then solves the inverse problem for the payload at the selected goal. Treat that value as a delta-v limit. Actual launch capacity also depends on thrust, atmosphere, gravity, controls and trajectory. An attached payload already counts toward the stock masses. Enter zero extra tonnes once attached.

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

Run `dotnet run --project tests/Workshop` from the repository root with .NET 10. Tests check 243 combinations of dimensions, face winding, closed seams, convex hull triangle budget, volume agreement, centroid, cost, lift forward and inverse payload calculations, transfer costs, phase angles, waits, atmospheric return and multi-stop timing.

A live KSP 1.12.5 test is still needed. In a test save, check mirrored placement, resizing, attachment fit, painting, variant changes, undo, craft reload and launch. Save two pinned assemblies as a workspace, reopen the editor, restore the cards and place a copy. Check all six views, then confirm stock stage totals agree at zero additional payload. Check the log for any missing stock models or collider warnings.
