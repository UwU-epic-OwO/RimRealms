$ErrorActionPreference = 'Stop'
$source = Join-Path $PSScriptRoot '../Source'
$files = 'Experience.cs','Progression.cs','ChoiceGrants.cs','ClassCatalog.cs','MagicClasses.cs','ExpansionCatalog.cs','Martial.cs','ClassDecisions.cs' | ForEach-Object { Join-Path $source "Characters/Progression/$_" }
Add-Type -Path $files

function Assert-Progression($condition, [string]$reason) {
    if (!$condition) { throw $reason }
}

function Assert-RejectedStep($state, $path, $training, $style, $subclass, $choice = $null) {
    $before = $state.Pack()
    Assert-Progression (!$state.Take($path, $training, $style, $subclass, $choice)) "Accepted $path '$training' '$style' '$subclass' '$choice' from $before"
    Assert-Progression ($state.Pack() -ceq $before) "Rejected step modified $before"
}

function Restore-Progression($state) {
    $packed = $state.Pack()
    $prefix=if($state.Rank([RimDND.PathClass]::Artificer)){'6|'}else{'3|'}
    Assert-Progression ($packed.StartsWith($prefix)) "Expected save version $prefix"
    $copy = [RimDND.Progression]::Unpack($packed)
    Assert-Progression ($copy.Pack() -ceq $packed -and $copy.Points -eq $state.Points) "Round trip failed for $packed"
    Assert-Progression ($copy.HitPoints -eq $state.HitPoints -and $copy.HitResistance -eq $state.HitResistance) "Durability changed for $packed"
    return $copy
}

$dice = @{
    Barbarian=12; Fighter=10; Paladin=10; Ranger=10
    Artificer=8; Bard=8; Cleric=8; Druid=8; Monk=8; Rogue=8; Warlock=8
    Wizard=6; Sorcerer=6
}
function Assert-Durability($state, $hp, $context) {
    Assert-Progression ($state.HitPoints -eq $hp) "Expected $hp HP at $context, got $($state.HitPoints)"
    Assert-Progression ([Math]::Abs($state.HitResistance - $hp/(50.0+$hp)) -lt 1e-9) "Resistance at $context"
    # OriginComp applies vitality once, with live Constitution. Progression
    # must only contribute independent class and choice modifiers here.
    $factor = 1.0
    foreach ($class in $state.Classes) {
        foreach ($feature in [RimDND.ClassCatalog]::For($class,$state.Subclass($class))) {
            if ($feature.Rank -le $state.Rank($class) -and $feature.Changes.ContainsKey('IncomingDamageFactor')) {
                $factor *= 1 + $feature.Changes['IncomingDamageFactor']/100.0
            }
        }
        $training = $state.Training($class)
        if ($training) {
            $tier = [Math]::Ceiling($state.Level/4.0)
            if ($state.Rank([RimDND.PathClass]::Rogue) -ge 7) { $tier += 1 }
            if ($state.IsExpert($training)) { $tier *= 2 }
            Assert-Progression ($state.Multiplier($class) -eq $tier) "Character proficiency tier for $class at $context"
        }
    }
    for ($i=1; $i -le $state.Level; $i++) {
        $pick = $state.Pick($i)
        if ($pick -and !$state.IsExpert($pick)) {
            $bonuses = [RimDND.ClassCatalog]::Choice($pick).Changes
            if ($bonuses.ContainsKey('IncomingDamageFactor')) { $factor *= 1 + $bonuses['IncomingDamageFactor']/100.0 }
        }
    }
    Assert-Progression ([Math]::Abs($state.Factor('IncomingDamageFactor') - $factor) -lt 1e-8) "Damage multiplier at $context"
}
Assert-Durability ([RimDND.Progression]::new()) 0 'level zero'

