# Illustrative Cassandra Classic estimates. Assumptions here never affect the actual storyteller.
param(
    [ValidateRange(1,10000)][int]$RaidPoints=1950,
    [ValidateRange(1,10000)][int]$Power=65,
    [ValidateRange(0,20)][int]$EnemyLevel=0,
    [ValidateRange(0,1)][double]$Defeated=0.67,
    [ValidateRange(1,1000)][int]$Party=3,
    [ValidateRange(0,1)][double]$CombatFraction=0.7,
    [ValidateRange(0,240)][int]$CombatChecks=10,
    [ValidateRange(0,240)][int]$WorkChecks=90
)
if(!('RimDND.Experience' -as [type])){
    Add-Type -Path "$PSScriptRoot/../Source/Characters/Progression/Experience.cs"
}
$cost=[RimDND.Experience]::RaidCost($Power,$EnemyLevel)
$size=[Math]::Floor($RaidPoints/$cost)
$reward=[RimDND.Experience]::Defeat($Power,$EnemyLevel)
$pool=[Math]::Round($size*$Defeated)*$reward
$perCombat=$pool/$Party + $CombatChecks*[RimDND.Experience]::Combat
# Core 1.7 Storytellers.xml, Cassandra home ThreatBig cycle, after day 11.
$dailyCombat=1.5/(4.6+6.0)*$CombatFraction*$perCombat
if($dailyCombat -le 0 -and !$WorkChecks){throw 'This scenario earns no XP.'}

# Average within each level. Combat starts after day 11 and is smoothed
# across the season. Immediate level choices, no quests or saved-up levels.
function Get-WorkIncome([int]$Level) {
    [Math]::Min([RimDND.Experience]::WorkCap($Level),$WorkChecks*[RimDND.Experience]::WorkRate($Level))
}
$days=0.0
$milestones=@{}
foreach($level in 1..19){
    $remaining=[double][RimDND.Experience]::Cost($level)
    $work=Get-WorkIncome $level
    if($days -lt 11){
        $early=11-$days
        if($work -gt 0){$early=[Math]::Min($early,$remaining/$work)}
        $days+=$early
        $remaining=[Math]::Max(0.0,($remaining-$work*$early))
    }
    $days+=$remaining/($work+$dailyCombat)
    $milestones[($level+1)]=[Math]::Round($days,1)
}
[pscustomobject]@{
    RaidCostPerEnemy=$cost; CR=[RimDND.Experience]::Rating($Power,$EnemyLevel)
    Enemies=$size; DefeatXP=$reward; SharedPool=$pool
    PersonalXPPerFight=[Math]::Round($perCombat); WorkChecks=$WorkChecks
    WorkAt1=(Get-WorkIncome 1); WorkAt11=(Get-WorkIncome 11); WorkAt19=(Get-WorkIncome 19)
    DaysTo3=$milestones[3]; DaysTo5=$milestones[5]; DaysTo10=$milestones[10]
    ExpectedDays=$milestones[20]; ExpectedYears=[Math]::Round($days/60,2)
}
