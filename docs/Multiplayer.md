# Friends and agencies

Open **Friends → My agency** in a single-player save to begin a campaign. Choose a program, press **Represent**, and fly its four goals. Each program keeps its own progress even if you switch sides. **Stand down** pauses solo scoring. Luna is optional.

For multiplayer, Farbound supports [Luna Multiplayer 0.29.2](https://github.com/LunaMultiplayer/LunaMultiplayer/releases/tag/0.29.2) on KSP 1.12.5. Luna handles the server, pilot control, vessel and time synchronization, and server saves. Farbound adds campaign standings, diplomacy, mission scoring, cargo requests and a live stock report.

**Preview status.** The plugin compiles against KSP references. Automated tests use simulated pilots. Real KSP flight, editor selection, Luna vessel handoff and server backups still need a live acceptance pass. Use a disposable universe with people you trust. Everyone on that server can see room traffic and potentially submit incorrect results.

## Four home programs

Each agency operates from a different discoverable launch site on stock-size Kerbin. The pad, launch menu, unlock rules and surrounding terrain come from KSP 1. Each program has a different orbital assignment.

| Program | Home pad | Flight assignment | Kerbin inclination |
| --- | --- | --- | --- |
| Littoral | Cove | Equatorial relay | 0°–10° |
| Caldera | Crater | Retrograde observer | 145°–180° |
| Aurora | Glacier Lake | Polar survey | 85°–95° |
| Albatross | Mahi Mahi | Southern patrol | 50°–65° |

1. Land a controllable vessel within 5 km of your home pad for **2 points**. The optional **Show pad locations → Mark four pads** adds temporary flight waypoints. Select a program and use **Toggle navigation** to direct the navball. **Remove four markers** clears them. The pins use approximate coordinates when KSP provides no spawn point.
2. Discover the site through ordinary play. Launch there and climb to 30 km for **4 points**. In the editor, **Select … for this craft** appears only when Farbound can confirm discovery and KSP accepts the site for that editor. Verify the selection in the stock launch menu. If the button is missing, use that menu directly. Farbound never unlocks a pad or starts a launch.
3. Reach a stable orbit from that pad in the assigned inclination band for **8 points**. The periapsis must clear the atmosphere.
4. From the same pad, land a crew on another world for **12 points**. The last three goals use the active ship's recorded launch origin. If docking changes the vessel and KSP loses the origin, the game may no longer recognize that flight.

Each award pays once per agency. Each program starts with six trade credits. One point also earns one credit. Spending credits leaves the score intact. Headquarters goals require a home world named Kerbin with a radius of 600 km. The multiplayer rounds can still target bodies in other systems.

To build a physical headquarters, [commission a Hearth](Settlements.md) within 5 km of your pad, clear of the launch path. Return to **Friends** and register it while representing the local program. In multiplayer the manager makes that assignment in the lobby. The register shows kits on hand and whether a [shipyard](Shipyard.md) is open. Add a ground plan and shipyard to assemble local vehicles. The four programs share KSP's normal editor and home space center.

## Connect a group

1. Use matching KSP, Luna, Farbound, dependencies, planet packs and parts on each client. Follow [Luna's server setup](https://github.com/LunaMultiplayer/LunaMultiplayer/wiki) and configure the [server's mod control](https://github.com/LunaMultiplayer/LunaMultiplayer/wiki/Mod-support). Back up the universe before upgrading. A save with no agency data starts with four fresh programs.
2. Designate **one manager for the entire server**. Every room uses the same universe. The manager's opt-in lets Luna share settlement names, all filed ship designs, exploration progress and agency records with server users. See the data table below before accepting.
3. Connect to Luna. On a fresh connection, the manager opens **Friends → Manage this expedition**, reads the disclosure and chooses **Publish as sole manager**. Publication waits six seconds while Farbound listens for another manager. Give each pilot the eight-character code. They enter it under **Friends → Join as pilot**. A code selects a room. It offers no privacy or authentication.
4. Under **Agency**, select a program and press **Join** to change sides. New pilots start with Littoral. Wait until the manager sees the intended roster under **Mission**. Up to 12 guest pilots can fly alongside the manager.
5. Under **Agency**, an optional alliance requires a strict majority of the connected pilots in each program to vote for the other. The manager signs or dissolves the pact in the lobby. A pact applies only to the two named programs. It permits shared finishes and fee-free trade.

An established manager takes precedence over a new candidate. Simultaneous candidates use their random numbers as a tiebreaker. If two publishing managers detect one another, both stop sharing. A partition can still let conflicting writes through before detection. Farbound stops a participating session if it sees traffic from its earlier version 1 protocol. Match versions and reconnect before trying again. Missing required public Luna interfaces disable the room adapter.

## Fly a round

Under **Mission**, the manager selects a destination and starts a round. The manager records the pilot and program roster at the start. Late arrivals can watch until **Return to lobby**. Join the same Luna time subspace for a fairer race.

| Round | Finish |
| --- | --- |
| Co-op | Two pilots from the same agency or allied agencies complete the orbit and landing in either order. |
| Race | The first crewed landing report received by the manager wins. |
| Team race | Two competing pairs must be available at the start. The first qualifying same-agency or allied pair to finish both roles wins. |

One role requires stable orbit. The other requires landing a crew on solid ground. Hold Luna control of the same active vessel across the event. Switching to a ship already in position, boarding after touchdown or regaining control after the event earns no arrival. The manager records reports in arrival order. Reports repeat every 1.5 real seconds and latency can affect the finish.

Before a finish, each pilot can earn **2 points** for orbit and **4** for landing once per round. The winner earns **10** more. Two allied agencies split that bonus evenly and both register a win. An agency's contributions count completed campaign goals and credited roles. Agency changes and pact changes wait for the lobby. Resolve any open request before changing teams.

## Trade and transport

The manager visits flight to verify the current Hearths. **Supplies** displays up to 24 sites. In the lobby the manager may assign a site operator or choose **Common**. Assignment governs requests. The manager remains responsible for all settlement inventory and can still administer every site.

| Operator | Facility request | Sealed cargo request |
| --- | --- | --- |
| Common, your agency or an ally | Allowed | Free |
| Rival | Unavailable | Three credits paid to the operator |

A pilot submits one request at a time. The manager reviews the pilot number, agency, site, price and action in **Supplies**, then chooses **Approve** or **Decline**. The current operator and price must still match the quote. The game rechecks available credits and site stock at approval. A failed load transfers no credits. The manager must approve every transaction locally, including upgrades that spend construction kits.

For a cargo flight, the manager takes Luna control of an empty **Farbound Courier** at the site. Approving loads a sealed tonne of 10 kits, 100 ore or 100 fuel. The manager releases control through Luna. A pilot flies the ship and returns control to the manager at the destination. The manager unloads it under **Colonies → Routes** to establish a regular service. **Friends → Flights** shows up to 12 manifests and services, with sealed pods first. If Luna changes the pod's persistent part ID, the original manifest may no longer match. Verify cargo on both clients before repeating any load.

## Shared data and recovery

| Data | Behavior |
| --- | --- |
| Live room reports | Start on explicit join or management. Include random room and pilot numbers, team, votes, body index, flight phase, crew presence, milestone results, quotes, orders, site and pod part IDs, stocks, service counts and standings. A report is at most 1,024 bytes. Farbound reads the local Luna pilot name only to query the control lock. The report omits names, chat, craft files and save nodes. |
| Manager's server records | Opt-in enables Luna backup of `SettlementScenario`, `YardScenario`, `FarboundExpeditionScenario` and `FarboundAgencyScenario`. These contain site names, outstanding freight, **complete filed craft designs**, exploration progress, active agency, scores, credits, wins, contributions, orders, campaign flags, alliances and site operators. Future clients may receive the entire server snapshot. |
| Pilot progress | Farbound suppresses those four uploads for guests. Progress outside the room does not merge from guest saves. The manager's program choice persists. Guest selections last for the session. |
| Local state | Farbound excludes `FarboundFlightDeck` from Luna scenario sends and receives. Room codes, pilot numbers, votes, the current round and pending requests expire when the room closes. |
| Stock world | Luna applies its own server rules to vessel control, shared science, funds and other traffic independently of the Friends panel. |

Luna checks scenario modules approximately every 30 seconds. **Wait at least one full backup interval after the last change and verify server receipt before leaving or changing managers.** Leaving restores upload suppression immediately. Closing a room cannot retract data already delivered. A pilot drops off the board after about 15 seconds without a signal. Losing the manager ends the guest session. Reconnect to receive the latest server snapshot before taking over as manager.

Keep the same group for a session. After 12 distinct pilots have received order decisions, restart the room before accepting orders from additional pilots. Repeated or stale messages cannot apply the same approval twice during a session. An interrupted handoff or an unconfirmed server backup still requires manual reconciliation.

## Interface references and verification

- [KSP launch-site notes](https://forum.kerbalspaceprogram.com/topic/175520-modders-notes-for-making-history-expansion/), [community coordinates](https://forum.kerbalspaceprogram.com/topic/203236-new-launch-sites-location/) and [EditorDriver](https://kspmoddinglibs.github.io/KSPDocsSite/class_editor_driver.html) describe the stock sites and launch-selection interfaces.
- Luna 0.29.2 [ModApiSystem](https://github.com/LunaMultiplayer/LunaMultiplayer/blob/0.29.2/LmpClient/Systems/ModApi/ModApiSystem.cs) and [ModApiEvent](https://github.com/LunaMultiplayer/LunaMultiplayer/blob/0.29.2/LmpClient/Events/ModApiEvent.cs) send and receive a channel name and bytes. The [server relay](https://github.com/LunaMultiplayer/LunaMultiplayer/blob/0.29.2/Server/Message/ModDataMsgReader.cs) forwards them. The event supplies no authenticated sender identity. Farbound queries [vessel control](https://github.com/LunaMultiplayer/LunaMultiplayer/blob/0.29.2/LmpCommon/Locks/LockQueryControl.cs) locally.
- [ScenarioSystem](https://github.com/LunaMultiplayer/LunaMultiplayer/blob/0.29.2/LmpClient/Systems/Scenario/ScenarioSystem.cs) periodically checks records. [Server storage](https://github.com/LunaMultiplayer/LunaMultiplayer/blob/0.29.2/Server/System/Scenario/ScenarioBaseDataUpdater.cs) replaces each record by scenario name. Farbound adjusts [IgnoredScenarios](https://github.com/LunaMultiplayer/LunaMultiplayer/blob/0.29.2/LmpCommon/IgnoredScenarios.cs) in memory and preserves existing exclusions.

Run `dotnet run --project tests/Multiplayer` to check save round trips, the four flight profiles, protocol limits, truncated and stale traffic, alliances, scoring, fees, approvals, manager conflicts and publication restrictions.

For a live acceptance pass, try each program in solo play. Check pad discovery, map and navball pins, editor selection, scoring and persistence across scenes. Connect two clients to a fresh server, try conflicting manager sign-ups, then join a single manager. Decline a build and approve another once. Pass a loaded Courier between pilots. Verify the sealed tonne, both credit balances and the regular service. Run co-op and race. Use four pilots for a team race with two competing pairs. Switch vessels without earning an arrival, disconnect one pilot and check expiry. After the backup interval, reconnect and verify that the manager's inventory, designs, exploration and agency records persisted.
