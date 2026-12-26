# Illustrative Cassandra Classic estimates. Assumptions here never affect the actual storyteller.
param(
    [ValidateRange(1,10000)][int]$RaidPoints=1950,
    [ValidateRange(1,10000)][int]$Power=65,
    [ValidateRange(0,20)][int]$EnemyLevel=0,
    [ValidateRange(0,1)][double]$Defeated=0.67,
    [ValidateRange(1,1000)][int]$Party=3,
    [ValidateRange(0,1)][double]$CombatFraction=0.7,
    [ValidateRange(0,240)][int]$CombatChecks=10,
    [ValidateRange(0,100)][int]$WorkChecks=90
)
Add-Type -Path "$PSScriptRoot/../Source/Characters/Progression/Experience.cs"
$cost=[RimDND.Experience]::RaidCost($Power,$EnemyLevel)
$size=[Math]::Floor($RaidPoints/$cost)
$reward=[RimDND.Experience]::Defeat($Power,$EnemyLevel)
$pool=[Math]::Round($size*$Defeated)*$reward
$perCombat=$pool/$Party + $CombatChecks*[RimDND.Experience]::Combat
$work=$WorkChecks*[RimDND.Experience]::Work
# Core 1.7 Storytellers.xml, Cassandra home ThreatBig cycle, after day 11.
$dailyCombat=1.5/(4.6+6.0)*$CombatFraction*$perCombat
if($dailyCombat+$work -le 0){throw 'This scenario earns no XP.'}
$days=([RimDND.Experience]::Total(20)+11*$dailyCombat)/($work+$dailyCombat)
[pscustomobject]@{
    RaidCostPerEnemy=$cost; CR=[RimDND.Experience]::Rating($Power,$EnemyLevel)
    Enemies=$size; DefeatXP=$reward; SharedPool=$pool
    PersonalXPPerFight=[Math]::Round($perCombat); DailyWorkXP=$work
    ExpectedDays=[Math]::Round($days,1); ExpectedYears=[Math]::Round($days/60,2)
}
