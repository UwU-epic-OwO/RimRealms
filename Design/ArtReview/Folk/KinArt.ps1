# Align to the standard NL face. The portrait probe keeps the player's expression controllers.
function SmallHead {
    if($side){
        $face=if($gnome){
            'M83 120 C82 64 171 63 168 124 L165 139 Q177 138 173 145 Q171 148 165 148 Q164 162 149 168 Q132 164 119 153 Q85 150 83 120Z'
        }else{
            'M88 119 C85 68 170 68 165 125 L164 141 Q170 145 166 150 C165 177 132 171 118 154 Q88 150 88 119Z'
        }
    }else{
        $face=if($gnome){
            'M85 119 C85 64 171 64 171 119 C171 151 141 169 128 169 C115 169 85 151 85 119Z'
        }else{
            'M89 120 C87 68 169 68 167 120 C171 152 151 171 128 171 C105 171 85 152 89 120Z'
        }
    }
    ModelHead $face 'FFFFFF/FFF2EC' $ink 'BD9897' {
        if(!$back){
            if($side){$ctx.PushTransform([Windows.Media.TranslateTransform]::new(42,0))}
            Both {
                Airbrush 'E19485' 106 147 13 6 .42
                if(!$gnome){
                    Oval 'BE8876' 102 145 1.7 1.7
                    Oval 'C8917C' 108 147 1.4 1.4
                    Oval 'C8917C' 103 151 1.2 1.2
                }
            } $true (!$side)
            if($side){$ctx.Pop()}
            if($gnome){
                if($side){Shape 'AB7470' 'M160 145 Q168 145 172 142 Q170 150 160 145'}
                else{Shape 'C58A78' 'M121 145 Q128 141 135 145 Q128 151 121 145'}
            }
        }
    }
    if(!$gnome){
        if($side){$ctx.PushTransform([Windows.Media.TranslateTransform]::new(31,0))}
        Both {Shape 'FFEEE4/E6BBB0' 'M94 135 C79 126 80 150 94 149' '4A3234' 3} $true (!$side)
        if($side){$ctx.Pop()}
    }
}
function SmallEyes {
    if($side){$ctx.PushTransform([Windows.Media.TranslateTransform]::new(42,0))}
    Both {
        if($gnome){
            Shape $ink 'M101 128 Q107 130 117 128 Q118 141 110 141 Q104 141 104 133Z'
            Shape '668F88' 'M107 136 Q110 138 114 135 Q114 139 110 139 Q108 139 107 136'
        }else{
            Oval $ink 111 134 5.8 6.5
            Shape 'B17541' 'M108 136 Q111 138 115 135 Q114 139 111 139 Q109 139 108 136'
        }
        Oval 'FFF7DF' 109 131 1.6 1.6
    } $true (!$side)
    if($side){$ctx.Pop()}
}
foreach($dir in 'south','east','north'){
    $side=$dir -eq 'east'
    $back=$dir -eq 'north'
    foreach($kind in 'Gnome','Halfling'){
        $gnome=$kind -eq 'Gnome'
        Plate "$kind/Face" {SmallHead;if(!$back){SmallEyes}}
        Plate "$kind/StaticEyes" {if(!$back){SmallEyes}}
        foreach($form in 'normal','blush'){Plate "$kind/Head/Unisex/$form" {SmallHead}}
    }
    Plate 'Ram' {
        if($side){$ctx.PushTransform([Windows.Media.TranslateTransform]::new(40,0))}
        Both {
            Shape 'AB8269/493543' 'M111 99 C99 59 54 74 59 110 C63 139 95 139 88 111 C76 133 64 89 94 107 Q106 111 111 99Z' $ink 4.4
            Shape 'EBC89F' 'M64 111 Q60 79 90 81 Q67 85 64 111'
            Shape '47303A' 'M70 94 Q81 83 101 99 Q82 91 77 108 Q76 98 70 94'
            Seam '54383D' 'M90 79 Q99 89 90 103 M70 86 Q78 87 80 92' 2.6
        } $true (!$side)
        if($side){$ctx.Pop()}
    }
    Plate 'Sweep' {
        if($side){
            Shape '87778B/372C46' 'M143 109 Q116 105 103 89 Q87 74 67 78 C100 53 119 94 158 88 Q160 102 143 109Z' $ink 4.5
            Shape 'D9BCD3' 'M81 73 Q98 71 113 82 L132 92 Q114 89 101 79Z'
            Seam '36253A' 'M125 84 Q126 96 116 99 M140 88 Q141 102 131 105' 2.8
        }else{
            Both {
                Shape '88788A/392D46' 'M109 92 C81 89 80 68 52 69 Q66 75 77 94 Q86 108 97 109 Q111 106 109 92Z' $ink 4.5
                Shape 'DAC2D5' 'M65 73 C78 75 81 87 98 93 Q88 93 80 85Z'
                Seam '38263C' 'M93 87 Q94 98 84 102 M81 79 Q82 86 76 90' 2.5
            }
        }
    }
}
