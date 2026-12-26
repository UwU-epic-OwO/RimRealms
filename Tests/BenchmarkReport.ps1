# Analyze the repeated simulation batches written by the standalone ColonyLab DLL.
param([Parameter(Mandatory)][string]$Log)
$ErrorActionPreference='Stop'
function Get-Median([double[]]$Values){
    $sort=@($Values | Sort-Object)
    if(!$sort.Count){throw "Missing measurements"}
    ($sort[[int][Math]::Floor(($sort.Count-1)/2)]+$sort[[int][Math]::Floor($sort.Count/2)])/2
}
$active=$false
foreach($line in Get-Content -LiteralPath $Log){
    if($line -match '^core=(True|False) mods=(\d+) maps=(\d+) pawns=(\d+) colonists=(\d+) tick=(\d+)'){
        $meta=$Matches.Clone()
        $times=@()
        $bytes=@()
        $batch=0
        $sampleSize=0
        $steady=$false
        $startTick=[int]$meta[6]
        $active=$true
    }elseif($active -and $line -match '^Steady-state start tick=(\d+) pawns=(\d+)'){
        if($batch -or $steady -or [int]$Matches[1] -ne $startTick+14400){throw "Unexpected warmup in $line"}
        $steady=$true
        $startTick=[int]$Matches[1]
        $meta[4]=$Matches[2]
    }elseif($active -and $line -match '^batch=(\d+) ticks=(\d+) ms=([\d.,]+) bytes=(\d+)'){
        if($batch -eq 0){
            $sampleSize=[int]$Matches[2]
            if($steady -and $sampleSize -ne 3000 -or !$steady -and $sampleSize -notin 180,1800){throw "Unexpected sample size in $line"}
        }
        if($batch -ne [int]$Matches[1] -or [int]$Matches[2] -ne $sampleSize){ throw "Unexpected sample in $line" }
        if($steady -or $batch -gt 0){
            $times+=[double]::Parse($Matches[3].Replace(',','.'),[cultureinfo]::InvariantCulture)/$sampleSize
            $bytes+=([double]$Matches[4])/$sampleSize
        }
        $batch++
    }elseif($active -and $line -eq 'Complete'){
        $active=$false
        if(!$steady -and $batch -eq 0){continue} # reload verification
        if($batch -ne 8){throw "Incomplete run"}
        [pscustomobject]@{
            Core=$meta[1]
            ModCount=[int]$meta[2]-1
            Maps=$meta[3]
            Pawns=$meta[4]
            Colonists=$meta[5]
            Start=$startTick
            MeasuredTicks=$times.Count*$sampleSize
            MedianMsPerTick=[math]::Round((Get-Median $times),3)
            MeanMsPerTick=[math]::Round(($times|Measure-Object -Average).Average,3)
            MedianThreadBytesPerTick=[math]::Round((Get-Median $bytes))
        }
    }elseif($line -match '^Failure'){throw $line}
}
if($active){throw "Missing completion marker"}
