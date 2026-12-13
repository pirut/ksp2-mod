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
- Times labeled **Kd** use six-hour Kerbin days. Distances are metres, kilometres, megametres, gigametres or terametres.

## Assumptions

- The preview integrates central gravity and mass loss along a fixed inertial burn vector in the current sphere of influence. Ignition uses the time-weighted impulse of the changing acceleration. There is no preview for past starts, atmospheric flight, oversized steps, invalid conics or a predicted sphere transition during the burn.
- Engine estimates use each active engine's limiter and the current pressure. They assume full aligned thrust. Check multi-fuel ratios, crossfeed, electrical supply and staging. The total visible fuel mass is an upper bound.
- Descent uses local gravity and constant thrust throughout a vertical stop on flat ground. The displayed time is an ideal latest ignition. Sloped terrain, ship size, drag, tilt and engine spool-up can move that deadline. No throttle or landing controls are applied.
- The map uses screen overlays. Dots can overlap or be hidden by stock panels. A crossing prediction can change with drag, thrust or a revised maneuver.

## Verification

Run `dotnet run --project tests/Flight` with .NET 10. Pure numerical tests exercise descent timing, impossible stops, finite burn estimates, gravity integration, atmosphere crossings and warp restrictions. In KSP 1.12.5, check HUD persistence on reload, visibility with F2, countdown cancel on liftoff, ring alignment and node start/cutoff on an inclined orbit, stock part window access, warp cancellation and descent estimates over level terrain.
