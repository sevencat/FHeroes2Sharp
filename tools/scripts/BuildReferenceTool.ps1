<#
.SYNOPSIS
    Builds tools/reference/fh2_reference.cpp against a local fheroes2 checkout.

.DESCRIPTION
    The reference exporter links the engine's own decoding sources (AGG reader, ICN/TIL
    decoders, monochrome cursor decoder and the image save path) so that the C# ports can be
    compared with the original implementation instead of with a second C# encoder.

    Only a C++ compiler, SDL2 (headers and import library) and zlib are required; the game
    itself is not built. The produced executable is written to tools-output/reference, which is
    ignored by git.

    Two toolchains are supported:

      - MSVC (default): Visual Studio 2022/2026 with the C++ workload. The compiler, the MSVC
        headers and libraries and the Windows SDK are located by probing the standard install
        paths; vcvars64.bat is deliberately NOT invoked (it calls reg.exe, which some sandboxed
        shells block). The SDL2 development files are read from -Sdl2Root or from the local
        unpacking at tools-output/sdl2-devel; zlib from -ZlibRoot or tools-output/zlib.
      - MSYS2 UCRT64 g++: pass -MsysRoot.

.EXAMPLE
    pwsh tools/scripts/BuildReferenceTool.ps1

.EXAMPLE
    pwsh tools/scripts/BuildReferenceTool.ps1 -MsysRoot C:\msys64\ucrt64

.EXAMPLE
    pwsh tools/scripts/BuildReferenceTool.ps1 -Sdl2Root C:\deps\SDL2-2.30.9 -ZlibRoot C:\deps\zlib-1.3.1
#>
param(
    [Parameter(Mandatory = $false)]
    [string] $Fheroes2Source = '',

    [Parameter(Mandatory = $false)]
    [string] $MsysRoot = '',

    [Parameter(Mandatory = $false)]
    [string] $Sdl2Root = '',

    [Parameter(Mandatory = $false)]
    [string] $ZlibRoot = '',

    [Parameter(Mandatory = $false)]
    [string] $Output = (Join-Path $PSScriptRoot '../../tools-output/reference/fh2_reference.exe'),

    # Build only the standalone MP2 reader (fh2_mp2_dump.exe) and skip the reference exporter.
    [Parameter(Mandatory = $false)]
    [switch] $Mp2DumpOnly
)

$ErrorActionPreference = 'Stop'

# The fheroes2 checkout lives in ref/fheroes2-<version> next to the repository root.
$repositoryRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))

if (-not $Fheroes2Source) {
    $Fheroes2Source = Join-Path $repositoryRoot 'ref/fheroes2-1.1.19'
}

if (-not (Test-Path -LiteralPath (Join-Path $Fheroes2Source 'src/engine/image_tool.cpp'))) {
    throw "The fheroes2 source tree '$Fheroes2Source' does not contain src/engine/image_tool.cpp. Pass -Fheroes2Source."
}

$source = Join-Path $PSScriptRoot '../reference/fh2_reference.cpp'
if (-not (Test-Path -LiteralPath $source)) {
    throw "The reference exporter source '$source' does not exist."
}

# Everything the reference exporter touches. Deliberately a short list: pulling in the game
# sources would drag the UI, the audio stack and the resource system into a decoding test.
$engineSources = @(
    'src/engine/agg_file.cpp',
    'src/engine/image.cpp',
    'src/engine/image_color_conversion.cpp',
    'src/engine/image_palette.cpp',
    'src/engine/image_tool.cpp',
    'src/engine/logging.cpp',
    'src/engine/serialize.cpp',
    'src/engine/system.cpp',
    'src/engine/tools.cpp',
    'src/engine/zzlib.cpp'
) | ForEach-Object { Join-Path $Fheroes2Source $_ }

