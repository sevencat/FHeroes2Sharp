<#
.SYNOPSIS
    Compares the C# New Game flow (M3.2) with the reference fheroes2 C++ implementation.

.DESCRIPTION
    'fh2_reference newgame <Heroes2.agg> <OUTDIR>' draws the first frame of the New Game menu
    (game_newgame.cpp:416-498) and of the scenario info dialog (game_scenarioinfo.cpp:173-331)
    with the real game code and the probe's asset stand-ins, and writes 'newgame-menu.bmp' and
    'scenario-info.bmp'. 'FHeroes2.AssetProbe newgame <OUTDIR> --agg <Heroes2.agg> --h2d <h2d>'
    runs the C# port of the same code and writes the same files plus 'newgame.txt'. This script
    compares the two BMP files byte for byte.

    'fh2_newgame_dump <Heroes2.agg> <map> <OUT.txt>' prints the pure data of the flow: the rating
    table (Game::GetRating), the player control table (Players::Init), the step-4-player column
    offsets (Game::GetStep4Player), the player count modes and the campaign file lookup. The
    first scenario map is used for the dump and the output is compared byte for byte with the
    '[rating] .. [campaign]' sections of the probe's 'newgame.txt'.

    Build the pieces first:
        pwsh tools/scripts/BuildReferenceTool.ps1
        dotnet build tools/FHeroes2.AssetProbe

.EXAMPLE
    pwsh tools/scripts/CompareNewGameWithReference.ps1
#>
param(
    [Parameter(Mandatory = $false)]
    [string] $DataDirectory = '',

    [Parameter(Mandatory = $false)]
    [string] $Reference = (Join-Path $PSScriptRoot '../../tools-output/reference/fh2_reference.exe'),

    [Parameter(Mandatory = $false)]
    [string] $NewGameDump = (Join-Path $PSScriptRoot '../../tools-output/reference/fh2_newgame_dump.exe'),

    [Parameter(Mandatory = $false)]
    [string] $Probe = (Join-Path $PSScriptRoot '../../tools/FHeroes2.AssetProbe/bin/Debug/net10.0/FHeroes2.AssetProbe.exe'),

    [Parameter(Mandatory = $false)]
    [string] $WorkDirectory = (Join-Path $PSScriptRoot '../../tools-output/newgame-compare')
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
$dataRoot = Split-Path -Parent $archive
$h2dCandidates = @(
    (Join-Path (Split-Path -Parent $dataRoot) 'files\data\resurrection.h2d'),
    (Join-Path $dataRoot 'files\data\resurrection.h2d')
)
$h2d = $h2dCandidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not (Test-Path -LiteralPath $h2d)) {
    throw "'$h2d' does not exist; the NGEXTRA and difficulty icons need it."
}

$Reference = [System.IO.Path]::GetFullPath($Reference)
$NewGameDump = [System.IO.Path]::GetFullPath($NewGameDump)
$Probe = [System.IO.Path]::GetFullPath($Probe)
$WorkDirectory = [System.IO.Path]::GetFullPath($WorkDirectory)

if (-not (Test-Path -LiteralPath $Reference)) {
    throw "'$Reference' does not exist. Run tools/scripts/BuildReferenceTool.ps1 first."
}

if (-not (Test-Path -LiteralPath $NewGameDump)) {
    throw "'$NewGameDump' does not exist. Run tools/scripts/BuildReferenceTool.ps1 first."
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
Write-Host "H2D:     $h2d"
Write-Host 'Drawing the New Game flow frames with the reference engine ...'

$referenceOutput = & $Reference newgame $archive $referenceDirectory 2>&1
if ($LASTEXITCODE -ne 0) {
    throw "The reference exporter failed: $(@($referenceOutput)[-1])"
}

Write-Host 'Drawing the New Game flow frames with the C# port ...'
$probeOutput = & $Probe newgame $probeDirectory --agg $archive --h2d $h2d 2>&1
if ($LASTEXITCODE -ne 0) {
    throw "The asset probe failed: $(@($probeOutput)[-1])"
}

$fileNames = @('newgame-menu.bmp', 'scenario-info.bmp')
$differences = [System.Collections.Generic.List[string]]::new()
foreach ($name in $fileNames) {
    $referenceFile = Join-Path $referenceDirectory $name
    $probeFile = Join-Path $probeDirectory $name

    if (-not (Test-Path -LiteralPath $referenceFile)) {
        throw "The reference exporter did not write '$referenceFile'."
    }

    if (-not (Test-Path -LiteralPath $probeFile)) {
        $differences.Add(("{0}: missing in the port" -f $name))
        continue
    }

    $left = (Get-FileHash -LiteralPath $referenceFile -Algorithm SHA256).Hash
    $right = (Get-FileHash -LiteralPath $probeFile -Algorithm SHA256).Hash
    if ($left -ne $right) {
        $differences.Add(("{0}: bytes differ (reference {1}, port {2})" -f $name, $left.Substring(0, 16), $right.Substring(0, 16)))
    }
}

# --- data dump: rating / players / step4 / playercount / campaign -------------------------------
$mapsDirectory = Join-Path (Split-Path -Parent (Split-Path -Parent $dataRoot)) 'Maps'
if (-not (Test-Path -LiteralPath $mapsDirectory)) {
    $mapsDirectory = Join-Path (Split-Path -Parent $dataRoot) 'Maps'
}

$firstMap = Get-ChildItem -LiteralPath $mapsDirectory -File |
    Where-Object { $_.Extension -in @('.mp2', '.MP2', '.mx2', '.MX2') } |
    Sort-Object Name |
    Select-Object -First 1

if ($null -eq $firstMap) {
    throw "No scenario map was found in '$mapsDirectory'."
}

$referenceDump = Join-Path $referenceDirectory 'newgame-dump.txt'
$dumpOutput = & $NewGameDump $archive $firstMap.FullName $referenceDump 2>&1
if ($LASTEXITCODE -ne 0) {
    throw "fh2_newgame_dump failed: $(@($dumpOutput)[-1])"
}

$probeText = Join-Path $probeDirectory 'newgame.txt'
if (-not (Test-Path -LiteralPath $probeText)) {
    $differences.Add('newgame.txt: missing in the port')
}
else {
    $left = [System.IO.File]::ReadAllText($referenceDump) -replace "`r`n", "`n"
    $right = [System.IO.File]::ReadAllText($probeText) -replace "`r`n", "`n"
    if ($left -ne $right) {
        $differences.Add('newgame.txt: data differs (rating / players / step4 / playercount / campaign)')
    }
}

Write-Host ''
if ($differences.Count -eq 0) {
    Write-Host 'New Game flow: newgame-menu.bmp, scenario-info.bmp and newgame.txt are byte identical'
    exit 0
}

Write-Host ("New Game flow differences ({0}):" -f $differences.Count)
$differences | Select-Object -First 40 | ForEach-Object { Write-Host "  $_" }
exit 1
