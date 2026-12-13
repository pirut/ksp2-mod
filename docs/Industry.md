# Farbound Industry

The **Industry** page manages a single vessel's physical machinery. It works independently of the [settlement network](Settlements.md). Connect two craft by docking to share unlocked tanks, electric power and industrial cooling. Use a Courier or Hearth to move construction kits between this physical inventory and a nearby settlement.

## First production run

1. In the editor, add an FB Bloom, FB Prism and FB Leaf. Put at least 10 units of Ore in the Bloom. Add an empty FB-H16 Hydrogen Dewar and a command source.
2. Open **Industry**. Select **Fission** on the Prism and **Cryolysis** on the Bloom using the arrow buttons. These choices save with the craft. Leave both off to start manually in flight.
3. Launch and wait 100 game seconds at full output. Ten units of Ore should become 800 litres of liquid hydrogen. The generator throttles down when batteries are full. Locking an input or output tank excludes it from production.
4. For local construction, attach a Courier with spare kit capacity. Choose **Kit press** instead. A 100-second run at full power consumes 12.5 Ore and produces one construction kit. Deposit it on the **Colonies** page.
5. For an advanced expedition, land a Sieve on ore-bearing ground away from the home world. Collect helium-3, then use a Quartz foundry with liquid hydrogen and an empty Ingot to supply a Wisp. Tankers can transport helium-3 back to an orbital foundry. A second Sieve and a Bloom can supply ore and hydrogen locally.

## Production and research

Unlock parts through KSP's technology tree. The parts use the player's existing stock hardware as a base through ModuleManager. Sieve, Bloom, Quartz, Prism and Coda each run one process at a time. Machines start off and can also be controlled from their right-click menus.

| Part | Technology node | Role |
|---|---|---|
| Duplex and Climb | `advFuelSystems` | Matched methane and oxidizer tank and 420 kN vacuum engine |
| Prism | `largeElectrics` | Demand-following fission generator with 48 cartridges |
| Leaf | `advElectrics` | 150 kW industrial cooling |
| Grove | `specializedElectrics` | 540 kW industrial cooling |
| Bloom | `specializedElectrics` | Ore processing |
| Sieve | `advScienceTech` | Local soil and atmospheric collection |
| Quartz and Coda | `experimentalElectrics` | High-pressure refining and dual-fuel fusion power |
| Ingot and Wisp | `experimentalElectrics` | Empty two-tonne propellant tank and 95 kN vacuum engine |

Rates below are units per game second at full output. Positive electrical values supply the vessel. Material quantities use stock units for stock resources, litres for liquid hydrogen and methane, kilograms for helium-3, metallic hydrogen and pellets, and 100 kg per construction kit.

| Machine and mode | Inputs | Products | EC/s | Heat in kW |
|---|---|---|---:|---:|
| Sieve rock drill | Ground | 0.1 Ore | −12 | 24 |
| Sieve helium-3 sift | Off-world ground | 0.004 helium-3 | −36 | 80 |
| Sieve xenon scoop | Alien atmosphere | 0.4 xenon | −20 | 45 |
| Sieve hydrogen scoop | Alien atmosphere | 3 liquid hydrogen | −18 | 42 |
| Bloom cryolysis | 0.1 Ore | 8 liquid hydrogen | −20 | 52 |
| Bloom methalox | 0.2 Ore | 1 methane and 0.28 oxidizer | −24 | 62 |
| Bloom kit press | 0.125 Ore | 0.01 kit | −28 | 90 |
| Bloom monopropellant | 0.1 Ore | 0.2 monopropellant | −12 | 30 |
| Quartz pellet press | 0.002 helium-3 and 1 liquid hydrogen | 0.06 fusion pellets | −46 | 105 |
| Quartz metallic hydrogen | 0.001 helium-3 and 2 liquid hydrogen | 0.12 metallic hydrogen | −95 | 225 |
| Quartz plasma cell press | 0.03 pellets and 0.01 Ore | 0.05 plasma cells | −66 | 138 |
| Prism fission | 1 cartridge per 21,600 seconds | Electricity | +52 | 72 |
| Coda helium fusion | 0.0002 helium-3 | Electricity | +220 | 275 |
| Coda pellet fusion | 0.001 fusion pellet | Electricity | +285 | 380 |

Ground collection reaches its nominal rate at 5% local Ore abundance. Rich ground can double collection and its associated power and heat. Atmospheric scoops require at least 1 kPa away from the home world and reach nominal rates at 50 kPa. These are gameplay abstractions. No separate geological survey is required.

The Duplex holds 3,600 litres of methane and 1,008 units of oxidizer. Empty both before a refinery run. The Climb, Wisp and [Rook](Propulsion.md) use stock flight physics. The pellet drives support sustained acceleration under warp. The Cadence drive accepts whole cells in separate pulses. The press can leave a fractional unit in a tank until the next batch. Helium-3 and metallic hydrogen stores start empty in the editor. Use the Sieve and Quartz chain to unlock the Wisp's fuel supply.

## Heat and background operation

The Industry planner estimates full process demand in sunlit vacuum. Every machine adds 5 kW of passive cooling and 5,000 kJ of heat capacity. Leaf and Grove panels each add 1,500 kJ and their listed cooling rate. The loop gains 10% of base cooling in shade on a loaded vessel, up to 35% from air pressure and another 60% when splashed down. When storage fills, throughput falls to match sustainable cooling. Insufficient electricity also slows production.

The industrial heat budget is separate from KSP part temperature. Switch on the panels' stock radiator function to assist with engine and craft heat. Industrial cooling remains passive. The planner excludes other mods' power demands, stock engines and solar generation.

In single-player flight, Farbound advances both loaded and unloaded vessels. On a Luna server, each client limits processing to its active, controllable vessel. Take control through Luna before changing a process. Clock catch-up occurs when control returns. Multiplayer ownership and lock handoffs still need a live two-client test. Each machine stores its last universal time and residual heat. Returning to flight catches up elapsed time with up to 64 slices per update. Large jumps use the current environmental sample and can underestimate long chains with tiny intermediate tanks. Unloaded craft get no shade bonus. External generators and stock background processes are outside this calculation. Industrial transfers use the same explicit priority offsets on loaded and packed tanks. Higher offsets drain first and lower offsets fill first. Ties share the change proportionally. The industrial bus connects all unlocked stores on a vessel, independent of fuel line and staging topology. No material moves between separate nearby craft.

## Verification

Run `dotnet run --project tests/Industry` from the repository root with .NET 10. Checks cover material conservation, competing transactions, scarcity, pressure thresholds, temperature limits, demand-following generation, tank allocation, time rewind and 300 mixed-grid simulations.

The live KSP checks are pending. Confirm that the eleven parts appear, the first run above works, resource locks protect reserves, and the same balances survive a vessel switch, quickload and time warp. Check physical engine operation and stock radiator activation separately.