# Independent cumulative totals from the 2024 character advancement table.
$thresholds = 0,0,300,900,2700,6500,14000,23000,34000,48000,64000,85000,100000,120000,140000,165000,195000,225000,265000,305000,355000
foreach ($level in 0..19) {
    Assert-Progression ([RimDND.Experience]::Cost($level) -eq ($thresholds[$level+1]-$thresholds[$level])) "XP cost after level $level"
    Assert-Progression ([RimDND.Experience]::Total($level+1) -eq $thresholds[$level+1]) "XP total after level $level"
}
Assert-Progression ([RimDND.Experience]::Cost(20) -eq 0) 'XP beyond the level cap'
Assert-Progression ([RimDND.Experience]::Migrate(1,945) -eq 600) 'Banked full level plus half the next level'
$rates = 0,2,3,4,6,8,10,12,14,16,18,20,22,24,26,28,30,32,34,36,0
foreach ($level in 0..20) {
    Assert-Progression ([RimDND.Experience]::WorkRate($level) -eq $rates[$level]) "Work payment at level $level"
    Assert-Progression ([RimDND.Experience]::WorkCap($level) -eq 100*$rates[$level]) "Daily allowance at level $level"
}
Assert-Progression ([RimDND.Experience]::Combat -eq 50) 'Combat check XP unchanged'
Assert-Progression ([RimDND.Experience]::Defeat(39,0) -eq 100 -and [RimDND.Experience]::Defeat(40,0) -eq 200) 'Defeat band boundary'
Assert-Progression ([RimDND.Experience]::Defeat(40,2) -eq 450 -and [RimDND.Experience]::Rating(40,2) -eq '2') 'Classed defeat rating'
Assert-Progression ([RimDND.Experience]::Defeat(9000,20) -eq 155000 -and [RimDND.Experience]::RaidCost(10000,20) -eq 10000) 'Top defeat band'

