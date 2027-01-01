<#
.SYNOPSIS
    Compares the C# game settings dialog (dialog_game_settings.cpp) with the reference fheroes2 C++ implementation.

.DESCRIPTION
    'fh2_reference settings' runs the real fheroes2 sources (src/fheroes2/dialog/dialog_game_settings.cpp
    showConfigurationWindow layout, ui_option_item.cpp, ui_window.cpp, ui_button.cpp) and draws the
    configuration window on a STONEBAK tiled 640x480 canvas for the English UI and for the zh_CN
    language value, saving each as an 8 bit indexed BMP: '<work>/reference/settings*.bmp', and the
    option ROI table as '<work>/reference/settings.txt'.
    'FHeroes2.AssetProbe settings' runs the C# port of the same code and writes the same files:
    '<work>/probe/settings*.bmp' and '<work>/probe/settings.txt'. This script compares every file
    byte for byte.

    Both variants render the same untranslated English texts: the reference exporter's Translation
    stub never loads a catalog (fh2_probe_engine_stubs.cpp setLanguage returns false), so the
    zh_CN variant only differs by the language value ("zh_CN" vs ""), which selects the same
    English language name.

    Build the pieces first:
        pwsh tools/scripts/BuildReferenceTool.ps1
        dotnet build tools/FHeroes2.AssetProbe

.EXAMPLE
    pwsh tools/scripts/CompareSettingsWithReference.ps1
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
    [string] $WorkDirectory = (Join-Path $PSScriptRoot '../../tools-output/settings-compare')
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
# The H2D file lives under 'files/data' of the game root, which is either the archive folder
# (Data/Heroes2.agg) or its parent (Heroes2.agg next to files/).
$dataRoot = Split-Path -Parent $archive
$h2dCandidates = @(
    (Join-Path (Split-Path -Parent $dataRoot) 'files\data\resurrection.h2d'),
    (Join-Path $dataRoot 'files\data\resurrection.h2d')
)
$h2d = $h2dCandidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not (Test-Path -LiteralPath $h2d)) {
    throw "'$h2d' does not exist; the graphics option icon needs it."
}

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
Write-Host "H2D:     $h2d"
Write-Host 'Drawing the settings dialog with the reference engine ...'

# The exporter links the MSYS2 runtime, which is only found when its bin folder is on the PATH.
$msysBin = Join-Path $MsysRoot 'bin'
if (Test-Path -LiteralPath $msysBin) {
    $env:PATH = $msysBin + ';' + $env:PATH
}

$referenceOutput = & $Reference settings $archive $referenceDirectory 2>&1
if ($LASTEXITCODE -ne 0) {
    throw "The reference exporter failed: $(@($referenceOutput)[-1])"
}

Write-Host 'Drawing the settings dialog with the C# port ...'
$probeOutput = & $Probe settings $probeDirectory --agg $archive --h2d $h2d 2>&1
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
    Write-Host ("All {0} settings files are byte identical" -f $referenceFiles.Count)
    exit 0
}

Write-Host ("Settings files differ ({0} files, {1} differences):" -f $referenceFiles.Count, $differences.Count)
$differences | Select-Object -First 40 | ForEach-Object { Write-Host "  $_" }
exit 1
