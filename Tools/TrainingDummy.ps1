# Rebuild the 1x1 sparring target with the same vector primitives as the pawn sprites.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,PresentationFramework,WindowsBase
. (Join-Path $PSScriptRoot 'SpriteDrawing.ps1')
$folder=Join-Path $PSScriptRoot '../Textures/Things/RimRealms'
New-Item -ItemType Directory -Force -Path $folder | Out-Null
$ink='292320'
$visual=[Windows.Media.DrawingVisual]::new()
$ctx=$visual.RenderOpen()
foreach($outline in $true,$false){
    # Worn timber frame and pegged cross feet.
    Shape '87573B/694631' 'M54,217 L65,203 L128,212 L191,203 L202,217 L166,224 L193,232 L188,245 L128,233 L68,245 L63,232 L90,224 Z'
    Seam '573A2A' 'M67,233 L124,220 L192,207 M131,221 L190,234 M60,213 L104,221' 3
    Shape 'A47450/8D6040' 'M114,67 H142 V223 Q128,230 114,223 Z' '493024' 3
    Seam '714630' 'M120,184 V215 M136,198 V220'
    Shape 'A16D48' 'M28,93 L56,86 H200 L228,93 V117 H28 Z' '58392D' 3
    Both {
        Shape 'BE9862/A87B50' 'M31,82 L76,78 Q85,84 81,110 L77,128 L31,124 Q22,103 31,82Z' '654A35' 3
        Shape '735040' 'M40,81 L53,80 Q46,101 52,126 L39,125 Q33,105 40,81Z' '503A2C'
        Seam '865C40' 'M60,89 L73,88 M58,117 L71,118'
    }
    # Burlap head with a stitched seam and snug bindings around the neck.
    Shape 'DBBD80/C5975F' 'M98,33 Q97,11 128,11 Q159,11 158,33 L155,58 L144,77 L110,77 L99,55 Z' '61462D' 3
    Seam '936C46' 'M139,15 L144,60 M136,28 L146,26 M137,40 L148,38 M139,52 L150,50' 2.5
    Shape '72503A' 'M103,61 L153,61 L151,79 L105,79 Z' '4B3327' 3
    Seam 'B78D60' 'M106,66 L149,72 M106,73 L147,66' 3
    # Dark leather chest with an inset bullseye.
    Shape 'A7744F/7D5139' 'M71,83 Q75,74 96,74 H160 Q181,74 185,83 Q191,110 172,145 L169,171 Q168,184 145,185 H111 Q88,184 87,171 L84,145 Q65,110 71,83Z' '503426' 4
    Both {
        Shape '684536' 'M82,78 L98,74 L94,105 L78,110Z' '4B3327'
        Oval 'C59A62' 89 87 3 3
    }
    Shape '5D4031' 'M86,161 Q128,169 170,161 V174 Q128,181 86,174 Z' '473024'
    Oval '603D2B' 128 122 43 43
    Oval 'E2CFA7' 128 122 39 39
    Oval '9E4537' 128 122 31 31
    Oval 'E2CFA7' 128 122 21 21
    Oval 'AC4432' 128 122 12 12
}
$ctx.Close()
SaveSprite $visual 256 256 (Join-Path $folder 'TrainingDummy.png')
