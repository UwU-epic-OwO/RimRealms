# Render the brass sentinel and damaged arm variants with pwsh -STA.
param([string]$Preview,[string]$ArmPreview)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,PresentationFramework,WindowsBase
$folder=Join-Path $PSScriptRoot '../Textures/Things/RimRealms/Spirits'
$ink='272128'; $bronze='C98945'; $light='FFDC85'; $shade='8E4F32'; $gleam='FFF3C3'
$iron='474352'; $steel='777282'; $aqua='66F2E2'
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

function Hammer {
    Draw $iron 'M35,94 L72,97 64,155 28,143 Z'
    Draw $bronze 'M17,138 L63,136 73,179 55,203 25,198 10,174 Z'
    Draw $shade 'M14,174 L52,182 64,151 70,179 54,200 27,196 Z' 0
    Draw $light 'M16,142 L56,142 45,153 17,163 Z' 0
    Draw '' 'M16,169 L52,179 68,162 M39,177 L42,198 M26,173 L29,196' 3
    Draw $bronze 'M8,117 L16,91 Q32,69 67,75 L83,106 61,134 31,133 Z'
    Draw $light 'M12,116 L20,93 Q32,75 62,78 L32,98 Z' 0
    Draw $shade 'M12,116 L39,106 72,97 80,105 59,131 32,130 Z' 0
    Draw $light 'M8,117 L40,112 80,96 84,108 61,135 29,134 Z' 4
    Draw $bronze 'M18,120 L41,116 78,103 58,130 31,130 Z' 0
    Draw $gleam 'M24,96 L36,85 51,81 38,89 Z' 0
}
function Hull {
    Draw $iron 'M77,130 L179,130 172,194 153,217 103,217 84,194 Z'
    Draw $steel 'M87,176 L128,190 169,176 166,191 128,204 90,191 Z' 3
    Draw $bronze 'M66,104 Q128,75 190,104 L170,163 128,188 86,163 Z'
    Draw $shade 'M76,124 L128,145 180,124 168,162 128,185 88,162 Z' 0
    Draw $light 'M78,134 L128,158 178,134 173,145 128,170 83,145 Z' 0
}
function Crystal {
    Draw $light 'M128,112 L154,143 128,180 102,143 Z' 4
    Draw $aqua 'M128,124 L143,143 128,166 113,143 Z' 4
    Draw '299491' 'M116,143 L128,149 140,143 128,162 Z' 0
    Draw 'EDFFFF' 'M118,142 L128,129 126,142 Z' 0
}
function Front {
    Hull
    if($right){Hammer}
    if($left){
        $ctx.PushTransform([Windows.Media.ScaleTransform]::new(-1,1,128,128))
        Hammer
        $ctx.Pop()
    }
    Draw $iron 'M81,74 Q83,39 128,39 Q173,39 175,74 L167,108 128,130 89,108 Z'
    Draw $bronze 'M81,79 Q79,35 128,35 Q177,35 175,79 L128,96 Z'
    Draw $light 'M84,73 Q86,42 122,39 Q99,50 95,70 Z' 0
    Draw $shade 'M139,40 Q171,44 172,77 L129,91 90,79 Q161,76 139,40' 0
    Pair {
        Draw $bronze 'M93,67 Q72,69 53,45 Q53,74 78,93 L94,87 Z' 4
        Draw $light 'M85,72 Q72,71 58,56 Q61,66 79,79 Z' 0
        Draw $aqua 'M98,89 L121,97 Q109,108 98,89' 0
    }
    Draw $light 'M128,28 L142,45 128,102 114,45 Z' 4
    Draw $bronze 'M128,34 L139,46 128,91 Z' 0
    Crystal
}
function Back {
    Hull
    if($left){Hammer}
    if($right){
        $ctx.PushTransform([Windows.Media.ScaleTransform]::new(-1,1,128,128))
        Hammer
        $ctx.Pop()
    }
    Draw $bronze 'M80,89 Q75,34 128,34 Q181,34 176,89 L162,110 94,110 Z'
    Draw $light 'M85,74 Q87,42 122,39 Q102,49 95,74 Z' 0
    Draw $shade 'M141,42 Q173,46 173,87 L160,107 96,107 85,89 Q154,95 141,42' 0
    Draw $light 'M128,28 L140,42 134,99 122,99 116,42 Z' 4
    Pair {Draw $bronze 'M90,64 Q72,69 53,45 Q53,74 78,93 L94,87 Z' 4}
    Draw $iron 'M90,108 L166,108 155,153 128,169 101,153 Z'
    Draw $steel 'M99,117 L157,117 154,125 102,125 Z M104,132 L152,132 149,139 107,139 Z' 0
}
function Side($near,$far){
    if($far){
        $ctx.PushTransform([Windows.Media.TranslateTransform]::new(137,-4))
        Hammer
        $ctx.Pop()
    }
    Draw $iron 'M76,136 L173,126 165,195 144,218 100,218 82,199 Z'
    Draw $steel 'M87,186 L159,178 155,195 98,206 Z' 3
    Draw $bronze 'M58,88 L143,72 184,130 168,168 101,190 55,159 Z'
    Draw $shade 'M73,120 L176,132 165,166 101,187 61,158 Z' 0
    Draw $light 'M117,153 L174,143 169,153 117,170 Z' 0
    Draw $iron 'M94,80 Q109,35 171,48 L191,93 177,124 109,118 Z'
    Draw $aqua 'M157,97 L182,89 Q173,110 157,97' 0
    Draw $bronze 'M91,82 Q98,32 155,36 Q194,41 196,79 L128,99 Z'
    Draw $light 'M101,65 Q113,32 165,41 Q129,43 101,65' 0
    Draw $light 'M160,37 L179,29 193,43 198,89 183,80 Z' 4
    Draw $bronze 'M139,70 Q110,69 88,45 Q87,75 122,95 L140,89 Z' 4
    Draw $light 'M129,74 Q114,73 94,57 Q102,76 126,81 Z' 0
    Draw $light 'M177,123 L191,140 165,174 160,146 Z' 4
    Draw $aqua 'M177,133 L184,141 169,160 168,146 Z' 3
    if($near){
        $ctx.PushTransform([Windows.Media.TranslateTransform]::new(56,5))
        Hammer
        $ctx.Pop()
    }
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
        Save-Frame $visual 256 (Join-Path $folder "constructnew${variant}_$direction.png")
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
if($ArmPreview){Save-Frame $grid 1024 $ArmPreview}