$paths = [Enum]::GetValues([RimDND.PathClass])
$fighter = [RimDND.PathClass]::Fighter
$wizard = [RimDND.PathClass]::Wizard
$style = [RimDND.Progression]::Styles[0]
$stats = @('MeleeDamageFactor','MeleeCooldownFactor','RangedCooldownFactor','AimingDelayFactor','SmoothingSpeed','WorkSpeedGlobal','HackingStealth')
$stats += [regex]::Matches((Get-Content "$source/Characters/Attributes/Effects.cs" -Raw), '"(\w+)",\s*new Effect\(') | ForEach-Object { $_.Groups[1].Value }
Assert-Progression ($paths.Length -eq 13) 'Expected thirteen classes'
$count = 0
foreach ($path in $paths) {
    $die = $dice[$path.ToString()]
    Assert-Progression ([RimDND.Progression]::Die($path) -eq $die) "Hit die for $path"
    $options = [RimDND.ClassCatalog]::Options($path)
    $expectedBranches = switch ($path.ToString()) {
        'Artificer' { 4 }
        'Barbarian' { 4 }
        'Druid' { 4 }
        'Monk' { 5 }
        'Paladin' { 5 }
        'Cleric' { 7 }
        'Wizard' { 9 }
        default { 6 }
    }
    Assert-Progression ($options.Count -eq $expectedBranches -and ($options | Sort-Object -Unique).Count -eq $expectedBranches) "Subclass options for $path"
    $trainings = [RimDND.Progression]::Trainings($path)
    $asiRanks = @(4,8,12,16)
    if ($path -eq $fighter) { $asiRanks += 6,14 }
    if ($path -eq 'Rogue') { $asiRanks += 10 }

    foreach ($option in $options) {
        $training = $trainings[$count % $trainings.Length]
        $count++
        $features = @([RimDND.ClassCatalog]::For($path, $option))
        Assert-Progression (($features | Where-Object { $_.Subclass -ceq $option -and $_.Rank -eq 3 })) "Missing level 3 for $option"
        foreach ($feature in $features) {
            Assert-Progression ($feature.Rank -in 1..20 -and $feature.Name) "Invalid feature on $option"
            if ($feature.Reserved) { Assert-Progression (!$feature.Changes.Count) "Reserved stat change on $($feature.Name)" }
            foreach ($key in $feature.Changes.Keys) {
                Assert-Progression ($key -cin $stats) "Unknown $key on $($feature.Name)"
            }
        }
        $state = [RimDND.Progression]::new()
        $points = 0
        foreach ($rank in 1..20) {
            $context = "$path / $option at $rank"
            $cost = $thresholds[$rank]-$thresholds[$rank-1]
            $pick = if ($rank -eq 1) { $training } else { '' }
            $stance = if ($rank -eq 1 -and $path -eq $fighter) { $style } else { '' }
            $sub = if ($rank -eq 3) { $option } else { '' }
            $decision = $state.NextDecision($path,$sub,$pick)
            $choice = if ($decision) { $decision.Options[0] } else { '' }
            Assert-Progression ($state.CanTake($path) -and $state.Cost -eq $cost) "Eligibility or price at $context"
            Assert-Progression ($state.NeedsTraining($path) -eq ($rank -eq 1)) "Training timing at $context"
            if ($cost) {
                $state.XP = $cost-1
                Assert-RejectedStep $state $path $pick $stance $sub $choice
            }
            $state.XP = $cost+17
            if ($rank -eq 1) {
                Assert-RejectedStep $state $path 'invalid' $stance ''
                Assert-RejectedStep $state $path $pick 'invalid' ''
                Assert-RejectedStep $state $path $pick $stance $option
            }
            if ($rank -eq 3) {
                Assert-RejectedStep $state $path '' '' ''
                Assert-RejectedStep $state $path '' '' 'invalid'
            }
            Assert-RejectedStep $state $path $pick $stance $sub 'invalid'
            if ($decision) {
                Assert-RejectedStep $state $path $pick $stance $sub ''
                foreach ($candidate in $decision.Options) {
                    $trial = Restore-Progression $state
                    Assert-Progression ($trial.Take($path,$pick,$stance,$sub,$candidate)) "Rejected $candidate at $context"
                    $trial = Restore-Progression $trial
                    Assert-Progression ($trial.Pick($rank) -ceq $candidate) "Lost $candidate at $context"
                }
            }
            Assert-Progression ($state.Take($path,$pick,$stance,$sub,$choice)) "Failed at $context"
            if ($rank -in $asiRanks) { $points += 2 }
            Assert-Progression ($state.Points -eq $points -and $state.XP -eq 17) "ASI or XP at $context"
            Assert-Progression ($state.Level -eq $rank -and $state.Rank($path) -eq $rank) "Rank at $context"
            if ($rank -ge 3) { Assert-Progression ($state.Subclass($path) -ceq $option) "Lost $option" }
            if ($path -eq $fighter) {
                $attacks = 1 + [int]($rank -ge 5) + [int]($rank -ge 11) + [int]($rank -eq 20)
                Assert-Progression ($state.Attacks -eq $attacks) "Attack count at $context"
            }
            $state = Restore-Progression $state
            Assert-Durability $state ($die + ($rank-1)*($die/2+1)) $context
        }
        $state.XP = 100000
        Assert-Progression (!$state.CanTake($path)) "Missing cap for $option"
        Assert-RejectedStep $state $path '' '' ''
        foreach ($key in $stats) {
            $factor = $state.Factor($key)
            Assert-Progression ([double]::IsFinite($factor) -and $factor -gt 0) "Invalid $key on $option"
        }

        $scores = [int[]](19,10,10,10,10,20)
        if ($path -eq 'Barbarian') {
            Assert-Progression ($state.AllocationCap(0) -eq 24 -and $state.AllocationCap(2) -eq 24 -and $state.AllocationCap(1) -eq 20) "Primal Champion allocation caps"
            $scores[0] = 23
        } elseif ($path -eq 'Monk') {
            Assert-Progression ($state.AllocationCap(1) -eq 24 -and $state.AllocationCap(4) -eq 24 -and $state.AllocationCap(0) -eq 20) "Body and Mind allocation caps"
        }
        $before = $state.Pack()
        foreach ($bad in @((0,0,0,0,0,0),(2,0,0,0,0,0),(0,-1,0,0,0,0),(0,0,0,0,0,1),(0,9,9,0,0,0),(0,1))) {
            Assert-Progression (!$state.Spend($scores,$bad) -and $state.Pack() -ceq $before) "Invalid spend on $option"
        }
        Assert-Progression ($state.Spend($scores, (1,1,0,0,0,0))) "Spend failed for $option"
        $state = Restore-Progression $state
        Assert-Progression ($state.Spent(0) -eq 1 -and $state.Spent(1) -eq 1 -and $state.Points -eq ($points-2)) "Spend persistence on $option"
    }
}

