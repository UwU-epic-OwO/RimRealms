# pwsh -STA -File Tools/BestiarySprites.ps1 -Preview Screenshots/Bestiary.png
param([string]$Preview,[switch]$Dungeon)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,PresentationFramework,WindowsBase
$folder=Join-Path $PSScriptRoot '../Bestiary/Textures/Things/RimRealms/Bestiary'
New-Item -ItemType Directory -Force -Path $folder | Out-Null
. (Join-Path $PSScriptRoot 'SpriteDrawing.ps1')

. "$PSScriptRoot/CreaturePaint.ps1"
. "$PSScriptRoot/WinterWolf.ps1"

function Owlbear {
    $fur='886049/634538'
    $feather='AA7951'
    $mask='E2C99D'
    $shade='573D33'
    if($side){
        $body='M18,139 C16,101 42,88 78,90 C120,94 106,52 162,64 Q217,68 201,151 Q193,206 147,193 Q109,177 70,190 Q19,199 18,139Z'
        Shape $fur $body
        Shape '614032' 'M20,141 Q55,168 99,149 Q146,132 196,147 Q188,202 147,191 Q109,176 70,188 Q25,196 20,141Z'
        Glaze $body 'C3854D' 86 105 72 47
        Glaze $body 'A77047' 44 166 38 29
        Part '956440' 'M213,89 Q187,60 153,83 L161,86 Q134,92 119,116 L136,113 Q111,132 110,158 L130,147 Q121,164 130,180 L151,163 L149,184 Q200,179 213,143Z'
        Seam '694635' 'M130,139 L152,120 M145,150 Q156,134 168,133'
        Part $mask 'M219,83 Q184,63 151,94 L158,100 L144,122 L156,120 C151,158 190,177 217,157 Q235,147 234,122 Q239,100 219,83Z'
        Shape 'AE8252' 'M224,93 L208,109 Q197,89 169,82 Q151,72 148,60 Q181,68 198,80 Q207,68 216,64 L213,80Z' '664232'
        Oval 'B08158' 202 121 17 17
        Lid 204 121 1.12
        Shape '624334/372C28' 'M220,122 Q253,115 240,154 Q234,139 216,137Z' $shade
        Seam '956F53' 'M169,141 Q180,154 197,152'
    }else{
        ReverseBody {
            Shape $fur 'M128,22 C80,22 55,76 54,134 Q49,209 128,216 Q207,209 202,134 C201,76 176,22 128,22Z'
            Airbrush '52382B' 128 122 61 48
            Both {
                Shape $feather 'M64,116 Q63,57 105,36 Q86,69 89,104 L76,95Z'
                Seam $shade 'M68,126 Q76,101 86,92 M65,102 L76,81 M96,78 Q96,64 108,53'
            }
        }
        if($north){
            Both {
                Shape '986944' 'M128,29 Q95,18 63,15 L78,46 Q59,55 45,86 L62,80 L52,105 L83,94 L85,112 L108,97 L128,116Z' $shade
                Seam $shade 'M78,46 L98,55 M68,78 L87,68 M86,84 L103,74'
            }
            Shape '986944' 'M95,40 Q128,9 161,40 L136,95 L128,112 L118,96Z'
            Seam '704738' 'M116,62 L128,74 L140,62 M115,83 L128,94 L141,83'
            Seam $shade 'M104,220 Q128,206 152,220'
        }else{
            Both {
                Shape 'A5724A' 'M128,111 L86,97 L94,110 Q69,106 46,125 L58,128 L40,154 L56,152 L47,185 L76,177 L128,215Z' $shade
                Part $mask 'M128,162 Q108,122 70,145 Q48,167 73,194 L67,193 Q77,220 128,228Z'
                Shape '88583C' 'M128,161 Q97,140 75,143 L60,111 Q100,123 128,147Z'
                Seam '694632' 'M64,117 Q78,143 100,145 L126,164'
                Oval 'B68759' 99 178 18 18
                Lid 99 178 1.12
                Seam 'A77B58' 'M85,199 Q96,210 106,207'
            }
            Shape $mask 'M117,168 Q128,161 139,168 L136,201 H120Z'
            Shape '73513B/332C29' 'M114,199 Q128,186 142,199 Q139,221 128,233 Q117,219 114,199Z' $shade
        }
    }
}

