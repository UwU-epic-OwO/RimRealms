# Only for a disposable copy of RimWorld in Tests/Profile. Never load in a real save.
param([Parameter(Mandatory)][string]$GameDir,
      [string]$WorkshopDir='D:\Steam\steamapps\workshop\content\294100')
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../../../Tests/Profile").Path
$GameDir=(Resolve-Path $GameDir).Path
if(!$GameDir.StartsWith("$root\",[StringComparison]::OrdinalIgnoreCase)){throw 'Use a disposable game copy in Tests/Profile.'}
$out="$GameDir/Mods/FolkStudy"
New-Item -Type Directory -Force "$out/About","$out/Assemblies" ,"$out/Patches"|Out-Null
'<ModMetaData><name>Folk Study</name><author>Local</author><packageId>local.folk</packageId><supportedVersions><li>1.7</li></supportedVersions></ModMetaData>'|Set-Content "$out/About/About.xml"
Copy-Item "$PSScriptRoot/Attachments.xml" "$out/Patches"
& "$PSScriptRoot/Draw.ps1" -Destination $out
$sdk=(dotnet --list-sdks|Select-Object -Last 1)
$null=$sdk -match '^(\S+) \[(.+)\]'
$csc=Join-Path $Matches[2] "$($Matches[1])/Roslyn/bincore/csc.dll"
$refs=foreach($name in 'System.Private.CoreLib','System.Runtime','System.Collections','System.Linq','System.Threading','System.Collections.Concurrent','System.ObjectModel','netstandard','UnityStubs','Assembly-CSharp','System.Runtime.Extensions','System.Memory','System.Private.Uri','System.Text.RegularExpressions','System.Reflection.Primitives','System.Reflection.Emit.ILGeneration'){"/reference:$GameDir/$name.dll"}
$refs+="/reference:$WorkshopDir/2009463077/1.7/Assemblies/0Harmony.dll"
 dotnet $csc /noconfig /nostdlib /langversion:latest /target:library /nologo "/out:$out/Assemblies/FolkStudy.dll" @refs "$PSScriptRoot/Probe.cs"
if($LASTEXITCODE){throw "compile" }
