# One fresh autostart save per row. Use a separate game copy containing
# the smoke assembly. The supplied template and installed game are read-only.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Game,
    [Parameter(Mandatory)][string]$Profile,
    [string]$OutputRoot=(Join-Path $PSScriptRoot 'Profile/RaidTrials'),
    [int[]]$Points=@(1500),
    [ValidateRange(1,20)][int[]]$Levels=@(10),
    [int[]]$Seeds=@(79),
    [ValidateSet('rising','ordinary','mixed','full','casters','wizards','melee','rifles')][string[]]$Modes=@('ordinary','mixed','full','casters'),
    [ValidateSet('benchmark','line','spread','open','cover','bows','marine','party','many','few')][string[]]$Formation=@('line'),
    [ValidateSet('native','fantasy')][string]$Population='native',
    [ValidatePattern('^[a-zA-Z0-9_]+$')][string]$Faction='Pirate',
    [ValidateRange(60,18000)][int]$Ticks=1800,
    [ValidateRange(0,100)][int[]]$Rates=@(15),
    [ValidateSet('auto','fixed','auto-ban','fixed-ban')][string[]]$Policy=@('fixed'),
    [ValidateRange(0,600)][int[]]$Delays=@(0),
    [ValidateSet('hold','move','armor','both','offense','stagger','stock','near','nearIdle','nearLate')][string[]]$Opening=@('hold'),
    [ValidateSet(0,5,6,7)][int[]]$WizardCount=@(0),
    [ValidateRange(1,6)][int]$Parallel=1
)
$ErrorActionPreference='Stop'
$exe=(Resolve-Path -LiteralPath (Join-Path $Game 'RimWorld.exe')).Path
$template=(Resolve-Path -LiteralPath $Profile).Path
$sourceFiles='Config/ModsConfig.xml','Config/Prefs.xml','Saves/autostart.rws'
foreach($file in $sourceFiles){
    if(!(Test-Path -LiteralPath "$template/$file" -PathType Leaf)){throw "Missing $file in template"}
}
$batch=(New-Item -ItemType Directory -Path (Join-Path $OutputRoot ([guid]::NewGuid().ToString('N')))).FullName
Write-Host "Results in $batch"
$cases=foreach($budget in $Points){
    if($budget -lt 1){throw 'A positive incident budget is required'}
    foreach($seed in $Seeds){
        foreach($level in $Levels){
            foreach($mode in $Modes){
                foreach($layout in $Formation){
                    if($layout -in 'many','few' -and $level -le 5){throw 'Duel elite level must exceed 5'}
                    if($layout -in 'many','few' -and $mode -notin 'melee','wizards','rifles'){throw 'Choose a duel class'}
                    foreach($rate in $Rates){
                        foreach($rule in $Policy){
                            foreach($delay in $Delays){
                                foreach($start in $Opening){
                                    if($start -eq 'stagger' -and $layout -notin 'many','few'){throw 'Use duels for staggered starts'}
                                    if($start -eq 'stock' -and $layout -ne 'party'){throw 'Use party for gear controls'}
                                    if($start -notin 'hold','stagger','stock' -and ($layout -notin 'many','few' -or $mode -ne 'wizards')){throw 'Use wizard duels for opening controls'}
                                    foreach($size in $WizardCount){
                                        if($size -and ($mode -ne 'wizards' -or $layout -notin 'few','many')){throw 'WizardCount requires wizard duels'}
                                        "$budget,$level,$seed,$mode,$Population,$Faction,$Ticks,$layout,$rate,$rule,$delay,$start,$size"
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
    }
}
$checks=$cases | Sort-Object -Unique | ForEach-Object -Parallel {
    $ErrorActionPreference='Stop'
    $trial=$_
    $exe=$using:exe
    $root=Join-Path $using:batch ($trial.Replace(',','-'))
    New-Item -ItemType Directory -Path "$root/Config","$root/Saves" | Out-Null
    foreach($file in $using:sourceFiles){
        Copy-Item -LiteralPath "$using:template/$file" -Destination "$root/$file"
    }
    Set-Content -LiteralPath "$root/trial.in" -Value $trial -Encoding ascii
    $process=Start-Process -FilePath $exe -WorkingDirectory (Split-Path $exe) -WindowStyle Hidden -PassThru `
        -ArgumentList ('-savedatafolder="'+$root+'" -disableSteam -rrfrontier -rrphasec') `
        -RedirectStandardOutput "$root/out.txt" -RedirectStandardError "$root/err.txt"
    $status=if(!$process.WaitForExit(600000)){"Timeout PID $($process.Id)"}
        elseif(!(Test-Path "$root/frontier.txt")){'Missing log'}
        elseif($process.ExitCode -eq 0 -and (Get-Content "$root/frontier.txt" -Tail 1) -eq 'PASS' -and
            (Test-Path "$root/trial.csv")){'PASS'}
        elseif(Select-String -LiteralPath "$root/frontier.txt" -Pattern '^FAIL .*No raid generated' -Quiet){'No raid'}
        else{'Failed'}
    [pscustomobject]@{trial=$trial;status=$status;directory=$root}
} -ThrottleLimit $Parallel
$checks | Export-Csv -LiteralPath "$batch/status.csv"
$rows=foreach($item in $checks){
    if($item.status -eq 'PASS'){Import-Csv -LiteralPath "$($item.directory)/trial.csv"}
}
if($rows){$rows | Export-Csv -LiteralPath "$batch/summary.csv"}
$rows | Format-Table points,level,seed,mode,formation,attackers,classed,levels,attackersStanding,defendersStanding,ticks,casts,looseGear
if(@($rows).Count -ne @($cases | Sort-Object -Unique).Count){
    throw "Incomplete batch. Inspect $batch/status.csv and compare missing raids to their ordinary control."
}
