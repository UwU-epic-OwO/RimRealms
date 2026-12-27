param([string]$GameDir='D:\Steam\steamapps\common\RimWorld')
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
[void][Reflection.Assembly]::LoadFrom("$GameDir\Assembly-CSharp.dll")
$assembly=[Reflection.Assembly]::LoadFrom("$root\Assemblies\RimDND.dll")
$plan=$assembly.GetType('RimDND.PreparationPlan',$true)
$capacity=$plan.GetMethod('Capacity',[Reflection.BindingFlags]'Static,NonPublic')
$tables=@(
    @('Cleric','',4,6,9,22),@('Bard','',4,6,9,22),@('Druid','',4,6,9,22),
    @('Wizard','',4,6,9,25),@('Sorcerer','',2,6,9,22),@('Warlock','',2,4,6,15),
    @('Artificer','',2,4,6,15),@('Ranger','',2,4,6,15),@('Paladin','',2,4,6,15),
    @('Fighter','Eldritch Knight',0,3,4,13),@('Rogue','Arcane Trickster',0,3,4,13),
    @('Fighter','Champion',0,0,0,0),@('Rogue','Thief',0,0,0,0)
)
foreach($row in $tables){
    $previous=0
    for($level=0;$level -le 20;$level++){
        $value=$capacity.Invoke($null,@([RimDND.PathClass]$row[0],[int]$level,[string]$row[1]))
        $index=[array]::IndexOf(@(1,3,5,20),$level)
        if($value -lt $previous -or ($index -ge 0 -and $value -ne $row[$index+2])){throw "Bad limit for $row at $level"}
        $previous=$value
    }
}
$build=[RimDND.Progression]::new()
$build.XP=355000
foreach($path in 'Warlock','Sorcerer'){
    $training=if($build.NeedsTraining($path)){$build.AvailableTrainings($path)[0]}else{''}
    if(!$build.Take($path,$training,'')){throw "Cannot allocate $path"}
}
$first=1 -shl [int][RimDND.PathClass]::Warlock
$second=1 -shl [int][RimDND.PathClass]::Sorcerer
$masks=[int[]]@(($first -bor $second),$first,$first,$first,$second,$second)
$flags=[Reflection.BindingFlags]'NonPublic,Instance'
$live=$plan.GetConstructors($flags)[0].Invoke(@($build,$masks,$false))
$fit=$plan.GetMethod('Fit',$flags)
$fill=$plan.GetMethod('Fillable',$flags)
$used=$plan.GetField('Used',$flags)
$items=$fill.Invoke($live,(,[int[]](0..5)))
if(($items -join ',') -ne '0,1,2,4' -or $used.GetValue($live) -ne 0){throw 'Bulk preview overcommitted a class or changed live allocation'}
foreach($id in $items){if(!$fit.Invoke($live,@([int]$id,$true,-1))){throw 'Failed reassignment'}}
if($used.GetValue($live) -ne 4 -or $fit.Invoke($live,@(3,$false,-1)) -or
   !$fit.Invoke($live,@(3,$false,1)) -or $fit.Invoke($live,@(3,$false,4))){throw 'Swap allowed a class to borrow capacity'}
'PASS preparation thresholds, subclass gating, shared spell reassignment, filtered bulk fill and swaps'
