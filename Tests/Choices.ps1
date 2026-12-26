# Run in a fresh PowerShell process to load the current progression rules.
$ErrorActionPreference='Stop'
$files='Experience','Progression','ChoiceGrants','ClassCatalog','MagicClasses','ExpansionCatalog','Martial','ClassDecisions' | ForEach-Object {Join-Path $PSScriptRoot "../Source/Characters/Progression/$_.cs"}
Add-Type -Path $files
function Assert-Choice($ok,$description){ if(!$ok){throw $description} }
function Complete-Selection($state){
    for($j=0;$j -lt 20 -and $state.HasPending;$j++){
        foreach($key in @($state.GrantKeys())){
            if($state.Grant($key)){continue}
            $options=$state.GrantOptions($key)
            if($options.Length){Assert-Choice ($state.SetGrant($key,$options[0])) "Grant $key"}
        }
    }
    Assert-Choice (!$state.HasPending) 'Missing grant'
}
function Check-Selection($state,$name){
    $data=$state.Pack()
    $copy=[RimDND.Progression]::Unpack($data)
    Assert-Choice ($copy.Pack() -ceq $data) "Lost $name in round trip $data"
    Assert-Choice (!$copy.HasPending) "Incomplete $name"
}
$all=@([RimDND.ClassCatalog]::Feats)+@([RimDND.ClassCatalog]::Boons)
foreach($feat in $all){
    $s=[RimDND.Progression]::new()
    $s.XP=355000
    $rank=if($feat.StartsWith('Boon of ')){19}else{4}
    for($n=1;$n -le $rank;$n++){
        $training=if($n -eq 1){'Athletics'}else{''}
        $style=if($n -eq 1){'Archery'}else{''}
        $sub=if($n -eq 3){if($feat -eq 'Boon of Spell Recall'){'Eldritch Knight'}else{'Champion'}}else{''}
        $chosen=if($n -eq $rank){$feat}else{''}
        $pick=if($n -eq 7 -and $feat -ne 'Boon of Spell Recall'){'Dueling'}else{''}
        Assert-Choice ($s.Take('Fighter',$training,$style,$sub,$pick,$chosen)) "Fail $feat at $n"
        if($n -eq 1){
            $origin=if($feat -eq 'Healer'){'Skilled'}else{'Healer'}
            Assert-Choice ($s.SetGrant('Origin',$origin)) "Origin $feat"
        }
        Complete-Selection $s
    }
    if($feat -eq 'Resilient'){
        Assert-Choice (!$s.SetGrant('Score Resilient','STR') -and $s.TrainedSave(1)) 'Resilient incorrectly grants a duplicate'
    }
    if($feat -eq 'Skill Expert'){Assert-Choice ($s.IsExpert('Athletics') -and @($s.KnownSkills).Count -eq 2) 'Expertise failed'}
    if($feat -eq 'Boon of Skill'){Assert-Choice (@($s.KnownSkills).Count -eq 11) 'Boon of Skill'}
    if($rank -eq 4 -and $feat -ne 'Ability improvement'){
        Assert-Choice ($s.Points -eq 0) "Leaked free points for $feat"
        if($feat -ne 'Magic Initiate'){Assert-Choice (!$s.SetGrant('Origin',$feat)) 'Duplicate origin accepted'}
    }
    Check-Selection $s $feat
}
foreach($origin in [RimDND.ClassCatalog]::Origins){
    $s=[RimDND.Progression]::new()
    Assert-Choice ($s.Take('Rogue','Athletics','','','Athletics') -and $s.SetGrant('Origin',$origin)) "Origin $origin"
    Complete-Selection $s
    Check-Selection $s $origin
}
$s=[RimDND.Progression]::new()
$s.XP=355000
foreach($class in 'Ranger','Paladin','Fighter'){
    $nmax=if($class -eq 'Fighter'){7}else{2}
    for($n=1;$n -le $nmax;$n++){
        $training=if($s.NeedsTraining($class)){$s.AvailableTrainings($class)[0]}else{''}
        $style=if($n -eq 1 -and $class -eq 'Fighter'){$s.AvailableStyles[0]}else{''}
        $sub=if($n -eq 3){'Champion'}else{''}
        $decision=$s.NextDecision($class,$sub,$training)
        $pick=if($decision){$decision.Options[0]}else{''}
        $feat=if($n -eq 4){'Fighting Initiate'}else{''}
        Assert-Choice ($s.Take($class,$training,$style,$sub,$pick,$feat)) "Style path $class $n"
        Complete-Selection $s
    }
}
Assert-Choice ($s.AvailableStyles.Length -eq 5) 'Style sources should be unique'
Check-Selection $s 'Five styles'
Assert-Choice ($s.RetrainFeat(8,'Skill Expert')) 'Retrain style feat'
Complete-Selection $s
Assert-Choice ($s.AvailableStyles.Length -eq 6) 'Old style remained active'
Check-Selection $s 'Skill Expert retraining'
function New-ChoiceBuild($path,$branch,$rank,$first){
    $hero=[RimDND.Progression]::new()
    $hero.XP=355000
    for($i=1;$i -le $rank;$i++){
        $training=if($hero.NeedsTraining($path)){$hero.AvailableTrainings($path)[0]}else{''}
        $sub=if($i -eq 3){$branch}else{''}
        $pick=$hero.NextDecision($path,$sub,$training)
        $choice=if($i -eq 1 -and $first){$first}elseif($pick){$pick.Options[0]}else{''}
        Assert-Choice ($hero.Take($path,$training,'',$sub,$choice)) "$path $i"
        Complete-Selection $hero
    }
    Check-Selection $hero "$path $branch"
    return $hero
}
foreach($path in 'Sorcerer','Druid'){
    $branch=if($path -eq 'Sorcerer'){'Draconic'}else{'Moon'}
    $hero=New-ChoiceBuild $path $branch 20 ''
    $legacy=$hero.Pack().Replace('Quickened + Heightened','').Replace('Fire ancestry','').Replace('Flame Strike','')
    Assert-Choice ([RimDND.Progression]::Unpack($legacy).Pack() -ceq $hero.Pack()) "Missing pre-choice $path migration"
}
$lore=New-ChoiceBuild Bard Lore 10 ''
Assert-Choice ($lore.Grant('Lore proficiency') -and @($lore.KnownSkills).Count -ge 2) 'Lore bonus proficiency'
$blade=New-ChoiceBuild Warlock Fiend 11 'Pact of the Blade'
$tome=New-ChoiceBuild Warlock Fiend 11 'Pact of the Tome'
Assert-Choice ($blade.NextDecision('Warlock').Options.Contains('Lifedrinker')) 'Blade access'
Assert-Choice (!$tome.NextDecision('Warlock').Options.Contains('Lifedrinker')) 'Tome must not access Blade'
$legacy=($tome.Pack() -split '\|')
$choices=$legacy[6].Split(',')
$choices[8]='Ancient Secrets'
$choices[0]='Pact of the Chain'
$legacy[6]=$choices -join ','
$migrated=[RimDND.Progression]::Unpack(($legacy -join '|'))
Assert-Choice ($migrated.Level -eq 11 -and $migrated.Pick(9) -ne 'Ancient Secrets') 'Legacy invocation migration'
"PASS · $($all.Count) choices, $([RimDND.ClassCatalog]::Origins.Count) origins, five concurrent fighting styles, retraining and version 5 round trips."
