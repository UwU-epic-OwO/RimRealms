# Optional local comparison against the installed UNAGI Biotech attachment.
param([Parameter(Mandatory)][string]$GameDir,
      [string]$WorkshopDir='D:\Steam\steamapps\workshop\content\294100')
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$refDir="$WorkshopDir/3287187828/Textures/Things/Pawn/Humanlike/HeadAttachments/PointedEars"
foreach($dir in 'south','east','north'){
    $reference=[Drawing.Bitmap]::FromFile("$refDir/PointedEars_$dir.png")
    $study=[Drawing.Bitmap]::FromFile("$GameDir/Mods/FolkStudy/Textures/FolkStudy/Elf_$dir.png")
    try {
        if($study.Size -ne $reference.Size){throw "Different canvas sizes for $dir"}
        # Opaque skin alone passes coverage. Check the dark temple edge on both roots.
        if($dir -eq 'south'){
            foreach($row in @(@(270,184),@(285,188),@(300,194))){
                $y,$edge=$row
                foreach($x in $edge,(511-$edge)){
                    $step=if($x -lt 256){1}else{-1}
                    if($study.GetPixel(($x-$step),$y).A -lt 128 -or $study.GetPixel(($x+2*$step),$y).A -ge 128){
                        throw "Front root off cheek contour near x=$x y=$y"
                    }
                }
            }
            foreach($y in 266..305){
                foreach($start in 172,310){
                    $ink=0
                    for($x=$start;$x -lt $start+26;$x++){
                        $pixel=$study.GetPixel($x,$y)
                        if($pixel.A -ge 180 -and $pixel.R -lt 65){$ink++}
                    }
                    if($ink -lt 4){throw "Missing front ear outline near x=$start y=$y"}
                }
            }
        }
        $miss=0
        $count=0
        for($x=0;$x -lt $study.Width;$x++){
            for($y=0;$y -lt $study.Height;$y++){
                if($reference.GetPixel($x,$y).A -lt 180){continue}
                $count++
                # The front root sits four drawing units outward to clear the cheek.
                # Check the inset reference there and the original footprint everywhere else.
                $sample=$x
                if($dir -eq 'south'){
                    if($x -ge 180 -and $x -lt 256){$sample-=8}
                    if($x -ge 256 -and $x -lt 332){$sample+=8}
                }
                if($study.GetPixel($sample,$y).A -lt 128){$miss++}
            }
        }
        if(!$count -or $miss){throw "$dir missed $miss of $count reference pixels"}
        "$dir covered $count reference pixels"
    } finally {
        $reference.Dispose()
        $study.Dispose()
    }
}