# The dialog widgets (text, button fonts, buttons, StandardWindow) are pulled in verbatim from
# fheroes2 and call Assets::getImage(). Only the asset layer is stubbed by tools-reference/fh2_assets_stub.cpp
# (see the note there); these are the UI translation units themselves.
$uiSources = @(
    'src/fheroes2/gui/ui_font.cpp',
    'src/fheroes2/gui/ui_text.cpp',
    'src/fheroes2/gui/ui_button.cpp',
    'src/fheroes2/gui/ui_window.cpp',
    'src/fheroes2/gui/ui_option_item.cpp',
    'src/fheroes2/gui/ui_scrollbar.cpp'
) | ForEach-Object { Join-Path $Fheroes2Source $_ }
$engineSources += $uiSources
$engineSources += (Join-Path $PSScriptRoot '../reference/fh2_assets_stub.cpp')

# Hotkeys and settings: the real game translation units (game_hotkeys.cpp, settings.cpp) and
# TinyConfig, so that the hotkey file / configuration file handling is compared with the genuine
# code. Engine pieces they call but that are not linked (render engine, cursor, logging, players)
# are stubbed in fh2_probe_engine_stubs.cpp; the key naming helpers are copied from
# localevent.cpp into fh2_hotkey_shim.cpp (see the comment there).
$settingsSources = @(
    'src/fheroes2/game/game_hotkeys.cpp',
    'src/fheroes2/system/settings.cpp',
    'src/fheroes2/maps/maps_fileinfo.cpp',
    'src/fheroes2/maps/mp2_helper.cpp',
    'src/engine/dir.cpp',
    'src/engine/tinyconfig.cpp'
) | ForEach-Object { Join-Path $Fheroes2Source $_ }
$engineSources += $settingsSources
$engineSources += (Join-Path $PSScriptRoot '../reference/fh2_hotkey_shim.cpp')
$engineSources += (Join-Path $PSScriptRoot '../reference/fh2_maps_shim.cpp')
$engineSources += (Join-Path $PSScriptRoot '../reference/fh2_probe_engine_stubs.cpp')

# The scenario selection dialog (dialog_selectscenario.cpp): compiled verbatim so that the
# 'scenario' command draws the panel with the real ScenarioListBox / SelectScenario code. The
# source lives next to the other dialog translation units; its ListBox base is header-only.
$engineSources += (Join-Path $Fheroes2Source 'src/fheroes2/dialog/dialog_selectscenario.cpp')

# The H2D reader (h2d_file.cpp) feeds the generated settings option icons (game_assets.cpp:5202-5266).
# h2d.cpp (the H2DInitializer singleton) is not linked: the probe's asset stub reads the images
# directly through fheroes2::h2d::readImage() of h2d_file.cpp and the same resurrection.h2d path.
$engineSources += (Join-Path $Fheroes2Source 'src/engine/h2d_file.cpp')

# Headers of the game layer that the UI translation units include (game_assets.h, dialog.h,
# settings.h, ...), without compiling the game sources themselves.
$gameIncludeDirectories = @(
    'src/fheroes2/gui',
    'src/fheroes2/game',
    'src/fheroes2/dialog',
    'src/fheroes2/system',
    'src/fheroes2/agg',
    'src/fheroes2/army',
    'src/fheroes2/battle',
    'src/fheroes2/castle',
    'src/fheroes2/heroes',
    'src/fheroes2/kingdom',
    'src/fheroes2/maps',
    'src/fheroes2/monster',
    'src/fheroes2/resource',
    'src/fheroes2/spell',
    'src/fheroes2/ai',
    'src/fheroes2/editor',
    'src/fheroes2/world',
    'src/fheroes2/campaign',
    'src/fheroes2/h2d',
    'src/fheroes2'
) | ForEach-Object { Join-Path $Fheroes2Source $_ }

$missing = $engineSources | Where-Object { -not (Test-Path -LiteralPath $_) }
if ($missing) {
    throw "These reference sources are missing: $($missing -join ', ')"
}

$outputDirectory = Split-Path -Parent $Output
New-Item -ItemType Directory -Force -Path $outputDirectory | Out-Null
$outputDirectory = [System.IO.Path]::GetFullPath($outputDirectory)

