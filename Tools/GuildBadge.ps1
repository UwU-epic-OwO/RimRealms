Add-Type -AssemblyName PresentationCore
. "$PSScriptRoot/SpriteDrawing.ps1"
$visual=[Windows.Media.DrawingVisual]::new()
$ctx=$visual.RenderOpen()
Both {
    Shape '4875AB/132849' 'M64,102 L128,134 91,238 64,204 22,213 Z' '141725' 9
    Seam 'E8BD68' 'M70,135 L46,199 65,192 84,213 107,155' 6
}
Shape 'FFF2A7/BD6D23' 'M128,12 L211,54 211,138 128,186 45,138 45,54 Z' '21191C' 10
Shape '3767A1/13233D' 'M128,32 L193,65 193,128 128,164 63,128 63,65 Z' '7D471F' 5
Shape 'FFF3B2/E0922F' 'M128,44 L143,82 181,88 151,111 161,144 128,123 95,144 105,111 75,88 113,82 Z' '321D15' 5
Shape 'FFF6CE' 'M128,44 L128,99 113,82 Z M75,88 L128,99 105,111 Z M128,99 L151,111 161,144 Z'
Oval '321B1C' 128 100 14 14
Oval '69E2F1/135780' 128 100 10 10
$ctx.Close()
SaveSprite $visual 256 256 "$PSScriptRoot/../Textures/Things/Guild/Badge.png"
