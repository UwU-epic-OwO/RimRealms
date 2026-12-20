# pwsh -STA -File Tools/SpiritSprites.ps1 -Preview Tests/Probe/Spirits.png
# 256 px body coordinates. Render the silhouette first so intersecting shapes
# share an exterior outline. Give seams a local tint and a much lighter stroke.
param([string]$Preview)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,PresentationFramework,WindowsBase
$folder=Join-Path $PSScriptRoot '../Textures/Things/RimRealms/Spirits'
$ink='211F1E'
function ColorValue($hex){[Windows.Media.ColorConverter]::ConvertFromString("#$hex")}
function Paint($tone){
    if(!$tone){return}
    $ends=$tone.Split('/')
    if($ends.Count -eq 2){return [Windows.Media.LinearGradientBrush]::new((ColorValue $ends[0]),(ColorValue $ends[1]),90)}
    [Windows.Media.SolidColorBrush]::new((ColorValue $tone))
}
function Shape($tone,$path,$line='',$weight=2){
    if($outline -and !$tone){return}
    $fill=Paint $tone
    if($outline){$line=$ink;$weight=8}
    $pen=if($line){
        $p=[Windows.Media.Pen]::new((Paint $line),$weight)
        $p.LineJoin='Round';$p.StartLineCap='Round';$p.EndLineCap='Round';$p
    }
    $ctx.DrawGeometry($fill,$pen,[Windows.Media.Geometry]::Parse($path))
}
function Seam($color,$path,$w=1.8){Shape '' $path $color $w}
function Oval($tone,$x,$y,$rx,$ry){
    $pen=if($outline){[Windows.Media.Pen]::new((Paint $ink),8)}
    $ctx.DrawEllipse((Paint $tone),$pen,[Windows.Point]::new($x,$y),$rx,$ry)
}
function Ring($x,$y,$w){
    if(!$outline){$ctx.DrawEllipse($null,[Windows.Media.Pen]::new((Paint 'E9BE64'),4.5),[Windows.Point]::new($x,$y),$w,6)}
}
function Both([scriptblock]$paintPart,[bool]$a=$true,[bool]$b=$true){
    if($a){& $paintPart}
    if($b){
        $ctx.PushTransform([Windows.Media.ScaleTransform]::new(-1,1,128,128))
        & $paintPart
        $ctx.Pop()
    }
}
function ReverseBody([scriptblock]$body){
    if($north){$ctx.PushTransform([Windows.Media.ScaleTransform]::new(1,-1,128,128))}
    & $body
    if($north){$ctx.Pop()}
}
function Lion {
    $mane='795538/63442F';$wing='D9CEB8/C8B89E';$fur='BB915F/AB8356'
    if($side){
        if($far){Shape 'BFB198' 'M51,106 Q80,65 165,98 L175,136 Z'}
        Shape $fur 'M13,138 C14,86 92,85 157,94 Q203,95 192,168 C139,192 12,197 13,138Z'
        if($near){
            Shape '967044' 'M31,143 Q93,172 156,132 Q93,171 31,143Z'
            Shape $wing 'M159,107 Q110,89 34,142 Q26,157 66,145 Q51,164 94,149 Q85,163 122,148 Q119,158 158,134Z'
            Seam 'B59A73' 'M49,141 Q64,120 93,112 M78,146 Q94,124 110,119 M109,147 Q119,130 132,124'
        }
        Shape $mane 'M150,109 L137,111 Q145,98 158,98 L149,93 Q176,79 207,99 Q224,134 199,165 L196,156 Q188,178 167,182 L168,172 L161,177 Q148,167 151,144 L142,151 Q141,124 150,109Z' '59402B'
        Shape 'CBA46D' 'M196,112 Q215,106 226,124 L244,136 Q245,151 227,151 L197,147 Q186,139 196,112Z'
        Oval 'CBA46D' 192 112 10 12
        Oval 'B38B57' 192 112 6 8
        Oval $ink 219 126 3.7 3.7
        Shape $ink 'M236,136 L245,134 L242,142Z'
        Ring 181 87 21
        return
    }
    ReverseBody {
        Oval $fur 128 115 68 89
        Both {
            Shape $wing 'M80,62 Q45,78 48,134 Q48,142 54,135 Q51,167 59,157 Q65,188 80,162 Q98,143 88,97 Q86,57 80,62Z'
            Seam 'B19672' 'M55,124 Q63,100 81,94 M63,145 Q66,127 82,117'
        } $first $second
    }
    if(!$north){Shape $mane 'M128,114 Q120,105 104,111 L111,119 Q87,115 76,135 L87,133 Q65,150 76,180 L82,176 Q78,191 94,205 L96,199 Q102,215 116,219 L116,215 L128,227 L140,215 L140,219 Q154,215 160,199 L162,205 Q178,191 174,176 L180,180 Q191,150 169,133 L180,135 Q169,115 145,119 L152,111 Q136,105 128,114Z' '553B28'}
    if($north){
        Oval $mane 128 67 53 43
        Both {Oval '886344' 102 39 10 10}
        Ring 128 51 22
    }else{
        Both {Oval 'CDA56F' 104 148 11 12;Oval 'AF8655' 104 148 7 8}
        Shape 'CDA56F' 'M128,156 C111,130 94,162 110,184 Q113,204 128,204 Q143,204 146,184 C162,162 145,130 128,156Z'
        Both {Oval $ink 116 172 3.9 3.9}
        Shape $ink 'M121,190 Q128,188 135,190 Q128,201 121,190Z'
        Ring 128 98 23
    }
}
function Dragon {
    $hide='606F81/516073';$wing='8E9EB1/818FA4';$horn='D9B576';$belly='BD945B'
    if($side){
        if($far){Shape '8292A6' 'M80,112 Q106,71 180,103 L179,129Z'}
        Shape $hide 'M10,111 Q26,152 76,116 Q105,91 149,102 Q179,112 195,102 Q224,112 202,142 Q172,205 78,175 Q9,153 10,111Z'
        Shape $belly 'M138,179 Q158,169 169,152 Q188,128 206,136 Q185,173 138,179Z'
        Seam '946E43' 'M185,139 Q193,144 200,144 M173,151 Q179,156 190,155 M162,163 Q168,168 177,166'
        Shape $horn 'M200,113 Q195,94 172,89 Q181,102 184,115Z' '9E804C'
        Shape '627184' 'M182,108 Q204,100 222,120 Q246,130 244,140 Q241,147 226,144 L204,141 Q179,141 182,108Z'
        Shape $horn 'M198,115 Q190,104 161,101 Q169,111 190,117 Q200,121 198,115Z' '927143' 1.3
        Oval $ink 215 125 3.5 3.5
        Oval '37414B' 237 134 3.5 2
        if($near){
            Shape $wing 'M168,108 Q120,87 70,154 Q103,138 122,161 Q147,140 171,150 Q158,130 168,108Z'
            Seam '637387' 'M164,109 Q124,107 81,145 M164,109 Q138,117 123,155'
        }
        return
    }
    ReverseBody {
        Shape $hide 'M99,77 Q100,13 151,26 Q118,37 155,57 Q186,76 182,123 Q178,191 128,197 Q64,195 74,104 Q78,82 99,77Z'
        Both {
            Shape $wing 'M97,66 Q46,91 53,145 Q64,142 72,178 Q78,130 108,122 Q85,102 97,66Z'
            Seam '637387' 'M93,85 Q68,99 57,134 M96,101 Q73,116 69,152'
        } $first $second
    }
    if($north){
        Oval '59687A' 128 70 35 39
        Both {Shape $horn 'M107,58 Q95,64 102,97 Q114,80 115,64Z'}
    }else{
        Oval $belly 128 195 29 30
        Shape '617184' 'M128,153 C90,150 88,185 108,206 Q128,229 148,206 C168,185 166,150 128,153Z'
        Both {
            Shape $horn 'M109,165 Q95,168 102,132 Q103,129 105,135 Q106,147 116,155 Q118,162 109,165Z'
            Oval $ink 115 184 3.7 3.7
            Oval '37414B' 121 205 2.2 3
        }
    }
}