# Take every class once, then advance seven of them in reverse order.
$state = [RimDND.Progression]::new()
$state.XP = 355000
$hp = 0
foreach ($path in ($paths + $paths[12..6])) {
    $die = $dice[$path.ToString()]
    $hp += if (!$state.Level) { $die } else { $die/2+1 }
    $training = if (!$state.Level) { 'Athletics' } else { '' }
    $stance = if (!$state.Level) { $style } else { '' }
    $decision = $state.NextDecision($path,'',$training)
    $choice = if ($decision) { $decision.Options[0] } else { '' }
    Assert-Progression ($state.Take($path,$training,$stance,'',$choice)) "Multiclass failed on $path"
    Assert-Durability $state $hp "multiclass level $($state.Level)"
}
$state = Restore-Progression $state
Assert-Progression (@($state.Classes).Count -eq 13 -and !$state.Points -and $state.Level -eq 20 -and !$state.XP) 'Multiclass counts or total XP'
Assert-RejectedStep $state $fighter '' '' ''

# All 20 ways to reach Fighter 3 / Wizard 3, including interrupted class runs.
$orders = 0
foreach ($mask in 0..63) {
    $bits = [Convert]::ToString($mask,2).PadLeft(6,'0')
    if (($bits -replace '0','').Length -ne 3) { continue }
    $orders++
    $state = [RimDND.Progression]::new()
    $state.XP = 18500
    $legacy = ''
    for ($i = 0; $i -lt 6; $i++) {
        $path = if ($bits[$i] -eq '1') { $fighter } else { $wizard }
        $legacy += $path.ToString()[0]
        $rank = $state.Rank($path)+1
        $needs = !$i -or ($bits[$i] -ne $bits[0] -and $rank -eq 3)
        $pick = if (!$needs) { '' } elseif ($path -eq $fighter) { 'Athletics' } else { 'Scholarship' }
        $stance = if ($path -eq $fighter -and $rank -eq 1) { $style } else { '' }
        $sub = if ($rank -ne 3) { '' } elseif ($path -eq $fighter) { 'Champion' } else { 'Evocation' }
        Assert-Progression ($state.NeedsTraining($path) -eq $needs) "Training timing at $legacy"
        if ($stance) { Assert-RejectedStep $state $path $pick '' $sub }
        if ($pick) { Assert-RejectedStep $state $path '' $stance $sub }
        Assert-Progression ($state.Take($path,$pick,$stance,$sub)) "Failed level $legacy"
        $state = Restore-Progression $state
        Assert-Progression ($state.ClassAt($i+1) -eq $path) "Order at $legacy"
    }
    # Halfway from level 6 to 7 on the old 1050 XP cost becomes 4500 of 9000 XP.
    $old = [RimDND.Progression]::Unpack("1|525|$legacy|$style|Athletics|Scholarship")
    Assert-Progression ($old.Pack() -ceq $state.Pack()) "Legacy import $legacy"
    $hp = if ($legacy.StartsWith('F')) { 34 } else { 32 }
    Assert-Durability $old $hp "legacy $legacy"
}

$valid = $state.Pack()

# Defense only applies on a qualifying hit while wearing torso armor.
$state = [RimDND.Progression]::new()
$state.XP = 900
Assert-Progression ($state.Take($fighter,'Athletics','Defense') -and $state.Take($wizard,'','') -and $state.Take($wizard,'','')) 'Fighter 1 / Wizard 2'
Assert-Durability $state 18 'Defense with Wizard dip'
Assert-Progression ($state.Factor('IncomingDamageFactor') -eq 1.0) 'Defense must not grant unconditional damage reduction'