function Resolve-Sdl2Root {
    param([string] $Root)

    $candidates = @()
    if ($Root) {
        $candidates += $Root
    }

    $candidates += (Join-Path $PSScriptRoot '../../tools-output/sdl2-devel')

    foreach ($candidate in $candidates) {
        if (-not $candidate) {
            continue
        }

        $candidate = [System.IO.Path]::GetFullPath($candidate)
        if (Test-Path -LiteralPath (Join-Path $candidate 'include/SDL.h')) {
            return $candidate
        }

        # The VC development archive unpacks into a SDL2-<version> folder.
        $inner = Get-ChildItem -LiteralPath $candidate -Directory -ErrorAction SilentlyContinue | Where-Object { $_.Name -like 'SDL2-*' } | Select-Object -First 1
        if ($inner -and (Test-Path -LiteralPath (Join-Path $inner.FullName 'include/SDL.h'))) {
            return $inner.FullName
        }
    }

    return $null
}

function Resolve-ZlibHeaders {
    param([string] $Root)

    $candidates = @()
    if ($Root) {
        $candidates += $Root
    }

    $candidates += (Join-Path $PSScriptRoot '../../tools-output/zlib')

    foreach ($candidate in $candidates) {
        if (-not $candidate) {
            continue
        }

        $candidate = [System.IO.Path]::GetFullPath($candidate)
        $inner = $candidate
        if (-not (Test-Path -LiteralPath (Join-Path $inner 'zlib.h'))) {
            $found = Get-ChildItem -LiteralPath $candidate -Directory -ErrorAction SilentlyContinue | Where-Object { $_.Name -like 'zlib-*' } | Select-Object -First 1
            if ($found) {
                $inner = $found.FullName
            }
        }

        if (Test-Path -LiteralPath (Join-Path $inner 'zlib.h')) {
            return $inner
        }
    }

    return $null
}

function Find-MsvcInstallation {
    # Locate cl.exe and the SDK by probing the standard Visual Studio install paths. This avoids
    # running vcvars64.bat, which calls reg.exe.
    $roots = @('C:\Program Files\Microsoft Visual Studio', 'C:\Program Files (x86)\Microsoft Visual Studio',
               'D:\Program Files\Microsoft Visual Studio', 'E:\Visual Studio', 'E:\vs2022', 'E:\vs2026')
    foreach ($root in $roots) {
        if (-not (Test-Path -LiteralPath $root)) {
            continue
        }

        $cl = Get-ChildItem -LiteralPath $root -Recurse -Filter cl.exe -File -ErrorAction SilentlyContinue |
            Where-Object { $_.DirectoryName -like '*Hostx64\x64*' } |
            Select-Object -First 1
        if (-not $cl) {
            continue
        }

        $binDirectory = $cl.DirectoryName
        $msvcRoot = Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $binDirectory))
        return [pscustomobject]@{ BinDirectory = $binDirectory; MsvcRoot = $msvcRoot }
    }

    return $null
}

function Find-WindowsSdk {
    $roots = @("${env:ProgramFiles(x86)}\Windows Kits\10", 'E:\Windows Kits\10', 'D:\Windows Kits\10', 'C:\Windows Kits\10')
    foreach ($root in $roots) {
        if (-not (Test-Path -LiteralPath $root)) {
            continue
        }

        $versions = Get-ChildItem -LiteralPath (Join-Path $root 'Include') -Directory -ErrorAction SilentlyContinue |
            Sort-Object Name -Descending
        foreach ($version in $versions) {
            $um = Join-Path $version.FullName 'um'
            $ucrt = Join-Path $version.FullName 'ucrt'
            if ((Test-Path -LiteralPath $um) -and (Test-Path -LiteralPath $ucrt)) {
                $libRoot = Join-Path $root 'Lib'
                return [pscustomobject]@{
                    Version       = $version.Name
                    IncludeRoot   = Join-Path $root 'Include'
                    IncludeUm     = $um
                    IncludeUcrt   = $ucrt
                    IncludeShared = Join-Path $version.FullName 'shared'
                    IncludeWinrt  = Join-Path $version.FullName 'winrt'
                    LibUm         = Join-Path (Join-Path $libRoot $version.Name) 'um\x64'
                    LibUcrt       = Join-Path (Join-Path $libRoot $version.Name) 'ucrt\x64'
                    BinRoot       = Join-Path $root 'bin'
                }
            }
        }
    }

    return $null
}

$msysCompiler = if ($MsysRoot) { Join-Path $MsysRoot 'bin/g++.exe' } else { $null }

