param([string]$Profile=(Join-Path $PSScriptRoot 'Profile/Years/Lab'))
$ErrorActionPreference='Stop'
$start=[int](Get-Content -LiteralPath (Join-Path $Profile 'start.txt') -Raw)
$records=Import-Csv -LiteralPath (Join-Path $Profile 'checkpoints.tsv') -Delimiter "`t" -Header Tick,Slot,Bytes,Managed,Maps,Colonists,Pawns
$daily=@($records |Where-Object Slot -Like 'Autosave-*')
if(!$daily.Count){Write-Output 'Waiting for the first scheduled save.';return}
$previous=$start
$issues=0
$populationChanges=0
foreach($r in $daily){
    if($r.Colonists -ne '30'){$populationChanges++}
    if(([int]$r.Tick-$previous) -ne 60000 -or $r.Maps -ne '2' -or [long]$r.Bytes -le 0){
        Write-Warning "Check tick $($r.Tick), interval $([int]$r.Tick-$previous), maps $($r.Maps), colonists $($r.Colonists)"
        $issues++
    }
    $previous=[int]$r.Tick
}
$last=$daily[-1]
$final=$records[-1]
$verifiedFiles=$null
if($final.Slot -eq 'YearEnd'){
    # Compare the saved sidecars, then verify actual restoration in a separate process.
    $verifiedFiles=$true
    foreach($r in @($last,$final)){
        $file=Join-Path $Profile ("Saves/"+$r.Slot+".rws")
        if(!(Test-Path -LiteralPath $file) -or !(Test-Path -LiteralPath "$file.witness") -or
           (Get-Item -LiteralPath $file).Length -ne [long]$r.Bytes -or
           (Get-Content -LiteralPath "$file.witness" -First 1) -ne $r.Tick){
            Write-Warning "Missing or mismatched checkpoint for $($r.Slot)"
            $verifiedFiles=$false
        }
    }
    if($verifiedFiles){
        $auto=Get-Content -LiteralPath (Join-Path $Profile ("Saves/"+$last.Slot+".rws.witness"))
        $end=Get-Content -LiteralPath (Join-Path $Profile "Saves/YearEnd.rws.witness")
        if($end.Count -ne $auto.Count -or $end.Count -lt (1+[int]$final.Colonists) -or (Compare-Object $auto $end -CaseSensitive)){
            Write-Warning 'Final autosave and YearEnd do not have matching player pawn records.'
            $verifiedFiles=$false
        }
    }
}
$days=($previous-$start)/60000
[pscustomobject]@{
    Days=$days
    TargetDays=120
    Saves=$daily.Count
    Slots=($daily.Slot|Sort-Object -Unique).Count
    Exceptions=$issues
    DaysBelowOrAboveTargetPopulation=$populationChanges
    Latest=$last.Slot
    Maps=$last.Maps
    Colonists=$last.Colonists
    Spawned=$last.Pawns
    SaveMiB=[Math]::Round([long]$last.Bytes/1MB,2)
    ManagedMiB=[Math]::Round([long]$last.Managed/1MB,2)
    FinalFilesMatch=$verifiedFiles
    FullCohort=($populationChanges -eq 0)
    Completed=($days -eq 120 -and $daily.Count -eq 120 -and $issues -eq 0 -and $verifiedFiles)
}
