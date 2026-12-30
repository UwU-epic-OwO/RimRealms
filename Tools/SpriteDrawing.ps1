# Shared drawing primitives for RimRealms pawn textures.
$creatureRim=8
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
    if($outline){$line=$ink;$weight=$creatureRim}
    $pen=if($line){
        $p=[Windows.Media.Pen]::new((Paint $line),$weight)
        $p.LineJoin='Round';$p.StartLineCap='Round';$p.EndLineCap='Round';$p
    }
    $ctx.DrawGeometry($fill,$pen,[Windows.Media.Geometry]::Parse($path))
}
function Seam($color,$path,$w=1.8){Shape '' $path $color $w}
function Oval($tone,$x,$y,$rx,$ry){
    $pen=if($outline){[Windows.Media.Pen]::new((Paint $ink),$creatureRim)}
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
function SaveSprite($visual,$width,$height,$file){
    $bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new($width,$height,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $encoder=[Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream=[IO.File]::Create($file)
    try{$encoder.Save($stream)}finally{$stream.Dispose()}
}
