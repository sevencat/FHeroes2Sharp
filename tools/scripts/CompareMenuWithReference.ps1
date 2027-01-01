<#
.SYNOPSIS
    Compares the C# main menu screen with the reference fheroes2 C++ implementation.

.DESCRIPTION
    The main menu screen is composed of the HEROES.ICN background, the five BTNSHNGL.ICN signs
    (frames 1, 5, 9, 13, 17) clipped inside the screen, the tiled STONEBAK border and the two
    initial SHNGANIM lantern sprites (frames 0 and 1). Its pixels can only be proven correct
    against the original engine, so:

      * 'fh2_reference menu <Heroes2.agg> <OUTDIR>' renders the same screen with the coordinate
        arithmetic of src/fheroes2/game/game_mainmenu_ui.cpp and the lantern blits of
        Game::MainMenu (game_mainmenu.cpp:307-310);
      * 'FHeroes2.AssetProbe menu <Heroes2.agg> <OUTPUT.bmp>' uses the shared
        FHeroes2.UI.Menu.MainMenuRenderer that MainMenuScene draws with.

    Both write one 8 bit indexed BMP (01-menu.bmp) and this script compares them by SHA-256.
    HEROES.ICN is also shipped in heroes2x.agg (the Price of Loyalty variant); both tools look
    the archive up next to the base archive, exactly like AGG::getDataFromAggFile prefers the
    expansion archive.

    Build the pieces first:
        pwsh tools/scripts/BuildReferenceTool.ps1
        dotnet build tools/FHeroes2.AssetProbe

.EXAMPLE
    pwsh tools/scripts/CompareMenuWithReference.ps1
#>
param(
    [Parameter(Mandatory = $false)]
    [string] $DataDirectory = '',

    [Parameter(Mandatory = $false)]
    [string] $Reference = (Join-Path $PSScriptRoot '../../tools-output/reference/fh2_reference.exe'),

    [Parameter(Mandatory = $false)]
    [string] $Probe = (Join-Path $PSScriptRoot '../../tools/FHeroes2.AssetProbe/bin/Debug/net10.0/FHeroes2.AssetProbe.exe'),

    [Parameter(Mandatory = $false)]
    [string] $WorkDirectory = (Join-Path $PSScriptRoot '../../tools-output/menu-compare')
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

    # Same development fallback as FHeroes2.Assets.AssetLocator.
    $candidates += 'F:/game/fh2'

    foreach ($candidate in $candidates) {
        foreach ($file in @((Join-Path $candidate 'Heroes2.agg'), (Join-Path $candidate 'Data\Heroes2.agg'))) {
            if (Test-Path -LiteralPath $file) {
                return (Get-Item -LiteralPath $file).FullName
            }
        }
    }

    throw "Heroes2.agg was not found. Pass -DataDirectory or set the FHEROES2_DATA environment variable."
}

function Get-FileDigest {
    param([string] $Path)

    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash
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
$probeFile = Join-Path $WorkDirectory 'probe/01-menu.bmp'

foreach ($directory in @($referenceDirectory, (Split-Path $probeFile -Parent))) {
    if (Test-Path -LiteralPath $directory) {
        Remove-Item -LiteralPath $directory -Recurse -Force
    }

    New-Item -ItemType Directory -Force -Path $directory | Out-Null
}

Write-Host "Archive: $archive"
Write-Host 'Drawing the main menu with the reference engine ...'
$referenceOutput = & $Reference menu $archive $referenceDirectory 2>&1
if ($LASTEXITCODE -ne 0) {
    throw "The reference exporter failed: $(@($referenceOutput)[-1])"
}

Write-Host 'Drawing the main menu with the C# port ...'
$probeOutput = & $Probe menu $archive $probeFile 2>&1
if ($LASTEXITCODE -ne 0) {
    throw "The asset probe failed: $(@($probeOutput)[-1])"
}

$referenceFile = Join-Path $referenceDirectory '01-menu.bmp'
if (-not (Test-Path -LiteralPath $referenceFile)) {
    throw "The reference exporter wrote no file to '$referenceDirectory'."
}

if (-not (Test-Path -LiteralPath $probeFile)) {
    throw "The asset probe wrote no file to '$probeFile'."
}

if ((Get-FileDigest $referenceFile) -eq (Get-FileDigest $probeFile)) {
    Write-Host 'match 01-menu.bmp'
    Write-Host ''
    Write-Host 'Files: 1 of 1 are byte for byte identical'
    exit 0
}

Write-Host 'DIFF  01-menu.bmp'
Write-Host 'Files: 0 of 1 are byte for byte identical'
exit 1
