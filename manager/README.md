# Farbound Manager

A portable Windows x64 launcher for the [Farbound expansion](../README.md). **Manager 0.1.0** bundles both editions of **Farbound 0.2.0**. The game and third-party plugins are separate. This is an unsigned preview. Use a dedicated copy of KSP 1.12.5 and a new sandbox.

## First flight

1. Extract **Farbound-Manager-0.1.0-win-x64.zip** outside KSP. Open **Farbound Manager.exe**. The app uses an Edge or Chrome window, with the default browser as a fallback.
2. Choose **Connect KSP → Make a clean copy**. Select the folder with KSP_x64.exe and an existing parent folder outside it. The manager creates a new subfolder. Leave space on the drive for the game and snapshots. It copies the stock runtime, Squad, SquadExpansion and selected game folders. Any third-party edits inside those directories will carry over.
3. Pick **Full** for two new stars with eleven planets and moons. **Core** keeps the original system. Leave clouds off for the first test. Review the [dependencies](Dependencies.md) before confirming the downloads. CKAN users should install plugins through CKAN, then refresh the profile.
4. Choose **Diagnostics → Run diagnostics**. Follow the [flight and reload check](../docs/Verification.md). Save the summary before starting another game session. KSP rewrites its log each time it starts. Installed file checks and the live flight check answer different questions.
5. Open **Field guide** for a short Mun expedition. Check off its steps as you go. Progress is manual and stored separately for each profile.

## What changes on disk

| Action | Effect |
| --- | --- |
| Connect an existing folder | Validates its layout and records a local profile. The manager reads the game folder, available mods, saves and KSP.log. |
| Change edition or cloud switch | Changes the desired configuration. Choose **Apply changes** to change game files. Use different profiles and saves for different planetary systems. |
| Install, repair or replace | Stages the bundled Farbound files outside GameData, verifies SHA-256 and archives an existing Farbound folder before swapping. Approved plugin downloads add missing files. They can remain if a later mod installation step fails. |
| Disable | Moves the Farbound directory into FarboundManager/Backups. Keep affected saves closed until you restore their edition. |
| Roll back | Reinstates the last verified mod backup. This leaves third-party dependencies in place. |
| Back up or restore saves | Stores entire save folders under FarboundManager/Snapshots. Restore checks the edition and file hashes and saves the current folder for undo. Keep an independent backup off the drive. |
| Forget profile | Removes the entry and checklist from the manager. Game folders, snapshots and mod files stay in place. |

Snapshots and previous versions accumulate locally. Check free disk space. File and version detection cannot establish whether a modded game will work. Very large, redirected or unreadable save trees can prevent changes. Avoid opening the game or changing its files during a transfer. For a new Farbound release, obtain the newer manager package, connect a test copy and review the proposed changes. The manager does not automatically update itself.

## Privacy and scope

The manager binds to a temporary loopback port with a random per-session key. It keeps profiles under %APPDATA%\Farbound Manager. Exit manager ends the session immediately. Closing the window alone expires the session after about three minutes of inactivity. No account or remote service is required for the UI. Only confirmed downloads and links you open contact third parties.

The mod library lists plugins and top-level GameData folders. The manager installs Farbound and the missing plugins in its pinned catalog. It does not manage unrelated mods, update existing third-party DLLs or set up multiplayer servers. The diagnostic summary omits raw log text, paths, player names and arbitrary mod filenames. Review it before sharing.

## Build and verify

Run the [game build](../README.md#build-and-verify) first. With Go 1.24 or later available, run the following from the repository root.

~~~sh
python3 tools/manager.py
~~~

This command checks both existing dist archives against SHA256SUMS, renders launcher art from Full's planet maps, embeds the icon, runs the tests and writes the Windows ZIP and its separate digest to dist. The source has no external Go dependencies. The Windows executable needs neither Go nor Python installed.

The offline suite uses temporary installations and mock archives. After preparing the assets, run the following from the manager directory to verify the actual third-party GitHub downloads. The test reads and stages pinned plugin files in a temporary folder without executing them.

~~~powershell
$env:FARBOUND_CHECK_PUBLISHERS = '1'
go test -count=1 -v -run '^TestPublisherArchives$' .
Remove-Item Env:FARBOUND_CHECK_PUBLISHERS
~~~

See [next flight tests](FieldTrials.md) for the remaining gameplay work. A successful build does not verify live KSP behavior.
