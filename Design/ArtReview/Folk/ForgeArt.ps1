# Original 256-unit drawings. The face, eyes and expression plates share anchors.
function StoneHead {
    $shade=if($grey){'8D8094'}else{'A37873'}
    if($side){
        $face='M84 119 C80 66 162 66 168 113 Q172 122 166 129 C168 135 180 137 176 143 Q174 147 167 147 C169 164 166 171 146 171 Q129 170 116 154 Q84 151 84 119Z'
        ModelHead $face 'FFFFFF/ECDEDB' $ink $shade {
            ProfileLight 151 141 $shade
            Plane $shade 'M155 144 Q164 145 178 140 L177 149 Q162 149 155 144Z' .62
            Airbrush 'FFF6E9' 168 138 8 6 .98
            Shape '89585B' 'M158 144 Q169 146 174 142 Q171 150 158 144'
        }
        Shape 'FFF0E5/D8B3AD' 'M124 130 C103 119 106 154 124 144' '654451' 3
        Shape 'A16A68' 'M114 139 Q112 129 121 135 Q114 134 114 139'
    }else{
        $face='M84 122 C80 88 99 78 128 78 C157 78 176 88 172 122 L171 148 Q170 169 148 172 Q128 174 108 172 Q86 169 85 148Z'
        ModelHead $face 'FFFFFF/EFDEDA' $ink $shade {
            Both {Plane $shade 'M83 122 Q89 139 106 143 Q98 147 95 154 L85 143Z' .35}
            if(!$back){
                Both {CheekLight 108 140 $shade}
                NoseLight 14 $shade
                Shape 'AC7470' 'M114 142 C121 146 135 146 142 142 C138 149 118 149 114 142'
                Both {Shape '5A3537' 'M116 143 Q120 141 123 146 Q118 146 116 143'}
                Airbrush 'FFF7EA' 128 161 15 6 .85
            }
        }
        if(!$back){
            Both {Shape 'FFF1E5/D4A79B' 'M88 129 C73 119 77 149 90 144' $ink 3.6}
        }
    }
}
function BeardPlate {
    $dark=if($grey){'5C516F'}else{'56201B'}
    $light=if($grey){'FAF7FF/B1A9C7'}else{'B86239/74301F'}
    $gleam=if($grey){'FFFCFF'}else{'DE8852'}
    $metal=if($grey){'CCDCEC/617089'}else{'FFE398/D48832'}
    if($side){
        $lock='M127 133 Q136 143 151 146 Q166 145 173 152 Q161 149 151 159 Q161 162 170 159 Q174 184 155 200 Q147 196 144 185 L139 190 Q119 168 127 133Z'
        Shape $light $lock $ink 4
        Glaze $lock $dark 135 165 21 31 .46
        Shape $dark 'M129 149 Q129 170 140 184 L145 176 Q137 171 129 149Z'
        Shape $gleam 'M147 166 Q156 168 168 162 Q162 171 153 173Z'
        Shape $dark 'M132 147 Q142 168 165 163 Q150 168 154 183 Q141 174 132 147Z'
        Shape $metal 'M141 182 Q153 182 165 176 L162 185 Q157 189 147 190Z' $ink 2.5
    }elseif(!$back){
        $lock='M88 138 Q101 155 113 149 Q128 173 143 149 Q155 155 168 138 Q174 166 157 180 L156 175 Q146 196 128 202 Q110 196 100 175 L99 180 Q82 166 88 138Z'
        Shape $light $lock $ink 4.5
        $ctx.PushClip([Windows.Media.Geometry]::Parse($lock))
        Both {
            Airbrush $gleam 100 161 11 16 .5
            Shape $dark 'M86 147 Q93 165 101 170 L104 163 Q106 177 128 183 L128 202 L88 187Z'
            Shape $dark 'M92 151 Q102 165 115 161 Q114 165 128 170 L128 175 Q104 171 92 151Z'
            Shape $gleam 'M108 168 Q117 174 128 174 L128 179 Q117 177 108 168Z'
            Shape $gleam 'M117 159 Q122 163 128 162 L128 166 Q121 166 117 159Z'
            Seam $ink 'M106 171 Q108 177 116 182' 2
        }
        Shape $dark 'M111 163 Q128 177 145 163 Q142 170 128 175 Q114 170 111 163Z'
        $ctx.Pop()
        Both {
            Shape $light 'M128 145 C114 139 111 155 98 158 C111 162 122 153 128 148' $ink 2.8
            Shape $gleam 'M125 146 Q118 146 111 154 Q118 148 125 146'
        }
        Shape $metal 'M112 181 Q128 186 144 181 L142 191 Q128 196 114 191Z' $ink 2.8
        Shape 'FFF8D5' 'M123 187 L132 187 L127 191Z'
    }
}
function CaveHead {
    if($side){
        $face='M88 119 C84 72 165 68 166 119 Q160 129 177 143 Q172 146 163 143 Q166 167 151 169 Q143 169 124 156 Q87 155 88 119Z'
        ModelHead $face 'FFFFFF/E5DFD1' $ink '968474' {
            ProfileLight 150 142 '908076'
            Airbrush '796055' 163 145 13 6 .85
            Shape '836657' 'M159 142 Q166 144 176 142 Q167 148 159 142'
        }
    }else{
        $face='M89 121 C83 68 173 68 167 121 Q169 144 143 163 Q128 176 113 163 Q87 144 89 121Z'
        ModelHead $face 'FFFFFF/E9E2D1' $ink '91846E' {
            if(!$back){
                Both {CheekLight 109 140 '917762'}
                NoseLight 10 '786453'
                Shape '806650' 'M118 145 Q129 147 138 144 Q131 151 118 145'
                Airbrush 'FFF7DD' 128 141 6 7 .9
            }
        }
    }
}
function CaveEars {
    if($side){$ctx.PushTransform([Windows.Media.TranslateTransform]::new(36,0))}
    Both {
        Shape 'B9CB76/849344' 'M95 121 Q77 118 50 99 Q53 129 71 141 L78 139 Q86 155 97 141' $ink 4.8
        Airbrush '713635' 81 128 14 10 .64
        Shape '905042' 'M92 128 Q78 126 60 111 Q70 130 81 131 Q84 137 88 138 Q83 131 92 128'
        Shape 'F4BF59' 'M69 137 Q68 151 78 145 L76 138' $ink 2
    } $true (!$side)
    if($side){$ctx.Pop()}
}
function DrakeHead {
    if($side){
        $face='M86 117 C83 68 151 70 161 118 C164 132 176 132 190 136 Q197 145 185 155 Q184 169 161 168 C137 169 133 156 120 151 Q88 152 86 117Z'
        ModelHead $face 'FFFCF7/E9CCC1' $ink '965F58' {
            ProfileLight 144 141 '99605A'
            Shape 'FFE6BC' 'M139 148 Q162 154 192 146 L180 167 L151 167Z'
            Airbrush 'FFF7E2' 172 139 20 8 .95
            Shape $ink 'M178 139 Q184 137 188 141 Q183 149 178 139'
        }
    }else{
        $face='M86 117 C88 70 168 70 170 117 Q167 142 149 163 Q142 169 128 169 Q114 169 107 163 Q89 142 86 117Z'
        ModelHead $face 'FFFEFB/E6CABA' $ink '97584C' {
            if(!$back){
                Both {
                    CheekLight 107 139 '935249'
                    Airbrush 'FFFFFF' 108 117 16 6 .96
                }
                Shape 'FFE9C6' 'M102 147 Q128 125 154 147 Q147 172 128 168 Q109 172 102 147'
                Both {Shape $ink 'M115 141 Q121 140 123 146 Q116 147 115 141'}
            }
        }
    }
}
function DrakeHorns {
    if($side){$ctx.PushTransform([Windows.Media.TranslateTransform]::new(15,0))}
    Both {
        Shape 'FFDFAB/A87552' 'M94 109 Q79 98 74 68 Q86 84 109 90 Q114 102 94 109Z' $ink 4.5
    } $true (!$side)
    if($side){$ctx.Pop()}
}
function ForgeDots {
    if($side){$ctx.PushTransform([Windows.Media.TranslateTransform]::new($shift,0))}
    Both {DotEye 109 132} $true (!$side)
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
            Shape $tone 'M93 121 C99 110 107 111 121 117 Q122 123 117 123 C107 120 104 117 93 121Z' $ink 1.8
            Shape $ink 'M95 119 Q98 114 106 113 Q99 116 95 119'
        }else{Shape $ink 'M95 116 Q102 109 119 121 L116 123 Q105 116 95 116'}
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
        Plate "$kind/Face" {ForgeFace;if(!$back){ForgeDots;ForgeBrow 'normal';ForgeMouth 'normal'}}
        Plate "$kind/Trim" {if($stone){BeardPlate}elseif($drake){DrakeHorns}else{CaveEars}}
        Plate "$kind/StaticEyes" {if(!$back){ForgeDots;ForgeBrow 'normal';ForgeMouth 'normal'}}
        foreach($shape in 'normal','blush'){Plate "$kind/Head/Unisex/$shape" {ForgeFace}}
        if($back){continue}
        Plate "$kind/Eyeball/Unisex/normal" {ForgeEyes}
        Plate "$kind/Lid/Unisex/normal" {ForgeLid $false}
        Plate "$kind/Lid/Unisex/close" {ForgeLid $true}
        foreach($shape in 'normal','angled','flat','s-shaped'){Plate "$kind/Brow/Unisex/$shape" {ForgeBrow $shape}}
        foreach($shape in 'normal','open','sad','smile'){Plate "$kind/Mouth/Unisex/$shape" {ForgeMouth $shape}}
    }
}
