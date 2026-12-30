param([Parameter(Mandatory)][string]$GameDir)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../../../Tests/Profile").Path
$GameDir=(Resolve-Path $GameDir).Path
if(!$GameDir.StartsWith("$root\",[StringComparison]::OrdinalIgnoreCase)){throw 'Use a disposable game copy in Tests/Profile.'}
$out="$GameDir/Mods/IconStudy"
New-Item -ItemType Directory -Force "$out/About","$out/Assemblies"|Out-Null
'<ModMetaData><name>Icon Study</name><author>Local</author><packageId>local.icons</packageId><supportedVersions><li>1.7</li></supportedVersions></ModMetaData>'|Set-Content "$out/About/About.xml"
$sdk=(dotnet --list-sdks|Select-Object -Last 1)
$null=$sdk -match '^(\S+) \[(.+)\]'
$csc=Join-Path $Matches[2] "$($Matches[1])/Roslyn/bincore/csc.dll"
$refs=foreach($name in 'System.Private.CoreLib','System.Runtime','System.Collections','System.Linq','System.Threading','System.Collections.Concurrent','System.ObjectModel','netstandard','UnityStubs','Assembly-CSharp','System.Runtime.Extensions','System.Memory','System.Private.Uri','System.Text.RegularExpressions','System.Reflection.Primitives','System.Reflection.Emit.ILGeneration'){"/reference:$GameDir/$name.dll"}
dotnet $csc /noconfig /nostdlib /langversion:latest /target:library /nologo "/out:$out/Assemblies/IconStudy.dll" @refs "$PSScriptRoot/Probe.cs"
if($LASTEXITCODE){throw "compile" }