# Expertise can apply to a proficiency gained on the same level.
$rogue = [RimDND.PathClass]::Rogue
$bard = [RimDND.PathClass]::Bard
$state = [RimDND.Progression]::new()
$state.XP = 355000
Assert-Progression (!$state.ExpertiseOptions().Count -and $state.ExpertiseOptions('Athletics')[0] -ceq 'Athletics') 'Pending proficiency missing'
Assert-RejectedStep $state $rogue 'Athletics' '' '' 'Scouting'
Assert-Progression ($state.Take($rogue,'Athletics','','','Athletics')) 'Rogue rank 1 expertise'
Assert-Progression ($state.IsExpert('Athletics') -and !$state.ExpertiseOptions().Count) 'Duplicate expertise offered'
Assert-Progression ($state.Take($bard,'','','','')) 'Bard dip'
Assert-Progression ($null -eq $state.NextDecision($bard)) 'Exhausted expertise should skip'
Assert-RejectedStep $state $bard '' '' '' 'Athletics'
Assert-Progression ($state.Take($bard,'','','','')) 'Bard unable to skip exhausted choices'
Assert-Progression ($state.Take($bard,'Diplomacy','','Lore','')) 'Bard proficiency'
foreach ($rank in 2..5) {
    $sub = if ($rank -eq 3) { 'Thief' } else { '' }
    Assert-Progression ($state.Take($rogue,'','',$sub,'')) "Rogue rank $rank"
}
Assert-Progression (($state.NextDecision($rogue).Options -join ',') -ceq 'Diplomacy') 'Only unused proficiency should remain'
Assert-RejectedStep $state $rogue '' '' '' 'Athletics'
Assert-Progression ($state.Take($rogue,'','','','Diplomacy')) 'Expertise in a different class proficiency'
$state = Restore-Progression $state
Assert-Progression ($state.IsExpert('Diplomacy') -and $state.Multiplier($bard) -eq 6 -and $state.Multiplier($rogue) -eq 6) 'Tier must follow character level'
Assert-Progression ([Math]::Abs($state.Factor('CarryingCapacity')-1.30) -lt 0.000001) 'Rogue Athletics bonus'
$oldExpert = ($state.Pack() -replace '^3\|','2|' -replace '\|Athletics,,,,,,,,Diplomacy\|','|Tinkering,,Oratory,,,,,,Infiltration|')
Assert-Progression ($oldExpert.Contains('Tinkering')) 'Invalid old expertise fixture'
$migrated = [RimDND.Progression]::Unpack($oldExpert)
Assert-Progression ($migrated.Level -eq 9 -and $migrated.Pick(1) -ceq 'Athletics' -and !$migrated.Pick(3) -and $migrated.Pick(9) -ceq 'Diplomacy') 'Legacy expertise migration'

