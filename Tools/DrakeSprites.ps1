# Render an original sapphire drake using WPF path geometry. Run with pwsh -STA.
param([string]$Preview)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,PresentationFramework,WindowsBase
$folder=Join-Path $PSScriptRoot '../Textures/Things/RimRealms/Spirits'
$ink="26212C"; $sun="FFBF40"; $fire="FF7023"; $cream="FFF2BB"
$blue="3983CD"; $sky="77CAF0"; $deep="33519A"; $dark="353768"; $fin="59D1D8"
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
function Wing{
    Draw $deep 'M99 149 L72 55 Q29 65 6 112 Q34 106 30 139 Q54 128 61 158 Q79 144 99 161Z'
    Draw $fin 'M65 64 Q39 79 15 105 Q29 102 33 124 Z M70 74 L40 132 Q51 124 60 146Z M76 79 L68 148 Q80 135 93 148Z' 0
    Draw $blue 'M98 164 Q79 126 61 65 Q31 73 6 112 Q11 67 64 43 Q86 74 104 139Z'
    Draw $sky 'M14 88 Q29 63 63 47 L80 78 L60 56 Q31 67 14 88' 0
    Draw $cream 'M54 56 Q53 37 72 27 L67 50Z' 4
}
function Talons{
    Draw $deep 'M101 169 Q76 164 73 190 Q69 210 99 200 L107 190Z'
    Draw $cream 'M84 190 Q77 191 76 205 L88 200 M97 190 Q89 196 89 207 L101 200' 3
}
function Horns{
    Draw $sun 'M99 106 Q69 89 66 48 Q88 76 113 78Z'
    Draw $cream 'M71 57 Q82 71 107 80 L96 92 Q76 79 71 57' 0
    Draw '' 'M86 96 L99 75' 3
}
function Front{
    Wings $right $left {Wing}
    Draw $blue 'M128 105 Q76 103 79 157 Q78 205 128 214 Q178 205 177 157 Q180 103 128 105Z'
    Pair {Talons}
    Draw $fire 'M98 151 L158 151 L150 196 L128 214 L106 196Z' 4
    Draw $sun 'M105 160 L151 160 L143 190 L128 207 L113 190Z' 0
    Draw $cream 'M128 158 L140 176 L128 190 L116 176Z' 0
    Draw '' 'M106 181 L128 196 L150 181 M104 166 L128 180 L152 166' 3
    Pair {Horns}
    Draw $deep 'M128 74 Q89 71 82 113 L64 98 L73 132 L62 132 L84 154 L79 166 L128 156 L177 166 L172 154 L194 132 L183 132 L192 98 L174 113 Q167 71 128 74Z'
    Pair {Draw $fin 'M72 111 L91 125 L86 147 L74 138 L81 138Z' 0}
    Draw $blue 'M128 72 Q81 74 86 127 L91 144 L111 159 H145 L165 144 L170 127 Q175 74 128 72Z' 4
    Draw $sky 'M88 107 Q95 77 128 75 Q161 77 168 107 L144 99 L128 122 L112 99Z' 0
    Draw $sun 'M128 60 L140 86 L128 102 L116 86Z' 4
    Draw $cream 'M128 67 L128 96 L119 85Z' 0
    Pair {
        Draw $sun 'M90 107 L118 121 Q96 139 90 107Z' 4
        Draw $ink 'M100 113 L107 116 L104 125Z' 1
        Draw $cream 'M91 130 L110 144 L103 153Z' 3
    }
    Draw $dark 'M100 149 L156 149 L146 169 H110Z' 4
    Draw $sky 'M107 128 L149 128 L163 144 L154 157 L128 153 L102 157 L93 144Z' 4
    Pair {
        Draw $ink 'M107 136 L118 145 L110 145Z' 1
        Draw $cream 'M105 156 L117 155 L112 166Z' 3
    }
}
function Back{
    Pair {Horns}
    Draw $blue 'M128 70 Q83 71 83 114 L64 106 L80 142 L98 146 H158 L176 142 L192 106 L173 114 Q173 71 128 70Z'
    Draw $sky 'M93 96 Q127 55 163 96 L128 86Z' 0
    Draw $deep 'M128 115 Q75 109 76 157 Q77 204 128 204 Q179 204 180 157 Q181 109 128 115Z'
    Draw $blue 'M128 118 Q81 116 82 151 L128 178 L174 151 Q175 116 128 118Z' 0
    Wings $left $right {Wing}
    Draw $blue 'M109 175 C100 232 198 239 205 178 Q180 216 143 178' 5
    Draw $fin 'M128 184 Q149 214 186 202 Q154 222 128 184' 0
    Draw $sun 'M188 188 L208 160 L215 198 L204 192 L199 201Z' 4
    foreach($i in 0..3){
        $ctx.PushTransform([Windows.Media.TranslateTransform]::new(0,25*$i))
        Draw $sky 'M128 75 L141 99 L128 107 L115 99Z' 4
        $ctx.Pop()
    }
}
function Sail{
    Draw $deep 'M156 158 L109 55 Q48 38 10 76 Q45 81 49 111 Q75 104 94 133 Q118 126 137 164Z'
    Draw $fin 'M25 73 Q59 51 96 59 L50 99 Q46 78 25 73 M57 105 L106 65 L94 124 Q79 103 57 105 M102 125 L111 77 L137 143 Q119 120 102 125' 0
    Draw $blue 'M150 167 L103 64 Q51 50 10 76 Q36 31 112 43 Q151 89 163 140Z'
    Draw $sky 'M26 60 Q55 38 110 47 L137 87 L105 53 Q55 46 26 60' 0
    Draw $cream 'M95 54 Q82 48 80 29 L110 45Z' 4
}
function Side($near,$far){
    if($far){
        $ctx.PushTransform([Windows.Media.RotateTransform]::new(29,151,146))
        $ctx.PushTransform([Windows.Media.TranslateTransform]::new(29,3))
        Sail
        $ctx.Pop()
        $ctx.Pop()
    }
    Draw $deep 'M195 119 L185 166 Q181 204 126 203 Q50 199 38 141 Q31 125 18 130 Q41 104 68 145 Q70 130 104 122 L163 120Z'
    Draw $blue 'M188 120 L169 179 Q97 211 48 148 Q90 171 88 136 L142 127Z' 0
    Draw $sun 'M27 137 L7 113 L40 116 L34 123 L40 131Z' 4
    Draw $dark 'M160 125 L119 113 L136 106 L117 87 L145 88 L138 63 L178 79Z' 4
    Draw $blue 'M88 142 Q105 119 140 115 L155 86 L196 96 L192 155 Q187 185 153 198 L117 174' 4
    Draw $fire 'M172 135 L197 128 Q202 188 153 201 L162 173Z' 4
    Draw $sun 'M178 141 L192 138 Q195 168 167 187Z' 0
    Draw '' 'M169 155 L193 160 M164 169 L186 177' 3
    Draw $sun 'M174 97 L122 40 Q147 59 192 64Z'
    Draw $cream 'M137 53 L165 65 L178 66 L168 80Z' 0
    Draw $blue 'M155 103 Q168 48 211 72 L219 100 L246 113 L245 130 L236 143 L192 140 L158 119 L140 119Z'
    Draw $sky 'M166 87 Q184 62 207 75 L215 98 L192 85Z M218 104 L243 115 L242 127 L216 126 L203 113Z' 0
    Draw $sun 'M186 75 L202 56 L202 78Z' 4
    Draw $fin 'M168 99 L135 78 L141 103 L154 111 L140 122 L170 127Z' 4
    Draw $sun 'M179 88 L207 101 Q188 119 179 88Z' 4
    Draw $ink 'M190 94 L197 97 L193 107Z M227 113 L237 116 L233 120Z' 1
    Draw '' 'M201 120 Q218 132 244 129' 4
    Draw $cream 'M210 125 L222 128 L216 138Z' 3
    Draw $deep 'M130 161 Q122 195 144 203 L170 202 L163 184 L158 158' 4
    Draw $cream 'M153 193 L164 205 L148 204 M165 191 L175 202 L161 202' 3
    Draw $sky 'M104 148 L122 147 L132 164 L116 157 L107 171Z' 0
    if($near){Sail}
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
        Save-Frame $visual 256 (Join-Path $folder "skywyrm${variant}_$direction.png")
        $panel.PushTransform([Windows.Media.TranslateTransform]::new(256*$i,256*$row))
        $panel.DrawDrawing($visual.Drawing)
        $panel.Pop()
        $i++
    }
    $row++
}
$panel.Close()
if($Preview){Save-Frame $grid 1024 $Preview}
