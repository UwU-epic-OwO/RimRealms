# Recut the paused c268ac1 captures at their native pixel scales.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$frames=@{}
foreach($name in 'Gameplay','South','East','North'){
    $frames[$name]=[Drawing.Bitmap]::FromFile("$PSScriptRoot/$name.png")
}
$font=[Drawing.Font]::new('Segoe UI',11,[Drawing.FontStyle]::Bold)
$small=[Drawing.Font]::new('Segoe UI',10)
function Sheet($file,$rows){
    $extra=if($file -eq 'HeadTurns'){44}else{0}
    $b=[Drawing.Bitmap]::new(1038,(52+136*$rows.Count+$extra))
    $g=[Drawing.Graphics]::FromImage($b)
    $g.Clear([Drawing.Color]::FromArgb(26,32,40))
    $g.DrawString('CAMERA 14', $font,[Drawing.Brushes]::Wheat,165,4)
    $g.DrawString('CAMERA 8.1', $font,[Drawing.Brushes]::Wheat,488,4)
    $j=0
    foreach($label in 'Front','Side','Rear','Front','Side','Rear'){
        $x=if($j -lt 3){165+$j*102}else{488+($j-3)*181}
        $g.DrawString($label,$small,[Drawing.Brushes]::LightGray,$x,26)
        $j++
    }
    $y=51
    foreach($row in $rows){
        $label,$col,$line=$row
        $height=if($label -eq 'Hydra'){180}else{136}
        $mid=$y+$height/2
        $g.DrawLine([Drawing.Pens]::SlateGray,10,$y,1029,$y)
        $g.DrawString($label,$font,[Drawing.Brushes]::White,8,($mid-10))
        for($j=0;$j -lt 3;$j++){
            $x=[math]::Round(60+$col*85.65)
            $cy=[math]::Round(65+$line*85.5+368*$j)
            $w=if($label -eq 'Hydra'){50}elseif($label -eq 'Basilisk'){34}else{40}
            $h=if($label -eq 'Hydra'){51}elseif($label -eq 'Briar fox'){23}else{38}
            if($label -eq 'Mounted' -and $j -eq 1){$x+=8}
            if($label -eq 'Mounted'){$cy-=4}
            $part=$frames.Gameplay.Clone([Drawing.Rectangle]::new(($x-$w),($cy-$h),(2*$w),(2*$h)),$frames.Gameplay.PixelFormat)
            $g.DrawImageUnscaled($part,[int](215+102*$j-$w),[int]($mid-$h))
            $part.Dispose()
            $x=[math]::Round(89+$col*148.1)
            $cy=[math]::Round(106+$line*148.1)
            $frame=$frames[@('South','East','North')[$j]]
            $w=if($label -eq 'Hydra'){89}elseif($label -eq 'Basilisk'){58}else{70}
            $h=if($label -eq 'Hydra'){88}elseif($label -eq 'Briar fox'){47}else{66}
            if($label -eq 'Mounted' -and $j -eq 1){$x+=14}
            if($label -eq 'Mounted'){$cy-=8}
            $part=$frame.Clone([Drawing.Rectangle]::new(($x-$w),($cy-$h),(2*$w),(2*$h)),$frame.PixelFormat)
            $g.DrawImageUnscaled($part,[int](577+181*$j-$w),[int]($mid-$h))
            $part.Dispose()
        }
        $y+=$height
    }
    $b.Save("$PSScriptRoot/$file.png",[Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose()
    $b.Dispose()
}
try {
    Sheet HeadTurns @(
        @('Displacer beast',5,1),@('Basilisk',6,1),@('Owlbear',1,2),@('Troll',2,2),
        @('Winter wolf',1,1),@('Hydra',7,1),@('Mimic',7,2),@('Gelatinous cube',6,2))
    Sheet HeadControls @(
        @('Cougar',4,1),@('Timber wolf',0,1),@('Grizzly',0,2),
        @('Hellhound',2,1),@('Briar fox',3,1),@('Skywyrm',1,0),@('Grounded',2,0),@('Mounted',3,0))
}finally{
    foreach($frame in $frames.Values){$frame.Dispose()}
    $font.Dispose()
    $small.Dispose()
}
