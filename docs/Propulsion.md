# Farbound deep-space drives

Use Farbound's time-warp pilot to spend real propellant on long burns. It flies the active, loaded spacecraft. Try a short prograde burn in a disposable sandbox save before taking a crew beyond the home system.

## Build a ship

ModuleManager creates seven parts from your local KSP 1 models. Search for **Farbound** in the editor. A drive can also run at ordinary speed using stock staging and throttle.

| Part | Tech node | Dry mass | Performance |
| --- | --- | ---: | --- |
| FB-40 Kite | Ion Propulsion | 3.8 t | 40 kN, 55,000 s vacuum specific impulse |
| FB-3 Survey Pellet Vault | Ion Propulsion | 0.95 t | 3,200 kg of pellets |
| FB-180 Tern | Experimental Electrics | 12 t | 180 kN, 245,000 s vacuum specific impulse |
| FB-16 Expedition Pellet Vault | Experimental Electrics | 3.5 t | 16,000 kg of pellets |

- Each pellet unit is one kilogram. Drives draw from unlocked vaults across the craft. A locked vault still contributes to mass.
- Give the ship its own electricity supply, control source and launcher. The drives lose nearly all thrust in air.
- For a crossing, try one Tern, one full FB-16 and about four tonnes of payload. This gives roughly 1,440 km/s of total ideal delta-v. Carry enough for braking, course corrections and operations on arrival.

## Nuclear transfer stages

The 2.5 m **FB-140 Rook** uses the industrial hydrogen supply. Its **Thermal** mode delivers 140 kN at 970 s vacuum specific impulse. **Boost** adds stock oxidizer for 480 kN at 530 s. Connect a separate oxidizer source for Boost. The FB-H16 and FB-H72 dewars carry 16,000 and 72,000 litres of liquid hydrogen respectively. The Rook runs under stock physics and uses stock mode controls. The time-warp pilot supports only the two pellet drives.

## First burn

1. Enter a stable orbit, activate the drive, then cut stock throttle to zero. Expose the drive and check its thrust limiter.
2. In the Farbound drive panel select **Manual burn**, **Prograde**, and enter **100** m/s. Check the fuel and time estimates.
3. Select **Arm for standard warp** and enter ordinary time warp within 60 seconds. The pilot starts when KSP packs the ship. Physics warp does not engage it.
4. Watch the orbit change. The pilot returns to 1× at cutoff. To stop early, cancel in the panel or return to 1× yourself.

Prograde, retrograde, radial and normal modes follow the changing local orbital frame. Radial here means directly away from or toward the central body. In packed flight, steering is idealized. The pilot applies commanded acceleration without simulating torque, nozzle alignment, heat or rotation time. Each active drive runs at its limiter. Aim the craft normally for stock physics burns.

## Cross to another star

1. Leave the home planet's sphere of influence and coast into an orbit around the Sun. First choose a launch window that keeps the Sun clear of the flight path.
2. Open **Star crossing** and choose Oriven, Caldris, or a body selected in the map that also orbits your current primary. Try **500 km/s** with the example Tern craft.
3. The navigator leads the moving destination and allows for a finite departure burn. It reserves a matching arrival velocity budget when offering the crossing. Check the projected transfer time and braking distance before arming.
4. Fly the departure burn. Check the map and recalculate the correction afterward. Repeat midway as needed. The navigator assumes straight-line coasting. Gravity, close approaches and arrival braking change the result. The ship can miss the target or hit an intervening body.
5. After entering the destination's sphere of influence, check the periapsis and the **Arrival** tab. **Set braking alert** watches an inbound approach and stops standard warp with a 25% margin over the estimated ideal braking distance above the flight floor. It issues a warning only. It does not brake for you.
6. Brake in stages. A **Circularize** proposal targets the local circular velocity vector. It assumes an instantaneous change, so check the trajectory and make corrections before approach. A high-speed arrival or very low periapsis needs earlier manual braking.

The alert and pilot each apply to one flight session. Arming a burn clears an alert. A vessel switch, scene change, reload or sphere change cancels guidance. Save files retain the actual orbit and pellet amounts. No burn automatically resumes after loading.

## Flight boundaries

- The pilot requires control, a loaded active vessel, zero stock throttle, at least one enabled, activated, unobstructed Farbound drive, and unlocked pellets.
- Stay above 15 km altitude and at least 5 km above the atmosphere. The boundary uses the body's mean radius. Terrain, other vessels and future collisions remain the pilot's responsibility.
- Coast through patch transitions and then re-arm. Large time steps, near-zero speed, a degenerate orbit or unstable orbital elements stop the pilot. Lower warp and use a shorter burn if this happens.
- Avoid combining a programmed burn with other mods that independently change packed thrust or orbital state. Engines modified to require additional resources cannot use the pilot.

## Numerical checks and runtime validation

Run `dotnet run --project tests/Propulsion` from the repository root with .NET 10. The suite covers rocket-equation inversion, flow-limited cutoff, coast after cutoff, angular integration, all steering modes, depletion and flight boundaries, moving-target lead, both crossing distances, and long burns under gravity. It checks selected configuration constants as well.

The integrator uses double precision in the native [KSP orbit frame](https://kspmoddinglibs.github.io/KSPDocsSite/class_orbit.html). It advances fourth-order Runge–Kutta steps under central gravity and a changing mass. A trial orbit must round-trip before the live conic and vaults are updated.

Game verification still requires KSP 1.12.5. Check the seven editor parts, both Rook modes, staging, a 1,000 m/s burn on a 35.5 t Tern vessel (about 14.8 kg in 197 s), reserve lockouts, cancellation, a quicksave/reload and a full sphere crossing. Compare fuel loss and delivered delta-v, not the change in orbital speed alone, since gravity changes speed during the burn.
