# pwsh -STA -File Tools/BestiarySprites.ps1 -Preview Screenshots/Bestiary.png
param([string]$Preview,[switch]$Dungeon)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,PresentationFramework,WindowsBase
$folder=Join-Path $PSScriptRoot '../Addons/RimRealmsBestiary/Textures/Things/RimRealms/Bestiary'
New-Item -ItemType Directory -Force -Path $folder | Out-Null
$ink='211F1E'
. (Join-Path $PSScriptRoot 'SpriteDrawing.ps1')

function Owlbear {
    $fur='886049/634538'
    $feather='AA7951'
    $mask='E2C99D'
    $shade='573D33'
    if($side){
        Shape $fur 'M25,128 Q20,86 74,86 Q103,86 131,70 Q174,47 204,92 L203,154 C188,200 108,200 65,187 Q27,180 25,128Z'
        Shape $feather 'M40,106 Q53,85 83,89 Q105,90 127,75 Q171,50 192,85 Q153,77 110,104 Q65,95 40,106Z'
        Seam $shade 'M68,128 Q103,135 139,101 M123,127 Q142,121 154,104 M50,144 Q69,164 113,149'
        Shape '956440' 'M213,89 Q187,60 153,83 L161,86 Q134,92 119,116 L136,113 Q111,132 110,158 L130,147 Q121,164 130,180 L151,163 L149,184 Q200,179 213,143Z' $shade
        Seam '694635' 'M130,139 L152,120 M145,150 Q156,134 168,133'
        Shape $mask 'M220,86 Q187,68 157,94 L164,99 L150,119 L164,117 Q159,146 182,152 Q205,166 227,143 L234,124 Q239,101 220,86Z'
        Shape 'AE8252' 'M224,93 L209,109 Q200,89 172,82 Q154,72 152,62 Q184,70 198,82 Q207,70 216,67 L213,82Z' '664232'
        Oval 'B08158' 204 120 14 15
        Oval $ink 206 120 5 6
        Shape '624334/372C28' 'M223,120 Q251,115 242,143 Q232,132 219,133Z' $shade
        Seam '956F53' 'M176,138 Q186,147 194,145'
    }else{
        ReverseBody {
            Shape $fur 'M128,22 C80,22 55,76 54,134 Q49,209 128,216 Q207,209 202,134 C201,76 176,22 128,22Z'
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
                Shape $mask 'M128,162 Q108,122 70,145 Q48,167 73,194 L67,193 Q77,220 128,228Z'
                Shape '88583C' 'M128,161 Q97,140 75,143 L60,111 Q100,123 128,147Z'
                Seam '694632' 'M64,117 Q78,143 100,145 L126,164'
                Oval 'B68759' 99 178 18 18
                Oval $ink 99 178 5.5 6
                Seam 'A77B58' 'M85,199 Q96,210 106,207'
            }
            Shape '73513B/332C29' 'M114,199 Q128,186 142,199 Q139,221 128,233 Q117,219 114,199Z' $shade
        }
    }
}

