# Render an original forest fox and infernal hound using WPF path geometry. Run with pwsh -STA.
param([string]$Preview)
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
$mint='79DFBD';$jade='429E8A';$cream='FFF1CF';$shade='D7C8A7';$blush='F38A9D';$lemon='FFDA78';$pale='BFFFE0'
function Blossom($x,$y){
    $ctx.PushTransform([Windows.Media.TranslateTransform]::new($x,$y))
    Draw $blush 'M0,-9 C12,-14 13,-1 8,2 C13,11 3,16 -2,9 C-13,13 -16,2 -9,-2 C-12,-11 -4,-15 0,-9Z' 3
    Draw $cream 'M-5,-2 L0,-5 L5,0 L0,5 Z' 0
    $ctx.Pop()
}
function Crown {
    Draw $lemon 'M113,127 Q120,94 100,80 Q73,67 75,37 L87,54 L88,24 Q98,41 95,63 L111,75 L111,49 Q122,57 120,81 Q132,98 124,124 Z' 4
    Draw $mint 'M92,69 Q71,72 63,52 Q84,52 92,69Z' 3
    Blossom 88 48
    Blossom 114 72
}
function BrushTail {
    Draw $mint 'M90,168 C24,181 3,137 17,98 L19,108 Q20,79 50,51 L49,64 Q63,50 80,46 Q62,75 81,99 L73,95 Q97,122 90,168Z'
    Draw $jade 'M20,115 Q29,139 51,137 L44,131 Q62,136 70,129 L77,165 Q23,172 20,115' 0
    Draw $cream 'M21,116 Q23,86 47,58 L46,70 Q56,58 74,51 Q61,74 76,93 L68,90 L75,102 L59,91 L61,105 L44,94 L44,106 L32,98Z' 0
    Draw $pale 'M34,121 L47,111 L57,121 L46,130 Z' 0
}
function FoxFront {
    BrushTail
    Draw $mint 'M83,165 Q74,92 128,88 Q182,92 173,165 Q178,205 128,210 Q78,205 83,165Z'
    Draw $cream 'M83,148 L173,148 L180,180 L166,175 L171,195 L151,191 Q144,211 128,218 Q112,211 105,191 L85,195 L90,175 L76,180Z' 4
    Draw $shade 'M82,175 L101,171 L99,185 L118,184 L128,202 L138,184 L157,185 L155,171 L174,175 L170,152 L86,152Z' 0
    if(!$bare){Pair {Crown}}
    Pair {
        Draw $mint 'M91,141 Q69,129 70,71 Q99,80 113,115Z'
        Draw $cream 'M91,129 Q78,122 77,84 Q97,93 104,116Z' 0
        Draw $blush 'M94,126 L84,98 L102,114Z' 0
    }
    Draw $mint 'M128,106 Q94,105 90,139 L73,148 L84,152 L72,162 L94,164 Q115,186 128,187 Q141,186 162,164 L184,162 L172,152 L183,148 L166,139 Q162,105 128,106Z'
    Draw $cream 'M78,161 L94,153 L87,147 Q105,145 128,164 Q151,145 169,147 L162,153 L178,161 L161,161 Q137,184 128,184 Q119,184 95,161Z' 0
    Pair {
        Draw $ink 'M93,135 Q102,141 116,143 Q113,153 105,151 Q98,150 93,135' 1
        Draw '1B776E' 'M100,141 L112,145 Q105,151 100,141' 0
        Draw $cream 'M102,130 Q106,121 115,130 L112,134Z' 0
    }
    Draw $cream 'M128,109 L136,127 L128,143 L120,127Z' 0
    Draw $blush 'M128,118 L132,126 L128,134 L124,126Z' 0
    Draw $ink 'M120,165 Q128,161 136,165 Q128,179 120,165' 1
}
function FoxBack {
    if(!$bare){
        $ctx.PushTransform([Windows.Media.TranslateTransform]::new(0,-9))
        Pair {Crown}
        $ctx.Pop()
    }
    Pair {Draw $mint 'M87,113 Q68,98 70,52 Q96,59 111,94Z'}
    Draw $mint 'M128,80 Q96,76 85,112 L71,125 L85,126 L75,141 L128,143 L181,141 L171,126 L185,125 L171,112 Q160,76 128,80Z'
    Draw $pale 'M111,89 L128,95 L145,89 L128,107Z' 0
    Draw $cream 'M84,114 L107,131 L128,118 L149,131 L172,114 L165,138 L179,152 L149,155 L128,170 L107,155 L77,152 L91,138Z' 4
    Draw $mint 'M84,148 Q128,125 172,148 Q192,209 128,211 Q64,209 84,148Z'
    Draw $jade 'M86,171 Q113,202 170,169 Q179,214 107,206Z' 0
    $ctx.PushTransform([Windows.Media.TranslateTransform]::new(11,26))
    $ctx.PushTransform([Windows.Media.RotateTransform]::new(-20,84,158))
    BrushTail
    $ctx.Pop();$ctx.Pop()
    Draw $mint 'M63,191 Q79,215 124,196 Q130,162 96,152' 0
    Draw '' 'M63,191 Q79,215 124,196 M96,152 Q125,161 121,178' 4
}
function FoxSide {
    BrushTail
    Draw $mint 'M136,120 Q72,109 58,147 Q43,204 105,193 Q157,209 180,175 L176,126Z'
    Draw $jade 'M58,158 Q74,179 103,166 L97,175 Q132,182 149,159 L163,185 Q137,199 105,190 Q58,203 58,158' 0
    Draw '' 'M105,193 Q94,184 98,172' 4
    Draw $pale 'M73,142 Q96,116 129,126 L117,134 L123,136 Q97,134 73,142' 0
    Draw $cream 'M136,123 L124,145 L136,141 L128,173 L142,166 L139,187 L154,184 L154,203 Q190,193 200,157 L176,126 Z' 4
    Draw $shade 'M149,142 L140,162 L152,155 L145,178 L166,165 L162,179 L196,154Z' 0
    if(!$bare){
        $ctx.PushTransform([Windows.Media.TranslateTransform]::new(79,-9));Crown;$ctx.Pop()
    }
    Draw $mint 'M163,118 Q195,79 221,113 L230,131 L248,142 Q237,170 201,164 L166,158 L179,151 L153,143Z'
    Draw $cream 'M160,142 Q182,141 196,148 L190,141 Q206,135 221,145 L242,141 Q238,163 208,162 L177,157 L186,150Z' 0
    Draw $ink 'M201,121 L219,129 Q209,140 201,121Z M236,137 L248,141 L242,150 L237,145Z' 1
    Draw $jade 'M206,125 L215,129 Q209,132 206,125' 0
    Draw '' 'M240,149 Q232,154 220,152' 3
    Draw $cream 'M194,116 Q197,106 207,114 L205,118Z' 0
    if(!$bare){$ctx.PushTransform([Windows.Media.TranslateTransform]::new(54,-1));Crown;$ctx.Pop()}
    Draw $mint 'M167,138 Q139,116 137,77 Q172,83 187,118' 4
    Draw $cream 'M168,128 Q152,116 145,88 Q171,101 179,120Z' 0
    Draw $blush 'M166,123 L155,103 L173,119Z' 0
}
$blood='BD3A36';$red='F85437';$dark='53303D';$coal='3B2E3A';$ash='79545B';$fire='FF9929';$gold='FFF17F'
function DevilTail {
    Draw '' 'M75,148 C20,172 3,131 43,85' 18
    Draw '' 'M75,148 C20,172 3,131 43,85' 9 $blood
    Draw $red 'M54,105 L42,92 L18,96 Q34,70 30,47 L41,58 L40,25 Q83,53 54,105Z'
    Draw $fire 'M52,92 L43,84 L30,90 Q42,73 37,62 L46,68 L46,40 Q71,62 52,92' 0
    Draw $gold 'M51,82 L42,81 L50,59 Z' 0
}
function Horn {
    Draw $coal 'M104,121 Q43,112 68,49 Q69,87 113,90Z'
    Draw $ash 'M64,72 Q69,95 106,99 L105,108 Q73,106 64,72' 0
    Draw '' 'M84,83 L73,104 M98,89 L91,114' 3
}
function Ruff {
    Draw $coal 'M128,91 Q90,90 78,121 L57,132 L68,141 L56,169 L75,164 L69,191 L93,180 L95,206 L108,196 L128,218 L148,196 L161,206 L163,180 L187,191 L181,164 L200,169 L188,141 L199,132 L178,121 Q166,90 128,91 Z'
    Pair {
        Draw $blood 'M92,132 L67,158 L84,153 L78,178 L97,162 L101,186 L113,166Z' 0
        Draw $fire 'M89,146 L81,169 L101,146Z' 0
    }
}
function HoundFront {
    if(!$bare){DevilTail}
    Ruff
    Pair {Horn}
    Draw $blood 'M128,84 Q88,81 87,135 L77,153 L91,151 L88,173 L107,165 Q109,199 128,199 Q147,199 149,165 L168,173 L165,151 L179,153 L169,135 Q168,81 128,84Z'
    Draw $red 'M95,113 Q104,85 128,88 Q152,85 161,113 L140,104 L128,115 L116,104Z' 0
    Draw $dark 'M95,140 L87,146 L100,146 L95,164 L108,156 L128,177 L148,156 L161,164 L156,146 L169,146 L161,140 L128,130Z' 0
    Pair {
        Draw $ink 'M92,117 L120,133 Q102,153 92,117Z' 3
        Draw $gold 'M98,125 L116,134 Q102,139 98,125Z' 0

    }
    Draw $coal 'M107,157 Q128,138 149,157 Q162,185 128,185 Q94,185 107,157Z' 4
    Draw $ink 'M116,154 Q128,151 140,154 Q128,173 116,154Z' 1
    Draw '' 'M128,162 L128,169 M114,175 L128,169 L142,175' 3
    Pair { Draw $cream 'M105,169 L116,175 L105,185Z' 3 }
    Draw $fire 'M128,91 L135,111 L128,124 L121,111Z' 0
}
function HoundBack {
    $ctx.PushTransform([Windows.Media.TranslateTransform]::new(0,-21))
    Pair {Horn}
    Ruff
    $ctx.Pop()
    Draw $blood 'M76,124 L86,113 Q82,64 128,63 Q174,64 170,113 L180,124 L157,118 L165,141 L141,132 L128,149 L115,132 L91,141 L99,118Z' 4
    Draw $red 'M93,96 Q97,64 128,67 Q159,64 163,96 L129,78Z' 0
    Draw $blood 'M78,162 L98,149 L128,166 L158,149 L178,162 Q194,220 128,207 Q62,220 78,162Z'
    Draw $dark 'M80,175 Q128,199 176,175 Q181,216 128,204 Q75,216 80,175' 0
    if(!$bare){
        $ctx.PushTransform([Windows.Media.TranslateTransform]::new(25,34));DevilTail;$ctx.Pop()
        Draw $blood 'M96,173 Q128,160 134,183 Q118,179 99,192' 0
        Draw '' 'M95,175 Q128,160 134,183 M98,191 Q106,187 119,188' 4
    }
}
function HoundSide {
    if(!$bare){DevilTail}
    Draw $blood 'M144,115 Q42,86 44,163 Q44,214 101,196 Q160,208 182,169Z'
    Draw $dark 'M47,157 Q65,186 104,170 L97,179 Q121,186 146,168 L152,187 Q132,198 101,193 Q44,211 47,157' 0
    Draw $red 'M58,134 Q74,103 126,115 L101,121 L113,126 Q95,124 58,134' 0
    Draw '' 'M101,196 Q91,185 95,173' 4
    Draw $coal 'M190,102 Q206,80 191,49 Q225,74 214,111Z'
    Draw $coal 'M185,89 Q143,75 116,94 L124,99 L91,125 L109,126 L92,147 L117,145 L109,181 L127,170 L126,198 L142,189 L147,206 L164,195 L178,201 L203,154Z'
    Draw $blood 'M134,116 L109,139 L129,132 L119,168 L145,147 L134,180 L166,157 L171,187 L193,154Z' 0
    Draw $fire 'M137,133 L124,159 L151,135Z M146,172 L166,158 L143,186Z' 0
    Draw $blood 'M155,121 Q164,80 201,91 Q224,95 227,129 L246,134 Q247,187 198,178 L184,162 L157,170 L161,154 L144,157Z'
    Draw $red 'M169,110 Q199,77 219,112 L196,102Z' 0
    Draw $dark 'M158,146 L192,135 L199,149 L232,135 L225,174 L198,174 L186,155 L164,165 L171,149Z' 0
    Draw $coal 'M195,153 L226,130 L247,133 Q246,168 220,171 L200,164Z' 4
    Draw $ink 'M194,116 L216,129 Q198,143 194,116Z M233,132 L247,133 L243,146 L235,141Z' 2
    Draw $gold 'M198,122 L213,129 Q202,134 198,122' 0
    Draw '' 'M242,146 Q232,160 209,154' 3
    Draw $cream 'M208,155 L220,156 L216,172Z' 3
    $ctx.PushTransform([Windows.Media.TranslateTransform]::new(71,0));Horn;$ctx.Pop()
}