if ($msysCompiler -and (Test-Path -LiteralPath $msysCompiler)) {
    # --- MSYS2 UCRT64 g++ path -----------------------------------------------------------
    $env:PATH = (Join-Path $MsysRoot 'bin') + ';' + $env:PATH

    $compilerArguments = @(
        '-std=c++17'
        '-O2'
        '-DNDEBUG'
        '-DSDL_MAIN_HANDLED'
        '-DFH2_REFERENCE_PROBE'
        "-I$(Join-Path $Fheroes2Source 'src/engine')"
        "-I$(Join-Path $Fheroes2Source 'src')"
        "-I$(Join-Path $PSScriptRoot '../reference')"
        "-I$(Join-Path $MsysRoot 'include/SDL2')"
        $source
    ) + ($gameIncludeDirectories | ForEach-Object { "-I$_" }) + $engineSources + @(
        '-lmingw32'
        '-lSDL2'
        '-lz'
        '-static-libgcc'
        '-static-libstdc++'
        '-o'
        $Output
    )

    Write-Host "Compiling $([System.IO.Path]::GetFileName($source)) with $msysCompiler ..."
    & $msysCompiler @compilerArguments
    if ($LASTEXITCODE -ne 0) {
        throw "The C++ compiler failed with exit code $LASTEXITCODE."
    }

    Write-Host "Reference exporter written to '$Output'."

    foreach ($runtime in @('SDL2.dll', 'SDL3.dll')) {
        $runtimePath = Join-Path $MsysRoot "bin/$runtime"
        if (Test-Path -LiteralPath $runtimePath) {
            Copy-Item -LiteralPath $runtimePath -Destination $outputDirectory -Force
        }
    }

    exit 0
}

# --- MSVC path -----------------------------------------------------------------------------
$msvc = Find-MsvcInstallation
if (-not $msvc) {
    throw 'No Visual Studio C++ toolchain was found. Pass -MsysRoot for MSYS2 or install the MSVC build tools.'
}

$sdk = Find-WindowsSdk
if (-not $sdk) {
    throw 'No Windows SDK was found. Install the Windows 10/11 SDK.'
}

$resolvedSdl2 = Resolve-Sdl2Root $Sdl2Root
if (-not $resolvedSdl2) {
    throw 'SDL2 development files were not found. Unpack SDL2-devel into tools-output/sdl2-devel or pass -Sdl2Root.'
}

$resolvedZlib = Resolve-ZlibHeaders $ZlibRoot
if (-not $resolvedZlib) {
    throw 'zlib headers were not found. Unpack the zlib source into tools-output/zlib or pass -ZlibRoot.'
}

$buildDirectory = Join-Path $outputDirectory 'build'
New-Item -ItemType Directory -Force -Path $buildDirectory | Out-Null

# The zlib sources are compiled alongside the exporter: only the decompression path is used but
# the whole small library keeps the build simple and avoids a binary dependency.
$zlibSources = Get-ChildItem -LiteralPath $resolvedZlib -Filter *.c -File |
    Where-Object { $_.Name -notin @('example.c', 'minigzip.c', 'gzlib.c', 'gzread.c', 'gzwrite.c', 'gzclose.c') } |
    ForEach-Object { $_.FullName }

