<#
.SYNOPSIS
    Compares the C# MP2 map parser (Mp2File / Mp2::loadTile / loadAddon) with the reference fheroes2 layout.

.DESCRIPTION
    'fh2_mp2_dump <map> <out.txt>' (tools/reference/fh2_mp2_dump.cpp) reads a map with the real
    maps_fileinfo.cpp / mp2_helper.cpp and prints the parsed sections (info header, tile grid,
    add-on chain, castle / capture tables, info blocks). 'FHeroes2.AssetProbe mp2 <MAPDIR>
    <OUTDIR>' runs the C# port of the same reader over every .mp2/.mx2 file of <MAPDIR>.
    This script runs both over ref/fh2/Maps and compares every dump byte for byte.

.EXAMPLE
    pwsh tools/scripts/CompareMp2WithReference.ps1
#>
param(
    [Parameter(Mandatory = $false)]
    [string] $MapsDirectory = (Join-Path $PSScriptRoot '../../ref/fh2/Maps'),

    [Parameter(Mandatory = $false)]
    [string] $Reference = (Join-Path $PSScriptRoot '../../tools-output/reference/fh2_mp2_dump.exe'),

    [Parameter(Mandatory = $false)]
    [string] $Probe = (Join-Path $PSScriptRoot '../../tools/FHeroes2.AssetProbe/bin/Debug/net10.0/FHeroes2.AssetProbe.exe'),

    [Parameter(Mandatory = $false)]
    [string] $WorkDirectory = (Join-Path $PSScriptRoot '../../tools-output/mp2-compare')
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
    Where-Object { $_.Name -like '*.mp2' -or $_.Name -like '*.mx2' } |
    Sort-Object Name

Write-Host "Maps: $($maps.Count) files under $MapsDirectory"
Write-Host 'Reading the maps with the reference reader ...'

$failed = [System.Collections.Generic.List[string]]::new()
foreach ($map in $maps) {
    $output = Join-Path $referenceDirectory ($map.BaseName + '.txt')
    & $Reference $map.FullName $output
    if ($LASTEXITCODE -ne 0) {
        $failed.Add($map.Name)
    }
}

Write-Host 'Reading the maps with the C# port ...'
& $Probe mp2 $MapsDirectory $probeDirectory | Out-Null
if ($LASTEXITCODE -ne 0) {
    throw "The asset probe failed with exit code $LASTEXITCODE."
}

$differences = [System.Collections.Generic.List[string]]::new()
foreach ($map in $maps) {
    $name = $map.BaseName + '.txt'
    $referenceFile = Join-Path $referenceDirectory $name
    $probeFile = Join-Path $probeDirectory $name
    if (-not (Test-Path -LiteralPath $referenceFile)) {
        $differences.Add(("{0}: reference reader failed" -f $map.Name))
        continue
    }

    if (-not (Test-Path -LiteralPath $probeFile)) {
        $differences.Add(("{0}: missing in the port" -f $map.Name))
        continue
    }

    $left = (Get-FileHash -LiteralPath $referenceFile -Algorithm SHA256).Hash
    $right = (Get-FileHash -LiteralPath $probeFile -Algorithm SHA256).Hash
    if ($left -ne $right) {
        $differences.Add(("{0}: bytes differ" -f $map.Name))
    }
}

Write-Host ''
if ($differences.Count -eq 0) {
    Write-Host ("All {0} MP2 dumps are byte identical" -f $maps.Count)
    exit 0
}

Write-Host ("MP2 dumps differ ({0} files, {1} differences):" -f $maps.Count, $differences.Count)
$differences | Select-Object -First 40 | ForEach-Object { Write-Host "  $_" }
exit 1
