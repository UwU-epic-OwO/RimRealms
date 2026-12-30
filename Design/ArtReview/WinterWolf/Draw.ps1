# Local art study. Writes only to the sibling Pilot folder.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,PresentationFramework,WindowsBase
. "$PSScriptRoot/../../../Tools/SpriteDrawing.ps1"
$folder=Join-Path $PSScriptRoot Pilot
New-Item -ItemType Directory -Force $folder | Out-Null
$outline=$false
$ink='0D0D10'
$white='FFFDF5'
$fur='E0E7EB'
$blue='A0B4C5'
$deep='6B8092'

# A soft dab fades to the same hue at zero opacity. Clip it to the coat
# so only the interior of the animal picks up the powdery blue shadow.
function Airbrush($tone,$x,$y,$rx,$ry,$opacity=1){
    $color=ColorValue $tone
    $clear=[Windows.Media.Color]::FromArgb(0,$color.R,$color.G,$color.B)
    $brush=[Windows.Media.RadialGradientBrush]::new($color,$clear)
    $brush.Opacity=$opacity
    $ctx.DrawEllipse($brush,$null,[Windows.Point]::new($x,$y),$rx,$ry)
}
# Blur a separate drawing, then composite it below the sharp pen strokes.
function Feather($radius,[scriptblock]$draw){
    $layer=[Windows.Media.DrawingVisual]::new()
    & {
        $ctx=$layer.RenderOpen()
        & $draw
        $ctx.Close()
    }
    $layer.Effect=[Windows.Media.Effects.BlurEffect]::new()
    $layer.Effect.Radius=$radius
    $layer.Effect.KernelType='Gaussian'
    $bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new(256,256,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($layer)
    $ctx.DrawImage($bitmap,[Windows.Rect]::new(0,0,256,256))
}
function Draw-Profile {
    Shape $ink 'M81,110 C44,107 40,151 5,161 Q26,176 52,164 L47,169 Q69,166 85,146Z'
    $brushPath='M79,115 C48,114 43,151 13,161 Q35,168 59,154 L55,161 L76,144Z'
    Shape $blue $brushPath
    $ctx.PushClip([Windows.Media.Geometry]::Parse($brushPath))
    Airbrush $white 44 132 42 24
    Airbrush $deep 60 151 33 18
    Airbrush $white 21 157 27 21
    $ctx.Pop()

    Shape $ink 'M54,154 C52,124 72,92 98,100 C121,107 132,101 155,89 L151,84 L174,84 L186,106 L210,118 Q202,132 193,156 Q188,188 164,182 C144,178 127,159 107,161 C93,163 84,183 68,177 Q56,173 54,154Z'
    $flank='M60,154 C57,123 74,98 96,104 C119,111 135,107 159,91 L178,96 L201,119 Q190,139 187,156 Q181,182 162,174 C137,161 125,150 106,155 C89,158 84,175 70,171 Q62,167 60,154Z'
    Shape $fur $flank
    $ctx.PushClip([Windows.Media.Geometry]::Parse($flank))
    Airbrush $white 105 110 72 34
    Airbrush $deep 103 153 68 28
    Airbrush '7D97B0' 157 168 57 34
    Airbrush $white 75 164 29 33
    Airbrush 'FFF5DC' 85 154 24 21 0.8
    Airbrush 'FFFAEB' 112 144 39 13 0.86
    Airbrush $white 144 152 26 15 0.64
    Feather 6 {
        Shape '7891A8' 'M134,117 Q150,151 174,154 L165,164 Q186,159 196,129Z'
    }
    $ctx.Pop()

    # Vary the distance between both edges of the ink, from a fine point
    # at the withers to a broad sweep across the bottom of the mane.
    Shape $ink 'M199,105 Q193,131 169,131 Q146,128 126,114 Q139,115 144,109 L133,109 Q151,101 151,95 L138,96 Q153,79 181,79Z'
    Shape $fur 'M197,105 Q189,128 169,128 Q150,126 135,117 Q150,114 154,104 L146,105 Q157,99 160,90 L147,93 Q159,81 181,83Z'
    Airbrush $white 168 103 22 19
    Feather 4 {
        Shape $ink 'M138,118 C148,130 167,129 173,133 C172,140 162,144 154,146 Q165,145 168,136 Q151,135 138,118Z'
    }
    Shape $ink 'M133,115 C146,126 165,127 174,130 Q173,138 159,142 Q169,136 168,133 Q147,131 133,115Z'

    Shape $ink 'M172,98 Q165,82 167,68 Q181,71 191,80 Q199,70 207,67 L210,86 Q220,92 226,104 Q238,110 250,112 Q252,127 238,131 Q226,134 211,131 Q204,139 192,141 L198,131 Q181,134 174,129 Q182,128 184,123 Q173,123 163,115 Q172,115 175,106 L166,109Z'
    Shape $fur 'M178,97 Q172,86 171,74 L191,85 L204,73 L205,89 Q216,94 222,108 L246,116 Q243,130 210,126 L201,134 L204,125 Q194,130 184,129 L193,120 Q180,121 171,116 Q181,111 181,102 L173,105Z'
    Shape $deep 'M174,80 Q181,82 187,89 L178,94Z M197,84 L202,78 L202,86Z'
    Airbrush $blue 193 106 21 13
    Airbrush $white 202 96 12 9
    Airbrush $white 212 117 22 10
    Airbrush $white 229 119 14 7
    # One ink shape joins a flick of upper lid to a rounded pupil.
    Shape $ink 'M199,99 Q204,100 210,100 Q216,101 214,107 C211,112 203,109 205,103 Q200,102 198,98Z'
    Shape $ink 'M236,111 Q244,109 249,114 L245,121 Q237,121 236,111Z M212,120 Q232,125 246,118 Q237,128 212,120Z'
}
function Draw-Body {
    Shape $ink 'M149,78 Q148,23 108,4 Q99,29 107,46 L102,42 L107,77Z'
    Shape $blue 'M142,70 Q140,29 111,12 Q103,32 114,53 L108,49 L114,71Z'
    Airbrush $white 115 29 9 17
    Shape $ink 'M128,42 C97,42 81,58 85,83 C91,107 94,111 81,137 Q62,190 128,200 Q194,190 175,137 C162,111 165,107 171,83 C175,58 159,42 128,42Z'
    $body='M128,46 C101,46 87,61 91,82 C97,107 101,113 87,139 Q69,186 128,194 Q187,186 169,139 C155,113 159,107 165,82 C169,61 155,46 128,46Z'
    Shape $blue $body
    $ctx.PushClip([Windows.Media.Geometry]::Parse($body))
    Airbrush $white 128 89 54 87
    Airbrush $fur 128 148 55 63
    Both {
        Airbrush 'FFF8E8' 99 75 18 38
        Airbrush $deep 91 114 17 32 0.72
    }
    Airbrush $white 128 65 30 45
    $ctx.Pop()
}
function Draw-Head {
    Shape $ink 'M128,105 Q95,104 86,137 L91,133 Q86,151 74,161 L84,158 L79,178 L128,200 L177,178 L172,158 L182,161 Q170,151 165,133 L170,137 Q161,104 128,105Z'
    Shape $fur 'M128,109 Q103,109 94,128 L100,124 Q95,145 82,157 L93,152 L86,174 L128,194 L170,174 L163,152 L174,157 Q161,145 156,124 L162,128 Q153,109 128,109Z'
    Airbrush $white 128 134 32 25
    Shape $ink 'M128,152 L117,153 Q105,139 97,134 L97,168 Q94,177 85,184 L95,182 L92,195 Q105,197 109,207 L116,225 Q128,235 140,225 L147,207 Q151,197 164,195 L161,182 L171,184 Q162,177 159,168 L159,134 Q151,139 139,153Z'
    Shape $fur 'M128,157 L115,158 L101,143 L102,170 L94,179 L102,176 L98,192 Q109,196 114,207 L120,222 Q128,228 136,222 L142,207 Q147,196 158,192 L154,176 L162,179 L154,170 L155,143 L141,158Z'
    Airbrush $white 128 197 19 24
    Both {
        Shape $deep 'M104,152 Q110,155 115,163 L105,169Z'
        Airbrush $blue 112 185 13 15
        Airbrush $white 110 177 10 6
        Shape $ink 'M104,182 Q108,184 115,184 C122,185 120,195 114,194 Q109,193 110,187 Q105,186 103,181Z'
    }
    Shape $ink 'M119,215 Q128,211 137,215 Q137,222 128,224 Q119,222 119,215Z'
}
function Draw-Rear {
    Feather 5 {
        Shape $deep 'M91,95 Q104,123 128,134 Q152,123 165,95Z'
        Shape $deep 'M92,100 Q103,120 128,129 Q153,120 164,100 Q155,125 128,133 Q101,125 92,100Z'
    }
    Shape $ink 'M128,39 L117,41 Q108,35 97,29 L96,60 Q91,77 77,88 L86,87 Q81,100 74,105 L90,102 L86,116 Q98,114 104,109 Q113,123 128,130 Q143,123 152,109 Q158,114 170,116 L166,102 L182,105 Q175,100 170,87 L179,88 Q165,77 160,60 L159,29 Q148,35 139,41Z'
    Shape $fur 'M128,44 L115,46 L101,39 L101,62 Q96,77 85,85 L94,82 Q93,92 82,101 L97,97 L92,112 L106,104 Q115,117 128,125 Q141,117 150,104 L164,112 L159,97 L174,101 Q163,92 162,82 L171,85 Q160,77 155,62 L155,39 L141,46Z'
    Airbrush $white 128 76 34 33
    Airbrush $blue 128 111 19 13
    Both { Shape $blue 'M102,41 L115,46 L103,57Z' }
}
foreach($dir in 'east','south','north'){
    $north=$dir -eq 'north'
    $visual=[Windows.Media.DrawingVisual]::new()
    $ctx=$visual.RenderOpen()
    if($dir -eq 'east'){ Draw-Profile }
    else{
        ReverseBody { Draw-Body }
        if($north){Draw-Rear}else{Draw-Head}
    }
    $ctx.Close()
    SaveSprite $visual 256 256 "$folder/WinterWolf_$dir.png"
}
