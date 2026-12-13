# Optional for Windows. Verification is read-only unless -Install is present.
# Supply the path to the separate test copy that contains KSP_x64.exe.
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$KspRoot,
    [switch]$Install
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Confirm-RegularItem([string]$Path, [bool]$Directory) {
    $item = Get-Item -Force -LiteralPath $Path
    if ($item.PSProvider.Name -ne 'FileSystem' -or $item.PSIsContainer -ne $Directory -or
        ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "An ordinary local file or folder is required. Check $Path"
    }
}

function Confirm-Payload([string]$Base) {
    Confirm-RegularItem $Base $true
    foreach ($name in $expected.Keys) {
        $path = $Base
        $parts = $name.Split('/')
        for ($i = 0; $i -lt $parts.Length; $i++) {
            $path = Join-Path $path $parts[$i]
            Confirm-RegularItem $path ($i -lt $parts.Length - 1)
        }
        if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $expected[$name]) {
            throw "The contents of $name differ from this package. Use a new copy of the correct ZIP."
        }
    }
}

$manifest = Join-Path $PSScriptRoot 'Farbound.sha256'
Confirm-RegularItem $manifest $false
$expected = @{}
foreach ($line in Get-Content -LiteralPath $manifest) {
    if ($line -cnotmatch '^([a-f0-9]{64})  ((?:[A-Za-z0-9_-]+/)*[A-Za-z0-9_-]+\.(?:cfg|png|dll))$') {
        throw 'Invalid path or hash in Farbound.sha256.'
    }
    $name = $Matches[2]
    $hash = $Matches[1]
    if ($expected.ContainsKey($name) -or ($name.EndsWith('.dll') -and $name -cne 'Plugins/Farbound.dll')) {
        throw "Unexpected or duplicate file $name"
    }
    $expected.Add($name, $hash)
}
if (!$expected.ContainsKey('Plugins/Farbound.dll') -or !$expected.ContainsKey('Settlements/SettlementParts.cfg')) {
    throw 'Incomplete mod manifest.'
}
$full = $expected.ContainsKey('Systems/Oriven.cfg')
$variant = if ($full) { 'full' } else { 'core' }
Confirm-RegularItem $KspRoot $true
$root = (Get-Item -LiteralPath $KspRoot).FullName
$mods = Join-Path $root 'GameData'
$target = Join-Path $mods 'Farbound'
Confirm-RegularItem (Join-Path $root 'KSP_x64.exe') $false
Confirm-RegularItem $mods $true
Confirm-RegularItem (Join-Path $mods 'Squad') $true
$manager = @(Get-ChildItem -LiteralPath $mods -File | Where-Object { $_.Name -match '^ModuleManager(?:\.[0-9]+)*\.dll$' })
if ($manager.Count -ne 1) { throw 'Install exactly one ModuleManager DLL in the test copy with CKAN.' }
if ($full) {
    $kop = Join-Path $mods 'Kopernicus'
    Confirm-RegularItem $kop $true
    if (@(Get-ChildItem -LiteralPath $kop -Filter 'Kopernicus.dll' -File -Recurse).Count -ne 1) {
        throw 'The full package needs Kopernicus and its dependencies. Install with CKAN first.'
    }
}
if ($Install) {
    if (Test-Path -LiteralPath $target) { throw 'Farbound already exists. This helper never overwrites a previous installation.' }
    $source = Join-Path (Join-Path $PSScriptRoot 'GameData') 'Farbound'
    Confirm-Payload $source
    $temporary = Join-Path $root ('Farbound-setup-' + [guid]::NewGuid().ToString('N'))
    [void](New-Item -ItemType Directory -Path $temporary -ErrorAction Stop)
    try {
        foreach ($name in $expected.Keys) {
            $to = Join-Path $temporary $name
            [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($to))
            [IO.File]::Copy((Join-Path $source $name), $to, $false)
        }
        Confirm-Payload $temporary
        [IO.Directory]::Move($temporary, $target)
    } finally {
        if (Test-Path -LiteralPath $temporary) {
            Remove-Item -LiteralPath $temporary -Recurse -Force
        }
    }
}
Confirm-Payload $target
if (!$full -and (Test-Path -LiteralPath (Join-Path $target 'Systems'))) {
    throw 'Unexpected Systems folder in a core installation. Check for old files.'
}
Write-Host "Verified $($expected.Count) Farbound files ($variant)."
Write-Host 'This checks file integrity and dependency presence only. Confirm KSP 1.12.5 and dependency versions in CKAN.'
Write-Host 'Launch the test copy, create a fresh Sandbox and press Ctrl + Shift + B.'
