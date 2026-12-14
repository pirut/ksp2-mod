# The next Farbound flight tests

## 1. Validate a complete save cycle on the gaming PC

Use Diagnostics in separate Core and Full profiles. Start a fresh sandbox with clouds off. Check that the live catalog loads 43 common parts and, for Full, the relay and all 13 new bodies. Visit the VAB, launch a powered craft with a Farbound part, quicksave, reload and exit. Export one summary per profile. Next, test cloud layers on a copy of Full. Inspect the body list in the Tracking Station and make a landing. A successful plugin scan cannot confirm terrain or flight behavior.

## 2. Protect surface launches

[The shipyard](../src/Bridge/YardLaunch.cs) checks nearby vessels and their parts. [District buildings](../src/Settlements/DistrictView.cs) are drawn separately. A pad that looks occupied can pass the vessel check.

Test with a completed module in the predicted release footprint, then repeat with it one tile farther away. Use a shared model of district bounds for preview and launch. Highlight the obstruction in the planner. The first launch should keep every kit and create no vessel. The second should create exactly one vessel and debit the quoted kit cost once. Repeat after a reload and on a slope.

## 3. Make the Mun supply run a continuous campaign

The manager's Field guide links several existing systems with a manual checklist. Connect the same steps to actual game events. Start a drill run with empty tanks, mine 100 units of Ore at least 2.5 km away, unload, repeat the route, supply an orbital yard and release a locally built survey probe.

Persist the source site, route, build and vessel identities at each step. Save mid-delivery and again before turning in the survey. After each reload there should be one active route, one inventory change per manifest and one reward per survey. Show the exact reason a route is idle and give the player a way to correct it.

## 4. Make interstellar arrivals predictable

[The current navigator](../src/Propulsion/DriveMath.cs) starts with a straight-line estimate. Compare it with the flight integrator on a crossing to Oriven. Plot the projected closest approach, braking point and propellant left at capture. Test trajectories with insufficient fuel and repeat after a time warp and reload. Record prediction error before making a new predictor the default.
