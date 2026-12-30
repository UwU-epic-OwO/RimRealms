# pwsh -STA -File Tools/SpiritSprites.ps1 -Preview Tests/Probe/Spirits.png
# 256 px body coordinates. Render the silhouette first so intersecting shapes
# share an exterior outline. Give seams a local tint and a much lighter stroke.
param([string]$Preview)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,PresentationFramework,WindowsBase
$folder=Join-Path $PSScriptRoot '../Textures/Things/RimRealms/Spirits'
. (Join-Path $PSScriptRoot "SpriteDrawing.ps1")
. "$PSScriptRoot/CreaturePaint.ps1"
function Lion {
    $mane='795538/63442F';$wing='D9CEB8/C8B89E';$fur='BB915F/AB8356'
    if($side){
        if($far){Part 'AD9570' 'M44,121 Q81,90 96,67 Q112,45 136,87 L144,122Z'}
        $body='M20,160 Q14,94 71,104 Q102,110 131,97 Q178,81 192,138 Q195,189 155,188 Q96,158 66,181 Q22,199 20,160Z'
        Shape $fur $body
        Glaze $body '69422C' 120 176 102 42
        Glaze $body 'EDD19D' 54 148 37 28
        if($near){
            Part $wing 'M152,132 C162,39 116,66 84,94 Q53,119 20,125 Q26,137 57,132 Q41,154 83,142 Q69,163 114,146 Q118,159 152,132Z'
            Shape 'AA906B' 'M33,131 Q63,129 106,102 Q87,124 55,135 L64,131 Q46,152 84,139 L90,131 Q75,153 113,142 L123,127 Q126,144 152,127 L152,132 Q118,159 114,146 Q69,163 83,142 Q41,154 57,132Z'
            Airbrush 'FFEDC4' 123 96 24 22
        }
        Feather 4 {Shape '5B3B24' 'M126,109 Q110,146 140,182 L153,134Z'}
        Part $mane 'M132,111 L115,116 Q120,96 140,91 L130,85 Q175,55 210,91 Q228,143 196,163 L197,153 Q191,181 163,193 L163,179 Q154,185 143,185 Q130,166 135,141 Q130,147 120,149 Q121,128 132,111Z'
        Airbrush 'A47B4D' 165 105 36 31
        Part 'CFA874/AD7440' 'M175,109 Q197,81 222,106 L228,122 L243,126 L241,145 Q233,160 206,150 L182,157 L186,143 Q171,132 175,109Z'
        Oval 'D7B176' 176 103 13 13
        Oval '835737' 176 103 8 9
        Shape 'F1D7A3' 'M204,139 Q212,120 235,127 L241,137 Q241,153 211,146Z'
        Lid 214 116
        Shape $ink 'M227,125 L244,125 L239,135 L231,133Z M211,141 Q234,144 236,130 Q238,148 211,141Z'
        Ring 184 64 21
        return
    }
    ReverseBody {
        Oval $fur 128 115 68 89
        Airbrush '83532E' 128 151 63 46
        Both {
            Part $wing 'M80,62 Q45,78 48,134 Q48,142 54,135 Q51,167 59,157 Q65,188 80,162 Q98,143 88,97 Q86,57 80,62Z'
            Seam 'B19672' 'M55,124 Q63,100 81,94 M63,145 Q66,127 82,117'
        } $first $second
    }
    if(!$north){Part $mane 'M128,114 Q120,105 104,111 L111,119 Q87,115 76,135 L87,133 Q65,150 76,180 L82,176 Q78,191 94,205 L96,199 Q102,215 116,219 L116,215 L128,227 L140,215 L140,219 Q154,215 160,199 L162,205 Q178,191 174,176 L180,180 Q191,150 169,133 L180,135 Q169,115 145,119 L152,111 Q136,105 128,114Z'}
    if($north){
        Part $mane 'M128,24 Q183,24 186,80 L177,77 L181,97 L164,91 L155,111 L142,106 L128,120 L114,106 L101,111 L92,91 L75,97 L79,77 L70,80 Q73,24 128,24Z'
        Airbrush 'A77D4B' 128 58 45 28
        Both {Oval $ink 97 42 14 14;Oval '886344' 97 42 10 10}
        Ring 128 51 22
    }else{
        Both {Oval 'CDA56F' 104 148 11 12;Oval 'AF8655' 104 148 7 8}
        Shape 'CDA56F' 'M128,156 C111,130 94,162 110,184 Q113,204 128,204 Q143,204 146,184 C162,162 145,130 128,156Z'
        Both {Lid 116 172 0.84}
        Shape $ink 'M121,190 Q128,188 135,190 Q128,201 121,190Z'
        Ring 128 98 23
    }
}
function Dragon {
    $hide='7388A0/44556B'
    $wing='96AAC0/657E9A'
    $horn='DDB978/B58448'
    if($side){
        if($far){Part '53677F' 'M85,144 Q113,66 147,58 Q166,70 161,136Z'}
        # Curl the tip back under the haunch. Keep the jaw clear of the chest.
        Shape $ink 'M9,106 C35,152 43,100 88,137 L84,176 C58,151 9,185 9,106Z'
        Shape $hide 'M13,116 C33,154 54,113 82,142 L81,165 C52,149 18,176 13,116Z'
        Shape 'B89769' 'M19,136 Q32,154 62,144 L70,157 Q31,161 19,136Z'
        $body='M61,163 C62,132 80,116 112,117 Q142,122 150,101 C162,68 137,70 161,43 L164,55 L181,44 L176,64 L198,72 C179,102 204,110 194,158 Q191,202 159,194 C122,178 119,164 91,186 Q61,204 61,163Z'
        Part $hide $body 4
        Glaze $body 'B2C4CD' 89 142 44 31
        Shape 'C5A16F/9B704B' 'M185,89 Q182,100 191,119 Q207,174 173,193 L154,190 Q181,164 172,126 Q166,102 185,89Z'
        Seam '745138' 'M174,124 Q182,130 194,128 M175,146 Q188,152 195,148 M169,168 Q184,174 190,170' 2.4
        Shape '364759' 'M152,100 Q158,88 152,75 L159,81 L163,67 L172,81 Q164,102 152,100Z'
        Part $horn 'M203,50 Q193,25 163,13 Q178,39 180,54Z' 4
        # Deep cheek behind the tapered snout, with open space below the chin.
        Part $hide 'M163,63 Q170,32 201,39 L214,34 L212,48 Q220,54 224,66 L246,76 L240,94 Q215,108 192,94 L165,102 L173,86 L153,83Z'
        Shape '4C6078' 'M159,80 L181,65 Q185,78 201,79 L178,90 L184,82Z'
        Shape 'ADBBC1' 'M187,85 Q205,72 242,81 L238,93 Q213,105 187,85Z'
        Seam $ink 'M201,87 Q222,94 241,86' 3
        Part $horn 'M186,57 Q169,36 134,32 Q160,47 170,66 Q181,71 186,57Z' 4
        Shape $ink 'M191,52 Q201,58 215,55 Q207,62 204,68 Q195,72 195,61Z'
        Oval $ink 234 77 3 2.5
        if($near){
            Part $wing 'M160,126 Q159,101 131,78 C120,65 103,70 98,88 Q86,125 49,149 Q82,138 96,161 Q124,142 149,156Z'
            Shape '526981' 'M121,85 Q89,134 66,143 Q85,141 96,157 Q119,138 146,151 Q137,122 121,85Z'
            Shape '9EB2C5' 'M158,120 Q127,65 110,86 L96,114 Q110,100 120,96 L97,156 Q115,128 124,99 Q139,127 146,149 L138,108Z'
        }
        return
    }
    ReverseBody {
        Shape $hide 'M101,85 C62,47 111,4 166,19 Q89,22 143,65Z'
        $body='M128,54 C84,56 70,101 82,130 Q60,175 128,190 Q196,175 174,130 C186,101 172,56 128,54Z'
        Shape $hide $body
        Glaze $body '98B1BE' 128 107 49 60
        Both {
            Part $wing 'M101,133 Q64,149 57,169 Q55,146 34,148 Q44,119 29,110 Q59,94 59,71 Q75,36 94,70 Q108,96 101,133Z'
            Shape '516980' 'M76,66 Q60,101 36,111 Q46,121 38,144 Q55,142 57,157 Q61,129 76,66Z'
            Shape 'ABBCCD' 'M85,73 Q71,80 60,99 L41,112 Q58,110 71,96 L40,142 Q63,126 70,108 L58,155 Q70,139 85,73Z'
        } $first $second
    }
    if($north){
        Part $hide 'M94,68 L101,46 L116,26 H140 L155,46 L162,68 L152,65 L155,98 L128,115 L101,98 L104,65Z'
        Both {Part $horn 'M115,58 Q104,79 75,100 Q88,73 96,47 Q110,41 115,58Z' 4}
        Shape '95A8B6' 'M117,61 L128,43 L139,61 L128,101Z'
    }else{
        Part $hide 'M95,158 L96,110 L114,134 H142 L160,110 L161,158 L148,183 H108Z'
        Both {Part $horn 'M110,164 Q85,144 73,96 Q93,121 119,135Z' 4}
        Part $hide 'M128,137 L100,143 L87,137 L96,165 L89,180 L104,178 L115,215 L141,215 L152,178 L167,180 L160,165 L169,137 L156,143Z'
        Shape 'A4B6C2' 'M128,144 L140,173 L136,205 L120,205 L116,173Z'
        Both {
            Shape $ink 'M98,151 Q104,157 118,161 Q112,174 105,165Z'
            Shape $ink 'M112,189 L119,194 L118,202 Q112,199 112,189Z'
        }
        Seam '273244' 'M116,209 Q128,212 140,209' 2.6
    }
}

