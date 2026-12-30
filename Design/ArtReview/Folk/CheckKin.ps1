param([Parameter(Mandatory)][string]$Static,
      [Parameter(Mandatory)][string]$NL,
      [Parameter(Mandatory)][string]$Unagi)
$ErrorActionPreference='Stop'
$slots=@{3='RR_Gnome';5='RR_Tiefling';6='RR_Tiefling';7='RR_Tiefling';10='RR_Aasimar';12='RR_Halfling';14='Baseliner'}
$ids=@{}
foreach($folder in $Static,$NL,$Unagi){
    $notes=Get-Content "$folder/study.txt"
    $mods=([xml](Get-Content "$folder/Config/ModsConfig.xml" -Raw)).ModsConfigData.activeMods.li
    if((($mods -contains 'nals.facialanimation') -ne ($folder -ne $Static)) -or
       (($mods -contains 'unagi.facialanimation') -ne ($folder -eq $Unagi))){throw "Wrong animation profile in $folder"}
    if(Select-String -Path "$folder/log.txt" -Pattern ' ERROR | ERR |Exception:|XML error' -Quiet){throw "Review $folder/log.txt"}
    foreach($key in $slots.Keys){
        $row=@($notes -match "^$key \S+ $($slots[$key]) ")
        if($row.Count -ne 1){throw "Missing slot $key in $folder"}
        $id=$row[0].Split(' ')[1]
        if($folder -eq $Static){$ids[$key]=$id}
        if($id -ne $ids[$key]){throw "Changed pawn in slot $key"}
    }
    foreach($key in 3,12){
        $kind=$slots[$key].Substring(3)
        $id=$ids[$key]
        if(!($notes -match "^silhouette $id Study_RR_$kind ")){throw "Missing $kind head"}
        if($folder -ne $Static -and !($notes -contains "portrait $id Study${kind}Head")){throw "Missing $kind NL head"}
    }
    if($notes -match "^silhouette $($ids[14]) "){throw 'Child control changed'}
    if($folder -eq $Static){
        if($notes -match '^portrait '){throw 'Unexpected controller in static run'}
        foreach($view in 0..2){
            if(!(Test-Path "$folder/implant$view.png")){throw "Missing bionic eye view $view in $folder"}
        }
    }elseif(!($notes -match "^portrait $($ids[10]) RGBA\(0\.780, 0\.870, 0\.940,")){throw 'Missing silver eye tint'}
    foreach($frame in (0..15|ForEach-Object {"pose$_"}) + (0..7|ForEach-Object {"map$_"})){
        if(!(Test-Path "$folder/$frame.png")){throw "Missing $frame in $folder"}
    }
    "Verified gallery and profile in $folder"
}
