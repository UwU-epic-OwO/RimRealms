# The drawing space is 256 units, even on the 512 px animation plates.
. "$PSScriptRoot/../../Tools/CreaturePaint.ps1"
$outline=$false

# Static portraits only. One solid oval at each socket, even on tinted heads.
function DotEye($x,$y){
    Oval '100D10' $x $y 5.2 6.1
}

# Use curved shadow boundaries and control contrast separately from softness.
function Plane($tone,$path,$opacity){
    $ctx.PushOpacity($opacity)
    Shape $tone $path
    $ctx.Pop()
}
function ModelHead($path,$base,$edge,$shadow,[scriptblock]$paint){
    Shape $base $path
    $ctx.PushClip([Windows.Media.Geometry]::Parse($path))
    # Dragonborn use separate cheek plates in place of the shared shadows.
    if($shadow -and $side){
        Plane $shadow 'M75 102 Q95 142 137 144 Q127 148 143 162 Q157 168 176 158 L175 180 L74 176Z' .38
        Airbrush $shadow 103 144 33 21 .32
    }elseif($shadow){
        Both {
            Plane $shadow 'M79 104 C90 146 101 162 128 166 L128 181 L73 176Z' .42
            Airbrush $shadow 88 145 20 29 .27
        }
    }
    & $paint
    $ctx.Pop()
    Seam $edge $path 5.7
}

function CheekLight($x,$y,$shade){
    $ctx.PushTransform([Windows.Media.TranslateTransform]::new($x,$y))
    Plane $shade 'M-15 -12 Q-2 -6 10 -10 Q5 1 -9 0 L-4 3 Q-14 0 -15 -12Z' .42
    Airbrush 'FFFEF9' -4 4 15 6 .52
    $ctx.Pop()
}

function NoseLight($width,$shade){
    $ctx.PushTransform([Windows.Media.TranslateTransform]::new(128,143))
    $ctx.PushTransform([Windows.Media.ScaleTransform]::new(($width/14),1))
    Plane $shade 'M-14 0 Q-9 -1 -6 -6 Q2 -3 10 -5 L14 0 Q2 9 -14 0Z' .61
    Airbrush 'FFF9EF' -2 -6 12 5 .66
    $ctx.Pop()
    $ctx.Pop()
}

function ProfileLight($x,$y,$shade){
    $ctx.PushTransform([Windows.Media.TranslateTransform]::new($x,$y))
    Plane $shade 'M-15 -13 Q-2 -7 11 -12 Q8 -3 -8 -2 L-4 0 Q-14 -1 -15 -13Z' .46
    Airbrush 'FFFFFF' -8 2 14 6 .5
    $ctx.Pop()
}
