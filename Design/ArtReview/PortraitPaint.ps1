# The drawing space is 256 units, even on the 512 px animation plates.
. "$PSScriptRoot/../../Tools/CreaturePaint.ps1"
$outline=$false

# Soften the interior paint before inking. Never diffuse the final silhouette,
# an expression plate, or the boundary between a moving part and the face.
function ModelHead($path,$base,$edge,$shadow,[scriptblock]$paint){
    Shape $base $path
    $ctx.PushClip([Windows.Media.Geometry]::Parse($path))
    Airbrush 'FFFFFF' 120 104 49 51 .82
    if($side){
        Airbrush $shadow 99 144 45 39 .72
        Airbrush $shadow 134 166 54 24 .72
        Airbrush 'FFFDFC' 149 108 32 40 .8
    }else{
        Both {
            Airbrush $shadow 87 142 23 50 .76
            Airbrush $shadow 106 166 33 17 .7
        }
        Airbrush 'FFFDFC' 128 125 23 49 .78
    }
    & $paint
    $ctx.Pop()
    Seam $edge $path 5.7
}

function CheekLight($x,$y,$shade){
    Airbrush $shade $x ($y-9) 19 11 .81
    Airbrush 'FFFEF9' ($x-4) ($y+2) 15 7 .94
    Airbrush $shade ($x-6) ($y+10) 15 6 .38
}

function NoseLight($width,$shade){
    Both { Airbrush $shade (128-$width*.73) 138 ($width*.52) 13 .6 }
    Airbrush $shade 128 146 ($width+4) 6 .98
    Airbrush 'FFFEF3' 128 137 $width 9 1
    Airbrush 'FFFFFF' 127 132 ($width*.46) 14 .85
}

function ProfileLight($x,$y,$shade){
    Airbrush $shade $x ($y-10) 18 12 .87
    Airbrush 'FFFFFF' ($x-7) $y 17 9 .87
    Airbrush $shade ($x-10) ($y+7) 17 8 .49
}
