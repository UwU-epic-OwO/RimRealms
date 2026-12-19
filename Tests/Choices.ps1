# Run in a fresh PowerShell process to load the current progression rules.
$ErrorActionPreference='Stop'
$files='Experience','Progression','ChoiceGrants','ClassCatalog','MagicClasses','Martial','ClassDecisions' | ForEach-Object {Join-Path $PSScriptRoot "../Source/$_.cs"}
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
        $sub=if($n -eq 3){'Champion'}else{''}
        $chosen=if($n -eq $rank){$feat}else{''}
        $pick=if($n -eq 7){'Dueling'}else{''}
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
        Assert-Choice (!$s.SetGrant('Origin',$feat)) 'Duplicate origin accepted'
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
"PASS · $($all.Count) choices, $([RimDND.ClassCatalog]::Origins.Count) origins, five concurrent fighting styles, retraining and version 5 round trips."
