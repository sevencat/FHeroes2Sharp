<#
.SYNOPSIS
    Compares the C# hotkey / settings handling with the reference fheroes2 C++ implementation.

.DESCRIPTION
    'fh2_reference hotkeys' runs the real fheroes2 sources (src/fheroes2/game/game_hotkeys.cpp,
    src/fheroes2/system/settings.cpp and src/engine/tinyconfig.cpp) and dumps the hotkey table,
    the saved hotkey file, the load round trip and the configuration file handling as text.
    'FHeroes2.AssetProbe hotkeys' runs the C# port of the same code and writes the same text.
    Both write '<work>/reference/hotkeys.txt' and '<work>/probe/hotkeys.txt'; this script
    compares them byte for byte. Each run gets its own HOME so that the config directory
    (System::GetConfigDirectory("fheroes2")) stays inside the work folder.

    Build the pieces first:
        pwsh tools/scripts/BuildReferenceTool.ps1
        dotnet build tools/FHeroes2.AssetProbe

.EXAMPLE
    pwsh tools/scripts/CompareHotKeysWithReference.ps1
#>
param(
    [Parameter(Mandatory = $false)]
    [string] $DataDirectory = '',

    [Parameter(Mandatory = $false)]
    [string] $Reference = (Join-Path $PSScriptRoot '../../tools-output/reference/fh2_reference.exe'),

    [Parameter(Mandatory = $false)]
    [string] $Probe = (Join-Path $PSScriptRoot '../../tools/FHeroes2.AssetProbe/bin/Debug/net10.0/FHeroes2.AssetProbe.exe'),

    # Folder that holds the MSYS2 runtime the reference exporter links against.
    [Parameter(Mandatory = $false)]
    [string] $MsysRoot = 'D:\msys64\ucrt64',

    [Parameter(Mandatory = $false)]
    [string] $WorkDirectory = (Join-Path $PSScriptRoot '../../tools-output/hotkey-compare')
)

$ErrorActionPreference = 'Stop'

function Resolve-ArchivePath {
    param([string] $Directory)

    $candidates = @()
    if ($Directory) {
        $candidates += $Directory
    }
    elseif ($env:FHEROES2_DATA) {
        $candidates += $env:FHEROES2_DATA
    }

    # The fheroes2 reference build kept in ref/fh2 holds the game data next to the executable.
    $candidates += (Join-Path $PSScriptRoot '../../ref/fh2')

    foreach ($candidate in $candidates) {
        foreach ($file in @((Join-Path $candidate 'Heroes2.agg'), (Join-Path $candidate 'Data\Heroes2.agg'))) {
            if (Test-Path -LiteralPath $file) {
                return (Get-Item -LiteralPath $file).FullName
            }
        }
    }

    throw "Heroes2.agg was not found. Pass -DataDirectory or set the FHEROES2_DATA environment variable."
}

$archive = Resolve-ArchivePath $DataDirectory
$Reference = [System.IO.Path]::GetFullPath($Reference)
$Probe = [System.IO.Path]::GetFullPath($Probe)
$WorkDirectory = [System.IO.Path]::GetFullPath($WorkDirectory)

if (-not (Test-Path -LiteralPath $Reference)) {
    throw "'$Reference' does not exist. Run tools/scripts/BuildReferenceTool.ps1 first."
}

if (-not (Test-Path -LiteralPath $Probe)) {
    throw "'$Probe' does not exist. Run 'dotnet build tools/FHeroes2.AssetProbe' first."
}

$referenceDirectory = Join-Path $WorkDirectory 'reference'
$probeDirectory = Join-Path $WorkDirectory 'probe'

foreach ($directory in @($referenceDirectory, $probeDirectory)) {
    if (Test-Path -LiteralPath $directory) {
        Remove-Item -LiteralPath $directory -Recurse -Force
    }

    New-Item -ItemType Directory -Force -Path $directory | Out-Null
}

$referenceHome = Join-Path $referenceDirectory 'home'
$probeHome = Join-Path $probeDirectory 'home'
New-Item -ItemType Directory -Force -Path $referenceHome | Out-Null
New-Item -ItemType Directory -Force -Path $probeHome | Out-Null

Write-Host "Archive: $archive"
Write-Host 'Running the hotkey / settings dump with the reference engine ...'

# The exporter links the MSYS2 runtime, which is only found when its bin folder is on the PATH.
$msysBin = Join-Path $MsysRoot 'bin'
if (Test-Path -LiteralPath $msysBin) {
    $env:PATH = $msysBin + ';' + $env:PATH
}

# System::GetConfigDirectory uses HOME (or APPDATA on Windows); keep the probe's config directory
# inside the work folder.
$savedHome = $env:HOME
$savedAppData = $env:APPDATA
try {
    $env:HOME = $referenceHome
    $env:APPDATA = $referenceHome
    $referenceOutput = & $Reference hotkeys $archive $referenceDirectory 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw "The reference exporter failed: $(@($referenceOutput)[-1])"
    }
}
finally {
    $env:HOME = $savedHome
    $env:APPDATA = $savedAppData
}

Write-Host 'Running the hotkey / settings dump with the C# port ...'
$probeOutput = & $Probe hotkeys $probeDirectory --home $probeHome 2>&1
if ($LASTEXITCODE -ne 0) {
    throw "The asset probe failed: $(@($probeOutput)[-1])"
}

$referenceFile = Join-Path $referenceDirectory 'hotkeys.txt'
$probeFile = Join-Path $probeDirectory 'hotkeys.txt'
if (-not (Test-Path -LiteralPath $referenceFile) -or -not (Test-Path -LiteralPath $probeFile)) {
    throw "hotkeys.txt is missing ('$referenceFile' / '$probeFile')."
}

$referenceLines = Get-Content -LiteralPath $referenceFile
$probeLines = Get-Content -LiteralPath $probeFile

$differences = [System.Collections.Generic.List[string]]::new()
$maxLines = [Math]::Max($referenceLines.Count, $probeLines.Count)
for ($i = 0; $i -lt $maxLines; ++$i) {
    $left = if ($i -lt $referenceLines.Count) { $referenceLines[$i] } else { '<missing>' }
    $right = if ($i -lt $probeLines.Count) { $probeLines[$i] } else { '<missing>' }
    if ($left -cne $right) {
        $differences.Add(("line {0}: reference '{1}' / port '{2}'" -f ($i + 1), $left, $right))
    }
}

Write-Host ''
if ($differences.Count -eq 0) {
    Write-Host ("hotkeys.txt is identical ({0} lines)" -f $referenceLines.Count)
    exit 0
}

Write-Host ("hotkeys.txt differs ({0} lines, {1} differences):" -f $referenceLines.Count, $differences.Count)
$differences | Select-Object -First 40 | ForEach-Object { Write-Host "  $_" }
exit 1
