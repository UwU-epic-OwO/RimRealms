param([string]$Profile=(Join-Path $PSScriptRoot 'Profile/Years/Lab'))
$ErrorActionPreference='Stop'
$start=[int](Get-Content -LiteralPath (Join-Path $Profile 'start.txt') -Raw)
$records=Import-Csv -LiteralPath (Join-Path $Profile 'checkpoints.tsv') -Delimiter "`t" -Header Tick,Slot,Bytes,Managed,Maps,Colonists,Pawns
$daily=@($records |Where-Object Slot -Like 'Autosave-*')
if(!$daily.Count){Write-Output 'Waiting for the first scheduled save.';return}
$previous=$start
$issues=0
foreach($r in $daily){
    if(([int]$r.Tick-$previous) -ne 60000 -or $r.Maps -ne '2' -or $r.Colonists -ne '30'){
        Write-Warning "Check tick $($r.Tick), interval $([int]$r.Tick-$previous), maps $($r.Maps), colonists $($r.Colonists)"
        $issues++
    }
    $previous=[int]$r.Tick
}
$last=$daily[-1]
$days=($previous-$start)/60000
[pscustomobject]@{
    Days=$days
    TargetDays=120
    Saves=$daily.Count
    Slots=($daily.Slot|Sort-Object -Unique).Count
    Exceptions=$issues
    Latest=$last.Slot
    Maps=$last.Maps
    Colonists=$last.Colonists
    Spawned=$last.Pawns
    SaveMiB=[Math]::Round([long]$last.Bytes/1MB,2)
    ManagedMiB=[Math]::Round([long]$last.Managed/1MB,2)
    Completed=($days -eq 120 -and $records[-1].Slot -eq 'YearEnd')
}
