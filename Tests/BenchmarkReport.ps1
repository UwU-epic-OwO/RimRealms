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
        $active=$true
    }elseif($active -and $line -match '^batch=(\d+) ticks=(\d+) ms=([\d.,]+) bytes=(\d+)'){
        if($batch -ne [int]$Matches[1] -or [int]$Matches[2] -ne 180){ throw "Unexpected sample in $line" }
        if($batch -gt 0){
            $times+=[double]::Parse($Matches[3].Replace(',','.'),[cultureinfo]::InvariantCulture)/180
            $bytes+=([double]$Matches[4])/180
        }
        $batch++
    }elseif($active -and $line -eq 'Complete'){
        $active=$false
        if($batch -eq 0){continue} # reload verification
        if($batch -ne 8){throw "Incomplete run"}
        [pscustomobject]@{
            Core=$meta[1]
            ModCount=[int]$meta[2]-1
            Maps=$meta[3]
            Pawns=$meta[4]
            Colonists=$meta[5]
            Start=$meta[6]
            MedianMsPerTick=[math]::Round((Get-Median $times),3)
            MeanMsPerTick=[math]::Round(($times|Measure-Object -Average).Average,3)
            MedianThreadBytesPerTick=[math]::Round((Get-Median $bytes))
        }
    }elseif($line -match '^Failure'){throw $line}
}
if($active){throw "Missing completion marker"}