function Twig {
    $stem='654A38'
    Seam $stem 'M116,157 Q99,135 107,104 M104,132 Q88,124 85,109 M100,125 L79,119 M105,122 L115,111' 5
    foreach($p in @(@(80,117),@(108,103))){
        $x=$p[0];$y=$p[1]
        Oval 'D9958A' $x $y 7 4
        Oval 'D9958A' $x $y 4 7
        Oval 'EAC298' $x $y 2 2
    }
}
function Canine {
    $coat=if($fox){'8B9472'}else{'8C503B'}
    $shade=if($fox){'676F51'}else{'69392C'}
    $face=if($fox){'DCCCB0'}else{'90553D'}
    $horn='514944'
    if($side){
        if(!$fox -and $whole){
            Shape 'CA6939' 'M50,156 Q9,155 12,115 Q20,124 21,116 Q20,93 38,80 Q29,92 43,101 Q59,116 52,146Z'
            Shape 'E5A251' 'M41,143 Q18,127 34,107 Q35,119 44,122 Q50,128 41,143Z'
        }
        Shape $coat 'M32,146 Q43,134 67,122 Q109,92 166,108 Q202,108 202,152 Q197,184 99,180 Q41,181 32,146Z'
        if($fox){
            Shape $coat 'M129,117 Q81,97 60,118 Q41,123 23,114 Q7,161 52,173 Q79,177 94,150 L83,152 Q104,124 129,117Z'
            Shape $face 'M77,111 Q62,122 60,131 L72,133 Q63,145 55,146 L66,151 Q52,161 41,164 Q12,155 23,114 Q37,125 51,115 Q64,111 77,111Z'
            Seam $shade 'M130,116 Q110,116 85,149 L95,147 Q78,177 56,173 M115,172 Q138,165 149,136'
        }else{
            Seam $shade 'M40,141 Q56,161 91,132 Q106,119 135,116 M67,169 Q90,170 119,138'
            Shape $horn 'M208,108 Q204,72 152,82 Q166,100 208,108Z' '382F29'
        }
        Shape $coat 'M208,137 Q193,169 171,173 L175,162 L160,168 L163,145 L148,150 Q153,128 168,119 L150,119 Q159,105 182,101 Q211,86 226,120 L244,132 Q241,148 208,137Z' $shade
        Shape $face 'M205,139 Q202,119 214,115 Q223,113 228,122 L244,132 Q243,149 205,139Z'
        if($fox){
            Shape $coat 'M185,113 Q168,103 170,76 Q191,79 201,102Z' $shade
            Shape $face 'M183,105 Q174,98 174,84 Q189,87 193,99 Q177,90 183,105Z'
            if($whole){
                $ctx.PushTransform([Windows.Media.TranslateTransform]::new(88,-58))
                Twig
                $ctx.Pop()
            }
        }else{
            Shape $horn 'M206,106 Q205,83 163,89 Q149,90 140,81 Q143,102 171,102 Q185,101 194,112 Q204,115 206,106Z' '372D27'
        }
        Oval $ink 222 122 3.6 3.6
        Shape $ink 'M237,130 L245,130 L242,137Z'
        return
    }
    if($north){$ctx.PushTransform([Windows.Media.ScaleTransform]::new(1,-1,128,128))}
    Oval $coat 128 121 69 81
    if($fox){
        Shape $face 'M77,72 Q126,-17 179,72 L163,62 L159,85 L147,68 Q145,83 128,96 Q110,83 109,68 L96,85 L93,63Z'
    }elseif($whole){
        Shape 'C56B3D' 'M128,89 Q122,74 111,68 Q83,39 135,15 Q120,33 141,42 L143,32 Q169,62 138,76Z' $shade
        Shape 'E6A457' 'M128,82 Q125,68 113,57 Q111,47 119,40 Q118,55 134,59 L137,50 Q148,60 128,82Z'
    }
    Both {Seam $shade 'M68,128 Q74,98 92,90'}
    Shape $coat 'M67,133 L54,141 L70,165 L66,177 L79,173 L81,201 L90,194 L99,208 L128,219 L157,208 L166,194 L175,201 L177,173 L190,177 L186,165 L202,141 L189,133Z'
    if(!$north){
        Shape $face 'M95,193 Q100,165 128,195 Q155,165 161,193 C159,211 144,208 139,224 Q128,236 117,224 C112,208 96,211 95,193Z'
        Both {Oval $ink 116 200 3.7 3.7}
        Shape $ink 'M122,219 Q128,216 134,219 Q128,228 122,219Z'
    }else{Oval $coat 128 187 33 34}
    if($fox){
        Both {
            Shape $coat 'M92,181 Q80,164 83,136 Q109,143 113,163Z' $shade
            Shape $face 'M96,173 Q86,164 87,144 L106,163Z'
            if($whole){Twig}
        }
    }else{
        Both {
            Shape $horn 'M108,174 Q85,164 87,141 Q85,121 104,107 Q96,126 112,141 Q124,170 108,174Z' '362E2A'
        }
    }
    if($north){$ctx.Pop()}
}
function Limb {
    if($brass){
        Oval 'A48756' 54 111 22 25
        Seam '765D39' 'M32,110 C32,79 76,78 76,110 Q76,138 54,136 Q32,136 32,110Z' 2.5
        Shape 'B3925E' 'M43,109 Q52,99 62,110 L54,179 L29,171Z' '71593A' 2.4
        Shape '87745A/675944' 'M22,157 L66,165 Q74,168 73,179 L64,219 Q63,225 53,224 L15,217 Q8,216 10,201 L14,167 Q15,160 22,157Z' '493E32' 2.4
        Seam '67553F' 'M14,180 L63,189 L68,189'
    }else{
        Shape '918478/796D62' 'M14,170 L28,136 L57,129 L75,153 L98,160 L106,196 L88,207 L85,219 L42,222 L22,206Z' '51483E' 2.7
        Seam '62594F' 'M19,191 L46,158 L74,153 M30,142 L46,158 M47,221 L38,201 M69,220 L61,199 M87,207 L83,188'
    }
}
function Guardian {
    $base=if($brass){'AC8D58/937443'}else{'94887C/7C7166'}
    $edge=if($brass){'735934'}else{'60574D'}
    if($side -and $far){
        $ctx.PushTransform([Windows.Media.ScaleTransform]::new(-1,1,128,128))
        Limb
        $ctx.Pop()
    }
    if($brass){
        Shape $base 'M44,157 Q36,46 127,36 Q215,35 214,151 Q209,187 157,194 Q128,213 99,194 Q54,184 44,157Z'
        if($side){Seam $edge 'M111,38 Q145,50 152,102 L204,102 M153,102 L144,193 M191,103 Q205,144 190,176' 2.5}
        else{Seam $edge 'M128,38 L128,94 M65,68 Q85,71 96,99 L91,129 L99,192 M191,68 Q172,71 160,99 L166,129 L157,192 M94,99 Q128,89 161,99 M91,129 Q128,139 166,129' 2.5}
    }else{
        Shape $base 'M40,166 L36,129 L58,82 L100,47 L153,47 L194,72 L219,126 L208,174 L172,201 L94,201 L58,181Z'
        if($side){Seam $edge 'M48,133 L86,105 L77,76 M86,105 L117,119 L143,101 Q179,136 216,121 M143,101 L138,77 M119,177 L156,188 L175,172' 2.5}
        else{Seam $edge 'M59,81 L58,113 L85,114 L97,131 L96,147 L82,167 M194,75 L196,115 L171,114 L159,131 L159,147 L174,166 M58,113 L41,141 M196,115 L213,142 M83,168 Q128,189 174,166' 2.5}
        Shape '838245' 'M55,89 Q64,65 85,58 Q89,43 104,48 Q116,31 140,44 Q153,38 157,51 Q180,49 199,83 Q194,101 177,83 Q171,96 161,86 Q149,114 133,94 Q121,105 113,88 Q102,102 91,87 Q82,101 78,92 Q63,109 55,89Z' '626132' 2
    }
    if(!$north){
        $x=if($side){181}else{128}
        $ctx.PushTransform([Windows.Media.TranslateTransform]::new(($x-128),0))
        if($brass -or $core){
            $gem=if($brass){'91C4B0/629C92'}else{'F2C36B/D39242'}
            Shape $gem 'M128,134 L141,152 L128,172 L115,152Z' $edge 2.6
            Seam $edge 'M128,137 L128,168' 1.2
        }else{Shape '534940' 'M128,134 L141,152 L128,172 L115,152Z'}
        if($brass){Seam $ink 'M111,114 Q128,116 148,114' 6}
        else{Both {Oval $ink 118 116 3.6 3.6}}
        $ctx.Pop()
    }
    if($side){
        if($near){
            $ctx.PushTransform([Windows.Media.TranslateTransform]::new(43,0))
            Limb
            $ctx.Pop()
        }
    }else{Both {Limb} $first $second}
}

