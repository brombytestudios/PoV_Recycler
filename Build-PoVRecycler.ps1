<#
.SYNOPSIS
Baut das Plugin "PoV Recycler" nach Tools\PoVRecycler\dist\Senfdeckel-PoVRecycler\.

.DESCRIPTION
- Kompiliert mit dem in Windows enthaltenen csc.exe (.NET Framework 4, C# 5), wie die anderen eigenen Plugins.
- Referenzen: BepInEx.dll und 0Harmony.dll aus dem BepInExPack in downloads\ (Version laut Tools\mods.json),
  Valheim- und Unity-Dateien aus server\valheim_server_Data\Managed, Jotunn.dll und SeneaL-API.dll aus server\BepInEx\plugins.
  PoV wird nicht referenziert (Zugriff per Reflection). Dazu model\src\Geometry.cs, DesignKit.cs, DesignA2.cs, Surfaces.cs und MeshBuild.cs (eigenes Modell A2, ab 1.2.0).
- Ergebnis: dist\Senfdeckel-PoVRecycler\PoVRecycler.dll und dist\Senfdeckel-PoVRecycler.sha256.txt.
  Gehoert nach BepInEx\plugins\Senfdeckel-PoVRecycler\ bei allen Spielern und auf dem Server.

.EXAMPLE
.\Tools\PoVRecycler\Build-PoVRecycler.ps1
#>
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$root = Split-Path -Parent (Split-Path -Parent $here)
$src = Join-Path $here 'src'
$out = Join-Path $here 'dist\Senfdeckel-PoVRecycler'

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path $csc)) { throw 'csc.exe (.NET Framework 4) nicht gefunden.' }

$mods = Get-Content (Join-Path $root 'Tools\mods.json') -Raw | ConvertFrom-Json
$bep = $mods.packages | Where-Object { $_.kind -eq 'bepinex' } | Select-Object -First 1
$core = Join-Path $root ("downloads\{0}-{1}-{2}\extracted\BepInExPack_Valheim\BepInEx\core" -f $bep.namespace, $bep.name, $bep.version)
foreach ($n in 'BepInEx.dll', '0Harmony.dll') { if (-not (Test-Path (Join-Path $core $n))) { throw "$n fehlt in $core. Erst Tools\Install-Mods.ps1 -DownloadOnly." } }

$managed = Join-Path $root 'server\valheim_server_Data\Managed'
$gameNames = 'assembly_valheim.dll', 'assembly_utils.dll', 'assembly_guiutils.dll', 'UnityEngine.dll', 'UnityEngine.CoreModule.dll',
             'UnityEngine.UI.dll', 'UnityEngine.UIModule.dll', 'UnityEngine.TextRenderingModule.dll', 'Unity.TextMeshPro.dll',
             'UnityEngine.PhysicsModule.dll', 'UnityEngine.AnimationModule.dll', 'UnityEngine.ParticleSystemModule.dll',
             'UnityEngine.AudioModule.dll', 'SoftReferenceableAssets.dll', 'UnityEngine.AssetBundleModule.dll', 'netstandard.dll'
$gameRefs = $gameNames | ForEach-Object { Join-Path $managed $_ } | Where-Object { Test-Path $_ }
foreach ($n in 'assembly_valheim.dll', 'UnityEngine.CoreModule.dll', 'UnityEngine.UI.dll', 'Unity.TextMeshPro.dll') {
    if (-not ($gameRefs | Where-Object { $_ -like "*\$n" })) { throw "$n fehlt in $managed." }
}
$plugins = Join-Path $root 'server\BepInEx\plugins'
$jotunn = Join-Path $plugins 'ValheimModding-Jotunn\Jotunn.dll'
$seneal = Join-Path $plugins 'seneaL-SeneaL_API\SeneaL-API\SeneaL-API.dll'
foreach ($p in $jotunn, $seneal) { if (-not (Test-Path $p)) { throw "$p fehlt." } }

if (Test-Path $out) { Remove-Item $out -Recurse -Force }
New-Item -ItemType Directory -Force $out | Out-Null

$dll = Join-Path $out 'PoVRecycler.dll'
$refArgs = @(("/r:" + (Join-Path $core 'BepInEx.dll')), ("/r:" + (Join-Path $core '0Harmony.dll')), '/r:System.dll', '/r:System.Core.dll',
             ("/r:" + $jotunn), ("/r:" + $seneal)) + ($gameRefs | ForEach-Object { "/r:$_" })
$files = @(Get-ChildItem $src -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName })
# Modell (A2) teilt sich Geometrie, Texturen und Meshdaten mit der Vorschau in model\src\ (dort auch geprueft)
$files += (Join-Path $here 'model\src\Geometry.cs'), (Join-Path $here 'model\src\DesignKit.cs'), (Join-Path $here 'model\src\DesignA2.cs'),
          (Join-Path $here 'model\src\Surfaces.cs'), (Join-Path $here 'model\src\MeshBuild.cs')
foreach ($f in $files) { if (-not (Test-Path $f)) { throw "$f fehlt." } }
& $csc /nologo /target:library /platform:anycpu /optimize+ /codepage:65001 /warnaserror+ ("/out:" + $dll) @refArgs @files
if ($LASTEXITCODE -ne 0) { throw 'Kompilieren fehlgeschlagen.' }

$lines = foreach ($f in Get-ChildItem $out -File) { '{0}  {1}  {2} Byte' -f (Get-FileHash $f.FullName -Algorithm SHA256).Hash, $f.Name, $f.Length }
$lines | Set-Content (Join-Path $here 'dist\Senfdeckel-PoVRecycler.sha256.txt') -Encoding ASCII
$lines | ForEach-Object { Write-Host $_ }
Write-Host "Gebaut: $out (gegen BepInEx aus $($bep.name) $($bep.version), Jotunn und SeneaL API aus server\, Valheim aus server\)"
