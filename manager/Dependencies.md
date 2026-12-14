# Farbound dependencies for KSP 1.12.5

Close KSP and choose a separate test installation. Select **Core** to keep the original planetary system or **Full** for Farbound's new worlds. Check the listed requirements before approving a download. Existing plugin files are left in place. If the game folder contains a `CKAN` entry, use [CKAN](https://github.com/KSP-CKAN/CKAN/releases) for all dependency changes in that installation.

| Selection | Required plugins | Download if all are missing |
| --- | --- | ---: |
| Core | ModuleManager | 66,902 bytes |
| Full | Core plus Modular Flight Integrator, Harmony 2, KSP Texture Loader and Kopernicus | 2,407,223 bytes |
| Full with cloud layers | Full plus EVE Redux | 3,208,693 bytes |

[Luna Multiplayer](https://github.com/LunaMultiplayer/LunaMultiplayer/releases/tag/0.29.2) is optional. Coordinate its version with your server, install the client and Harmony 2 according to the upstream instructions, and avoid duplicate copies of `0Harmony.dll`. The manager detects the client but never installs it. See [multiplayer setup](https://github.com/pirut/ksp2-mod/blob/main/docs/Multiplayer.md).

## Releases and installation targets

The links point to the publisher's release, its license information and the matching CKAN metadata. The manager contains no third-party plugin binaries. It downloads the selected archives directly from the projects, verifies them and copies only the indicated GameData entries without changing their contents.

| Upstream release | License information | CKAN record | GameData target | Plugin checked |
| --- | --- | --- | --- | --- |
| [ModuleManager 4.3.0](https://github.com/sarbian/ModuleManager/releases/tag/v4.3.0) | [CC-BY-SA](https://github.com/sarbian/ModuleManager/blob/v4.3.0/README.md) | [ModuleManager](https://github.com/KSP-CKAN/CKAN-meta/blob/master/ModuleManager/ModuleManager-4.3.0.ckan) | `ModuleManager.4.3.0.dll` | `ModuleManager.4.3.0.dll` |
| [Modular Flight Integrator 1.3.0.0](https://github.com/sarbian/ModularFlightIntegrator/releases/tag/v1.3.0.0) | [MIT](https://github.com/sarbian/ModularFlightIntegrator/blob/v1.3.0.0/LICENSE) | [ModularFlightIntegrator](https://github.com/KSP-CKAN/CKAN-meta/blob/master/ModularFlightIntegrator/ModularFlightIntegrator-1.3.0.0.ckan) | `ModularFlightIntegrator/` | `ModularFlightIntegrator.dll` |
| [Harmony 2 2.2.1.0](https://github.com/KSPModdingLibs/HarmonyKSP/releases/tag/2.2.1.0) | [MIT](https://github.com/KSPModdingLibs/HarmonyKSP/blob/2.2.1.0/LICENSE) | [Harmony2](https://github.com/KSP-CKAN/CKAN-meta/blob/master/Harmony2/Harmony2-2.2.1.0.ckan) | `000_Harmony/` | `0Harmony.dll` |
| [KSP Texture Loader 1.0.47](https://github.com/Phantomical/KSPTextureLoader/releases/tag/v1.0.47) | [MIT](https://github.com/Phantomical/KSPTextureLoader/blob/v1.0.47/LICENSE) | [KSPTextureLoader](https://github.com/KSP-CKAN/CKAN-meta/blob/master/KSPTextureLoader/KSPTextureLoader-1.0.47.ckan) | `KSPTextureLoader/` | `KSPTextureLoader.dll` |
| [Kopernicus 1.12.1-257](https://github.com/Kopernicus/Kopernicus/releases/tag/release-257) | [LGPL-3.0](https://github.com/Kopernicus/Kopernicus/blob/release-257/LICENSE) | [Kopernicus](https://github.com/KSP-CKAN/CKAN-meta/blob/master/Kopernicus/Kopernicus-2-release-1.12.1-257.ckan) | `Kopernicus/` | `Kopernicus.dll` |
| [EVE Redux 1.11.7.2](https://github.com/LGhassen/EnvironmentalVisualEnhancements/releases/tag/1.11.7.2) | [MIT and GPL portions](https://github.com/LGhassen/EnvironmentalVisualEnhancements/blob/1.11.7.2/README.md) | [EnvironmentalVisualEnhancements](https://github.com/KSP-CKAN/CKAN-meta/blob/master/EnvironmentalVisualEnhancements/EnvironmentalVisualEnhancements-3-1.11.7.2.ckan) | `EnvironmentalVisualEnhancements/` | `EVEManager.dll` |
| [Luna Multiplayer 0.29.2](https://github.com/LunaMultiplayer/LunaMultiplayer/releases/tag/0.29.2) | [MIT](https://github.com/LunaMultiplayer/LunaMultiplayer/blob/0.29.2/LICENSE) | [LunaMultiplayer](https://github.com/KSP-CKAN/CKAN-meta/blob/master/LunaMultiplayer/LunaMultiplayer-0.29.2.ckan) | `LunaMultiplayer/` | `LmpClient.dll` (detect only) |

ModuleManager was created by [Ialdabaoth](https://github.com/Ialdabaoth) and is maintained by [sarbian](https://github.com/sarbian). EVE's README identifies GPL-covered DDS texture loader code in addition to the MIT license listed by CKAN.

- [ModuleManager](https://github.com/sarbian/ModuleManager/blob/v4.3.0/.github/workflows/create-release.yml) ships a versioned DLL at the archive root. Only that file goes directly into GameData.
- [Modular Flight Integrator](https://github.com/sarbian/ModularFlightIntegrator/blob/v1.3.0.0/.github/workflows/create-release.yml) packages its own folder. [Harmony's instructions](https://github.com/KSPModdingLibs/HarmonyKSP/blob/2.2.1.0/ReadMe.md) specify the whole `000_Harmony` folder.
- [KSP Texture Loader](https://github.com/Phantomical/KSPTextureLoader/blob/v1.0.47/.github/workflows/build.yml) and [Kopernicus](https://github.com/Kopernicus/Kopernicus/blob/release-257/.github/workflows/build.yml) build GameData trees. The installer selects the named subtree and skips all sibling folders, including bundled copies of other dependencies.
- [EVE Redux](https://github.com/LGhassen/EnvironmentalVisualEnhancements/blob/1.11.7.2/EveManager/EveManager.csproj) puts `EVEManager.dll` under `EnvironmentalVisualEnhancements/Plugins`. Its [source version file](https://github.com/LGhassen/EnvironmentalVisualEnhancements/blob/1.11.7.2/ContentEVE/GameData/EnvironmentalVisualEnhancements/EnvironmentalVisualEnhancements.version) shows 1.11.7.1 for the 1.11.7.2 release. Disable Farbound cloud layers if using StockVolumetricClouds.

## Pinned downloads

These SHA-256 values and byte counts cover the complete ZIP archives. They come from the linked CKAN records and are compiled into [the release catalog](internal/addons/catalog.go). Changing the selected profile cannot change the source URLs or these pins.

| Archive | Bytes | SHA-256 |
| --- | ---: | --- |
| [ModuleManager 4.3.0](https://github.com/sarbian/ModuleManager/releases/download/v4.3.0/ModuleManager-4.3.0.zip) | 66902 | `c77188831a749c583d23243754782fc68f8ce80366f3f3008bd33ac5921607af` |
| [Modular Flight Integrator 1.3.0.0](https://github.com/sarbian/ModularFlightIntegrator/releases/download/v1.3.0.0/ModularFlightIntegrator-1.3.0.0.zip) | 13551 | `5c9cb0656b2973936dc3cbf64117296c38420723ebdd4e5f801b13aa7474dfea` |
| [Harmony 2 2.2.1.0](https://github.com/KSPModdingLibs/HarmonyKSP/releases/download/2.2.1.0/HarmonyKSP_2.2.1.0_for_KSP1.8%2B.zip) | 359801 | `51d63f6739eaf22f12ce9456adace54385520c67cc13735d5300d5aa15c79476` |
| [KSP Texture Loader 1.0.47](https://github.com/Phantomical/KSPTextureLoader/releases/download/v1.0.47/KSPTextureLoader.zip) | 911910 | `e431912830f8aabf432c9f842fa08297946a50fa135242e65ff880ea1d8d22f9` |
| [Kopernicus 1.12.1-257](https://github.com/Kopernicus/Kopernicus/releases/download/release-257/Kopernicus-1.12.1-257.zip) | 1055059 | `d90708b45df0dc704fae806ec4117cceb1de3e5439776846fd1ac287924ed8fe` |
| [EVE Redux 1.11.7.2](https://github.com/LGhassen/EnvironmentalVisualEnhancements/releases/download/1.11.7.2/Environmental_Visual_Enhancements_Redux-1.11.7.2.zip) | 801470 | `fe1ad45337f65976ae27001d629408b653ee75f7a88274a1621f6cedc3506ecc` |

## Checks and recovery

1. Scans are offline. A ready status means one nonempty matching DLL was found where expected. The scan uses the ModuleManager filename and available KSP-AVC version files. It cannot authenticate an existing file or guarantee that a plugin loads.
2. Full uses the dependency minimums from the linked Kopernicus and texture loader records. They include ModuleManager 4.2.3, Modular Flight Integrator 1.2.4.0 and KSP Texture Loader 1.0.26. A duplicate DLL, partial target, known old version or linked game folder can block installation. Repair that copy with its original manager or switch to a clean game folder.
3. After approval, downloads use HTTPS with a restricted set of GitHub redirect hosts. The installer verifies byte counts and SHA-256 before reading a ZIP. It rejects unsafe paths, links, duplicate files and scripts in the selected subtree. It runs no installer, shell script or plugin.
4. New entries are staged together outside GameData. The manager checks the staged plugins, rechecks the game folder and confirms KSP is closed before moving anything into place. Windows moves refuse existing destinations. If a move or verification fails, the manager attempts to retract only its own new entries. If a rollback error identifies a path, inspect it before retrying. A process crash or power failure can interrupt the batch.
5. Dependencies remain shared by other mods when you remove or change Farbound. Keep a separate installation for each set of mods and saves. After the first launch, check the log for loading errors before opening an existing save.

The offline tests exercise temporary game folders and simulated ZIP layouts. Run `go test ./internal/addons` from the manager directory. The separate publisher check downloads the exact pinned archives into a temporary folder. Neither check executes plugins or loads a KSP save.
