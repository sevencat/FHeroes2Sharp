<#
.SYNOPSIS
    Compares the C# adventure map object catalog (map_object_info.cpp) with the reference fheroes2 C++ implementation.

.DESCRIPTION
    'fh2_object_info_dump <GROUP_NAME|current> <out.txt>' (tools/reference/fh2_object_info_dump.cpp) links
    the real map_object_info.cpp and prints the object groups of the catalog: for every object its type
    and metadata, the ground level parts (ICN type, ICN index, tile offset, object type, animation
    frames, layer), the top level parts, the getObjectInfo / getGroundLevelOccupiedTileOffset /
    getGroundLevelUsedTileOffset results, followed by the getObjectPartByIcn / getObjectTypeByIcn lookup
    table for every ICN type 0..127 and index 0..511. 'current' prints the groups ported in C# so far.
    'FHeroes2.AssetProbe objectinfo <GROUP_NAME|current> <out.txt>' runs the C# port (MapObjectInfo)
    over the same input and prints the identical text. The script compares every individual group and
    the 'current' dump byte for byte.

    The list of groups checked individually is kept in sync with the ported groups
    (M4.2a: STREAMS, LANDSCAPE_TOWN_BASEMENTS, LANDSCAPE_FLAGS, KINGDOM_HEROES, KINGDOM_TOWNS,
    MONSTERS, MAP_EXTRAS; M4.2b: ROADS, LANDSCAPE_MOUNTAINS, LANDSCAPE_ROCKS; M4.2c:/n    LANDSCAPE_TREES, LANDSCAPE_WATER, LANDSCAPE_MISCELLANEOUS; M4.2d: ADVENTURE_DWELLINGS,
    ADVENTURE_MINES, ADVENTURE_POWER_UPS, ADVENTURE_TREASURES, ADVENTURE_WATER, ADVENTURE_MISCELLANEOUS).

    Build the pieces first:
        pwsh tools/scripts/BuildReferenceTool.ps1 -Mp2DumpOnly
        dotnet build tools/FHeroes2.AssetProbe

.EXAMPLE
    pwsh tools/scripts/CompareObjectInfoWithReference.ps1
#>
param(
    [Parameter(Mandatory = $false)]
    [string] $Reference = (Join-Path $PSScriptRoot '../../tools-output/reference/fh2_object_info_dump.exe'),

    [Parameter(Mandatory = $false)]
    [string] $Probe = (Join-Path $PSScriptRoot '../../tools/FHeroes2.AssetProbe/bin/Debug/net10.0/FHeroes2.AssetProbe.exe'),

    [Parameter(Mandatory = $false)]
    [string] $WorkDirectory = (Join-Path $PSScriptRoot '../../tools-output/objectinfo-compare'),

    [Parameter(Mandatory = $false)]
    [string[]] $Groups = @(
        'ROADS',
        'STREAMS',
        'LANDSCAPE_MOUNTAINS',
        'LANDSCAPE_ROCKS',
        'LANDSCAPE_TREES',
        'LANDSCAPE_WATER',
        'LANDSCAPE_MISCELLANEOUS',
        'ADVENTURE_ARTIFACTS',
        'ADVENTURE_DWELLINGS',
        'ADVENTURE_MINES',
        'ADVENTURE_POWER_UPS',
        'ADVENTURE_TREASURES',
        'ADVENTURE_WATER',
        'ADVENTURE_MISCELLANEOUS',
        'LANDSCAPE_TOWN_BASEMENTS',
        'LANDSCAPE_FLAGS',
        'KINGDOM_HEROES',
        'KINGDOM_TOWNS',
        'MONSTERS',
        'MAP_EXTRAS'
    )
)

$ErrorActionPreference = 'Stop'

$Reference = [System.IO.Path]::GetFullPath($Reference)
$Probe = [System.IO.Path]::GetFullPath($Probe)
$WorkDirectory = [System.IO.Path]::GetFullPath($WorkDirectory)

if (-not (Test-Path -LiteralPath $Reference)) {
    throw "'$Reference' does not exist. Run tools/scripts/BuildReferenceTool.ps1 -Mp2DumpOnly first."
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

$cases = @($Groups) + @('current')
$differences = [System.Collections.Generic.List[string]]::new()

foreach ($case in $cases) {
    $referenceDump = Join-Path $referenceDirectory ($case + '.txt')
    $probeDump = Join-Path $probeDirectory ($case + '.txt')

    & $Reference $case $referenceDump | Out-Null
    if ($LASTEXITCODE -ne 0) {
        $differences.Add(("{0}: the reference dump failed" -f $case))
        continue
    }

    & $Probe objectinfo $case $probeDump | Out-Null
    if ($LASTEXITCODE -ne 0) {
        $differences.Add(("{0}: the C# probe failed" -f $case))
        continue
    }

    $left = [System.IO.File]::ReadAllBytes($referenceDump)
    $right = [System.IO.File]::ReadAllBytes($probeDump)
    if ($left.Length -ne $right.Length -or [System.Linq.Enumerable]::SequenceEqual($left, $right) -eq $false) {
        $differences.Add(("{0}: object catalog dump differs" -f $case))
    }
    else {
        Write-Host ("{0}: identical ({1} bytes)" -f $case, $left.Length)
    }
}

Write-Host ''
if ($differences.Count -eq 0) {
    Write-Host ("All {0} object catalog dumps are byte identical" -f $cases.Count)
    exit 0
}

Write-Host ("Object catalog dumps differ ({0} of {1}):" -f $differences.Count, $cases.Count)
$differences | Select-Object -First 40 | ForEach-Object { Write-Host "  $_" }
exit 1