function Save-Frame($visual,$size,$path){
    $bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new($size,$size,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $encoder=[Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream=[IO.File]::Create($path)
    try{$encoder.Save($stream)}finally{$stream.Dispose()}
}
$grid=[Windows.Media.DrawingVisual]::new()
$panel=$grid.RenderOpen()
$panel.DrawRectangle((Brush '5D6750'),$null,[Windows.Rect]::new(0,0,1024,1024))
$row=0
foreach($kind in 'briar','hellhound'){
  foreach($variant in '','_bare'){
    $bare=$variant -eq '_bare'
    $i=0
    foreach($direction in 'south','east','north','west'){
        $visual=[Windows.Media.DrawingVisual]::new()
        $ctx=$visual.RenderOpen()
        if($direction -eq 'west'){$ctx.PushTransform([Windows.Media.ScaleTransform]::new(-1,1,128,128))}
        if($kind -eq 'briar'){
            switch($direction){ 'north'{FoxBack} 'south'{FoxFront} default{FoxSide} }
        }else{
            switch($direction){ 'north'{HoundBack} 'south'{HoundFront} default{HoundSide} }
        }
        if($direction -eq 'west'){$ctx.Pop()}
        $ctx.Close()
        Save-Frame $visual 256 (Join-Path $folder "${kind}${variant}_$direction.png")
        $panel.PushTransform([Windows.Media.TranslateTransform]::new(256*$i,256*$row))
        $panel.DrawDrawing($visual.Drawing)
        $panel.Pop()
        $i++
    }
    $row++
  }
}
$panel.Close()
if($Preview){Save-Frame $grid 1024 $Preview}
