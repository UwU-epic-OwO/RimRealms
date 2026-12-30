# Original 256-unit drawings. The face, eyes and expression plates share anchors.
function StoneHead {
    if($side){
        Shape 'FFFFFF/EADAD5' 'M84 119 Q81 81 124 80 Q165 77 168 114 L171 125 L166 130 L177 140 Q179 146 167 147 L168 163 Q159 174 133 169 L116 153 Q84 152 84 119Z' $ink 6
        Shape 'B39492' 'M89 119 L116 140 L145 145 L132 148 L140 162 L163 164 L157 168 L134 166 L117 150 Q94 149 89 119'
        Shape 'FFF0E5' 'M124 130 Q106 122 109 138 Q113 151 124 144' '704955' 3
        Shape 'A47B79' 'M159 142 L177 141 Q172 150 161 146Z'
        Shape 'FFF6E8' 'M163 136 L168 135 L173 140 L166 139Z'
    }else{
        Shape 'FFFFFF/EBDAD6' 'M84 122 Q79 78 128 78 Q177 78 172 122 L171 153 Q169 166 148 172 L108 172 Q87 166 85 153Z' $ink 6
        Both {
            Shape 'C1A5A1' 'M87 113 L98 139 L111 143 L97 146 L104 161 L124 169 L109 169 L89 155Z'
            if(!$back){
                Shape 'FFF1E5/D4A79B' 'M89 128 Q76 121 79 136 Q81 147 91 144' $ink 3.4
                Shape 'B29796' 'M92 119 L122 124 L114 137 L101 139Z'
                Shape 'FFF7ED' 'M94 140 L112 138 L103 143Z'
            }
        }
        if(!$back){
            Shape 'DFAFA0' 'M120 129 L136 129 L142 142 Q128 154 114 142Z'
            Shape 'FFF1DB' 'M122 130 L133 130 L138 139 Q128 136 118 139Z'
            Shape '8C5755' 'M114 141 Q128 144 142 141 L135 148 L121 148Z'
            Both {Shape '452D33' 'M116 142 L123 143 L124 146Z'}
        }
    }
}
function BeardPlate {
    $dark=if($grey){'544E69'}else{'502020'}
    $light=if($grey){'F5F2FF/A6A0BF'}else{'B76035/773524'}
    $metal=if($grey){'CCDCEC/617089'}else{'FFE398/D48832'}
    if($side){
        Shape $light 'M127 133 L140 145 L166 147 L171 151 L155 151 L151 161 L170 160 Q175 188 155 200 L144 187 L139 190 L126 165Z' $ink 4
        Shape $dark 'M132 147 L146 165 L161 157 L163 164 L148 172 L154 189 L138 170Z'
        Shape $metal 'M141 182 L164 176 L162 185 L147 190Z' $ink 2.5
    }elseif(!$back){
        Shape $light 'M88 138 L102 151 L113 149 Q128 173 143 149 L154 151 L168 138 L166 165 L158 179 L154 175 L143 193 L128 202 L113 193 L102 175 L98 179 L90 165Z' $ink 4.5
        Both {
            Shape $dark 'M94 151 L109 162 L108 171 L117 168 L128 175 L115 180 L103 172Z'
            Shape $light 'M128 145 Q115 142 109 149 L99 159 Q113 159 128 148' $ink 2.8
        }
        Shape $dark 'M114 184 L128 178 L142 184 L128 193Z'
        Shape $metal 'M112 181 Q128 186 144 181 L142 191 Q128 196 114 191Z' $ink 2.8
        Shape 'FFF8D5' 'M123 187 L132 187 L127 191Z'
    }
}
function CaveHead {
    if($side){
        Shape 'FFFFFF/E3DDD0' 'M88 119 Q84 84 126 82 Q165 82 166 119 L163 131 L177 144 L163 143 Q167 164 151 169 L124 156 Q87 157 88 119Z' $ink 6
        Shape 'B5A59A' 'M118 137 L147 146 L134 148 L149 163 L125 152Z M159 140 L174 143 L160 145Z'
    }else{
        Shape 'FFFFFF/E7E0CF' 'M89 121 Q84 81 128 81 Q172 81 167 121 L165 140 L141 164 Q128 174 115 164 L91 140Z' $ink 6
        if(!$back){
            Both {Shape 'BCAB9E' 'M92 122 L124 125 L114 140 L99 143 L113 158 L94 139Z'}
            Shape '958875' 'M128 129 L138 145 L128 149 L118 145Z'
            Shape 'FFF2D7' 'M128 132 L133 143 L124 144Z'
        }
    }
}
function CaveEars {
    if($side){$ctx.PushTransform([Windows.Media.TranslateTransform]::new(36,0))}
    Both {
        Shape 'B9CB76/849344' 'M95 121 Q77 118 50 99 Q53 129 71 141 L78 139 Q86 155 97 141' $ink 4.8
        Shape '865246' 'M91 127 Q77 124 60 111 Q71 133 82 132 L87 140Z'
        Shape 'F4BF59' 'M69 137 Q68 151 78 145 L76 138' $ink 2
    } $true (!$side)
    if($side){$ctx.Pop()}
}
function DrakeHead {
    if($side){
        Shape 'FFFCF7/E2C8B9' 'M86 117 Q82 79 123 81 Q154 82 161 119 L171 131 L191 137 Q196 147 184 155 L179 166 L143 167 L120 151 Q88 152 86 117Z' $ink 6
        Shape 'B28982' 'M94 127 L123 133 L147 148 L136 148 L150 163 L121 148Z'
        Shape 'FFE2B9' 'M144 151 L187 148 L178 163 L150 164Z'
        Shape $ink 'M178 139 L188 141 L181 145Z'
    }else{
        Shape 'FFFEFB/E3C8B6' 'M86 117 Q89 82 128 82 Q167 82 170 117 L162 144 L146 166 Q128 172 110 166 L94 144Z' $ink 6
        Both {
            Shape 'AE8377' 'M91 112 L119 128 L106 141 L115 158 L98 144Z'
            if(!$back){Shape 'FFF4E0' 'M93 114 L115 121 L121 131 L104 124Z'}
        }
        if(!$back){
            Shape 'FFE3C0' 'M103 145 L128 132 L153 145 L145 163 Q128 170 111 163Z'
            Shape 'DFB59D' 'M111 145 L122 131 L134 131 L145 145 Q128 154 111 145'
            Both {Shape $ink 'M115 140 L123 144 L121 147 L115 145Z'}
        }
    }
}
function DrakeHorns {
    if($side){$ctx.PushTransform([Windows.Media.TranslateTransform]::new(15,0))}
    Both {
        Shape 'FFDFAB/A87552' 'M94 109 Q79 98 74 68 Q86 84 109 90 Q114 102 94 109Z' $ink 4.5
        Shape 'DE8341/963F26' 'M99 121 L64 109 L72 128 L64 133 L86 145 L97 138' $ink 4.5
        Shape '823226' 'M91 126 L72 116 L81 130 L76 133 L90 137Z'
    } $true (!$side)
    if($side){$ctx.Pop()}
}
function ForgeEyes {
    if($side){$ctx.PushTransform([Windows.Media.TranslateTransform]::new($shift,0))}
    Both {
        $x=if($stone){109}else{108}
        $h=if($stone){5.5}else{8}
        Oval $ink $x 131 9 $h
        Oval 'FFF6DC' $x 131 7 ($h-1.5)
        $iris=if($grey){'E5D8FF'}elseif($stone){'508FA0'}elseif($drake){'FFD54B'}else{'EF9419'}
        Oval $iris $x 131 5.6 ($h-1)
        if(!$grey){
            $width=if($drake){1.7}else{3.1}
            Oval $ink $x 131 $width ($h-1.8)
        }
        Oval 'FFFFFF' ($x+2) 129 1.4 1.4
    } $true (!$side)
    if($side){$ctx.Pop()}
}
function ForgeLid($closed){
    if($side){$ctx.PushTransform([Windows.Media.TranslateTransform]::new($shift,0))}
    Both {
        if($closed){Seam $ink 'M99 130 Q108 136 118 131' 3.3}
        elseif($stone){Shape $ink 'M97 125 Q111 123 120 129 L117 131 Q110 128 97 128Z'}
        else{Shape $ink 'M95 121 Q109 120 120 128 L117 131 Q107 125 98 126Z'}
    } $true (!$side)
    if($side){$ctx.Pop()}
}
function ForgeBrow($mood){
    if($side){$ctx.PushTransform([Windows.Media.TranslateTransform]::new($shift,0))}
    Both {
        $angle=switch($mood){'angled'{16};'s-shaped'{-22};'flat'{-7};default{if($grey){9}else{0}}}
        $ctx.PushTransform([Windows.Media.RotateTransform]::new($angle,109,119))
        if($stone){
            $tone=if($grey){'E7E3F4'}else{'643221'}
            Shape $tone 'M94 119 Q99 111 106 113 L121 117 L119 124 L103 119 L95 121Z' $ink 2
        }else{Shape $ink 'M95 116 L103 113 L119 121 L116 123 L102 118Z'}
        $ctx.Pop()
    } $true (!$side)
    if($side){$ctx.Pop()}
}
function ForgeMouth($mood){
    if($side){
        $offset=if($drake){41}elseif($stone){30}else{26}
        $ctx.PushTransform([Windows.Media.TranslateTransform]::new($offset,0))
    }
    if($drake){$ctx.PushTransform([Windows.Media.ScaleTransform]::new(1.45,.85,128,153))}
    switch($mood){
        'open' {
            Shape '411C29' 'M116 152 Q128 150 140 152 Q139 164 128 164 Q117 164 116 152'
            Shape 'E08278' 'M120 160 Q128 156 136 160 Q128 166 120 160'
        }
        'sad' {Seam $ink 'M117 157 Q128 149 139 157' 2.8}
        'smile' {Seam $ink 'M116 151 Q128 162 140 151' 2.8}
        default {Seam $ink 'M116 153 Q126 156 140 152' 2.7}
    }
    if(!$stone){
        Shape 'FFEBCA' 'M118 154 L123 155 L121 160Z' $ink 1.1
        if(!$side){Shape 'FFEBCA' 'M133 155 L138 154 L135 160Z' $ink 1.1}
    }
    if($drake){$ctx.Pop()}
    if($side){$ctx.Pop()}
}
function ForgeFace {
    if($stone){StoneHead}elseif($drake){DrakeHead}else{CaveHead}
}
foreach($kind in 'Dwarf','Duergar','Goblin','Kobold'){
    $grey=$kind -eq 'Duergar'
    $stone=$kind -in 'Dwarf','Duergar'
    $drake=$kind -eq 'Kobold'
    $shift=if($stone){44}elseif($drake){35}else{43}
    foreach($dir in 'east','south','north'){
        $back=$dir -eq 'north'
        $side=$dir -eq 'east'
        Plate "$kind/Face" {ForgeFace;if(!$back){ForgeEyes;ForgeBrow 'normal';ForgeLid $false;ForgeMouth 'normal'}}
        Plate "$kind/Trim" {if($stone){BeardPlate}elseif($drake){DrakeHorns}else{CaveEars}}
        Plate "$kind/StaticEyes" {if(!$back){ForgeEyes;ForgeLid $false;ForgeBrow 'normal';ForgeMouth 'normal'}}
        foreach($shape in 'normal','blush'){Plate "$kind/Head/Unisex/$shape" {ForgeFace}}
        if($back){continue}
        Plate "$kind/Eyeball/Unisex/normal" {ForgeEyes}
        Plate "$kind/Lid/Unisex/normal" {ForgeLid $false}
        Plate "$kind/Lid/Unisex/close" {ForgeLid $true}
        foreach($shape in 'normal','angled','flat','s-shaped'){Plate "$kind/Brow/Unisex/$shape" {ForgeBrow $shape}}
        foreach($shape in 'normal','open','sad','smile'){Plate "$kind/Mouth/Unisex/$shape" {ForgeMouth $shape}}
    }
}
