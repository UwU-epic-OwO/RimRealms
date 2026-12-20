# Draw a basalt spirit, with honey quartz seams and moss on the mantle.
param([string]$Preview)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,PresentationFramework,WindowsBase
$folder=Join-Path $PSScriptRoot '../Textures/Things/RimRealms/Spirits'
$ink="272128";$stone="8B7970";$dark="574E52";$pale="CBB599";$gold="F7A43A";$light="FFF2AD";$moss="95AB57"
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
function Boulder {
    Draw $stone 'M25 145 L20 113 34 86 64 82 90 103 85 138 61 158 Z'
    Draw $pale 'M24 113 L36 89 63 85 75 95 45 103 Z' 0
    Draw $dark 'M23 118 L44 135 75 125 84 105 83 137 61 156 28 144 Z' 0
    Draw $moss 'M28 97 L32 82 49 75 52 65 60 75 72 74 85 87 77 94 56 91 47 100 Z' 4
    Draw 'C7D96D' 'M35 86 L49 78 56 80 67 78 77 85 53 83 Z' 0
}
function Fist {
    Draw $gold 'M34 141 L62 134 72 158 38 165 Z' 4
    Draw $stone 'M12 176 L22 150 58 143 81 163 78 198 51 211 22 204 Z'
    Draw $dark 'M16 179 L42 191 65 184 77 164 76 195 50 208 24 202 Z' 0
    Draw $pale 'M18 171 L24 152 57 146 70 158 42 155 Z' 0
    Draw '' 'M21 191 L44 199 62 193 M42 199 L45 179 M55 195 L58 180' 3
}
function Body {
    Draw $dark 'M68 145 L78 105 174 105 189 145 167 196 146 212 110 212 84 196 Z'
    Draw $stone 'M79 183 L127 197 175 183 180 212 158 225 95 225 75 210 Z' 5
    Draw $dark 'M78 201 L132 213 176 198 176 211 156 222 96 222 79 210 Z' 0
}
function Face {
    Draw $stone 'M73 103 L84 60 116 44 154 49 180 75 177 119 155 142 107 142 83 129 Z'
    Draw $dark 'M77 104 L109 98 128 108 161 93 175 102 173 119 154 139 107 139 85 127 Z' 0
    Draw $ink 'M77 90 L127 107 175 88 159 118 128 122 93 117 Z' 2
    Pair {Draw $gold 'M90 99 L119 109 111 115 99 113 Z' 0; Draw $light 'M99 105 L114 110 104 110 Z' 0}
    Draw $pale 'M81 81 L87 61 116 47 152 52 161 62 114 63 Z' 0
    Draw '' 'M111 123 L126 117 145 124 M142 51 L137 67 146 72 139 83' 3
    Draw $moss 'M85 62 L97 45 110 45 124 32 149 41 166 58 143 55 133 63 109 56 Z' 4
    Draw 'C7D96D' 'M107 49 L126 36 147 43 132 44 126 50 Z' 0
}
function Crystal {
    Draw $gold 'M128 133 L151 157 129 191 105 157 Z'
    Draw $light 'M127 143 L137 157 129 175 116 156 Z' 0
    Draw $gold 'M84 144 L98 160 88 162 104 179 M171 144 L158 158 167 163 153 180' 3 $gold
}
function Arms($a,$b,[scriptblock]$paint){
    if($a){& $paint}
    if($b){
        $ctx.PushTransform([Windows.Media.ScaleTransform]::new(-1,1,128,128))
        & $paint
        $ctx.Pop()
    }
}
function Front {
    Arms $right $left { Boulder }
    Body
    Face
    if($core){Crystal}else{Draw $ink "M128 133 L151 157 129 191 105 157 Z"}
    Arms $right $left { Fist }
}
function Back {
    Arms $left $right {Boulder}
    Body
    Draw $stone 'M72 135 L81 70 115 47 151 49 182 73 187 139 155 182 104 178 Z'
    Draw $dark 'M77 133 L94 113 150 123 178 90 184 138 154 179 106 175 Z' 0
    Draw $pale 'M81 99 L91 71 112 55 149 54 171 72 112 72 Z' 0
    Draw $moss 'M81 71 L95 47 108 49 131 33 147 43 158 42 176 71 145 64 132 77 112 65 103 76 Z' 4
    Draw '' 'M79 134 L108 115 119 97 M181 140 L149 123 131 135' 4
    if($core){Draw '' 'M128 157 L112 142 128 120 146 142 Z' 4 $gold}
    Arms $left $right {Fist}
}
function Side($near,$far) {
    if($far){$ctx.PushTransform([Windows.Media.TranslateTransform]::new(146,-8));Fist;$ctx.Pop()}
    Body
    Draw $stone 'M38 143 L55 84 111 48 169 50 208 79 223 117 205 137 175 145 159 174 91 176 Z'
    Draw $dark 'M44 143 L114 128 151 98 200 103 211 94 219 116 203 135 174 141 157 170 90 173 Z' 0
    Draw $pale 'M71 78 L111 51 168 53 191 72 114 65 Z' 0
    Draw $ink 'M139 86 L210 107 161 120 Z' 3
    Draw $gold 'M154 95 L193 106 169 114 Z' 0
    Draw $light 'M170 103 L186 106 174 109 Z' 0
    Draw '' 'M132 54 L127 76 114 84 M194 128 L205 122 215 124' 3
    Draw $moss 'M83 64 L103 43 127 44 145 34 157 46 172 43 186 63 155 58 144 68 118 56 Z' 4
    if($core){Draw $gold 'M174 143 L186 143 167 178 160 167 Z' 4}
    if($near){$ctx.PushTransform([Windows.Media.TranslateTransform]::new(37,0));Boulder;Fist;$ctx.Pop()}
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
foreach($variant in '','_l','_r','_lr','_c','_lc','_rc','_lrc'){
    $left=$variant -notmatch 'l'
    $right=$variant -notmatch 'r'
    $core=$variant -notmatch 'c'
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
        Save-Frame $visual 256 (Join-Path $folder "earthnew${variant}_$direction.png")
        if(!$variant){
            $sheet.PushTransform([Windows.Media.TranslateTransform]::new(256*($i%2),256*[Math]::Floor($i/2)))
            $sheet.DrawDrawing($visual.Drawing)
            $sheet.Pop()
        }
        $i++
    }
}
$sheet.Close()
if($Preview){Save-Frame $previewVisual 512 $Preview}