# Exercise the shared Skill Expert pool, even when two professions would otherwise
# be offered by different classes. Compare actual factors, not localized labels.
$skills = [RimDND.Progression]::Skills
Assert-Progression ($skills.Count -eq 11) 'Unexpected proficiency pool'
$effects = @{}
foreach ($skill in $skills) {
    # Use a starting proficiency with no shared stats to isolate the candidate.
    $initial = if ($skill -eq 'Medicine') { 'Arcana' } else { 'Medicine' }
    $base = [RimDND.Progression]::new()
    $base.XP = 355000
    foreach ($n in 1..17) {
        $training = if ($n -eq 1) { $initial } else { '' }
        $branch = if ($n -eq 3) { 'Evocation' } else { '' }
        $feat = if ($n -eq 4) { 'Skill Expert' } else { '' }
        Assert-Progression ($base.Take($wizard,$training,'',$branch,$null,$feat)) "Skill Expert fixture at $n"
        if ($n -notin 4,5,9,13,17) { continue }
        $trained = [RimDND.Progression]::Unpack($base.Pack())
        Assert-Progression ($trained.SetGrant('Skill Expert',$skill)) "Cannot train $skill at $n"
        $expert = [RimDND.Progression]::Unpack($trained.Pack())
        Assert-Progression ($expert.SetGrant('Expertise',$skill) -and $expert.IsExpert($skill)) "Cannot specialize in $skill at $n"
        $tier = [Math]::Ceiling($n/4.0)
        if ($n -eq 4) { $effects[$skill] = @{} }
        foreach ($key in $stats) {
            $before = $base.Factor($key)
            if ($before -eq 0) { continue }
            $delta = $trained.Factor($key)/$before - 1
            $twice = $expert.Factor($key)/$before - 1
            if ($n -eq 4 -and [Math]::Abs($delta) -gt 1e-8) {
                $effects[$skill][$key] = $delta
            }
            $expected = $tier * [double]$effects[$skill][$key]
            Assert-Progression ([Math]::Abs($delta-$expected) -lt 1e-8 -and [Math]::Abs($twice-2*$expected) -lt 1e-8) "Incorrect $skill training or expertise on $key at $n"
            Assert-Progression ([Math]::Abs($trained.TrainingFactor($key)/$base.TrainingFactor($key)-1-$delta) -lt 1e-8) "Preview differs from applied $skill on $key at $n"
        }
    }
}
foreach ($skill in $skills) {
    foreach ($other in $skills) {
        if ($skill -eq $other) { continue }
        $better = $false
        foreach ($key in $effects[$skill].Keys) {
            $sign = if ($key -in 'PawnTrapSpringChance','FoodPoisonChance','AimingDelayFactor','FilthRate') { -1 } else { 1 }
            Assert-Progression ($sign*$effects[$skill][$key] -gt 0) "Unintended penalty in $skill on $key"
            if ($sign*($effects[$skill][$key]-[double]$effects[$other][$key]) -gt 1e-8) { $better = $true }
        }
        Assert-Progression $better "$skill has no advantage over $other in the common training pool"
    }
}

# A pre-rework Rogue record stores the choice twice (training and expertise).
$oldInvestigation = '3|49|9||,,,,,,,,,Investigation,,|,,,,,,,,,,,|Investigation|0,0,0,0,0,0'
$loaded = [RimDND.Progression]::Unpack($oldInvestigation)
Assert-Progression ($loaded.Pack() -ceq $oldInvestigation -and $loaded.IsExpert('Investigation')) 'Legacy Investigation choice or XP lost'
Assert-Progression ($loaded.TrainingFactor('ResearchSpeed') -eq 1.08 -and $loaded.TrainingFactor('HackingStealth') -eq 1.08 -and $loaded.TrainingFactor('HuntingStealth') -eq 1) 'Investigation should reward research and discreet hacking, not hunting'
foreach ($key in $effects['Investigation'].Keys) {
    Assert-Progression ([Math]::Abs($loaded.Factor($key)-1-2*$effects['Investigation'][$key]) -lt 1e-8) "Legacy Investigation did not receive the current $key effect"
}

# Stack two expert risk reductions through real picks and the Skilled origin.
Assert-Progression ($loaded.SetGrant('Origin','Skilled') -and $loaded.SetGrant('Skilled 1','Scouting') -and
    $loaded.SetGrant('Skilled 2','Scholarship') -and $loaded.SetGrant('Skilled 3','Medicine')) 'Stacked proficiency fixture'
$loaded.XP = 355000
foreach ($n in 2..17) {
    $sub = if ($n -eq 3) { 'Thief' } else { '' }
    $choice = if ($n -eq 6) { 'Scouting' } else { '' }
    Assert-Progression ($loaded.Take($rogue,'','',$sub,$choice)) "Stacked expertise at Rogue $n"
}
$copy = [RimDND.Progression]::Unpack($loaded.Pack())
Assert-Progression ($copy.Pack() -ceq $loaded.Pack() -and $copy.TrainingTier(17) -eq 6) 'Reliable Talent and expertise survive save round trip'
$risk = (1 - 12*0.05)*(1 - 12*0.03)
Assert-Progression ([Math]::Abs($copy.TrainingFactor('PawnTrapSpringChance')-$risk) -lt 1e-8) 'Two expert trap reductions should leave some risk'
Assert-Progression ($copy.Factor('PawnTrapSpringChance') -gt 0 -and $copy.Factor('PawnTrapSpringChance') -le $risk) 'Class and training together must leave a positive trap factor'
Assert-Progression ([Math]::Abs($copy.TrainingFactor('ResearchSpeed')-1.72) -lt 1e-8) 'Scholarship and expert Investigation still add on research speed'

