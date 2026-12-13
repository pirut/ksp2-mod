# Farbound development goal

Build an original, installable expansion for Kerbal Space Program 1.12.5. A player should be able to learn to fly, design a custom spaceplane, gather science, found a self-supporting settlement, prove a cargo run, build and deploy a vessel from a distant shipyard, then reach another star. Friends should be able to contribute to a common expedition and compete on milestones.

[The evidence ledger](Promises.md) separates published KSP 2 features, tentative designs, promotional examples, revisions and exclusions. Those categories matter. A concept image does not define a software requirement. This is an independent KSP 1 mod. It uses original content and leaves each game's proprietary assets with its owner.

## Acceptance checks

- Build one plugin against the KSP 1.12.5 public API. Test deterministic logic without Unity. Produce a GameData archive free of game assemblies, dependencies and saves.
- Validate core play on a clean KSP 1.12.5 install with ModuleManager. Validate star travel on a second installation with Kopernicus and its prerequisites.
- Follow an expedition through launch, survey, recovery, settlement, automation, local construction and an interstellar encounter. Confirm both save reload and time warp preserve state and account for resources.
- Check multiplayer with two distinct clients, join and leave, clock differences and vessel ownership. Record what is shared and what stays local.
- Track evidence for each feature group, including stock equivalents, partial implementations, optional integrations, gaps, previews and items outside the scope of a mod.
- Document installation, required dependencies, first flight, troubleshooting and safe removal. Distinguish passing logic tests from in-game results.

Keep the project in preview until there is evidence for the in-game checks. A compile-only reference cannot simulate flight, loads, rendering, or network play.
