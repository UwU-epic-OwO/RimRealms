param([string[]]$Profiles=@())
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$root=(Resolve-Path "$PSScriptRoot/../../..").Path
$module="$root/Biotech/Ancestries"
$expected=@{}
$hashes=@{}
foreach($file in @(Get-Item "$root/Defs/RimRealms_Ancestry.xml")+@(Get-ChildItem "$module/Defs/*.xml")){
    $defs=[xml](Get-Content $file.FullName -Raw)
    foreach($def in $defs.SelectNodes('/Defs/XenotypeDef[defName] | /Defs/GeneDef[defName]')){
        $owner=if($file.Directory.Name -eq 'Defs' -and $file.Directory.Parent.FullName -eq $root){$root}else{$module}
        $xeno=$def.LocalName -eq 'XenotypeDef'
        $size=if($xeno){64}else{128}
        $category=if($xeno){'Xenotypes'}else{'Genes'}
        $key=$def.defName -replace '^(RR_|RimRealms_)',''
        $path="UI/RimRealms/$category/$key"
        if($def.iconPath -cne $path){throw "Wrong icon path for $key"}
        $png="$owner/Textures/$path.png"
        $hash=(Get-FileHash $png).Hash
        if($hashes[$hash]){throw "$key repeats $($hashes[$hash])"}
        $hashes[$hash]=$key
        $image=[Drawing.Bitmap]::FromFile($png)
        try{
            if($image.Width -ne $size -or $image.Height -ne $size){throw "Wrong resolution for $key"}
            $opaque=0
            for($x=0;$x -lt $size;$x++){
                for($y=0;$y -lt $size;$y++){
                    $pixel=$image.GetPixel($x,$y)
                    if(!$pixel.A){continue}
                    if(!$x -or !$y -or $x -eq $size-1 -or $y -eq $size-1){throw "Clipped $key"}
                    if($xeno -and ($pixel.R -ne $pixel.G -or $pixel.G -ne $pixel.B)){throw "Color in $key"}
                    if($pixel.A -gt 240){$opaque++}
                }
            }
            if($opaque -lt .08*$size*$size){throw "Sparse $key"}
        }finally{$image.Dispose()}
        $expected[$def.defName]="$($def.defName) $size $path"
    }
}
if($expected.Count -ne 27){throw 'Check gallery coverage against current definition count'}
"PASS $($expected.Count) distinct icons, dimensions, margins and tint masks"
foreach($profile in $Profiles){
    $actual=Get-Content "$profile/icons.txt"
    foreach($line in $expected.Values){
        if($actual -cnotcontains $line){throw "Missing live texture $line in $profile"}
    }
    if(Select-String -Path "$profile/log.txt" -Pattern ' ERROR | ERR |Exception:|XML error' -Quiet){throw "Review $profile/log.txt"}
    "PASS $($actual[0]) game textures"
}
