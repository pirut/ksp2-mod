# Flight instruments

Open **Farbound → Flight** from the app launcher or with **Ctrl + Shift + B**. The panel works in flight and in the flight map. These instruments use the active vessel and its current orbital patch.

## A first flight

1. On the pad, choose **Orbit → Start 10-second launch cue**. The countdown uses game time, leaves staging to you and can be skipped. Fly normally.
2. Select **Pin telemetry** to keep a compact readout after closing Farbound. Choose the left or right edge. It shows apsides, radar altitude, vertical speed, the next guidance cue and the hottest part as a fraction of its temperature limit.
3. Select **Map guides** and open the stock map. Cyan dots mark the atmospheric boundary in the orbital plane. Violet dots mark the sphere of influence. An entry or SOI tag shows the predicted crossing and time remaining. Zoom out if the ring extends beyond the camera.
4. In orbit, add a future stock maneuver node and activate the intended engine with throttle at zero. **Maneuver** estimates ignition, burn duration, propellant and acceleration at the start and end. Gold map dots trace the powered segment. The **Start** and **Cutoff** tags bracket it.
5. Use **Warp to −60 s** to have KSP coast to one minute before ignition. Orient with **Orbit → Node** if the crew or probe supports that SAS mode. Fly the burn yourself. For a long fusion burn, see [the drive pilot](Propulsion.md).
6. On approach, switch to **Descent**. Watch radar altitude, horizontal speed, vertical speed, hover throttle and the estimated braking window. Begin braking early and account for lateral motion.

Both overlay toggles and the side preference are saved per game. F2 hides them with the stock UI. The countdown is an unsaved cue. It ends when the craft launches, the vessel changes or the timer expires.

## Orbit and resource controls

- **Orbit** lists apoapsis, periapsis, entry, sphere changes and the first maneuver when applicable. Warp buttons appear when the vessel is controlled, clear of atmosphere, at 1× and far enough from the event. The controller omits jumps past a predicted earlier burn start, entry or sphere change. Active drive programs and braking alerts also disable jumps. **Return to 1×** cancels stock auto-warp.
- SAS buttons expose the modes currently available on the vessel. Pilot qualifications and probe capabilities still apply.
- **Parts** searches by title and displays identifiers for identical parts. Select a part to see core and skin temperature, resource levels and locks. At 1× choose **Open stock part controls** to manage a buried tank or engine using its normal action window.
- **Systems** groups visible resources by type. Use the arrows to switch resources. The cyan portion of the gauge represents unlocked units and gold represents reserves. Match a tank to the part list by its number. This view updates during flight and warp.
- Times labeled **Kd** use six-hour Kerbin days. Distances are metres, kilometres, megametres, gigametres or terametres.

## Pause and plan

1. In single player, take control at 1× and cancel any programmed burn or braking alert. Choose **Flight → Systems → Pause to plan transfers, reserves and action groups**. The main window gives way to a paused draft. KSP's own pause menu remains separate.
2. **Lock** a tank to reserve its contents. **Unlock** makes them available. Pick a **From** and **To** tank for the same resource. Select **10%** or **Half** of the source contents, **Fill** up to the receiver's free capacity, or **Balance** to equalize fill percentages. Choose the fuller source first, or use **Swap**. Press **Queue** to add the displayed quantity to the draft.
3. Change resources and repeat. Projected amounts update after each command. A newly locked tank stays protected until you queue an unlock. Plasma cell transfers use whole units. Sealed resources stay read-only. Transfers require the stock transfer unlock in career and a valid crossfeed path when that difficulty option is active.
4. Optionally select **Lights** or **RCS**. These set the final states of the corresponding stock action groups. Check the craft's custom bindings first. The planner has no dedicated ignition or staging controls.
5. Review the batch below the tanks. **Undo** removes one command. **Clear** resets the draft. **Discard & resume** returns to flight without edits. **Apply … & resume** releases Farbound's pause, then rechecks control, the vessel and parts, affected tanks, group states and transfer permissions before writing. Transfers apply instantly within the same craft. Up to 64 commands fit in a batch.

Esc, hiding the UI, an outside resume, a changed vessel or opening the stock pause menu discards the draft. A stock menu keeps control of its own pause. Drafts never survive a reload. A failed preflight check stops the entire batch. If a group binding throws, Farbound attempts to restore tank values, flow locks and group states. Other actions triggered by custom bindings may have lasting effects.

## Assumptions

- The preview integrates central gravity and mass loss along a fixed inertial burn vector in the current sphere of influence. Ignition uses the time-weighted impulse of the changing acceleration. There is no preview for past starts, atmospheric flight, oversized steps, invalid conics or a predicted sphere transition during the burn.
- Engine estimates use each active engine's limiter and the current pressure. The maneuver page names the first mass-bearing propellant expected to run out at full thrust. It combines mixture ratios across engines and counts unlocked tanks throughout the vessel. Estimated duration assumes aligned thrust, unrestricted tank access and adequate power. Check crossfeed, intake, staging and electric supply. The separate Cadence pulse program has its own estimates in **Drives**.
- Descent uses local gravity and constant thrust throughout a vertical stop on flat ground. The displayed time is an ideal latest ignition. Sloped terrain, ship size, drag, tilt and engine spool-up can move that deadline. No throttle or landing controls are applied.
- The map uses screen overlays. Dots can overlap or be hidden by stock panels. A crossing prediction can change with drag, thrust or a revised maneuver.

## Verification

Run `dotnet run --project tests/Flight` with .NET 10. Tests cover descent timing, finite burns, mixture limits, gravity integration, atmosphere crossings, warp restrictions, pause ownership, draft replay and conservation. An in-memory vessel fixture runs the tank commit path through control changes, changed parts, transfer restrictions and a simulated group failure.

Game verification requires KSP 1.12.5. Check HUD persistence on reload, F2 visibility, countdown cancellation on liftoff, guide alignment and node start/cutoff on an inclined orbit, part window access, warp cancellation and descent estimates over level terrain. For a pause test, launch two tanks with 90 and 10 units. Queue **Half** from the first, then lock it. Confirm universal time stands still. Discard once and verify the stock readouts remain 90 and 10. Repeat with Apply and expect 45 and 55 with the first tank locked. Check Esc, F2, stock pause ownership and that flight controls return after each exit.
