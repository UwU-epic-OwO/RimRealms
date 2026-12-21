param([string]$GameDir='D:\Steam\steamapps\common\RimWorld', [string]$WorkshopDir='D:\Steam\steamapps\workshop\content\294100')
$ErrorActionPreference='Stop'
# Compile against the exact runtime shipped with the game, including Waylith's Unity types.
$sdk = (dotnet --list-sdks | Select-Object -Last 1)
if ($sdk -notmatch '^(\S+) \[(.+)\]') { throw 'Install a .NET SDK (8 or newer).' }
$csc = Join-Path $Matches[2] "$($Matches[1])\Roslyn\bincore\csc.dll"
$refs = foreach($name in 'System.Private.CoreLib','System.Runtime','System.Collections','System.Linq','System.Threading','System.Collections.Concurrent','System.ObjectModel','netstandard','UnityStubs','Assembly-CSharp','System.Runtime.Extensions','System.Memory','System.Private.Uri','System.Text.RegularExpressions','System.Reflection.Primitives','System.Reflection.Emit.ILGeneration') {
    $dll = Join-Path $GameDir "$name.dll"
    if(Test-Path -LiteralPath $dll){ "/reference:$dll" }
}
$refs+="/reference:$WorkshopDir\2009463077\1.7\Assemblies\0Harmony.dll"
$out=Join-Path $PSScriptRoot '../../Tests/Profile/UploadHelper'
New-Item -ItemType Directory -Force "$out/About","$out/Assemblies" | Out-Null
dotnet $csc /noconfig /nostdlib /langversion:latest /target:library /optimize+ /deterministic /nologo "/out:$out/Assemblies/RimRealmsLocalPreview.dll" @refs "$PSScriptRoot/Preview.cs"
if($LASTEXITCODE){throw 'Preview helper build failed'}
Copy-Item "$PSScriptRoot/About.xml" "$out/About/About.xml"
Copy-Item "$PSScriptRoot/../../Design/Workshop/RimRealms.gif" "$out/Cover.gif"