function WinterWolf {
    $ice='DCE6E8/B8CBD5'
    $dark='728C9C'
    $white='EFF3EC'
    if($side){
        Shape '8BA7B7' 'M88,145 Q60,131 38,107 L10,113 Q23,86 62,93 L58,86 Q88,89 107,117Z'
        Shape $white 'M10,113 Q23,87 54,93 L42,98 L57,106 Q28,102 10,113Z'
        Shape $ice 'M51,151 Q47,111 101,107 Q158,106 171,91 L205,130 Q204,175 151,177 Q52,179 51,151Z'
        Seam '90A7B3' 'M63,149 Q83,131 111,131 M85,166 Q114,159 128,144'
        Shape $white 'M195,91 Q161,74 122,96 L142,98 L103,119 L131,118 Q118,129 113,148 L137,141 L135,165 L156,155 L159,182 Q203,166 207,133Z' $dark
        Seam 'A1B4BB' 'M141,132 L153,117 M154,147 L161,129'
        Shape $ice 'M176,110 L158,74 Q177,70 197,94 Q213,92 223,116 L245,124 Q242,148 207,142 L181,153 L186,132 L167,139Z'
        Shape $white 'M185,142 L199,119 L220,130 L242,126 Q238,145 207,142 L195,149Z'
        Shape '7894A4' 'M167,82 L193,100 L181,106Z'
        Oval $ink 211 116 4.7 5
        Shape '293640' 'M233,120 L245,124 L241,132 L233,130Z'
        Seam $dark 'M213,137 Q230,139 239,134'
    }else{
        ReverseBody {
            Shape '99B3C3' 'M117,77 Q107,44 67,36 Q80,22 101,28 L98,22 Q151,25 145,81Z'
            Shape $white 'M67,36 Q78,23 99,28 L92,31 L105,39Z'
            Oval $ice 128 124 52 77
            Both {Seam '93ABBA' 'M90,113 Q92,79 107,75 M98,114 L112,91'}
        }
        if($north){
            Both {
                Shape $white 'M128,55 L79,19 L83,53 L52,84 L67,81 L57,112 L78,105 L81,127 L108,118 L128,143Z' $dark
                Shape 'BCD1DA' 'M79,19 L109,38 L88,58Z'
                Seam '94A9B9' 'M72,91 L93,78 M90,105 L104,91'
            }
            Shape $ice 'M97,76 Q92,37 128,33 Q164,37 159,76 L128,109Z'
            Seam '94A9B9' 'M115,108 L128,123 L141,108'
        }else{
            Both {
                Shape $white 'M128,110 L103,93 L101,108 L77,98 L81,115 L51,130 L66,136 L50,162 L72,157 L70,184 L128,201Z' $dark
                Shape $ice 'M128,134 L108,135 L75,103 L76,157 L63,184 L79,184 L77,201 L109,214 L128,231Z'
                Shape $dark 'M82,119 L102,143 L85,153Z'
                Shape $white 'M128,163 L112,185 L82,179 L106,207 L128,231Z'
                Oval $ink 108 174 5 5
                Seam $dark 'M88,187 L103,196'
            }
            Shape '28343D' 'M116,214 Q128,207 140,214 Q134,227 128,227 Q122,227 116,214Z'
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
        Seam $edge 'M79,134 L97,127 L110,134 M129,127 L138,134 L154,131'
        Shape $moss 'M165,123 L151,88 L183,99 L185,80 L200,101 Q221,100 230,119 L246,133 L241,151 L187,153 L167,164 L174,146 L151,148Z' $edge
        Shape $scale 'M182,145 Q195,131 222,136 L243,139 L240,151 L187,153Z'
        Shape 'D1B669' 'M166,99 L186,105 L181,114Z'
        Oval 'E9A841' 210 120 10 9
        Oval $ink 210 120 3 7
        Oval $edge 235 132 3 2.5
        Seam $edge 'M193,140 Q213,144 244,140 M199,112 L216,109'
    }else{
        ReverseBody {
            Shape $moss 'M66,15 Q86,38 121,40 Q182,45 189,124 Q188,185 128,190 Q62,171 73,109 Q76,84 95,65 Q72,51 66,15Z'
            Both {
                Seam $edge 'M90,96 L101,85 L105,96 M84,119 L99,107 M90,145 L107,128'
            }
            foreach($y in 66,89,112){
                $ctx.PushTransform([Windows.Media.TranslateTransform]::new(0,$y))
                Shape $spine 'M113,5 L128,-17 L143,5 L128,12Z' $edge
                $ctx.Pop()
            }
        }
        if($north){
            Both {
                Shape $moss 'M128,30 L91,41 L68,34 L72,60 L49,69 L82,93 L78,115 L128,133Z' $edge
                Shape $scale 'M64,73 L83,69 L98,91Z'
                Seam $edge 'M94,59 L108,68 M89,94 L115,110'
            }
            Shape $moss 'M99,55 L98,28 Q128,19 158,28 L157,55 L128,105Z'
            Shape $spine 'M114,89 L128,66 L142,89 L128,101Z' $edge
        }else{
            Both {
                Shape $moss 'M128,127 L98,115 L96,129 L64,106 L73,142 L49,137 L69,174 L82,169 L96,219 L128,226Z' $edge
                Shape $scale 'M76,125 L94,143 L84,155Z'
                Oval 'E9AB40' 98 172 11 11
                Oval $ink 98 172 3 8
                Seam $edge 'M81,162 L102,156 L111,163 M104,190 L92,187'
            }
            Shape $moss 'M108,139 L128,128 L148,139 L138,190 L118,190Z'
            Shape $scale 'M93,202 Q128,190 163,202 L159,221 Q128,234 97,221Z'
            Oval $edge 110 206 3 4
            Oval $edge 146 206 3 4
            Seam $edge 'M98,217 Q128,222 158,217'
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