function SaveSprite($visual,$width,$height,$file){
    $bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new($width,$height,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $encoder=[Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream=[IO.File]::Create($file)
    try{$encoder.Save($stream)}finally{$stream.Dispose()}
}
$legacy=[ordered]@{seraph='celestial';skywyrm='dragon';briar='fey';hellhound='fiend';constructnew='construct';earthnew='earth'}
$sheet=[Windows.Media.DrawingVisual]::new()
$panel=$sheet.RenderOpen()
$panel.DrawRectangle((Paint '7D8271'),$null,[Windows.Rect]::new(0,0,1024,1536))
$row=0
foreach($kind in $legacy.Keys){
    $fox=$kind -eq 'briar'
    $brass=$kind -eq 'constructnew'
    $variants=if($fox -or $kind -eq 'hellhound'){'','_bare'}
        elseif($kind -eq 'earthnew'){'','_l','_r','_lr','_c','_lc','_rc','_lrc'}
        else{'','_leftgone','_rightgone','_grounded'}
    foreach($variant in $variants){
        $whole=!$variant
        $left=$variant -notin '_leftgone','_grounded','_l','_lr','_lc','_lrc'
        $right=$variant -notin '_rightgone','_grounded','_r','_lr','_rc','_lrc'
        $core=$variant -notmatch 'c'
        $i=0
        foreach($direction in 'south','east','north','west'){
            $north=$direction -eq 'north'
            $west=$direction -eq 'west'
            $side=$west -or $direction -eq 'east'
            $first=if($north){$left}else{$right}
            $second=if($north){$right}else{$left}
            $near=if($west){$left}else{$right}
            $far=if($west){$right}else{$left}
            $visual=[Windows.Media.DrawingVisual]::new()
            $ctx=$visual.RenderOpen()
            if($west){$ctx.PushTransform([Windows.Media.ScaleTransform]::new(-1,1,128,128))}
            foreach($outline in $true,$false){
                switch($kind){
                    'seraph'{Lion}
                    'skywyrm'{Dragon}
                    'briar'{Canine}
                    'hellhound'{Canine}
                    default{Guardian}
                }
            }
            if($west){$ctx.Pop()}
            $ctx.Close()
            $bounds=$visual.ContentBounds
            if($bounds.Left -lt 0 -or $bounds.Top -lt 0 -or $bounds.Right -gt 256 -or $bounds.Bottom -gt 256){throw "Clipping $kind$variant $direction $bounds"}
            SaveSprite $visual 256 256 (Join-Path $folder "${kind}${variant}_$direction.png")
            if($whole){
                if(!$west){SaveSprite $visual 256 256 (Join-Path $folder "$($legacy[$kind])_$direction.png")}
                $panel.PushTransform([Windows.Media.TranslateTransform]::new(256*$i,256*$row))
                $panel.DrawDrawing($visual.Drawing)
                $panel.Pop()
            }
            $i++
        }
    }
    $row++
}
$panel.Close()
if($Preview){SaveSprite $sheet 1024 1536 $Preview}
