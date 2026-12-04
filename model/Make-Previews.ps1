<#
.SYNOPSIS
Rendert die Entwuerfe fuer ein eigenes Recycler-Modell nach Tools\PoVRecycler\model\preview\.

.DESCRIPTION
Kompiliert alle src\*.cs mit dem Windows-csc (.NET Framework 4, C# 5) und rendert je Entwurf zwei
Ansichten plus eine Uebersicht (_entwuerfe.png). Nur Vorschau: Software-Renderer mit prozeduralen Oberflaechen; im Spiel
kaemen Valheims eigene Materialien (Holz, Eisen, Stein) auf dieselbe Geometrie. Keine fremden Grafiken, keine neue Software.

.EXAMPLE
.\Tools\PoVRecycler\model\Make-Previews.ps1
#>
[CmdletBinding()]
param(
    # a2 = Pruefung und Vorschau des eingebauten Modells (Standard), entwuerfe = die drei Entwuerfe vom 03.12.2026
    [ValidateSet('a2', 'entwuerfe')] [string] $Mode = 'a2'
)
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { throw 'csc.exe (.NET Framework 4) nicht gefunden.' }
$obj = Join-Path $here 'obj'
$out = Join-Path $here 'preview'
New-Item -ItemType Directory -Force $obj, $out | Out-Null
$exe = Join-Path $obj 'Make-Previews.exe'
$srcFiles = @(Get-ChildItem (Join-Path $here 'src') -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName })
& $csc /nologo /target:exe /platform:x64 /optimize+ /codepage:65001 /warnaserror+ ("/out:" + $exe) /r:System.Drawing.dll @srcFiles
if ($LASTEXITCODE -ne 0) { throw 'Kompilieren fehlgeschlagen.' }
& $exe $out $Mode
if ($LASTEXITCODE -eq 3) { Write-Warning 'Huellenpruefung NICHT bestanden (siehe A2_huellenpruefung.txt).' } elseif ($LASTEXITCODE -ne 0) { throw 'Rendern fehlgeschlagen.' }
Get-ChildItem $out -Filter '*.png' | ForEach-Object { '{0}  {1:N0} Byte' -f $_.Name, $_.Length }
