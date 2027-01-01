<#
.SYNOPSIS
    Compares the C# scenario map list (Maps::FileInfo MP2 header reader and Maps::getAllMapFileInfos) with the reference fheroes2 C++ implementation.

.DESCRIPTION
    'fh2_reference maps' runs the real maps_fileinfo.cpp (readMP2Map, getAllMapFileInfos) on the
    maps of the game root derived from the archive path and lists the fields of every map for
    1..6 human players in '<work>/reference/maps.txt'.
    'FHeroes2.AssetProbe maps' runs the C# port of the same code and writes the same file:
    '<work>/probe/maps.txt'. This script compares the file byte for byte.

    Build the pieces first:
        pwsh tools/scripts/BuildReferenceTool.ps1
        dotnet build tools/FHeroes2.AssetProbe

.EXAMPLE
    pwsh tools/scripts/CompareMapsWithReference.ps1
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
    [string] $MsysRoot = 'D://msys64//ucrt64',

    [Parameter(Mandatory = $false)]
    [string] $WorkDirectory = (Join-Path $PSScriptRoot '../../tools-output/maps-compare')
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

Write-Host "Archive: $archive"
Write-Host 'Listing the scenario maps with the reference engine ...'

# The exporter links the MSYS2 runtime, which is only found when its bin folder is on the PATH.
$msysBin = Join-Path $MsysRoot 'bin'
if (Test-Path -LiteralPath $msysBin) {
    $env:PATH = $msysBin + ';' + $env:PATH
}

$referenceOutput = & $Reference maps $archive $referenceDirectory 2>&1
if ($LASTEXITCODE -ne 0) {
    throw "The reference exporter failed: $(@($referenceOutput)[-1])"
}

Write-Host 'Listing the scenario maps with the C# port ...'
$probeOutput = & $Probe maps $probeDirectory --agg $archive 2>&1
if ($LASTEXITCODE -ne 0) {
    throw "The asset probe failed: $(@($probeOutput)[-1])"
}

$referenceFiles = @(Get-ChildItem -LiteralPath $referenceDirectory -File | Sort-Object Name)
$probeFiles = @(Get-ChildItem -LiteralPath $probeDirectory -File | Sort-Object Name)

$differences = [System.Collections.Generic.List[string]]::new()
if ($referenceFiles.Count -eq 0) {
    throw "The reference exporter wrote no files to '$referenceDirectory'."
}

$probeNames = @($probeFiles | ForEach-Object { $_.Name })
foreach ($referenceFile in $referenceFiles) {
    if ($probeNames -notcontains $referenceFile.Name) {
        $differences.Add(("{0}: missing in the port" -f $referenceFile.Name))
        continue
    }

    $probeFile = Join-Path $probeDirectory $referenceFile.Name
    $left = (Get-FileHash -LiteralPath $referenceFile.FullName -Algorithm SHA256).Hash
    $right = (Get-FileHash -LiteralPath $probeFile -Algorithm SHA256).Hash
    if ($left -ne $right) {
        $differences.Add(("{0}: bytes differ (reference {1}, port {2})" -f $referenceFile.Name, $left.Substring(0, 16), $right.Substring(0, 16)))
    }
}

foreach ($probeFile in $probeFiles) {
    if (@($referenceFiles | ForEach-Object { $_.Name }) -notcontains $probeFile.Name) {
        $differences.Add(("{0}: extra file in the port" -f $probeFile.Name))
    }
}

Write-Host ''
if ($differences.Count -eq 0) {
    Write-Host ("All {0} map list files are byte identical" -f $referenceFiles.Count)
    exit 0
}

Write-Host ("Settings files differ ({0} files, {1} differences):" -f $referenceFiles.Count, $differences.Count)
$differences | Select-Object -First 40 | ForEach-Object { Write-Host "  $_" }
exit 1
