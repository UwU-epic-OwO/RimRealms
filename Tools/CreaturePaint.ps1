# Creature-specific inking. Other icon and scenery generators keep their own pens.
$ink='100F14'
$creatureRim=12
function Part($tone,$path,$width=5){
    Shape $tone $path $ink $width
}
function Glaze($path,$tone,$x,$y,$rx,$ry,$opacity=0.85){
    if($outline){return}
    $ctx.PushClip([Windows.Media.Geometry]::Parse($path))
    Airbrush $tone $x $y $rx $ry $opacity
    $ctx.Pop()
}
function Lid($x,$y,$size=1){
    if($outline){return}
    $ctx.PushTransform([Windows.Media.TranslateTransform]::new($x,$y))
    $ctx.PushTransform([Windows.Media.ScaleTransform]::new($size,$size))
    Shape $ink 'M-11,-8 Q-7,-5 1,-5 C8,-4 7,6 0,5 Q-5,5 -4,-2 Q-10,-3 -11,-8Z'
    $ctx.Pop()
    $ctx.Pop()
}
# A soft dab fades to the same hue at zero opacity. Clip it to the coat
# so only the interior of the animal picks up the powdery blue shadow.
function Airbrush($tone,$x,$y,$rx,$ry,$opacity=1){
    if($outline){return}
    $color=ColorValue $tone
    $clear=[Windows.Media.Color]::FromArgb(0,$color.R,$color.G,$color.B)
    $brush=[Windows.Media.RadialGradientBrush]::new($color,$clear)
    $brush.Opacity=$opacity
    $ctx.DrawEllipse($brush,$null,[Windows.Point]::new($x,$y),$rx,$ry)
}
# Blur a separate drawing, then composite it below the sharp pen strokes.
function Feather($radius,[scriptblock]$draw){
    if($outline){return}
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
