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
        Shape 'F7F5F3/C3BBC5' 'M86 104 Q89 82 114 77 Q142 73 157 94 Q166 106 169 118 L192 143 Q196 149 187 155 L166 165 Q157 169 144 165 L122 155 L105 156 L109 151 Q91 151 82 156 L91 141 L75 144 Q85 132 81 128 L70 129 Q82 117 86 104Z' '100F16' 5.5
        Shape '827782' 'M83 126 Q99 110 116 113 L156 146 L184 156 L163 165 Q151 167 140 161 L117 151 L94 150 L102 137 L83 140 L92 127Z'
        Shape 'B6ACB8' 'M87 135 Q112 112 132 129 L147 143 L116 135 L101 143 L108 133Z'
        Shape 'DDD5D5' 'M78 125 Q98 115 106 105 L121 112 Q106 126 97 129 L101 122Z'
        Shape 'F7F2EA' 'M90 149 L112 132 L129 138 Q118 139 109 147 L109 143Z'
        Shape '524651' 'M119 112 L144 116 L160 122 L146 135 L128 128Z'
        Shape 'F9F3ED' 'M123 100 Q143 101 170 121 L191 143 L186 149 L175 147 L157 131 L151 121Z'
        Shape '9C939F' 'M159 125 L180 143 L165 143 L150 137Z'
        Shape 'DCD6D7' 'M153 132 L170 145 L181 146 L187 153 L148 148 L127 134 L138 131Z'
        Shape '443843' 'M173 138 Q180 138 183 144 Q178 145 173 138Z'
        Shape 'F6F0E9' 'M129 145 L179 154 L162 162 Q148 162 129 145Z'
        Shape '8B808D' 'M127 138 L138 143 L132 144Z M113 145 L123 140 L125 145 L112 150Z M146 95 L158 108 L148 103Z'
        Shape 'FFFFFF' 'M137 104 Q157 109 168 122 L153 116Z'
    } elseif($back){
        Shape 'EFE9E8/ADA3AF' 'M88 121 Q82 80 128 77 Q174 80 168 121 L181 121 L164 138 L174 139 L154 153 L159 156 L128 166 L97 156 L102 153 L82 139 L92 138 L75 121Z' '110D16' 5.5
        Both {
            Shape '857986' 'M92 115 Q110 129 128 132 L128 163 L105 156 L112 153 L89 140 L103 140 L85 126 L102 131Z'
            Shape 'C7BEC7' 'M95 130 L128 140 L128 151 L114 141 L100 138Z M102 146 L128 155 L128 162Z'
            Shape 'AB9FA9' 'M106 97 L128 113 L128 126 L116 117Z'
        }
    } else {
        Shape 'FFFFFF/CEC7CD' 'M84 106 Q88 83 112 80 L128 76 L144 80 Q168 83 172 106 L170 122 L181 118 L166 136 L173 136 L153 150 L157 152 L143 159 L138 166 L128 170 L118 166 L113 159 L99 152 L103 150 L83 136 L90 136 L75 118 L86 122Z' '100E16' 5.5
        Both {
            Shape '837886' 'M88 108 L121 122 L123 150 L128 168 L117 161 L106 153 L112 153 L89 138 L103 140 L83 124 L94 126Z'
            Shape 'D4CBD0' 'M86 125 L108 132 L117 144 L97 134 L103 135Z M94 140 L111 145 L117 153Z'
            Shape '514351' 'M89 110 L122 121 L117 134 L101 128Z'
            Shape 'FFFDF7' 'M91 102 Q108 106 126 121 L111 116Z'
            Shape 'A197A6' 'M96 98 L117 105 L121 114 L106 104Z M112 91 L125 96 L126 103 L116 99Z'
            Shape 'F6F3EF' 'M106 127 L116 128 L121 141Z'
        }
        Shape 'E5DFDF' 'M109 146 L147 146 L138 163 L128 168 L118 163Z' '3B303D' 2.5
        Shape 'FBF8F4' 'M122 119 L113 137 L108 144 L115 153 L128 157 L141 153 L148 144 L143 137 L134 119' '51434D' 2.4
        Both {
            Shape 'BDB3BE' 'M121 126 L114 140 L111 145 L119 151 L128 154 L128 148 L119 141Z'
            Shape '332736' 'M114 141 Q120 142 121 148 Q115 146 114 141Z'
            Shape 'FFFFFF' 'M119 122 L128 114 L128 141 L123 136Z'
        }
        Shape 'D9D1D8' 'M119 101 L128 106 L137 101 L128 117Z'
        Shape 'ACA2AD' 'M123 127 L128 130 L133 127 L128 134Z'
        Shape 'AAA0AB' 'M121 159 L128 161 L135 159 L128 165Z'
    }
}
function Crown {
    if($side){
        Shape 'F4EEE5/B1A6AD' 'M148 101 Q123 84 96 63 Q101 85 115 94 L132 104Z' $ink 3.8
        Shape 'DED6D7' 'M146 95 Q136 83 125 68 Q146 79 157 98 L164 112Z' $ink 3.5
        Shape 'FFF9F1/B9B0BB' 'M160 117 C133 106 94 111 57 68 Q65 94 88 105 L82 105 Q103 118 131 118 L143 121 L139 115 L161 122Z' $ink 4
        Shape '837A89' 'M69 84 Q95 104 138 110 L151 117 L130 114 L140 119 L111 114 L93 107 L100 107 Q81 99 69 84Z'
        Shape 'FFFCF1' 'M78 87 Q99 100 119 103 L134 108 Q101 106 78 87'
        Shape 'A097A5' 'M87 93 L91 101 L94 102 L91 96Z M99 99 L103 108 L107 109 L103 101Z M112 103 L116 112 L121 113 L117 105Z'
    } else {
        if($back){
            Shape 'F3F0ED/BCB2BF' 'M94 106 Q126 93 162 106 L144 119 L128 125 L112 119Z'
        }
        Both {
            Shape 'FFF9EF/C2B9C1' 'M121 96 Q109 83 99 65 Q99 85 108 96 L117 101' $ink 3.6
            Shape 'F9F6F0/ABA0AE' 'M119 116 C105 94 76 90 62 65 Q64 91 91 108 L85 109 L108 115 L119 121Z' $ink 4
            Shape '837889' 'M70 84 Q89 102 106 106 L116 117 L93 109 L97 108 Q75 96 70 84Z'
            Shape 'FFFFFF' 'M75 86 Q93 96 104 103 Q87 98 75 86Z'
            Shape '8B8290' 'M82 89 L83 97 L86 99 L86 92Z M93 96 L94 105 L98 107 L97 99Z'
        }
    }
}
function Iris {
    Shape '201723' 'M97 115 L117 121 Q114 129 105 127 Q100 126 97 115Z'
    Shape 'FF8D29/FFDE83' 'M101 117 L114 121 Q112 127 106 125 Q102 124 101 117Z'
    Shape '211627' 'M106 117 Q105 121 109 126 Q111 122 109 118Z'
    Oval 'FFFAD2' 111 121 1.4 1.3
}
function Sockets([scriptblock]$draw){
    if($side){
        $ctx.PushTransform([Windows.Media.ScaleTransform]::new(-1,1,127,128))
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
        else{Shape $ink 'M121 135 Q151 149 192 147 L188 151 Q152 154 121 135Z'}
    }else{
        if($open){Shape '351425' 'M106 141 Q128 159 150 141 Q142 161 128 163 Q114 160 106 141';Shape 'E6817B' 'M117 156 Q128 153 139 156 Q128 165 117 156';Both {Shape 'FFF3CE' 'M112 146 L118 149 L117 154Z'}}
        else {Shape $ink 'M105 140 L117 148 L128 151 L139 148 L151 140 Q143 152 128 155 Q113 152 105 140'}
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
