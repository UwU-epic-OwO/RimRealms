param([string]$GameDir='D:\Steam\steamapps\common\RimWorld', [switch]$Smoke)
$ErrorActionPreference='Stop'
# Compile against the exact runtime shipped with the game, including Waylith's Unity types.
$sdk = (dotnet --list-sdks | Select-Object -Last 1)
if ($sdk -notmatch '^(\S+) \[(.+)\]') { throw 'Install a .NET SDK (8 or newer).' }
$csc = Join-Path $Matches[2] "$($Matches[1])\Roslyn\bincore\csc.dll"
$refs = foreach($name in 'System.Private.CoreLib','System.Runtime','System.Collections','System.Linq','System.Threading','System.Collections.Concurrent','System.ObjectModel','netstandard','UnityStubs','Assembly-CSharp','System.Runtime.Extensions','System.Memory','System.Private.Uri') {
    $dll = Join-Path $GameDir "$name.dll"
    if(Test-Path -LiteralPath $dll){ "/reference:$dll" }
}
$dest = Join-Path $PSScriptRoot 'Assemblies'
New-Item -ItemType Directory -Force -Path $dest | Out-Null
$src = (Get-ChildItem (Join-Path $PSScriptRoot 'Source') -Filter *.cs).FullName
if ($Smoke) {
    $src += Join-Path $PSScriptRoot 'Tests\GameProbe.cs'
    $src += Join-Path $PSScriptRoot 'Tests\PowerChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\AllPaths.cs'
    $src += Join-Path $PSScriptRoot 'Tests\CombatChecks.cs'
    foreach($probe in 'SpellChecks','PrayerChecks','LimbChecks','ReturnChecks','RestorationChecks','GraveChecks','NecroChecks','ServantChecks','FamiliarChecks','FeyChecks','GroundChecks','ApproachChecks','MaterialChecks','CastingChecks','SaveChecks','HandChecks','EarthChecks','TravelChecks','GateChecks','ArrivalChecks','DestinationChecks','CircleChecks','ResistanceChecks','PactChecks','MartialMagicChecks','TalentChecks','AutomationChecks','AutoSpellChecks','PassiveChecks','MetaChecks','FormChecks','FormSpellChecks','FormCombatChecks','WordChecks','BondChecks','DeveloperChecks','SpiritChecks','BarbarianChecks','InstinctChecks','PathChecks','FeatTriggerChecks','StyleChecks','LandingChecks','FrameworkChecks','ConditionChecks','PsiChecks','ScoreChecks','RecoveryFeatChecks','MartialReviewChecks','DivineReviewChecks','ArcaneReviewChecks'){
        $src += Join-Path $PSScriptRoot "Tests\$probe.cs"
    }
    $src += Join-Path $PSScriptRoot 'Tests\TrayChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\WeaveChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\MartialChecks.cs'
    $dest = Join-Path $PSScriptRoot 'Tests\Probe'
    New-Item -ItemType Directory -Force -Path $dest | Out-Null
}
dotnet $csc /noconfig /nostdlib /langversion:latest /target:library /optimize+ /deterministic /nologo "/out:$dest\RimDND.dll" @refs @src
if($LASTEXITCODE){ throw 'RimDND compilation failed' }
