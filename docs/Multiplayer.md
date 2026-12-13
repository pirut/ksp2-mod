# Friends and multiplayer

Farbound's optional **Friends** panel runs over [Luna Multiplayer 0.29.2](https://github.com/LunaMultiplayer/LunaMultiplayer/releases/tag/0.29.2) for KSP 1.12.5. Luna supplies the server, vessel synchronization, pilot control, time synchronization and server saves. Farbound adds expedition goals, races, settlement requests and a live stock report. Single-player games do not need Luna.

**Preview status.** The adapter compiles against KSP's public API. The protocol, consent checks and simulated clients have automated tests. A live two-client server test is still outstanding. Use a disposable universe with people you trust. A room code selects a channel on the current server. It is visible to other connected clients and grants no private or authenticated channel.

## Set up the expedition

1. Use matching KSP, Luna, Farbound and dependency versions on every client, including planet packs and parts. Follow [Luna's server setup](https://github.com/LunaMultiplayer/LunaMultiplayer/wiki). Permit the same parts in the [server's mod control](https://github.com/LunaMultiplayer/LunaMultiplayer/wiki/Mod-support).
2. Choose **one settlement manager for the entire server**. All rooms on that server use Luna's single universe. Joining a separate room does not isolate a save. Two publishing managers can overwrite one another. The role is a player agreement, with no server-enforced election.
3. Connect to Luna. The manager opens **Friends → Manage this expedition** on a fresh connection and reviews what will be published. Choose **Publish as sole manager**. Share the eight-character code with the other pilots. They select **Join as pilot**. The manager can open **Colonies** and **Shipyard**. Pilots use **Friends → Supplies**.
4. Visit flight so the manager can verify the current Hearths. Up to 24 sites appear on the supplies board. A room supports up to 12 guest pilots. If 12 distinct pilots have already submitted resolved requests during a session, start another session before inviting additional pilots.

## Fly together

In **Mission**, the manager selects a world and starts a round. Each pilot should control their ship before completing an objective. Joining a vessel already on the surface or in orbit earns no immediate credit.

- **Co-op** requires two pilots. One establishes an orbit with periapsis clear of the atmosphere. A different pilot lands a crew on solid ground on the same world. Either event can happen first.
- **Race** rewards the first crewed landing report the manager receives. Reports repeat every 1.5 real seconds. Latency and time-warp subspaces can affect finish order. Use the same subspace for a fairer race.
- **Supply runs** use the manager's inventory. A pilot selects a site and requests one facility upgrade or a sealed tonne of cargo. The manager checks the cost and chooses **Approve** or **Decline**. For cargo, the manager must control an empty Farbound Courier at the requested site. Approving physically loads it. Release the vessel through Luna, let the pilot fly it, then return control to the manager at the destination. The manager unloads it in **Colonies → Routes** to establish regular service. Stay in the same subspace and use Luna's normal control handoff. Simultaneous flight controls are outside Farbound's scope.

Switching to a raw stock vessel, docking and releasing locks are Luna operations. If a sealed pod loses its persistent part ID during synchronization, Farbound cannot connect it to the original manifest. Do not repeat a load until both pilots verify the cargo. A remote request alone can never change stock. Only the manager's local approval can spend resources.

## What is shared

| Data | Behavior |
| --- | --- |
| Live room traffic | Starts on explicit join or management. Includes a randomly assigned pilot number, body indexes, flight phase, crew presence, goal results, request codes, site part IDs and stocks. No chat, usernames, craft files or raw save nodes travel in these packets. |
| Luna server records | Manager opt-in enables Luna's normal backup for `SettlementScenario`, `YardScenario` and `FarboundExpeditionScenario`. This includes custom site names, **complete filed craft designs**, exploration progress and outstanding freight. Anyone with access to that universe may receive these records on connection. Only publish material meant to be shared. |
| Guest saves | Farbound suppresses these three scenario uploads for guests. Guest progress outside the mission room does not merge with the manager's save. A manager change requires a fresh connection to receive the latest server snapshot. |
| Local preferences | `FarboundFlightDeck` is excluded from both Luna send and receive. The room code, scoreboard and pending multiplayer requests live in memory and expire when the room closes. |
| Stock world | Luna's traffic, vessel ownership, shared science and funds follow its own server rules, independently of the Friends panel. |

Luna polls scenario modules approximately every 30 seconds. Wait at least one full backup interval after the last change and verify the server received the update **before leaving the room or changing managers**. Leaving immediately restores local upload suppression. Closing the room cannot retract data already delivered. A disconnected pilot disappears from the board after about 15 seconds. A lost manager ends the guest session. A past pilot must reconnect before publishing as manager.

The adapter targets the following upstream APIs at tag 0.29.2.

- [ModApiSystem](https://github.com/LunaMultiplayer/LunaMultiplayer/blob/0.29.2/LmpClient/Systems/ModApi/ModApiSystem.cs) relays a bounded byte array. [ModApiEvent](https://github.com/LunaMultiplayer/LunaMultiplayer/blob/0.29.2/LmpClient/Events/ModApiEvent.cs) supplies the channel and bytes without a sender identity. [Server relay](https://github.com/LunaMultiplayer/LunaMultiplayer/blob/0.29.2/Server/Message/ModDataMsgReader.cs) forwards these messages.
- [ScenarioSystem](https://github.com/LunaMultiplayer/LunaMultiplayer/blob/0.29.2/LmpClient/Systems/Scenario/ScenarioSystem.cs) periodically checks scenario records. [Server storage](https://github.com/LunaMultiplayer/LunaMultiplayer/blob/0.29.2/Server/System/Scenario/ScenarioBaseDataUpdater.cs) replaces each record by scenario name. The adapter uses [IgnoredScenarios](https://github.com/LunaMultiplayer/LunaMultiplayer/blob/0.29.2/LmpCommon/IgnoredScenarios.cs) in memory and preserves preexisting exclusions.

## Verify

Run `dotnet run --project tests/Multiplayer` for message bounds, truncation, stale packets, wrong rooms, race and co-op scoring, refusals, duplicate approvals, lost pilots and scenario upload restrictions.

A live acceptance pass needs two clients. Confirm both see the same bodies. Join as pilot, request and decline a build, then approve once and compare stocks. Pass a loaded Courier between clients and verify the sealed tonne survives. Run both mission modes, switch vessels without earning a landing, disconnect one pilot and check expiry. After the backup interval, reconnect and verify that only the manager's inventory, designs and progress persisted.
