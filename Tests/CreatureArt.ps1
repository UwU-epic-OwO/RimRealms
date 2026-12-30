$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$root=Split-Path $PSScriptRoot
$spirit=Join-Path $root 'Textures/Things/RimRealms/Spirits'
$bestiary=Join-Path $root 'Bestiary/Textures/Things/RimRealms/Bestiary'
$aliases=@{seraph='celestial';skywyrm='dragon';briar='fey';hellhound='fiend';constructnew='construct';earthnew='earth'}
$states=@('briar','briar_bare','hellhound','hellhound_bare')
foreach($kind in 'seraph','skywyrm','constructnew'){
    $states+=@($kind,"${kind}_leftgone","${kind}_rightgone","${kind}_grounded")
}
$states+='earthnew','earthnew_l','earthnew_r','earthnew_lr','earthnew_c','earthnew_lc','earthnew_rc','earthnew_lrc'
function Test-CreatureTexture($file){
    $image=[Drawing.Bitmap]::FromFile($file)
    try{
        if($image.Width -ne 256 -or $image.Height -ne 256){throw "Size $file"}
        for($i=0;$i -lt 256;$i++){
            if($image.GetPixel($i,0).A -or $image.GetPixel($i,255).A -or
               $image.GetPixel(0,$i).A -or $image.GetPixel(255,$i).A){throw "Clipped $file"}
        }
        if(!$image.GetPixel(128,128).A){throw "Empty center $file"}
    }finally{$image.Dispose()}
}
foreach($dir in 'south','east','north','west'){
    foreach($state in $states){
        $file=Join-Path $spirit "${state}_$dir.png"
        Test-CreatureTexture $file
        if($dir -ne 'west' -and $aliases[$state]){
            $alias=Join-Path $spirit "$($aliases[$state])_$dir.png"
            if((Get-FileHash $alias).Hash -ne (Get-FileHash $file).Hash){throw "Alias $alias"}
        }
    }
    if($dir -eq 'west'){continue}
    Test-CreatureTexture (Join-Path $spirit "aberration_$dir.png")
    foreach($kind in 'Owlbear','WinterWolf','Basilisk','Troll','Mimic','GelatinousCube','DisplacerBeast','Hydra'){
        Test-CreatureTexture (Join-Path $bestiary "${kind}_$dir.png")
    }
}
Test-CreatureTexture (Join-Path $bestiary 'Chest.png')
# The west mesh supplies the reflection. An explicit west file must encode
# the opposite side's anatomy in east coordinates, including single losses.
foreach($state in $states){
    $opposite=$state.Replace('_leftgone','_swap').Replace('_rightgone','_leftgone').Replace('_swap','_rightgone')
    if($state -match '^earthnew_([lr])(c?)$'){
        $side=if($Matches[1] -eq 'l'){'r'}else{'l'}
        $opposite="earthnew_$side$($Matches[2])"
    }
    $west=Get-FileHash (Join-Path $spirit "${state}_west.png")
    $east=Get-FileHash (Join-Path $spirit "${opposite}_east.png")
    if($west.Hash -ne $east.Hash){throw "West mesh orientation or wrong missing side on $state"}
}
'PASS 24 four-way spirit states, 18 aliases, aberration, eight Bestiary families and lure'
