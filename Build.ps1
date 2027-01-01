param([string]$GameDir='D:\Steam\steamapps\common\RimWorld', [switch]$Smoke, [switch]$Benchmark, [string]$WorkshopDir='D:\Steam\steamapps\workshop\content\294100')
$ErrorActionPreference='Stop'
# Compile against the exact runtime shipped with the game, including Waylith's Unity types.
$sdk = (dotnet --list-sdks | Select-Object -Last 1)
if ($sdk -notmatch '^(\S+) \[(.+)\]') { throw 'Install a .NET SDK (8 or newer).' }
$csc = Join-Path $Matches[2] "$($Matches[1])\Roslyn\bincore\csc.dll"
$refs = foreach($name in 'System.Private.CoreLib','System.Runtime','System.Collections','System.Linq','System.Threading','System.Collections.Concurrent','System.ObjectModel','netstandard','UnityStubs','Assembly-CSharp','System.Runtime.Extensions','System.Memory','System.Private.Uri','System.Text.RegularExpressions','System.Reflection.Primitives','System.Reflection.Emit.ILGeneration') {
    $dll = Join-Path $GameDir "$name.dll"
    if(Test-Path -LiteralPath $dll){ "/reference:$dll" }
}
if ($Benchmark) {
    if ($Smoke) { throw 'Build the isolated benchmark and the gameplay probes separately.' }
    $lab = Join-Path $PSScriptRoot 'Tests/Profile/ColonyLab'
    New-Item -ItemType Directory -Force -Path "$lab/Assemblies","$lab/About" | Out-Null
    Copy-Item (Join-Path $PSScriptRoot 'Tests/ColonyLab.xml') "$lab/About/About.xml" -Force
    dotnet $csc /noconfig /nostdlib /langversion:latest /target:library /optimize+ /deterministic /nologo "/out:$lab/Assemblies/ColonyLab.dll" @refs (Join-Path $PSScriptRoot 'Tests/ColonyBenchmark.cs')
    if ($LASTEXITCODE) { throw 'ColonyLab compilation failed' }
    return
}
foreach($dependency in '2009463077\1.7\Assemblies\0Harmony.dll'){
    $dll=Join-Path $WorkshopDir $dependency
    if(!(Test-Path -LiteralPath $dll)){throw "Missing dependency $dll. Check -WorkshopDir."}
    $refs += "/reference:$dll"
}
$dest = Join-Path $PSScriptRoot 'Assemblies'
New-Item -ItemType Directory -Force -Path $dest | Out-Null
# Keep partial-class field initialization order independent of folder layout.
$src = (Get-ChildItem (Join-Path $PSScriptRoot 'Source') -Recurse -Filter *.cs | Sort-Object Name).FullName
if ($Smoke) {
    $src += Join-Path $PSScriptRoot 'Tests\GuildFirefight.cs'
    $src += Join-Path $PSScriptRoot 'Tests\GuildChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\GuildEncounterChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\GuildContractChecks.cs'
    foreach($probe in 'GuildErrandChecks','GuildReliefChecks','GuildLootChecks','GuildRepeatChecks'){
        $src += Join-Path $PSScriptRoot "Tests\$probe.cs"
    }
    $src += Join-Path $PSScriptRoot 'Tests\GuildArchiveChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\GuildSignalChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\GuildCryptChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\GuildEnchantChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\GuildWeaponChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\GuildArmorChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\AdventureChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\GuideChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\GoodberryChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\FrontierChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\ForceChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\MonsterTrials.cs'
    $src += Join-Path $PSScriptRoot 'Tests\ReleasePlayChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\PyramidChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\RaidTrial.cs'
    $src += Join-Path $PSScriptRoot 'Tests\StrikeChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\FolkPortraitChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\FolkChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\CombatBrainChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\FeatBrowserChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\FeatureTooltipChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\ExpeditionChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\DelegateChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\IndustryChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\IsekaiChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\ServantSleepChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\TrainingDummyChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\PsychicChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\TinyHutChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\BuildPlanChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\TrainingPreviewChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\StatusAVChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\ConditionAVChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\DefenseAVChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\FocusTransferChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\RaidMagicChecks.cs'
    foreach($probe in 'LiveReview','ColonyAVChecks','AdventureAVChecks','ArcanaAVChecks','CornerKpv','CrowdedScene','VanillaBox'){
        $src += Join-Path $PSScriptRoot ('Tests\'+$probe+'.cs')
    }
    $src += Join-Path $PSScriptRoot 'Tests\MageFight.cs'
    $src += Join-Path $PSScriptRoot 'Tests\GameProbe.cs'
    $src += Join-Path $PSScriptRoot 'Tests\HealthLayoutChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\AreaPilot.cs'
    $src += Join-Path $PSScriptRoot 'Tests\MeteorChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\PassageChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\MartialAVChecks.cs'
    $src += (Get-ChildItem (Join-Path $PSScriptRoot 'Tests') -Filter '*GeometryChecks.cs').FullName
    $src += Join-Path $PSScriptRoot 'Tests\GeometryPersistence.cs'
    $src += Join-Path $PSScriptRoot 'Tests\GeometryPerformance.cs'
    $src += Join-Path $PSScriptRoot 'Tests\SpellInventory.cs'
    $src += Join-Path $PSScriptRoot 'Tests\SpellCardChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\SpellImpactChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\SpellArtChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\SpellInterfaceChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\PowerChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\AllPaths.cs'
    $src += Join-Path $PSScriptRoot 'Tests\CombatChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\SpellGroundChecks.cs'
    foreach($probe in 'CriticalChecks','BarkskinChecks','VengeanceChecks','RogueFinishChecks','MartialFinishChecks','CasterFinishChecks','IllnessChecks','CEHazardEdges','HazardChecks','LanceChecks','LuckChecks','GuardChecks','MonkDefenseChecks','NatureDefenseChecks','DefenseChecks','ExtendedArmorChecks','RaidPerfChecks','SoulPersistence','TravelPersistence','ColonySoak','ColonyYears','CEFirefight','CEFollowChecks','RecruitPersistence','RecruitAutosave','SoulAutosave','AppearanceChecks','AppearanceGallery','MeleeAppearanceChecks','CombatExtendedChecks','PersistenceChecks','RegrowthChecks','TrickChecks','BestiaryChecks','BestiarySiteChecks','BestiaryCaravanChecks','BestiaryPowerChecks','PartyFight','AdventurerSpellChecks','AdventurerTacticsChecks','AdventurerBuildChecks','AdventurerChecks','TypeFinishChecks','CreatureFinishChecks','HostileActionChecks','SteedChecks','CaravanRideChecks','FaithfulChecks','RideFight','RideEdges','WingFight','BehemothFight','MonsterChecks','AlphaChecks','MenagerieChecks','JoeChecks','JoeRepairChecks','JoeReturnChecks','LineageChecks','HeritageChecks','SkyChecks','RepairChecks','ElementBodyChecks','ConstructBodyChecks','CreatureChecks','CelestialChecks','IllusionChecks','TransmuteChecks','WardChecks','CallChecks','SoulChecks','MindChecks','AnimalSpellChecks','CraftChecks','WishChecks','UtilityChecks','WayChecks','DivinationChecks','StructureChecks','ZoneChecks','StrikeSpellChecks','BoonSpellChecks','ControlSpellChecks','SpellChecks','PrayerChecks','LimbChecks','ReturnChecks','RestorationChecks','GraveChecks','NecroChecks','ServantChecks','FamiliarChecks','FeyChecks','GroundChecks','ApproachChecks','MaterialChecks','CastingChecks','SaveChecks','HandChecks','EarthChecks','TravelChecks','GateChecks','ArrivalChecks','DestinationChecks','CircleChecks','ResistanceChecks','MagicalDamageChecks','PactChecks','MartialMagicChecks','TalentChecks','AutomationChecks','AutoSpellChecks','PassiveChecks','MetaChecks','FormChecks','ProviderFormChecks','AlphaPowerChecks','MenageriePowerChecks','BorrowedChecks','FormSpellChecks','FormCombatChecks','WordChecks','BondChecks','DeveloperChecks','SpiritChecks','BarbarianChecks','InstinctChecks','PathChecks','FeatTriggerChecks','StyleChecks','LandingChecks','CompanionChecks','HookChecks','FrameworkChecks','ConditionChecks','PsiChecks','ScoreChecks','RecoveryFeatChecks','MartialReviewChecks','DivineReviewChecks','ArcaneReviewChecks'){
        $src += Join-Path $PSScriptRoot "Tests\$probe.cs"
    }
    $src += Join-Path $PSScriptRoot 'Tests\FinishChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\TrayChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\MenuAudit.cs'
    $src += Join-Path $PSScriptRoot 'Tests\ExpansionChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\ExpansionCombat.cs'
    $src += Join-Path $PSScriptRoot 'Tests\WeaveChecks.cs'
    $src += Join-Path $PSScriptRoot 'Tests\MartialChecks.cs'
    $dest = Join-Path $PSScriptRoot 'Tests\Probe'
    New-Item -ItemType Directory -Force -Path $dest | Out-Null
}
# RimWorld can start with only the selected language loaded. Include the
# English source phrases needed to resolve dynamically composed RRText labels.
$index = Join-Path ([IO.Path]::GetTempPath()) ("RimRealms-" + [guid]::NewGuid() + ".txt")
try {
    $phrases = foreach($file in Get-ChildItem "$PSScriptRoot/Languages/English/Keyed" -Filter *.xml | Sort-Object Name){
        $data=[xml](Get-Content $file.FullName -Raw -Encoding utf8)
        foreach($entry in $data.LanguageData.ChildNodes){
            if($entry.Name.StartsWith('RRText_')){
                $entry.Name
                $entry.InnerText.Replace("\n","`n").Replace("`r","").Replace("`n","\n")
            }
        }
    }
    [IO.File]::WriteAllLines($index,[string[]]$phrases,[Text.UTF8Encoding]::new($false))
    # The combined gameplay probes exceed Windows' process command-line limit.
    # Keep the exact source order and quote spaces without changing the build paths.
    $response = $index + '.rsp'
    $paths = foreach($path in $src){ '"' + $path + '"' }
    [IO.File]::WriteAllLines($response,[string[]]$paths,[Text.UTF8Encoding]::new($false))
    dotnet $csc /noconfig /nostdlib /langversion:latest /target:library /optimize+ /deterministic /nologo "/out:$dest\RimDND.dll" "/resource:$index,RimRealms.Phrases" @refs "@$response"
    if($LASTEXITCODE){ throw 'RimDND compilation failed' }
} finally {
    if($response -and (Test-Path -LiteralPath $response)){Remove-Item -LiteralPath $response}
    if(Test-Path -LiteralPath $index){Remove-Item -LiteralPath $index}
}
