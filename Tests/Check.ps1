param([string]$GameDir='D:\Steam\steamapps\common\RimWorld')
$ErrorActionPreference='Stop'
if([Environment]::Version.Major -lt 10){throw 'Run in PowerShell 7.6 or newer (net10).'}
[void][Reflection.Assembly]::LoadFrom("$GameDir\Assembly-CSharp.dll")
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot\..\Assemblies\RimDND.dll"))
function Assert-RimDnd($condition,[string]$reason) {if(!$condition){throw $reason}}
function Assert-Number([double]$value,[double]$target) {Assert-RimDnd ([Math]::Abs($value-$target) -lt 0.000001) "Expected $target, got $value"}
$sum=0
for ($n=0;$n -lt 5000;$n++) {
    $seed="generation|$n"
    $ordinary=[RimDND.Origins]::Generate($seed,$false)
    $dice=[RimDND.Origins]::Generate($seed,$true)
    Assert-RimDnd (($ordinary -join ',') -eq ([RimDND.Origins]::Roll($seed) -join ',')) 'Legacy generation changed'
    Assert-RimDnd (($dice -join ',') -eq ([RimDND.Origins]::Generate($seed,$true) -join ',')) 'Roll is unstable'
    Assert-RimDnd ($ordinary.Length -eq 6 -and $dice.Length -eq 6) 'Invalid ability count'
    for ($i=0;$i -lt 6;$i++){
        Assert-RimDnd ($ordinary[$i] -ge 8 -and $ordinary[$i] -le 12) 'Ordinary score outside 8–12'
        Assert-RimDnd ($dice[$i] -ge 3 -and $dice[$i] -le 18) 'Dice outside 3–18'
        $sum+=$dice[$i]
    }
}
Assert-RimDnd ([Math]::Abs($sum/30000-12.2446) -lt 0.09) 'Unexpected 4d6 distribution'
Assert-Number ([RimDND.Origins]::BuyTotal([int[]](15,14,13,12,10,8))) 27
Assert-Number ([RimDND.Origins]::BuyTotal([int[]](16,8,8,8,8,8))) -1
Assert-Number ([RimDND.Origins]::BuyTotal([int[]](7,8,8,8,8,8))) -1
$original=[int[]](10,10,11,12,13,14)
Assert-RimDnd ([RimDND.Origins]::Arrangement($original,[int[]](13,10,14,12,10,11))) 'Permutation rejected'
Assert-RimDnd (![RimDND.Origins]::Arrangement($original,[int[]](13,10,14,12,11,11))) 'Changed duplicate accepted'
"PASS: 5,000 seeds per generator, 4d6 mean $($sum/30000), point costs and rearrangement."
$stats=[RimDND.Effects]::All
$names=Get-ChildItem "$GameDir\Data\Core\Defs\Stats\Stats_Pawns*.xml" | ForEach-Object {([xml](Get-Content $_ -Raw)).Defs.StatDef.defName}
Assert-Number $stats.Count 43
foreach ($key in $stats.Keys) {
    Assert-RimDnd ($key -in $names) "Missing $key"
    $e=$stats[$key]
    foreach($a in [Enum]::GetValues([RimDND.Ability])) {
        if(!$e.Uses($a)){continue}
        $sample=[int[]](14,14,14,14,14,14)
        $even=$e.Value($sample,$null)
        $sample[[int]$a]=15
        $odd=$e.Value($sample,$null)
        if($e.Major){Assert-Number $even $odd}
        else {Assert-RimDnd ($even -ne $odd) "$key should change at $a 15"}
        $sample[[int]$a]=16
        Assert-RimDnd ($e.Value($sample,$null) -ne $odd) "$key should change at $a 16"
    }
    foreach($i in 1..30){
        $v=[int[]](@($i)*6)
        Assert-Number ($e.Value($v,$v)) ([int](!$e.Offset))
        Assert-Number ($e.Normalized($v,$v)) ([int](!$e.Offset))
        $change=$e.Value($v,$null)
        Assert-RimDnd ([double]::IsFinite($change) -and ($e.Offset -or $change -gt 0)) "Invalid $key at $i"
        if ($e.Major -and ($i%2 -eq 1) -and $i -gt 1){Assert-Number $change ($e.Value([int[]](@($i-1)*6),$null))}
    }
}
Assert-Number ([RimDND.Effects]::Mod(9)) -1
Assert-Number ($stats['MeleeDamageFactor'].Value([int[]](15,10,10,10,10,10),$null)) 1.28
Assert-Number ($stats['MeleeDamageFactor'].Value([int[]](16,10,10,10,10,10),$null)) 1.48
Assert-Number ($stats['MeleeHitChance'].Value([int[]](15,17,10,10,10,10),$null)) 5.76
Assert-Number ($stats['MeleeHitChance'].Value([int[]](15,17,10,10,10,10),[int[]](13,15,10,10,10,10))) 2.92
Assert-Number ($stats['RestRateMultiplier'].Value([int[]](10,10,15,10,10,10),$null)) 1.375
$v=[int[]](24,16,24,14,16,10)
Assert-Number ($stats['MeleeDamageFactor'].Value($v,$null)) 2.68
Assert-Number ($stats['MeleeCooldownFactor'].Value($v,$null)) (1/2.96)
Assert-Number ($stats['IncomingDamageFactor'].Value($v,$null)) 0.25
Assert-Number ($stats['GeneralLaborSpeed'].Value($v,$null)) 1.324
Assert-Number ($stats['MentalBreakThreshold'].Value($v,$null)) -0.072
Assert-Number ($stats['PawnTrapSpringChance'].Value($v,$null)) 0.616
$b=[RimDND.Block]::new()
$b.Kind='Natural'
$b.Base=[RimDND.Origins]::Roll('stable')
$b.Child=[RimDND.Origins]::Background('NavyScientist52',$null)
$b.Adult=$b.Child
$b.Combine()
Assert-Number $b.Scores[3] ($b.Base[3]+3)
Assert-RimDnd ([RimDND.Block]::Unpack($b.Pack()).Pack() -eq $b.Pack()) 'Origin round trip failed'
Assert-RimDnd (([RimDND.Origins]::Roll('stable') -join ',') -eq ($b.Base -join ',')) 'Unstable generation'
$gains=[Collections.Generic.Dictionary[string,int]]::new()
$gains['Social']=5
$gains['Crafting']=3
$gains['Mining']=-7
Assert-RimDnd (([RimDND.Origins]::Background('ModStory',$gains) -join ',') -eq '0,1,0,0,0,1') 'Story inference failed'
Assert-RimDnd (([RimDND.Origins]::Background('Teacher20',$gains) -join ',') -eq '0,0,0,1,0,1') 'Authored story lost priority'
$gains.Clear()
Assert-Number (([RimDND.Origins]::Background('ModStory',$gains) | Measure-Object -Sum).Sum) 2
$animal=[RimDND.Origins]::InferSpecies(1,1,5,$true,'Advanced',0.5)
Assert-RimDnd (($animal -join ',') -eq '13,13,12,4,15,8') 'Race inference failed'
$bear=[RimDND.Origins]::Species('Bear_Grizzly')
$strong=$bear.Clone()
$strong[0]=20
Assert-Number ($stats['MeleeDamageFactor'].Normalized($strong,$bear)) (2/1.72)
Assert-Number ($stats['MeleeDamageFactor'].Value($strong,$bear)) 1.28
$count=0
foreach ($file in Get-ChildItem "$GameDir\Data\Core\Defs\ThingDefs_Races\Races_Animal*.xml"){
    foreach($def in ([xml](Get-Content $file -Raw)).Defs.ThingDef){
        if(!$def.defName -or $def.Abstract -eq 'True'){continue}
        $template=[RimDND.Origins]::Species($def.defName)
        Assert-RimDnd ($template.Length -eq 6) "Missing species $($def.defName)"
        $count++
    }
}
Assert-RimDnd ($count -gt 50) 'Animal discovery failed'
"PASS: 43 stats across scores 1–30, numeric examples, background cap, origin serialization, $count species."
