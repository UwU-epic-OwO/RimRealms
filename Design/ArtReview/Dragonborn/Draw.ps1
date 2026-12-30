# Rebuild only the disposable Dragonborn art pilot.
param([Parameter(Mandatory)][string]$Destination)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase
. "$PSScriptRoot/../../../Tools/SpriteDrawing.ps1"
. "$PSScriptRoot/../PortraitPaint.ps1"
$ink='170F15'
function Plate($name,[scriptblock]$draw){
    $v=[Windows.Media.DrawingVisual]::new()
    $ctx=$v.RenderOpen()
    $ctx.PushTransform([Windows.Media.ScaleTransform]::new(2,2))
    & $draw
    $ctx.Pop()
    $ctx.Close()
    $path="$Destination/Textures/StudyDragon/$name`_$dir.png"
    New-Item -Type Directory -Force (Split-Path $path) | Out-Null
    SaveSprite $v 512 512 $path
}
function Skull {
    if($side){
        $face='M86 104 C95 70 147 65 167 116 Q173 128 190 140 Q198 148 184 155 C144 178 152 156 118 151 Q108 149 93 151 Q101 146 103 140 Q92 144 75 143 Q87 134 86 104Z'
        ModelHead $face 'FFFFFF/E5DFE8' $ink $null {
            Shape 'AAA0AE' 'M80 112 Q103 132 128 130 Q153 152 196 150 L163 174 L80 154Z'
            Shape 'D9D2DC' 'M81 142 Q102 128 108 114 Q113 123 134 130 Q120 138 104 138 L112 132 Q99 140 81 142Z'
            Shape 'F7F4F8' 'M97 132 Q109 125 113 119 L128 128 Q116 133 97 132Z'
            Shape 'C5BCCB' 'M104 149 Q113 145 120 137 Q126 143 141 146 Q125 150 104 149Z'
            ProfileLight 146 133 '73657D'
            Airbrush 'FFFFFF' 165 134 18 9 .95
            Shape '302433' 'M174 137 Q181 136 184 143 Q177 144 174 137Z'
        }
    } elseif($back){
        $face='M86 123 C79 63 177 63 170 123 L179 125 Q173 137 157 144 L164 146 Q128 181 92 146 L99 144 Q83 137 77 125Z'
        ModelHead $face 'FAF7FA/D6CED9' $ink $null {
            Both {
                Shape 'ABA2B2' 'M77 125 Q105 139 128 146 L128 168 L83 149Z'
                Shape 'DAD5E0' 'M102 143 Q119 140 128 132 L128 154 Q115 146 102 143Z'
            }
        }
    } else {
        $face='M85 108 C88 68 168 68 171 108 L168 124 L179 122 Q174 136 157 142 L162 144 Q128 193 94 144 L99 142 Q82 136 77 122 L88 124Z'
        ModelHead $face 'FFFFFF/EAE4EB' $ink $null {
            Both {
                Shape 'ADA2B3' 'M88 111 Q104 120 119 121 Q103 143 128 159 L128 172 Q94 155 79 121 L93 128Z'
                Shape 'E1DAE5' 'M82 125 Q99 133 114 132 Q109 137 99 139 Q90 135 82 125Z'
                Shape 'D3CCD7' 'M99 143 Q109 142 113 138 Q114 144 122 149 Q109 149 99 143Z'
                Airbrush '92849B' 107 123 16 9 .48
            }
            Shape 'CBC1CF' 'M113 139 Q128 145 143 139 Q137 146 128 149 Q119 146 113 139Z'
            Both { Shape '251B29' 'M113 139 Q120 138 121 145 Q115 145 113 139Z' }
        }
    }
}
function Crown {
    if($side){
        Shape 'F3EFF3' 'M148 99 Q129 90 101 66 Q106 90 126 101Z' $ink 4.5
        Shape 'FAF8F8/B6ACB8' 'M158 119 C135 108 95 121 61 70 Q87 91 114 94 Q140 97 158 119Z' $ink 5
        Feather 1.6 { Shape '968B9B' 'M79 87 Q99 103 132 106 L149 114 Q103 111 79 87' }
    } else {
        Both {
            Shape 'F8F5F6' 'M121 97 Q108 85 102 68 Q99 87 110 99' $ink 4
            Shape 'FFFDFC/B5AAB7' 'M118 116 Q67 105 64 69 Q77 88 94 93 Q108 97 118 116Z' $ink 5
            Feather 1.6 { Shape '928797' 'M73 87 Q91 101 104 102 L113 112 Q84 104 73 87' }
        }
    }
}
function Iris {
    Shape '201723' 'M95 114 L118 120 Q116 131 105 128 Q98 126 95 114Z'
    Shape 'FF8D29/FFDE83' 'M100 116 L115 120 Q114 129 106 126 Q102 125 100 116Z'
    Shape '211627' 'M106 117 Q105 121 109 126 Q111 122 109 118Z'
}
function Sockets([scriptblock]$draw){
    if($side){
        $ctx.PushTransform([Windows.Media.TranslateTransform]::new(41,0))
        & $draw
        $ctx.Pop()
    }else{Both $draw}
}
function Eyes {Sockets {Iris}}
function Lids($closed){
    Sockets {
        if($closed){Shape '1B1321' 'M96 117 Q104 126 117 123 Q107 133 96 117Z'}
        else {Shape '1C1420' 'M94 112 Q104 116 118 120 L116 123 Q101 119 94 112Z'}
    }
}
function Brows($style){
    Sockets {
        switch($style){
            'angled' {Shape $ink 'M93 106 L121 118 L121 122 L111 117Z'}
            's-shaped' {Shape $ink 'M94 112 Q110 112 118 108 Q119 116 94 112Z'}
            'flat' {Shape $ink 'M95 109 L118 112 L118 115Z'}
            default {Shape $ink 'M93 108 Q108 109 119 115 L117 117Z'}
        }
    }
}
function Mouth($open){
    if($side){
        if($open){Shape '301427' 'M123 135 Q152 148 192 147 Q166 169 144 157Z';Shape 'DD7471' 'M144 153 Q166 149 177 155 Q160 163 144 153';Shape 'FFF2C7' 'M166 148 L174 148 L171 154Z M148 144 L154 146 L153 150Z'}
        else{Shape $ink 'M125 138 Q158 148 192 147 L188 151 Q152 153 125 138Z'}
    }else{
        if($open){Shape '351425' 'M106 141 Q128 159 150 141 Q142 161 128 163 Q114 160 106 141';Shape 'E6817B' 'M117 156 Q128 153 139 156 Q128 165 117 156';Both {Shape 'FFF3CE' 'M112 146 L118 149 L117 154Z'}}
        else {Shape $ink 'M106 144 L119 148 L128 150 L137 148 L150 144 Q144 151 128 154 Q112 151 106 144'}
    }
}
foreach($dir in 'east','north','south'){
    $side=$dir -eq 'east'
    $back=$dir -eq 'north'
    Plate 'Face' {Skull;if(!$back){Eyes;Lids $false;Brows 'normal';Mouth $false}}
    Plate 'Crest' {
        $ctx.PushTransform([Windows.Media.TranslateTransform]::new(0,-7))
        Crown
        $ctx.Pop()
    }
    Plate 'Visor' {
        if($side){
            Shape '292737' 'M131 124 L159 116 L179 132 L192 139 L172 157 L137 149Z' $ink 4
            Shape 'EAA755' 'M140 131 L157 123 L167 128 L156 128Z'
            Shape '797581/48434F' 'M143 145 L164 131 L190 134 L196 142 L191 163 L181 175 L148 175 L134 162Z' $ink 5
            Shape '363443' 'M166 134 L173 155 L189 165 L179 172 L150 172 L138 161 L161 159Z'
            Shape '9C99A1' 'M169 135 L190 137 L193 143 L171 141Z'
            Seam $ink 'M178 146 L176 153 M184 147 L182 154 M190 148 L188 155' 2.7
        }elseif(!$back){
            Shape '292737' 'M87 117 L115 123 L128 129 L141 123 L169 117 L157 150 L128 157 L99 150Z' $ink 4
            Both {Shape 'EAA755' 'M95 124 L119 132 L103 131Z'}
            Shape '797581/48434F' 'M98 146 L112 141 L144 141 L158 146 L151 166 L140 175 L116 175 L105 166Z' $ink 4.5
            Shape 'A49FA8' 'M103 147 L115 143 L141 143 L153 147 L128 149Z'
            Shape '353440' 'M106 160 L128 166 L150 160 L140 172 L116 172Z'
            foreach($j in 116,122,128,134,140){Seam $ink "M$j 152 v7" 3}
        }
    }
    foreach($s in 'normal','blush'){Plate "Head/Unisex/$s" {Skull}}
    if($back){continue}
    Plate 'Eyeball/Unisex/normal' {Eyes}
    Plate 'Lid/Unisex/normal' {Lids $false}
    Plate 'Lid/Unisex/close' {Lids $true}
    foreach($s in 'normal','angled','flat','s-shaped'){Plate "Brow/Unisex/$s" {Brows $s}}
    Plate 'Mouth/Unisex/normal' {Mouth $false}
    Plate 'Mouth/Unisex/open' {Mouth $true}
    Plate 'Mouth/Unisex/smile' {
        if($side){Shape $ink 'M126 130 Q154 148 191 147 Q162 159 126 130';Shape 'FFF0BF' 'M164 148 L172 148 L168 153Z'}
        else{Shape $ink 'M104 136 Q128 157 152 136 Q144 153 128 154 Q112 153 104 136';Both {Shape 'FFF0BF' 'M112 143 L118 146 L117 151Z'}}
    }
    Plate 'Mouth/Unisex/sad' {
        if($side){Shape $ink 'M125 146 Q138 138 154 144 L190 148 Q181 152 154 147 Q137 142 125 146'}
        else{Shape $ink 'M108 153 Q128 143 148 153 Q128 150 108 153'}
    }
}
