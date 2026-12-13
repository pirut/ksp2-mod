# Add a panel to Farbound

Farbound exposes a small C# interface for installed KSP 1 mods. Your assembly references Farbound.dll, the same KSP API and Unity IMGUI. Use the game's main thread. Registration places a button under **Home → Installed extensions**. Dispose the returned handle as your component leaves the scene.

```csharp
using System;
using UnityEngine;
using Farbound;

[KSPAddon(KSPAddon.Startup.Flight, false)]
public sealed class OrbitNote : MonoBehaviour
{
    private IDisposable panel;
    private void Start()
    {
        panel = FarboundExtensions.Register("example.orbitnote", "Orbit note", Draw,
            () => FlightGlobals.ready ? "Live" : "Waiting");
    }

    private static void Draw()
    {
        var v = FlightGlobals.ready ? FlightGlobals.ActiveVessel : null;
        GUILayout.Label(v == null ? "Waiting for a vessel." :
            "Periapsis   " + (v.orbit.PeA / 1000).ToString("N1") + " km");
    }

    private void OnDestroy() { panel?.Dispose(); }
}
```

## Interface guide

- The window provides a header, a back button, input locking and one vertical scroll region. Use `GUILayout` in the space provided. Group readings and actions in short rows that fit 500 pixels. Let longer labels wrap. Leave the window, skin and global colors as you found them.
- Describe a button by its effect, show costs before a transaction, display measurement units, and state how to recover from missing requirements. Pair color and audio with text. Farbound uses teal for selection, amber for attention and white for primary values.
- Use a distinct reverse-domain ID. A duplicate ID, invalid title or missing draw callback throws an argument exception. Names are case sensitive. A title is plain text up to 42 characters. Give text fields a unique control name beginning with `FarboundInput` so focused fields suppress flight shortcuts.
- UI callbacks can run many times per frame. Spend resources only on explicit button events and perform simulation updates outside IMGUI. Keep the optional summary quick and read-only. An exception unregisters the failing panel for that session and writes a diagnostic to the game log.
- `FarboundExtensions.ApiVersion` is 2. Registration does not write a save or synchronize a panel over multiplayer. Another installed mod runs with the same game access as Farbound.

## Colony services

`SettlementServices.TryGetSite(vessel, out siteId, out name, out kits)` reports a nearby operating yard. Recheck at the point of use. `TrySpendKits(siteId, amount)` verifies location and inventory for the active vessel. Only proceed on success. `RefundKits` is for immediate compensation if your operation fails and is limited by remaining storage. Handle game saves on your side. Treat the ID as local to this save, never as a network authorization token.

Use `FarboundExtensions.Sites()` for read-only snapshots of local settlement names, inventories, population, power balance, body, orbital status and service state. It returns an empty array outside flight, during catch-up and for Luna guests. Query on demand. Retaining the result does not keep it up to date.

## Add a physical section

A top-level config can assign an existing service to any new installed part. Use its runtime part name. For example, a mod that defines a hydroponics pod can use this config.

```cfg
FARBOUND_SECTION
{
    part = ExampleHydroponics
    service = Greenhouse
}
```

The available roles are `Habitat`, `Greenhouse`, `Drill`, `Foundry`, `Depot`, `Shipyard` and `Generator`. A registered part contributes one section under normal power and placement rules, exactly as a native part would. The optional `Generator` role supplies six units. Try a blackout in the editor, then dock the pod to a powered Hearth and compare the bonus after a reload. Farbound ignores changes to its native sections and disables duplicate mappings. Load matching configs for multiplayer. New kinds of service or processing logic still require code.