function Aberration {
    $flesh='806582/44354F'
    # Each stalk has a dark under-stroke and a narrower coloured core.
    foreach($mirror in 1,-1){
        $ctx.PushTransform([Windows.Media.ScaleTransform]::new($mirror,1,128,128))
        foreach($arc in 'M85,114 C14,73 27,144 19,167 Q16,185 30,182','M86,149 C30,150 90,208 49,217','M104,170 Q86,196 105,209 Q121,227 102,239'){
            Seam $ink $arc 21
            Seam '685074' $arc 11
        }
        foreach($arc in 'M98,101 Q53,94 62,48','M115,91 Q94,60 113,26'){
            Seam $ink $arc 18
            Seam '775D82' $arc 9
        }
        foreach($point in @(@(62,48),@(113,26))){
            Oval $ink $point[0] $point[1] 17 17
            Oval 'AE899E' $point[0] $point[1] 12 12
            Oval $ink $point[0] $point[1] 6 7
        }
        $ctx.Pop()
    }
    Oval $flesh 128 125 80 63
    Airbrush 'AD88A0' 114 94 52 22
    if($north){
        Both {Oval $ink 95 122 14 15;Oval 'B492AC' 95 122 9 9;Oval $ink 95 122 4 5}
        Oval $ink 128 148 10 11
        Oval 'B492AC' 128 148 6 6
    }else{
        if($side){$ctx.PushTransform([Windows.Media.TranslateTransform]::new(28,0))}
        Part 'EACCA8/BA9386' 'M73,117 Q118,56 181,111 Q164,176 107,156 Q87,148 73,117Z' 6
        Oval 'B34766' 133 119 26 32
        Oval $ink 135 119 10 27
        Shape $ink 'M68,109 Q119,60 187,111 Q126,79 68,119Z'
        if($side){$ctx.Pop()}
    }
}