function Basilisk {
    $moss='81905D/526449'
    $scale='B0AC6A'
    $edge='42533F'
    $spine='C88C50'
    if($side){
        Shape $moss 'M10,98 Q27,138 75,120 Q134,82 181,109 L205,147 Q158,187 94,164 Q10,159 10,98Z'
        Shape 'B2AE70' 'M32,141 Q62,155 121,151 L175,146 L163,162 Q106,180 32,141Z'
        Seam $edge 'M105,153 L101,163 M132,152 L132,165 M155,152 L157,160 M56,132 L61,141'
        Shape $spine 'M65,124 L58,111 L86,114 L79,96 L107,105 L105,83 L134,99 L141,78 L164,102 L184,90 L181,119 Q111,104 65,124Z' $edge
        Airbrush 'CED081' 117 135 44 15
        Part $moss 'M163,119 L146,78 L179,94 L185,67 L201,93 Q222,94 230,116 L245,133 L240,157 Q211,164 186,158 L163,169 L169,147 L145,151Z'
        Shape $scale 'M179,150 Q191,135 219,138 L243,141 L239,156 Q210,162 186,156Z'
        Shape 'D1B669' 'M158,91 L184,102 L177,114Z'
        Oval 'E9A841' 207 117 11 11
        Oval $ink 207 117 3 8
        Oval $edge 234 132 3 3
        Seam $edge 'M190,146 Q213,150 242,144 M195,109 Q207,102 217,106'
    }else{
        ReverseBody {
            Shape $moss 'M66,15 Q86,38 121,40 Q182,45 189,124 Q188,185 128,190 Q62,171 73,109 Q76,84 95,65 Q72,51 66,15Z'
            Airbrush '314834' 128 130 50 43
            Both {
                Seam $edge 'M90,96 L101,85 L105,96 M84,119 L99,107 M90,145 L107,128'
            }
            foreach($y in 70,101){
                $ctx.PushTransform([Windows.Media.TranslateTransform]::new(0,$y))
                Shape $spine 'M113,5 L128,-17 L143,5 L128,12Z' $edge
                $ctx.Pop()
            }
        }
        if($north){
            Both {
                Part $moss 'M128,30 L95,41 L74,36 L78,62 L58,71 L87,93 L83,113 L128,128Z'
                Shape $scale 'M71,74 L88,70 L101,90Z'
                Seam $edge 'M94,59 L108,68 M89,94 L115,110'
            }
            Shape $moss 'M99,55 L98,28 Q128,19 158,28 L157,55 L128,105Z'
            Shape $spine 'M114,89 L128,66 L142,89 L128,101Z' $edge
        }else{
            Both {
                Part $moss 'M128,131 L101,121 L99,132 L71,113 L80,145 L59,140 L76,173 L87,169 L98,214 L128,220Z'
                Shape $scale 'M81,128 L97,144 L88,155Z'
                Oval 'E9AB40' 100 170 11 11
                Oval $ink 100 170 3 8
                Seam $edge 'M85,161 L103,155 L113,161 M105,187 L95,184'
            }
            Shape $moss 'M108,139 L128,128 L148,139 L138,190 L118,190Z'
            Shape $scale 'M95,197 Q128,185 161,197 L157,215 Q128,226 99,215Z'
            Oval $edge 111 201 3 4
            Oval $edge 145 201 3 4
            Seam $edge 'M100,212 Q128,217 156,212'
        }
    }
}

$kinds='Owlbear','WinterWolf','Basilisk'
if($Dungeon){
    . (Join-Path $PSScriptRoot 'DungeonSprites.ps1')
    $kinds='Troll','Mimic','GelatinousCube','DisplacerBeast','Hydra'
    $north=$side=$false
    $chest=[Windows.Media.DrawingVisual]::new()
    $ctx=$chest.RenderOpen()
    foreach($outline in $true,$false){Chest}
    $ctx.Close()
    SaveSprite $chest 256 256 (Join-Path $folder 'Chest.png')
}
$height=256*$kinds.Count
$sheet=[Windows.Media.DrawingVisual]::new()
$panel=$sheet.RenderOpen()
$panel.DrawRectangle((Paint '827E68'),$null,[Windows.Rect]::new(0,0,768,$height))
$row=0
foreach($kind in $kinds){
    $col=0
    foreach($direction in 'south','east','north'){
        $side=$direction -eq 'east'
        $north=$direction -eq 'north'
        $visual=[Windows.Media.DrawingVisual]::new()
        $ctx=$visual.RenderOpen()
        foreach($outline in $true,$false){& $kind}
        $ctx.Close()
        $bounds=$visual.ContentBounds
        if($bounds.Left -lt 0 -or $bounds.Top -lt 0 -or $bounds.Right -gt 256 -or $bounds.Bottom -gt 256){throw "Clipping $kind $direction"}
        SaveSprite $visual 256 256 (Join-Path $folder "${kind}_$direction.png")
        $panel.PushTransform([Windows.Media.TranslateTransform]::new(256*$col,256*$row))
        $panel.DrawDrawing($visual.Drawing)
        $panel.Pop()
        $col++
    }
    $row++
}
$panel.Close()
if($Preview){SaveSprite $sheet 768 $height $Preview}
