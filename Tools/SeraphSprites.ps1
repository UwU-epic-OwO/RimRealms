# Render an original winged lion using WPF path geometry. Run with pwsh -STA.
param([string]$Preview,[string]$WingPreview)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,PresentationFramework,WindowsBase
$folder=Join-Path $PSScriptRoot '../Textures/Things/RimRealms/Spirits'
$ink='272128'; $mane='D79A50'; $ochre='A2653E'; $sun='FFD577'
$fur='F4E8CC'; $warm='CBBDA9'; $white='FFFDF1'; $wing='EDEFE8'; $blue='A3B0B6'
function Brush($hex) { [Windows.Media.SolidColorBrush]::new([Windows.Media.ColorConverter]::ConvertFromString("#$hex")) }
function Draw($fill,$path,$weight=5,$edge=$ink){
    $b=if($fill){Brush $fill}
    $pen=if($weight){[Windows.Media.Pen]::new((Brush $edge),$weight)}
    if($pen){$pen.LineJoin='Round';$pen.StartLineCap='Round';$pen.EndLineCap='Round'}
    $ctx.DrawGeometry($b,$pen,[Windows.Media.Geometry]::Parse($path))
}
function Pair([scriptblock]$draw){
    & $draw
    $ctx.PushTransform([Windows.Media.ScaleTransform]::new(-1,1,128,128))
    & $draw
    $ctx.Pop()
}
function Wings([bool]$screenLeft,[bool]$screenRight,[scriptblock]$draw){
    if($screenLeft){& $draw}
    if($screenRight){
        $ctx.PushTransform([Windows.Media.ScaleTransform]::new(-1,1,128,128))
        & $draw
        $ctx.Pop()
    }
}
function Halo($x,$y,$w){
    $c=[Windows.Point]::new($x,$y)
    foreach($tone in $ink,$sun){
        $width=if($tone -eq $ink){8}else{4}
        $ctx.DrawEllipse($null,[Windows.Media.Pen]::new((Brush $tone),$width),$c,$w,9)
    }
}
function OuterWing {
    Draw $wing 'M106,144 C93,118 95,99 68,89 Q28,72 9,32 Q4,71 28,96 L13,86 Q18,116 42,129 L26,124 Q37,148 59,154 L46,154 Q65,176 91,173 Z'
    Draw $blue 'M96,149 Q97,123 70,108 Q31,92 13,58 Q18,81 42,102 L29,98 Q48,113 62,115 Q43,115 24,102 Q37,120 51,128 L43,129 Q61,140 71,140 Q57,145 40,136 Q50,149 68,153 L57,158 Q67,166 91,170 Z' 0
    Draw $white 'M12,46 Q26,76 67,92 Q85,98 87,114 Q77,101 54,96 Q27,87 12,46' 0
    Draw '' 'M28,96 L42,105 M42,129 L54,133 M59,154 L67,155' 3
    Draw $fur 'M95,143 Q89,116 68,109 L48,100 Q53,114 64,119 L55,118 Q63,132 75,132 L68,133 Q79,148 95,143 Z' 3
}
function Tail {
    Draw '' 'M3,0 C-36,-22 -55,13 -39,31 Q-27,44 -14,34' 14
    Draw '' 'M3,0 C-36,-22 -55,13 -39,31 Q-27,44 -14,34' 5 $fur
    Draw $mane 'M-23,38 Q-23,26 -12,24 Q-4,22 1,18 Q-1,40 -23,38 Z' 4
}
function Front {
    $ctx.PushTransform([Windows.Media.TranslateTransform]::new(125,90))
    Tail
    $ctx.Pop()
    Draw $fur 'M83,141 Q83,93 128,93 Q173,93 173,141 L171,187 Q169,209 128,210 Q87,209 85,187 Z'
    Wings $right $left {OuterWing}
    Draw $mane 'M128,88 Q78,89 76,129 L66,151 L76,148 L67,173 L83,168 Q81,189 95,203 L100,192 Q106,210 128,222 Q150,210 156,192 L161,203 Q175,189 173,168 L189,173 L180,148 L190,151 L180,129 Q178,89 128,88 Z'
    Draw $ochre 'M80,144 L74,168 L88,162 Q86,186 94,194 L98,182 Q110,206 128,218 Q149,205 157,182 L162,194 Q170,179 168,162 L182,168 L176,144 Q128,171 80,144' 0
    Draw $sun 'M77,139 Q93,112 109,112 L102,119 Q131,109 161,123 L153,113 Q171,120 179,138 Q174,95 128,91 Q85,95 77,139' 0
    Pair {
        Draw $fur 'M103,138 C91,138 73,111 83,104 Q94,97 111,119 Z' 4
        Draw $ochre 'M95,128 Q76,102 96,114 L105,120 Z' 0
    }
    Draw $fur 'M128,113 Q94,112 94,146 L87,160 L96,158 L92,172 L105,170 Q110,189 128,189 Q146,189 151,170 L164,172 L160,158 L169,160 L162,146 Q162,112 128,113 Z' 4
    Draw $warm 'M96,151 L91,157 L100,155 L96,169 L106,166 Q113,174 128,176 Q143,174 150,166 L160,169 L156,155 L165,157 L160,151 Q132,145 96,151' 0
    Pair {
        Draw $ink 'M100,141 Q105,147 119,149 Q115,158 109,155 Q103,154 100,141 Z' 1
        Draw '7BD9D7' 'M105,147 L116,150 Q109,157 105,147' 0
    }
    Draw $mane 'M128,113 L136,124 L128,139 L120,124 Z' 0
    Draw $white 'M109,171 Q113,163 128,160 Q143,163 147,171 Q145,184 128,186 Q111,184 109,171' 0
    Draw $ink 'M119,163 Q128,160 137,163 Q135,171 128,172 Q121,171 119,163' 1
    Draw '' 'M128,171 L128,176 M119,178 L128,176 L137,178' 3
    Halo 128 77 35
}
function Back {
    Draw $mane 'M85,83 Q86,55 128,55 Q170,55 171,83 Q185,106 181,129 L171,123 L172,150 L128,170 L84,150 L85,123 L75,129 Q71,106 85,83 Z'
    Pair {
        Draw $fur 'M93,92 C82,88 72,58 84,57 Q96,56 107,76 Z' 4
    }
    Draw $ochre 'M84,96 Q108,109 128,106 Q148,109 172,96 L162,119 L170,117 L154,144 L104,144 L86,117 L94,119 Z' 0
    Draw $fur 'M128,114 Q81,110 81,155 C74,209 102,213 128,208 C154,213 182,209 175,155 Q175,110 128,114 Z'
    Draw $warm 'M84,166 Q96,193 128,185 Q160,193 172,166 Q174,211 128,205 Q80,211 84,166' 0
    Wings $left $right {
        OuterWing
        Draw $wing 'M91,113 Q110,108 116,135 Q117,159 100,173 L99,163 L77,173 Q87,163 88,149 Q80,126 59,114 Q76,115 89,128 Z' 4
        Draw $blue 'M111,132 Q117,149 103,164 L103,155 L88,164 Q108,155 111,132' 0
    }
    $ctx.PushTransform([Windows.Media.TranslateTransform]::new(129,188))
    Tail
    $ctx.Pop()
    Halo 128 39 34
}
function Side([bool]$near,[bool]$far) {
    if($far){
        Draw $blue 'M144,118 Q160,81 112,30 Q111,44 118,57 L89,40 Q94,63 108,75 L87,68 Q96,98 138,113 Z'
        Draw $wing 'M141,89 Q140,70 116,40 Q119,56 134,72 L96,48 Q108,72 131,83 L104,76 Z' 0
        Draw '' 'M118,57 L127,68 M108,75 L119,82' 3
    }
    Draw $fur 'M135,112 C99,95 44,100 40,145 C34,191 63,202 92,196 Q111,202 152,193 Q193,186 183,142 Z'
    Draw $warm 'M45,150 Q58,176 93,171 L81,181 Q116,187 147,164 L151,190 Q117,200 92,193 Q45,205 45,150' 0
    Draw '' 'M89,177 Q82,184 92,196' 4
    Draw '' 'M59,140 C14,130 13,180 36,181' 15
    Draw '' 'M59,140 C14,130 13,180 36,181' 6 $fur
    Draw $mane 'M29,182 Q40,173 52,185 L62,192 Q33,196 29,182 Z' 4
    Draw $mane 'M138,176 Q126,119 158,87 C182,59 223,82 226,121 L220,167 L213,163 Q211,180 194,192 L195,180 Q181,200 151,207 L155,197 L133,191 Z'
    Draw $ochre 'M139,168 L138,188 L160,194 L156,203 Q181,195 198,173 L197,185 L213,159 Q171,162 160,137 Z' 0
    Draw $sun 'M149,112 Q164,76 198,81 L177,88 L184,91 Q163,95 149,112' 0
    Draw $fur 'M217,102 Q233,109 231,132 L246,142 Q245,158 233,164 Q223,174 201,160 L185,163 L192,154 L179,150 Q187,123 199,111 Z' 4
    Draw $warm 'M187,146 L207,134 L218,140 L213,151 L242,152 L228,163 L204,157 L191,159 L197,152 Z' 0
    Draw $fur 'M187,124 Q166,117 172,98 Q188,95 200,117' 4
    Draw $ochre 'M190,117 Q179,116 178,104 Q188,108 190,117' 0
    Draw $mane 'M226,111 L222,120 L227,125 L228,117 Z' 0
    Draw $white 'M215,145 L240,140 L245,147 L236,159 L220,164 L208,156 Z' 0
    Draw $ink 'M207,123 L224,130 Q212,141 207,123 Z M236,141 L247,141 L242,150 L237,147 Z' 1
    Draw '7BD9D7' 'M211,127 L221,131 Q214,135 211,127' 0
    Draw '' 'M239,148 Q233,156 222,154' 3
    if($near){
        Draw $wing 'M149,117 Q110,103 88,69 Q57,54 14,52 Q30,73 52,83 L25,77 Q38,99 71,109 L49,108 Q71,131 93,131 L82,136 Q120,154 152,146 C177,133 163,117 149,117 Z'
        Draw $blue 'M29,62 Q69,86 107,92 L52,83 Q76,108 118,112 Q89,121 39,88 Q57,106 84,112 L68,114 Q94,129 120,126 Q112,137 93,136 Q148,156 157,138 L137,124 L91,82 Z' 0
        Draw $white 'M24,55 Q64,59 86,72 L110,98 Q66,70 51,67 L67,68 Z' 0
        Draw '' 'M52,83 L77,91 M71,109 L96,114 M93,131 L106,132' 3
        Draw $fur 'M149,111 Q127,108 94,84 Q100,99 115,110 L97,105 Q108,119 127,123 L113,125 Q138,142 155,135 Q173,121 149,111 Z' 3
        Draw $white 'M148,113 Q120,104 103,94 Q114,109 127,113 L111,113 Q126,122 140,122 L130,126 Q151,135 159,125 Q162,117 148,113 Z' 0
    }
    Halo 186 58 35
}
function Save-Frame($visual,$size,$path){
    $bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new($size,$size,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $encoder=[Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream=[IO.File]::Create($path)
    try{$encoder.Save($stream)}finally{$stream.Dispose()}
}
$previewVisual=[Windows.Media.DrawingVisual]::new()
$sheet=$previewVisual.RenderOpen()
$sheet.DrawRectangle((Brush '5D6750'),$null,[Windows.Rect]::new(0,0,512,512))
$grid=[Windows.Media.DrawingVisual]::new()
$panel=$grid.RenderOpen()
$panel.DrawRectangle((Brush '5D6750'),$null,[Windows.Rect]::new(0,0,1024,1024))
# Rows: intact, left gone, right gone, grounded. Columns: south, east, north, west.
$row=0
foreach($variant in '','_leftgone','_rightgone','_grounded'){
    $left=$variant -notin '_leftgone','_grounded'
    $right=$variant -notin '_rightgone','_grounded'
    $i=0
    foreach($direction in 'south','east','north','west'){
        $visual=[Windows.Media.DrawingVisual]::new()
        $ctx=$visual.RenderOpen()
        switch($direction){
            'north'{Back}
            'south'{Front}
            'east'{Side $right $left}
            'west'{
                $ctx.PushTransform([Windows.Media.ScaleTransform]::new(-1,1,128,128))
                Side $left $right
                $ctx.Pop()
            }
        }
        $ctx.Close()
        Save-Frame $visual 256 (Join-Path $folder "seraph${variant}_$direction.png")
        if($row -eq 0){
            $sheet.PushTransform([Windows.Media.TranslateTransform]::new(256*($i%2),256*[Math]::Floor($i/2)))
            $sheet.DrawDrawing($visual.Drawing)
            $sheet.Pop()
        }
        $panel.PushTransform([Windows.Media.TranslateTransform]::new(256*$i,256*$row))
        $panel.DrawDrawing($visual.Drawing)
        $panel.Pop()
        $i++
    }
    $row++
}
$sheet.Close()
$panel.Close()
if($Preview){Save-Frame $previewVisual 512 $Preview}
if($WingPreview){Save-Frame $grid 1024 $WingPreview}