$responseFile = Join-Path $buildDirectory 'fh2_reference.rsp'
$arguments = @(
    '/nologo'
    '/std:c++17'
    '/EHsc'
    '/O2'
    '/MT'
    '/DNDEBUG'
    '/DSDL_MAIN_HANDLED'
    '/DFH2_REFERENCE_PROBE'
    '/W3'
    '/utf-8'
    "/I$(Join-Path $Fheroes2Source 'src/engine')"
    "/I$(Join-Path $Fheroes2Source 'src')"
    "/I$(Join-Path $PSScriptRoot '../reference')"
    "/I$(Join-Path $resolvedSdl2 'include')"
    "/I$resolvedZlib"
    "/Fo$buildDirectory\\"
    "/Fe$Output"
    "`"$source`""
) + ($gameIncludeDirectories | ForEach-Object { "/I$_" }) + ($engineSources | ForEach-Object { "`"$_`"" }) + ($zlibSources | ForEach-Object { "`"$_`"" }) + @(
    "`"$(Join-Path $resolvedSdl2 'lib\x64\SDL2.lib')`""
)

Set-Content -LiteralPath $responseFile -Value $arguments -Encoding ASCII

$env:PATH = $msvc.BinDirectory + ';' + $env:PATH
$env:INCLUDE = @(
    (Join-Path $msvc.MsvcRoot 'include')
    (Join-Path $sdk.IncludeRoot "$($sdk.Version)\cppwinrt")
    $sdk.IncludeShared
    $sdk.IncludeUm
    $sdk.IncludeUcrt
    $sdk.IncludeWinrt
) -join ';'
$env:LIB = @(
    (Join-Path $msvc.MsvcRoot 'lib\x64')
    $sdk.LibUm
    $sdk.LibUcrt
) -join ';'

if (-not $Mp2DumpOnly) {
    Write-Host "Compiling $([System.IO.Path]::GetFileName($source)) with $($msvc.BinDirectory)\cl.exe ..."
    & (Join-Path $msvc.BinDirectory 'cl.exe') "@$responseFile"
    if ($LASTEXITCODE -ne 0) {
        throw "The C++ compiler failed with exit code $LASTEXITCODE."
    }

    Write-Host "Reference exporter written to '$Output'."
}

# The exporter links SDL2.dll from the reference runtime; copy it next to the executable.
$runtimePath = Join-Path $resolvedSdl2 'lib\x64\SDL2.dll'
if (Test-Path -LiteralPath $runtimePath) {
    Copy-Item -LiteralPath $runtimePath -Destination $outputDirectory -Force
}

# The standalone MP2 reader (tools/reference/fh2_mp2_dump.cpp): reads a map file with the real
# maps_fileinfo.cpp / mp2_helper.cpp and prints the parsed sections. It links only those game
# sources plus the probe shims; no SDL2 is needed. Build failures are reported but do not fail
# the reference exporter build.
# The new game flow comparison tool (tools/reference/fh2_newgame_dump.cpp): prints the rating
# table, the player controls per human player count and the step-4-player offsets. It links the
# same game sources as the MP2 reader, with the Players glue provided by the probe stubs.
function Build-NewGameDump {
    $ngOutput = Join-Path $outputDirectory 'fh2_newgame_dump.exe'
    $ngBuildDirectory = Join-Path $buildDirectory 'newgame'
    New-Item -ItemType Directory -Force -Path $ngBuildDirectory | Out-Null
    $ngResponse = Join-Path $ngBuildDirectory 'fh2_newgame_dump.rsp'
    $ngArguments = @(
        '/nologo'
        '/std:c++17'
        '/EHsc'
        '/O2'
        '/MT'
        '/DNDEBUG'
        '/W3'
        '/utf-8'
        "/I$(Join-Path $Fheroes2Source 'src/engine')"
        "/I$(Join-Path $Fheroes2Source 'src')"
        "/I$(Join-Path $PSScriptRoot '../reference')"
        "/I$(Join-Path $resolvedSdl2 'include')"
        "/I$resolvedZlib"
        "/Fo$ngBuildDirectory\\"
        "/Fe$ngOutput"
        "`"$(Join-Path $PSScriptRoot '../reference/fh2_newgame_dump.cpp')`""
    ) + ($gameIncludeDirectories | ForEach-Object { "/I$_" }) + ($engineSources | ForEach-Object { "`"$_`"" }) + ($zlibSources | ForEach-Object { "`"$_`"" }) + @(
        "`"$(Join-Path $resolvedSdl2 'lib\x64\SDL2.lib')`""
    )
    Set-Content -LiteralPath $ngResponse -Value $ngArguments -Encoding ASCII
    & (Join-Path $msvc.BinDirectory 'cl.exe') "@$ngResponse"
    if ($LASTEXITCODE -eq 0) {
        Write-Host "New game flow reader written to '$ngOutput'."
    }
    else {
        Write-Warning "The new game flow reader (fh2_newgame_dump.exe) failed to build."
    }
}

function Build-Mp2Dump {
    $mp2Output = Join-Path $outputDirectory 'fh2_mp2_dump.exe'
    $mp2BuildDirectory = Join-Path $buildDirectory 'mp2'
    New-Item -ItemType Directory -Force -Path $mp2BuildDirectory | Out-Null
    $mp2Response = Join-Path $mp2BuildDirectory 'fh2_mp2_dump.rsp'
    $mp2Arguments = @(
        '/nologo'
        '/std:c++17'
        '/EHsc'
        '/O2'
        '/MT'
        '/DNDEBUG'
        '/W3'
        '/utf-8'
        "/I$(Join-Path $Fheroes2Source 'src/engine')"
        "/I$(Join-Path $Fheroes2Source 'src')"
        "/I$(Join-Path $PSScriptRoot '../reference')"
        "/I$(Join-Path $resolvedSdl2 'include')"
        "/I$resolvedZlib"
        "/Fo$mp2BuildDirectory\\"
        "/Fe$mp2Output"
        "`"$(Join-Path $PSScriptRoot '../reference/fh2_mp2_dump.cpp')`""
    ) + ($gameIncludeDirectories | ForEach-Object { "/I$_" }) + ($engineSources | ForEach-Object { "`"$_`"" }) + ($zlibSources | ForEach-Object { "`"$_`"" }) + @(
        "`"$(Join-Path $resolvedSdl2 'lib\x64\SDL2.lib')`""
    )
    Set-Content -LiteralPath $mp2Response -Value $mp2Arguments -Encoding ASCII
    & (Join-Path $msvc.BinDirectory 'cl.exe') "@$mp2Response"
    if ($LASTEXITCODE -eq 0) {
        Write-Host "MP2 reader written to '$mp2Output'."
    }
    else {
        Write-Warning "The MP2 reader (fh2_mp2_dump.exe) failed to build."
    }
}

# The world map loader summary (tools/reference/fh2_world_dump.cpp): reads a map with the real
# mp2_helper.cpp and the Maps::Tile stubs of the probe and prints the object / UID statistics
# of World::LoadMapMP2 (world_loadmap.cpp:141-709). Like the other dump readers it links the
# same sources as the reference exporter without SDL2 main.
function Build-WorldDump {
    $worldOutput = Join-Path $outputDirectory 'fh2_world_dump.exe'
    $worldBuildDirectory = Join-Path $buildDirectory 'world'
    New-Item -ItemType Directory -Force -Path $worldBuildDirectory | Out-Null
    $worldResponse = Join-Path $worldBuildDirectory 'fh2_world_dump.rsp'
    $worldArguments = @(
        '/nologo'
        '/std:c++17'
        '/EHsc'
        '/O2'
        '/MT'
        '/DNDEBUG'
        '/W3'
        '/utf-8'
        "/I$(Join-Path $Fheroes2Source 'src/engine')"
        "/I$(Join-Path $Fheroes2Source 'src')"
        "/I$(Join-Path $PSScriptRoot '../reference')"
        "/I$(Join-Path $resolvedSdl2 'include')"
        "/I$resolvedZlib"
        "/Fo$worldBuildDirectory\\"
        "/Fe$worldOutput"
        "`"$(Join-Path $PSScriptRoot '../reference/fh2_world_dump.cpp')`""
    ) + ($gameIncludeDirectories | ForEach-Object { "/I$_" }) + ($engineSources | ForEach-Object { "`"$_`"" }) + ($zlibSources | ForEach-Object { "`"$_`"" }) + @(
        "`"$(Join-Path $resolvedSdl2 'lib\x64\SDL2.lib')`""
    )
    Set-Content -LiteralPath $worldResponse -Value $worldArguments -Encoding ASCII
    & (Join-Path $msvc.BinDirectory 'cl.exe') "@$worldResponse"
    if ($LASTEXITCODE -eq 0) {
        Write-Host "World loader summary written to '$worldOutput'."
    }
    else {
        Write-Warning "The world loader summary (fh2_world_dump.exe) failed to build."
    }
}

function Build-ObjectInfoDump {
    $objectInfoOutput = Join-Path $outputDirectory 'fh2_object_info_dump.exe'
    $objectInfoBuildDirectory = Join-Path $buildDirectory 'objectinfo'
    New-Item -ItemType Directory -Force -Path $objectInfoBuildDirectory | Out-Null
    $objectInfoResponse = Join-Path $objectInfoBuildDirectory 'fh2_object_info_dump.rsp'
    $objectInfoSource = Join-Path (Join-Path $Fheroes2Source 'src/fheroes2/maps') 'map_object_info.cpp'
    $objectInfoArguments = @(
        '/nologo'
        '/std:c++17'
        '/EHsc'
        '/O2'
        '/MT'
        '/DNDEBUG'
        '/W3'
        '/utf-8'
        "/I$(Join-Path $Fheroes2Source 'src/engine')"
        "/I$(Join-Path $Fheroes2Source 'src')"
        "/I$(Join-Path $PSScriptRoot '../reference')"
        "/I$(Join-Path $resolvedSdl2 'include')"
        "/I$resolvedZlib"
        "/Fo$objectInfoBuildDirectory\\"
        "/Fe$objectInfoOutput"
        "`"$(Join-Path $PSScriptRoot '../reference/fh2_object_info_dump.cpp')`""
        "`"$(Join-Path $PSScriptRoot '../reference/fh2_object_info_shim.cpp')`""
        "`"$objectInfoSource`""
    ) + ($gameIncludeDirectories | ForEach-Object { "/I$_" }) + ($engineSources | ForEach-Object { "`"$_`"" }) + ($zlibSources | ForEach-Object { "`"$_`"" }) + @(
        "`"$(Join-Path $resolvedSdl2 'lib\x64\SDL2.lib')`""
    )
    Set-Content -LiteralPath $objectInfoResponse -Value $objectInfoArguments -Encoding ASCII
    & (Join-Path $msvc.BinDirectory 'cl.exe') "@$objectInfoResponse"
    if ($LASTEXITCODE -eq 0) {
        Write-Host "Object catalog dump written to '$objectInfoOutput'."
    }
    else {
        Write-Warning "The object catalog dump (fh2_object_info_dump.exe) failed to build."
    }
}

function Build-MonsterInfoDump {
    $monsterInfoOutput = Join-Path $outputDirectory 'fh2_monster_info_dump.exe'
    $monsterInfoBuildDirectory = Join-Path $buildDirectory 'monsterinfo'
    New-Item -ItemType Directory -Force -Path $monsterInfoBuildDirectory | Out-Null
    $monsterInfoResponse = Join-Path $monsterInfoBuildDirectory 'fh2_monster_info_dump.rsp'
    $monsterInfoSource = Join-Path (Join-Path $Fheroes2Source 'src/fheroes2/monster') 'monster_info.cpp'
    $monsterInfoArguments = @(
        '/nologo'
        '/std:c++17'
        '/EHsc'
        '/O2'
        '/MT'
        '/DNDEBUG'
        '/W3'
        '/utf-8'
        "/I$(Join-Path $Fheroes2Source 'src/engine')"
        "/I$(Join-Path $Fheroes2Source 'src')"
        "/I$(Join-Path $PSScriptRoot '../reference')"
        "/Fo$monsterInfoBuildDirectory\\"
        "/Fe$monsterInfoOutput"
        "`"$(Join-Path $PSScriptRoot '../reference/fh2_monster_info_dump.cpp')`""
        "`"$(Join-Path $PSScriptRoot '../reference/fh2_monster_info_shim.cpp')`""
        "`"$monsterInfoSource`""
    ) + ($gameIncludeDirectories | ForEach-Object { "/I$_" })
    Set-Content -LiteralPath $monsterInfoResponse -Value $monsterInfoArguments -Encoding ASCII
    & (Join-Path $msvc.BinDirectory 'cl.exe') "@$monsterInfoResponse"
    if ($LASTEXITCODE -eq 0) {
        Write-Host "Monster info dump written to '$monsterInfoOutput'."
    }
    else {
        Write-Warning "The monster info dump (fh2_monster_info_dump.exe) failed to build."
    }
}

Build-Mp2Dump
Build-NewGameDump
Build-WorldDump
Build-ObjectInfoDump
Build-MonsterInfoDump
