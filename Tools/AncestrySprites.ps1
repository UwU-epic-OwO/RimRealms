# Original directional head attachments. Coordinates use a 128-unit head canvas.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$root=Join-Path $PSScriptRoot '../Addons/RimRealmsAncestors/Textures/RimRealms/Ancestries'
New-Item -ItemType Directory -Force -Path $root | Out-Null
function Draw-CrestShape([string]$color,[double[]]$coords,[float]$edge=0) {
    $points=for($i=0;$i -lt $coords.Length;$i+=2){
        [Drawing.PointF]::new($coords[$i],$coords[$i+1])
    }
    $brush=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml("#$color"))
    $g.FillPolygon($brush,[Drawing.PointF[]]$points)
    $brush.Dispose()
    if($edge -gt 0){
        $pen=[Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml('#30292a'),$edge)
        $pen.LineJoin='Round'
        $g.DrawPolygon($pen,[Drawing.PointF[]]$points)
        $pen.Dispose()
    }
}
foreach($item in 'Halo','Crest','Tusks','Marks'){
    foreach($face in 'south','east','north'){
        $bmp=[Drawing.Bitmap]::new(256,256)
        $g=[Drawing.Graphics]::FromImage($bmp)
        $g.SmoothingMode='AntiAlias'
        $g.ScaleTransform(2,2)
        if($item -eq 'Halo'){
            foreach($layer in @(@('6C4920',4.2),@('FFCD58',2.8),@('FFF9C7',1.3))){
                $pen=[Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml('#'+$layer[0]),[float]$layer[1])
                $g.DrawEllipse($pen,43,24,42,10)
                $pen.Dispose()
            }
            Draw-CrestShape FFF4BC (64,27,66,32,70,34,66,35,64,40,62,35,58,34,62,32) .65
        }else{
            foreach($side in 1,-1){
                $state=$g.Save()
                if($side -lt 0){$g.TranslateTransform(128,0);$g.ScaleTransform(-1,1)}
                if($face -eq 'east'){
                    if($side -lt 0){$g.Restore($state);continue}
                    if($item -eq 'Crest'){$g.TranslateTransform(139,0);$g.ScaleTransform(-1,1)}
                    if($item -eq 'Tusks'){$g.TranslateTransform(11,0)}
                    if($item -eq 'Marks'){$g.TranslateTransform(-8,0)}
                }
                if($item -eq 'Crest'){
                    Draw-CrestShape B87537 (74,51,83,44,88,34,89,27,93,37,91,46,85,55,78,57) 1.65
                    Draw-CrestShape E4AB54 (75,51,84,44,89,31,90,40,86,48,79,54)
                    Draw-CrestShape FFE1A0 (84,44,89,31,88,39)
                    Draw-CrestShape 87522D (80,46,89,49,88,50)
                    Draw-CrestShape 87522D (85,40,92,42,91,43)
                }
                if($face -ne 'north' -and $item -eq 'Tusks'){
                    $g.TranslateTransform(-2,0)
                    Draw-CrestShape F9E7BD (70,81,74,78,77,72,78,79,76,84,71,84) 1.2
                    Draw-CrestShape D2B390 (71,82,77,79,75,83,72,83)
                }
                if($face -ne 'north' -and $item -eq 'Marks'){
                    Draw-CrestShape 353540 (64,47,68,52,64,60,60,52)
                    Draw-CrestShape 353540 (70,51,78,54,75,56,68,57)
                    Draw-CrestShape 454553 (77,75,84,70,80,78,73,83)
                    Draw-CrestShape 454553 (73,74,75,74,72,80,70,80)
                }
                $g.Restore($state)
            }
        }
        $g.Dispose()
        $bmp.Save((Join-Path $root "${item}_$face.png"),[Drawing.Imaging.ImageFormat]::Png)
        $bmp.Dispose()
    }
}
