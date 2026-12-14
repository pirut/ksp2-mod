// Package addons checks dependencies for a selected Farbound package.
// Only Install performs network requests. The manager validates the selected
// KSP root and acquires the game lock before calling Install.
package addons

// Addon describes the pinned release and the observed installation separately.
// Ready denotes a file check, not a running-game compatibility test.
type Addon struct {
	ID            string `json:"id"`
	Name          string `json:"name"`
	Version       string `json:"version"`
	Detected      string `json:"detected"`
	State         string `json:"state"`
	Note          string `json:"note"`
	URL           string `json:"url"`
	Target        string `json:"target"`
	Required      bool   `json:"required"`
	CanInstall    bool   `json:"canInstall"`
	DownloadBytes int64  `json:"downloadBytes"`
}

type release struct {
	id, name, version, target string
	dll, metadata, minimum    string
	page, download, digest    string
	size                      int64
}

func (p release) needed(variant string, weather bool) bool {
	switch p.id {
	case "ModuleManager":
		return true
	case "LunaMultiplayer":
		return false
	case "EnvironmentalVisualEnhancements":
		return variant == "full" && weather
	default:
		return variant == "full"
	}
}

// SHA-256 values and byte counts are for entire upstream release archives.
// See manager/Dependencies.md for CKAN records, license labels and layout.
var catalog = []release{
	{
		id: "ModuleManager", name: "ModuleManager", version: "4.3.0", target: "ModuleManager.4.3.0.dll",
		dll: "ModuleManager.4.3.0.dll", metadata: "", minimum: "4.2.3",
		page:     "https://github.com/sarbian/ModuleManager/releases/tag/v4.3.0",
		download: "https://github.com/sarbian/ModuleManager/releases/download/v4.3.0/ModuleManager-4.3.0.zip",
		size:     66902, digest: "c77188831a749c583d23243754782fc68f8ce80366f3f3008bd33ac5921607af",
	},
	{
		id: "ModularFlightIntegrator", name: "Modular Flight Integrator", version: "1.3.0.0", target: "ModularFlightIntegrator",
		dll: "ModularFlightIntegrator.dll", metadata: "ModularFlightIntegrator.version", minimum: "1.2.4.0",
		page:     "https://github.com/sarbian/ModularFlightIntegrator/releases/tag/v1.3.0.0",
		download: "https://github.com/sarbian/ModularFlightIntegrator/releases/download/v1.3.0.0/ModularFlightIntegrator-1.3.0.0.zip",
		size:     13551, digest: "5c9cb0656b2973936dc3cbf64117296c38420723ebdd4e5f801b13aa7474dfea",
	},
	{
		id: "Harmony2", name: "Harmony 2", version: "2.2.1.0", target: "000_Harmony",
		dll: "0Harmony.dll", metadata: "Harmony.version", minimum: "2.0.0.0",
		page:     "https://github.com/KSPModdingLibs/HarmonyKSP/releases/tag/2.2.1.0",
		download: "https://github.com/KSPModdingLibs/HarmonyKSP/releases/download/2.2.1.0/HarmonyKSP_2.2.1.0_for_KSP1.8%2B.zip",
		size:     359801, digest: "51d63f6739eaf22f12ce9456adace54385520c67cc13735d5300d5aa15c79476",
	},
	{
		id: "KSPTextureLoader", name: "KSP Texture Loader", version: "1.0.47", target: "KSPTextureLoader",
		dll: "KSPTextureLoader.dll", metadata: "KSPTextureLoader.version", minimum: "1.0.26",
		page:     "https://github.com/Phantomical/KSPTextureLoader/releases/tag/v1.0.47",
		download: "https://github.com/Phantomical/KSPTextureLoader/releases/download/v1.0.47/KSPTextureLoader.zip",
		size:     911910, digest: "e431912830f8aabf432c9f842fa08297946a50fa135242e65ff880ea1d8d22f9",
	},
	{
		id: "Kopernicus", name: "Kopernicus", version: "1.12.1-257", target: "Kopernicus",
		dll: "Kopernicus.dll", metadata: "Kopernicus.version", minimum: "1.12.0",
		page:     "https://github.com/Kopernicus/Kopernicus/releases/tag/release-257",
		download: "https://github.com/Kopernicus/Kopernicus/releases/download/release-257/Kopernicus-1.12.1-257.zip",
		size:     1055059, digest: "d90708b45df0dc704fae806ec4117cceb1de3e5439776846fd1ac287924ed8fe",
	},
	{
		id: "EnvironmentalVisualEnhancements", name: "EVE Redux", version: "1.11.7.2", target: "EnvironmentalVisualEnhancements",
		dll: "EVEManager.dll", metadata: "EnvironmentalVisualEnhancements.version", minimum: "",
		page:     "https://github.com/LGhassen/EnvironmentalVisualEnhancements/releases/tag/1.11.7.2",
		download: "https://github.com/LGhassen/EnvironmentalVisualEnhancements/releases/download/1.11.7.2/Environmental_Visual_Enhancements_Redux-1.11.7.2.zip",
		size:     801470, digest: "fe1ad45337f65976ae27001d629408b653ee75f7a88274a1621f6cedc3506ecc",
	},
	{
		id: "LunaMultiplayer", name: "Luna Multiplayer", version: "0.29.2", target: "LunaMultiplayer",
		dll: "LmpClient.dll", metadata: "LunaMultiplayer.version", minimum: "",
		page: "https://github.com/LunaMultiplayer/LunaMultiplayer/releases/tag/0.29.2",
	},
}