# A new class must choose a different proficiency. Old duplicates migrate deterministically.
$state = [RimDND.Progression]::new()
$state.XP = 100000
foreach ($path in $fighter, [RimDND.PathClass]::Barbarian) {
    foreach ($rank in 1..5) {
        $pick = if ($state.NeedsTraining($path)) { $state.AvailableTrainings($path)[0] } else { '' }
        $stance = if ($path -eq $fighter -and $rank -eq 1) { 'Dueling' } else { '' }
        $sub = if ($rank -eq 3) { [RimDND.ClassCatalog]::Options($path)[0] } else { '' }
        if ($path -eq 'Barbarian' -and $rank -eq 3) {
            Assert-Progression ('Athletics' -notin $state.AvailableTrainings($path)) 'Known proficiency offered'
            Assert-RejectedStep $state $path 'Athletics' '' $sub ''
        }
        Assert-Progression ($state.Take($path,$pick,$stance,$sub)) "Training at $path $rank"
    }
}
$state = Restore-Progression $state
Assert-Progression ($state.Attacks -eq 2) 'Extra Attack stacked across classes'
Assert-Progression ([Math]::Abs($state.Factor('CarryingCapacity') - 1.15*1.15) -lt 0.000001) 'Athletics and Champion'
$duplicate = $state.Pack().Replace('Field Engineering','Athletics')
$oldDuplicate = [RimDND.Progression]::Unpack(($duplicate -replace '^3\|\d+\|','2|705|'))
Assert-Progression ($oldDuplicate.Level -eq 10 -and $oldDuplicate.Training('Barbarian') -ceq 'Field Engineering' -and $oldDuplicate.XP -eq 10500) 'Legacy duplicate or XP migration'

# Four classes can learn the entire Barbarian proficiency list before Barbarian 3.
$state = [RimDND.Progression]::new()
$state.XP = 355000
Assert-Progression ($state.Take($fighter,'Athletics',$style,'','')) 'Starting proficiency'
foreach ($entry in @(@('Rogue','Field Engineering'),@('Druid','Animal Handling'),@('Monk','Scouting'),@('Barbarian',''))) {
    $path = [RimDND.PathClass]$entry[0]
    foreach ($rank in 1..3) {
        $training = if ($rank -eq 3) { $entry[1] } else { '' }
        $sub = if ($rank -eq 3) { [RimDND.ClassCatalog]::Options($path)[0] } else { '' }
        $decision = $state.NextDecision($path,$sub,$training)
        $choice = if ($decision) { $decision.Options[0] } else { '' }
        if ($rank -eq 3 -and $path -eq 'Barbarian') {
            Assert-Progression (!$state.NeedsTraining($path) -and !$state.AvailableTrainings($path).Count) 'Exhausted proficiency must skip'
            Assert-RejectedStep $state $path 'Athletics' '' $sub $choice
        }
        Assert-Progression ($state.Take($path,$training,'',$sub,$choice)) "Proficiency exhaustion at $path $rank"
    }
}
$state = Restore-Progression $state
Assert-Progression (!$state.Training('Barbarian')) 'Exhausted class gained duplicate proficiency'