function Twig {
    $branch='M114,162 Q99,135 107,104 M104,132 Q88,124 85,109 M100,125 L79,119 M105,122 L115,111'
    Seam $ink $branch 11
    Seam '986547' $branch 5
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
        $body='M51,159 C47,116 72,98 102,107 Q127,112 154,95 Q191,75 201,125 Q192,193 163,184 C132,173 122,146 91,171 Q55,196 51,159Z'
        Shape $coat $body
        Glaze $body $shade 133 162 90 42
        if($fox){
            Part $coat 'M89,135 Q68,142 64,104 Q59,77 16,72 Q29,87 17,111 Q7,151 46,162 L40,154 Q64,166 88,145Z'
            Shape $face 'M21,76 Q49,81 58,98 L46,94 L51,109 L37,103 Q39,120 24,132 Q15,123 24,101 Q30,85 21,76Z'
            Glaze $body 'C2BB82' 103 137 49 31 0.54
        }else{
            Glaze $body 'D4874D' 86 151 48 33 0.68
            Part $horn 'M208,95 Q192,54 160,63 Q178,79 184,100Z' 4
        }
        Feather 5 {Shape $shade 'M139,111 Q145,147 162,151 Q179,161 186,128Z'}
        Part $coat 'M204,139 Q189,145 174,157 L176,147 Q162,152 149,147 L158,137 Q149,138 139,134 Q158,123 161,106 L148,107 Q160,89 184,88 Q211,78 224,106 L245,116 Q245,143 204,139Z'
        Shape $face 'M178,126 Q194,131 209,109 Q221,107 228,113 L242,118 Q242,139 206,136 L185,144 L191,135Z'
        Airbrush $shade 180 113 19 13
        if(!$fox){Part $horn 'M202,94 C188,64 155,99 134,68 Q142,101 174,92 L191,104Z' 4}
        Part $coat 'M177,106 Q162,91 165,66 Q184,74 192,94Z' 4
        Shape $shade 'M170,76 L186,94 L178,100Z'
        if($fox -and $whole){
            $ctx.PushTransform([Windows.Media.TranslateTransform]::new(84,-67))
            Twig
            $ctx.Pop()
        }
        if(!$fox){Airbrush 'C47849' 212 107 13 11}
        Lid 212 107 0.93
        Shape $ink 'M233,113 L246,116 L241,124 L235,122Z M209,128 Q229,133 238,125 Q232,136 209,128Z'
        return
    }
    if($north){$ctx.PushTransform([Windows.Media.ScaleTransform]::new(1,-1,128,128))}
    Shape $coat 'M128,37 C71,37 78,82 84,107 Q90,126 82,147 Q84,180 128,199 Q172,180 174,147 Q166,126 172,107 C178,82 185,37 128,37Z'
    Both {Airbrush $shade 99 108 14 30}
    Airbrush $face 128 69 38 29 0.6
    if($fox){
        Part $coat 'M118,76 Q86,69 92,14 Q149,23 147,71Z'
        Shape $face 'M95,17 Q126,22 137,39 L121,35 L126,48 L105,43 L102,53 Q91,32 95,17Z'
    }elseif($whole){
        Shape 'C56B3D' 'M128,89 Q122,74 111,68 Q83,39 135,15 Q120,33 141,42 L143,32 Q169,62 138,76Z' $shade
        Shape 'E6A457' 'M128,82 Q125,68 113,57 Q111,47 119,40 Q118,55 134,59 L137,50 Q148,60 128,82Z'
    }

    Part $coat 'M76,135 Q128,111 180,135 L190,143 L178,164 L182,175 L171,172 L169,195 L161,190 L153,204 L128,215 L103,204 L95,190 L87,195 L85,172 L74,175 L78,164 L66,143Z'
    if(!$north){
        Shape $face 'M98,190 Q103,163 128,191 Q153,163 158,190 C156,206 144,205 139,218 Q128,230 117,218 C112,205 100,206 98,190Z'
        Both {Lid 115 194 0.9}
        Shape $ink 'M121,213 Q128,210 135,213 Q128,223 121,213Z'
    }else{Oval $coat 128 184 31 32}
    if($fox){
        Both {
            Shape $coat 'M92,181 Q80,164 83,136 Q109,143 113,163Z' $shade
            Shape $face 'M96,173 Q86,164 87,144 L106,163Z'
            if($whole){Twig}
        }
    }else{
        Both {
            Part $coat 'M94,170 L77,138 Q94,144 102,154Z' 4
            Part $horn 'M108,174 Q85,164 87,141 Q85,121 104,107 Q96,126 112,141 Q124,170 108,174Z' 4
        }
    }
    if($north){$ctx.Pop()}
}
function Limb {
    if($brass){
        Oval $ink 54 111 26 29
        Oval 'A48756' 54 111 22 25
        Seam '765D39' 'M32,110 C32,79 76,78 76,110 Q76,138 54,136 Q32,136 32,110Z' 2.5
        Shape 'B3925E' 'M43,109 Q52,99 62,110 L54,179 L29,171Z' $ink 4
        Shape '87745A/675944' 'M22,157 L66,165 Q74,168 73,179 L64,219 Q63,225 53,224 L15,217 Q8,216 10,201 L14,167 Q15,160 22,157Z' $ink 5
        Seam '67553F' 'M14,180 L63,189 L68,189'
    }else{
        Shape '918478/796D62' 'M14,170 L28,136 L57,129 L75,153 L98,160 L106,196 L88,207 L85,219 L42,222 L22,206Z' $ink 5
        Shape '63584F' 'M17,175 L40,202 L88,192 L103,195 L86,205 L83,216 L44,219 L25,205Z'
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
        Shape '785934' 'M47,128 Q73,162 123,163 Q185,161 212,129 Q212,181 158,192 Q128,211 99,192 Q46,178 47,128Z'
        Airbrush 'E5BD75' 109 79 52 37
        if($side){Seam $edge 'M111,38 Q145,50 152,102 L204,102 M153,102 L144,193 M191,103 Q205,144 190,176' 2.5}
        else{Seam $edge 'M128,38 L128,94 M65,68 Q85,71 96,99 L91,129 L99,192 M191,68 Q172,71 160,99 L166,129 L157,192 M94,99 Q128,89 161,99 M91,129 Q128,139 166,129' 2.5}
    }else{
        Shape $base 'M40,166 L36,129 L58,82 L100,47 L153,47 L194,72 L219,126 L208,174 L172,201 L94,201 L58,181Z'
        Shape '635E57' 'M38,129 L85,148 L129,175 L186,155 L217,127 L206,173 L171,199 L94,199 L58,179 L42,166Z'
        Airbrush 'BCAA92' 103 108 44 26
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
        if($brass){Shape $ink 'M107,109 Q128,113 151,109 L146,120 H112Z'}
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

$legacy=[ordered]@{seraph='celestial';skywyrm='dragon';briar='fey';hellhound='fiend';constructnew='construct';earthnew='earth'}
$sheet=[Windows.Media.DrawingVisual]::new()
$panel=$sheet.RenderOpen()
$panel.DrawRectangle((Paint '7D8271'),$null,[Windows.Rect]::new(0,0,1024,1792))
$row=0
foreach($kind in (@($legacy.Keys) + "aberration")){
    $fox=$kind -eq 'briar'
    $brass=$kind -eq 'constructnew'
    $variants=if($kind -eq 'aberration'){''}elseif($fox -or $kind -eq 'hellhound'){'','_bare'}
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
            if($west -and $kind -eq 'aberration'){continue}
            $first=if($north){$left}else{$right}
            $second=if($north){$right}else{$left}
            $near=if($west){$left}else{$right}
            $far=if($west){$right}else{$left}
            $visual=[Windows.Media.DrawingVisual]::new()
            $ctx=$visual.RenderOpen()
            # GraphicMeshSet mirrors west at draw time even with an explicit
            # texture. Swap near/far anatomy above, mirror only the preview.
            foreach($outline in $true,$false){
                switch($kind){
                    'aberration'{Aberration}
                    'seraph'{Lion}
                    'skywyrm'{Dragon}
                    'briar'{Canine}
                    'hellhound'{Canine}
                    default{Guardian}
                }
            }
            $ctx.Close()
            $bounds=$visual.ContentBounds
            if($bounds.Left -lt 0 -or $bounds.Top -lt 0 -or $bounds.Right -gt 256 -or $bounds.Bottom -gt 256){throw "Clipping $kind$variant $direction $bounds"}
            SaveSprite $visual 256 256 (Join-Path $folder "${kind}${variant}_$direction.png")
            if($whole){
                if(!$west -and $legacy[$kind]){SaveSprite $visual 256 256 (Join-Path $folder "$($legacy[$kind])_$direction.png")}
                $panel.PushTransform([Windows.Media.TranslateTransform]::new(256*$i,256*$row))
                if($west){$panel.PushTransform([Windows.Media.ScaleTransform]::new(-1,1,128,128))}
                $panel.DrawDrawing($visual.Drawing)
                if($west){$panel.Pop()}
                $panel.Pop()
            }
            $i++
        }
    }
    $row++
}
$panel.Close()
if($Preview){SaveSprite $sheet 1024 1792 $Preview}
