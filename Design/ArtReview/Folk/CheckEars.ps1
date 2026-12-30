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
        $miss=0
        $count=0
        for($x=0;$x -lt $study.Width;$x++){
            for($y=0;$y -lt $study.Height;$y++){
                if($reference.GetPixel($x,$y).A -lt 180){continue}
                $count++
                if($study.GetPixel($x,$y).A -lt 128){$miss++}
            }
        }
        if(!$count -or $miss){throw "$dir missed $miss of $count reference pixels"}
        "$dir covered $count reference pixels"
    } finally {
        $reference.Dispose()
        $study.Dispose()
    }
}
