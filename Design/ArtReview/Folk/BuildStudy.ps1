# Only for a disposable copy of RimWorld in Tests/Profile. Never load in a real save.
param([Parameter(Mandatory)][string]$GameDir,
      [string]$WorkshopDir='D:\Steam\steamapps\workshop\content\294100')
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../../../Tests/Profile").Path
$GameDir=(Resolve-Path $GameDir).Path
if(!$GameDir.StartsWith("$root\",[StringComparison]::OrdinalIgnoreCase)){throw 'Use a disposable game copy in Tests/Profile.'}
$out="$GameDir/Mods/FolkStudy"
New-Item -Type Directory -Force "$out/About","$out/Assemblies" ,"$out/Patches","$out/Defs","$out/FA/Defs"|Out-Null
'<ModMetaData><name>Folk Study</name><author>Local</author><packageId>local.folk</packageId><supportedVersions><li>1.7</li></supportedVersions></ModMetaData>'|Set-Content "$out/About/About.xml"
'<loadFolders><v1.7><li>/</li><li IfModActive="Nals.FacialAnimation">FA</li></v1.7></loadFolders>' | Set-Content "$out/LoadFolders.xml"
Copy-Item "$PSScriptRoot/Heads.xml" "$out/Defs"
Copy-Item "$PSScriptRoot/Animation.xml" "$out/FA/Defs"
Copy-Item "$PSScriptRoot/StaticEyes.xml" "$out/Patches"
Copy-Item "$PSScriptRoot/Attachments.xml" "$out/Patches"
# Refresh the isolated copy's ancestry definitions before testing newly generated pawns.
foreach($file in 'RimRealms_Ancestors.xml','RimRealms_Metabolism.xml'){
    Copy-Item "$PSScriptRoot/../../../Biotech/Ancestries/Defs/$file" "$GameDir/Mods/RimRealms/Biotech/Ancestries/Defs/"
}
& "$PSScriptRoot/Draw.ps1" -Destination $out
& "$PSScriptRoot/ForgeDefs.ps1" -Destination $out
$sdk=(dotnet --list-sdks|Select-Object -Last 1)
$null=$sdk -match '^(\S+) \[(.+)\]'
$csc=Join-Path $Matches[2] "$($Matches[1])/Roslyn/bincore/csc.dll"
$refs=foreach($name in 'System.Private.CoreLib','System.Runtime','System.Collections','System.Linq','System.Threading','System.Collections.Concurrent','System.ObjectModel','netstandard','UnityStubs','Assembly-CSharp','System.Runtime.Extensions','System.Memory','System.Private.Uri','System.Text.RegularExpressions','System.Reflection.Primitives','System.Reflection.Emit.ILGeneration'){"/reference:$GameDir/$name.dll"}
$refs+="/reference:$WorkshopDir/2009463077/1.7/Assemblies/0Harmony.dll"
 dotnet $csc /noconfig /nostdlib /langversion:latest /target:library /nologo "/out:$out/Assemblies/FolkStudy.dll" @refs "$PSScriptRoot/../StudyEyeFit.cs" "$PSScriptRoot/Probe.cs" "$PSScriptRoot/Appearance.cs" "$PSScriptRoot/Forge.cs"
if($LASTEXITCODE){throw "compile" }
