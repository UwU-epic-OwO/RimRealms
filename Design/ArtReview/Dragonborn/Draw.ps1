# Rebuild only the disposable Dragonborn art pilot.
param([Parameter(Mandatory)][string]$Destination)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase
. "$PSScriptRoot/../../../Tools/SpriteDrawing.ps1"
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
        Shape 'FFFFFF' 'M86 104 Q92 78 121 78 Q154 76 164 117 L178 134 Q183 139 180 146 L173 151 L164 162 Q161 166 154 166 L127 162 Q120 161 116 155 L109 143 L91 148 L99 141 L75 143 Q86 131 85 113Z' '100F16' 6
        Shape 'A198A4' 'M91 110 Q100 130 127 129 L137 145 L176 146 L162 161 Q158 165 151 162 L126 159 Q121 158 118 153 L110 139 L97 144 L107 137 L80 140Z'
        Shape 'EEE9EC' 'M85 138 L109 117 L133 128Z'
        Shape 'E9E2E7' 'M122 134 Q135 144 174 147 L161 158 L139 155 Q128 151 122 134Z'
        Shape 'C1B8BF' 'M129 116 Q150 115 165 123 L145 135Z'
        Shape '302433' 'M165 132 Q172 131 174 138 Q167 139 165 132Z'
    } elseif($back){
        Shape 'E4DDE2' 'M86 123 Q82 80 128 78 Q174 80 170 123 L179 126 L158 145 L163 147 L128 164 L93 147 L98 145 L77 126Z' '110D16' 6
        Shape 'A79FAB' 'M84 127 Q128 147 172 127 L152 145 L157 147 L128 161 L99 147 L104 145Z'
    } else {
        Shape 'FFFFFF' 'M85 108 Q87 79 128 78 Q169 79 171 108 L168 124 L179 122 Q173 135 158 142 L162 144 L138 166 Q128 172 118 166 L94 144 L98 142 Q83 135 77 122 L88 124Z' '100E16' 6
        Both {
            Shape 'A89EAA' 'M90 108 L117 128 L111 141 L128 159 L128 166 L119 163 L99 145 L107 143 L84 127 L93 130Z'
            Shape 'E1DADD' 'M88 129 L113 134 L110 141Z'
            Shape 'BFB4BD' 'M93 114 L118 119 L115 134 L101 130Z'
            Shape 'B0A5B0' 'M119 127 L116 140 L128 149 L128 155 L109 143Z'
            Shape '251B29' 'M113 139 Q120 138 121 145 Q115 145 113 139Z'
        }
    }
}
function Crown {
    if($side){
        Shape 'F3EFF3' 'M148 99 Q129 90 101 66 Q106 90 126 101Z' $ink 4.5
        Shape 'FAF8F8/B6ACB8' 'M158 119 C135 108 95 121 61 70 Q87 91 114 94 Q140 97 158 119Z' $ink 5
        Shape '968B9B' 'M79 87 Q99 103 132 106 L149 114 Q103 111 79 87'
    } else {
        Both {
            Shape 'F8F5F6' 'M121 97 Q108 85 102 68 Q99 87 110 99' $ink 4
            Shape 'FFFDFC/B5AAB7' 'M118 116 Q67 105 64 69 Q77 88 94 93 Q108 97 118 116Z' $ink 5
            Shape '928797' 'M73 87 Q91 101 104 102 L113 112 Q84 104 73 87'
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
        # The inner corner of the left-hand drawing already points toward the east muzzle.
        # Move every eye layer together. RimWorld mirrors the whole head for west.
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
        if($open){Shape '301427' 'M129 136 Q148 143 179 141 L168 154 Q154 161 142 153Z';Shape 'DD7471' 'M144 152 Q155 148 166 153 Q155 159 144 152';Shape 'FFF2C7' 'M162 142 L170 142 L166 149Z M148 141 L154 142 L152 146Z'}
        else{Shape $ink 'M129 137 Q148 143 180 141 L178 145 Q148 148 129 137Z'}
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
        if($side){Shape $ink 'M128 132 Q151 144 180 141 Q157 154 128 132';Shape 'FFF0BF' 'M159 144 L167 144 L163 150Z'}
        else{Shape $ink 'M104 136 Q128 157 152 136 Q144 153 128 154 Q112 153 104 136';Both {Shape 'FFF0BF' 'M112 143 L118 146 L117 151Z'}}
    }
    Plate 'Mouth/Unisex/sad' {
        if($side){Shape $ink 'M128 144 Q137 136 152 140 L180 142 Q173 146 152 144 Q138 141 128 144'}
        else{Shape $ink 'M108 153 Q128 143 148 153 Q128 150 108 153'}
    }
}