foreach ($bad in '', 'garbage', '1|9999999999999999999999|W|||Medicine', '1|-1|W|||Medicine',
    '1|8|WX|||Medicine', '1|8|F||Athletics|', '1|8|F|Defense|Medicine|',
    ($valid -replace 'Athletics','Bogus'), ($valid -replace 'Champion','Bogus'),
    $duplicate, ($valid -replace '\|0,0,0,0,0,0$','|1,0,0,0,0,0'), ($valid -replace '^3','4')) {
    $decoded = [RimDND.Progression]::Unpack($bad)
    Assert-Progression (!$decoded.Level -and !$decoded.XP) "Malformed save granted levels or XP from $bad"
}
$state=[RimDND.Progression]::new()
$state.XP=355000
foreach ($n in 1..20) {
    $class=[RimDND.PathClass]::Warlock
    $training=if($state.NeedsTraining($class)){$state.AvailableTrainings($class)[0]}else{''}
    $sub=if($n -eq 3){'Fiend'}else{''}
    $decision=$state.NextDecision($class,$sub,$training)
    $choice=if($decision){$decision.Options[0]}else{''}
    $feat=switch($n){4{'Tough'} 8{'Resilient'} 12{'Speedy'} 16{'Ability improvement'} 19{'Boon of Fortitude'} default{''}}
    if ($n -eq 8) {
        $before=$state.Pack()
        Assert-Progression (!$state.Take($class,'','','','','Tough') -and $state.Pack() -ceq $before) 'Duplicate feat'
    }
    Assert-Progression ($state.Take($class,$training,'',$sub,$choice,$feat)) "Feat path $n"
    $save=$state.Pack()
    $state=[RimDND.Progression]::Unpack($save)
    Assert-Progression ($state.Pack() -ceq $save) "Feat round trip $n"
    $bonus=if($n -ge 4){2*$n}else{0}
    if($n -ge 19){$bonus+=35}
    Assert-Progression ($state.HitPoints -eq (8+5*($n-1)+$bonus)) "Tough retroactivity and Fortitude once at level $n"
}
Assert-Progression ($state.Points -eq 2 -and $state.Pick(12) -and $state.FeatAt(12) -ceq 'Speedy' -and $state.HitPoints -eq 178) 'Stacked decisions and durability'
Assert-Progression ($state.Pack().StartsWith('4|') -and $state.Factor('MoveSpeed') -ge 1.25) 'Feat multiplier'
$oldBoon=[RimDND.Progression]::Unpack($state.Pack().Replace("Boon of Fortitude",""))
Assert-Progression (!$oldBoon.ClaimBoon("Boon of Spell Recall") -and !$state.RetrainFeat(19,"Boon of Spell Recall")) 'Pact slots are not shared spell slots'
$legacyRecall=$state.Pack().Replace("Boon of Fortitude","Boon of Spell Recall")
Assert-Progression ([RimDND.Progression]::Unpack($legacyRecall).Pack() -ceq $legacyRecall) 'Preserve ineligible legacy Recall'
$oldElements=$state.Pack().Replace("Boon of Fortitude","Boon of Energy Resistance").Replace("Speedy","Elemental Adept")
$elements=[RimDND.Progression]::Unpack($oldElements)
Assert-Progression ($elements.Pack() -ceq $oldElements -and $elements.Grant('Energy Resistance I') -ceq 'All five elements (legacy)' -and $elements.Grant('Elemental Adept · Element') -ceq 'All five elements (legacy)') 'Preserve old broad elements'
Assert-Progression ($elements.SetGrant('Energy Resistance I','Acid') -and !$elements.SetGrant('Energy Resistance II','Acid') -and $elements.SetGrant('Energy Resistance II','Thunder') -and $elements.SetGrant('Elemental Adept · Element','Fire')) 'Two different resistances and one penetration'
$elementCopy=[RimDND.Progression]::Unpack($elements.Pack())
Assert-Progression ($elementCopy.Pack() -ceq $elements.Pack() -and $elementCopy.Grant('Energy Resistance I') -ceq 'Acid' -and $elementCopy.Grant('Elemental Adept · Element') -ceq 'Fire') 'Chosen elements survive reload'
Assert-Progression ($oldBoon.UnclaimedBoon -eq 19 -and $oldBoon.ClaimBoon("Boon of Fortitude") -and !$oldBoon.ClaimBoon("Boon of Speed") -and $oldBoon.Pack() -ceq $state.Pack()) 'Claim unfilled rank 19 once'
foreach($name in @([RimDND.ClassCatalog]::Feats)+@([RimDND.ClassCatalog]::Boons)){
    foreach($key in [RimDND.ClassCatalog]::Choice($name).Changes.Keys){Assert-Progression ($key -cin $stats) "Unknown feat stat $key"}
}
"PASS: $count subclasses through level 20, 355000 XP, hit dice and damage factors, character proficiency and expertise, ASI spending, 13 classes, $orders interleavings, feats, epic boons, save versions 1–6."
