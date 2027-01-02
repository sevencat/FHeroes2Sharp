<#
.SYNOPSIS
    Compares the C# world map loader (World::LoadMapMP2, world_loadmap.cpp:141-709) with the reference fheroes2 C++ implementation.

.DESCRIPTION
    'fh2_world_dump <map> <out.txt>' (tools/reference/fh2_world_dump.cpp) reads a map with the real
    mp2_helper.cpp and the Maps::Tile code of the probe and prints the object / UID statistics of
    the loaded world: the tile main object types (65/193 Peasant Hut conversion included), the
    object part counts, the distinct object UIDs, the castle and capture tables, the map objects
    (signs, events, sphinxes), the timed events and the rumors.
    'FHeroes2.AssetProbe world <map> <out.txt>' runs the C# port (World.LoadMapMP2) over the same
    map and prints the identical summary. This script runs both over every .mp2/.mx2 file of
    ref/fh2/Maps and compares the files byte for byte.

    Build the pieces first:
        pwsh tools/scripts/BuildReferenceTool.ps1
        dotnet build tools/FHeroes2.AssetProbe

.EXAMPLE
    pwsh tools/scripts/CompareWorldWithReference.ps1
#>
param(
    [Parameter(Mandatory = $false)]
    [string] $MapsDirectory = (Join-Path $PSScriptRoot '../../ref/fh2/Maps'),

    [Parameter(Mandatory = $false)]
    [string] $Reference = (Join-Path $PSScriptRoot '../../tools-output/reference/fh2_world_dump.exe'),

    [Parameter(Mandatory = $false)]
    [string] $Probe = (Join-Path $PSScriptRoot '../../tools/FHeroes2.AssetProbe/bin/Debug/net10.0/FHeroes2.AssetProbe.exe'),

    [Parameter(Mandatory = $false)]
    [string] $WorkDirectory = (Join-Path $PSScriptRoot '../../tools-output/world-compare')
)

$ErrorActionPreference = 'Stop'

$MapsDirectory = [System.IO.Path]::GetFullPath($MapsDirectory)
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

$maps = Get-ChildItem -LiteralPath $MapsDirectory -File |
    Where-Object { $_.Name -like '*.mp2' -or $_.Name -like '*.mx2' -or $_.Name -like '*.MP2' -or $_.Name -like '*.MX2' } |
    Sort-Object Name

Write-Host "Maps: $($maps.Count) files under $MapsDirectory"

$differences = [System.Collections.Generic.List[string]]::new()
$loadedCount = 0
foreach ($map in $maps) {
    $referenceDump = Join-Path $referenceDirectory ($map.Name + '.txt')
    $probeDump = Join-Path $probeDirectory ($map.Name + '.txt')

    & $Reference $map.FullName $referenceDump | Out-Null
    if ($LASTEXITCODE -ne 0) {
        $differences.Add(("{0}: the reference dump failed" -f $map.Name))
        continue
    }

    & $Probe world $map.FullName $probeDump | Out-Null
    if ($LASTEXITCODE -ne 0) {
        $differences.Add(("{0}: the C# probe failed" -f $map.Name))
        continue
    }

    $left = [System.IO.File]::ReadAllText($referenceDump)
    $right = [System.IO.File]::ReadAllText($probeDump)
    if ($left -ne $right) {
        $differences.Add(("{0}: world summary differs" -f $map.Name))
    }
    elseif ($left -match 'loaded=true') {
        $loadedCount++
    }
}

Write-Host ''
if ($differences.Count -eq 0) {
    Write-Host ("All {0} world dumps are byte identical ({1} maps loaded)" -f $maps.Count, $loadedCount)
    exit 0
}

Write-Host ("World dumps differ ({0} of {1} maps):" -f $differences.Count, $maps.Count)
$differences | Select-Object -First 40 | ForEach-Object { Write-Host "  $_" }
exit 1
