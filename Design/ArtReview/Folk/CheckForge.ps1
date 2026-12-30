# Compare isolated runs of the same pre-preview gallery save.
param([Parameter(Mandatory)][string]$Static,
      [Parameter(Mandatory)][string]$NL,
      [Parameter(Mandatory)][string]$Unagi)
$ErrorActionPreference='Stop'
$models=@{3='Dwarf';4='Duergar';8='Kobold';9='Goblin';10='Goblin';11='Dwarf';12='Dwarf';13='Kobold';14='Duergar'}
$ids=@{}
foreach($folder in $Static,$NL,$Unagi){
    $notes=Get-Content "$folder/study.txt"
    if($folder -eq $Static){
        foreach($view in 0..2){
            if(!(Test-Path "$folder/implant$view.png")){throw "Missing bionic eye view $view in $folder"}
        }
    }
    if(Select-String -Path "$folder/log.txt" -Pattern ' ERROR | ERR |Exception:|XML error' -Quiet){
        throw "Inspect game errors in $folder"
    }
    foreach($frame in (0..15|ForEach-Object {"pose$_"}) + (0..7|ForEach-Object {"map$_"})){
        if(!(Test-Path "$folder/$frame.png")){throw "Missing $frame in $folder"}
    }
    foreach($slot in $models.Keys){
        $kind=$models[$slot]
        $race=if($kind -eq 'Duergar'){'Dwarf'}else{$kind}
        $record=@($notes -match "^$slot (\S+) RR_$race ")
        if($record.Count -ne 1){throw "Check slot $slot in $folder"}
        $id=$record[0].Split(' ')[1]
        if($folder -eq $Static){$ids[$slot]=$id;continue}
        if($id -ne $ids[$slot]){throw "Pawn changed in slot $slot"}
        foreach($part in 'Head','Eyeball','Lid','Brow','Mouth'){
            if(!($notes -contains "$id ${part}ControllerComp Study$kind$part")){
                throw "Check $kind $part on $id in $folder"
            }
        }
    }
    "Verified nine subjects in $folder"
}
