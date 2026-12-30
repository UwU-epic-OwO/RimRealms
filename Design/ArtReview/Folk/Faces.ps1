# Both paths use the same head, eyes and mouth coordinates.
function BigHead {
    if($orc){
        if($side){
            $jawPath=if($female){'M87 123 C80 93 101 78 128 79 Q159 78 165 112 Q171 123 166 130 Q177 143 167 149 C172 169 161 173 138 169 Q126 164 118 154 Q89 151 87 123Z'}else{'M87 123 C80 93 101 78 128 79 Q159 78 165 112 Q171 123 166 130 Q179 144 169 149 C175 170 165 174 135 171 Q125 165 118 154 Q89 151 87 123Z'}
            ModelHead $jawPath 'FFFEFD/E4DDDC' $ink '91818A' {
                ProfileLight 153 141 '897581'
                Feather 3 {
                    Shape 'B7A3A7' 'M92 116 Q110 143 140 140 Q119 146 139 161 Q154 170 172 157 L166 175 L114 171Z'
                }
                Airbrush 'A17979' 165 145 13 6 .95
                Airbrush 'FFFEED' 165 139 9 7 .95
                Shape '6C515A' 'M157 143 Q164 145 171 142 Q167 149 157 143'
            }
            Shape 'FFFAF7/BFB4B4' 'M125 133 Q107 127 89 114 Q94 136 113 144 Q121 147 124 142' $ink 3.7
            Shape '9E787C' 'M116 135 Q107 132 99 125 Q106 138 112 139Z'
        }else{
            $jawPath=if($female){'M88 126 Q81 78 128 78 Q175 78 168 126 C166 155 161 161 141 170 Q128 174 115 170 C95 161 90 155 88 126Z'}else{'M88 126 Q81 78 128 78 Q175 78 168 126 C168 154 166 164 145 172 Q128 175 111 172 C90 164 88 154 88 126Z'}
            ModelHead $jawPath 'FFFEFC/E9DFE0' $ink '968386' {
                if(!$back){
                    Both {CheekLight 110 142 '937576'}
                    NoseLight 13 '906D6B'
                    Shape 'A88480' 'M116 144 Q128 147 140 144 Q129 154 116 144'
                    Both {Shape '513A42' 'M117 145 Q123 143 125 148 Q120 148 117 145'}
                    Airbrush 'A69297' 128 160 13 4 .63
                    Airbrush 'FFF9F6' 128 165 14 6 .82
                }
            }
            Both {
                Shape 'FFFDF9/C5B5B4' 'M95 129 Q81 124 73 116 Q77 138 91 144 Q95 144 96 141' $ink 3.8
                if(!$back){Shape 'A37D81' 'M92 134 Q86 132 81 127 Q83 135 89 140Z'}
            }
        }
    }elseif($side){
        $jawPath=if($female){'M87 118 Q84 78 126 77 Q162 77 165 114 Q165 127 163 131 Q172 142 163 146 Q165 171 154 169 Q130 167 118 151 Q88 149 87 118Z'}else{'M87 118 Q84 78 126 77 Q162 77 165 114 Q165 127 163 131 Q172 142 163 146 Q167 162 155 170 Q130 169 118 151 Q88 149 87 118Z'}
        ModelHead $jawPath 'FFFFFF/EBE7E6' '0E0F16' '887C93' {
            ProfileLight 151 140 '746778'
            Airbrush '968892' 163 144 9 5
            Shape '867583' 'M159 141 Q164 142 167 140 Q165 147 159 141'
        }
        Shape 'F6F2EF' 'M122 131 Q108 124 109 138 Q113 148 123 146' '584F55' 3
    }else{
        $jawPath=if($female){'M88 120 Q87 78 128 77 Q169 78 168 120 Q166 153 135 170 Q128 172 121 170 Q90 153 88 120Z'}else{'M88 120 Q87 78 128 77 Q169 78 168 120 Q168 149 150 162 Q143 169 138 170 Q128 172 118 170 Q113 169 106 162 Q88 149 88 120Z'}
        ModelHead $jawPath 'FFFFFF/EBE8E9' '0E0F16' '8F8197' {
            if(!$back){
                Both {CheekLight 110 141 '796879'}
                NoseLight 8 '8E737B'
                Shape '927F89' 'M122 145 Q128 146 134 144 Q129 150 122 145'
                Airbrush 'FFFFFF' 128 161 14 6 .85
            }
        }
    }
}
function EyePair([scriptblock]$stroke){
    if($side){
        $ctx.PushTransform([Windows.Media.TranslateTransform]::new(43,0))
        & $stroke
        $ctx.Pop()
    }else{Both $stroke}
}
function Pupils {
    EyePair {
        Shape '1A131C' 'M101 126 L119 129 Q118 139 110 139 Q102 138 101 126'
        Shape 'FFF0DD' 'M103 129 L117 131 Q114 139 106 136Z'
        Oval '1B1520' 111 132 5 6
        $tone=if($orc){'EDAB3F'}else{'8EC6D9'}
        Oval $tone 111 133 3.7 4
        Oval '241B23' 111 131 2.6 3.7
        Oval 'FFFEF0' 113 130 1.4 1.4
    }
}
function Lashes($closed){
    EyePair {
        if($closed){Shape $ink 'M99 128 Q108 135 119 132 Q109 141 99 128'}
        elseif($female){Shape $ink 'M98 124 Q106 125 120 130 L118 132 Q105 129 101 129Z'}
        else{Shape $ink 'M98 125 Q108 124 120 130 L117 132 Q104 128 98 125'}
    }
}
function Ridge($mood){
    EyePair {
        if($female){$ctx.PushTransform([Windows.Media.ScaleTransform]::new(.96,.80,110,119))}
        switch($mood){
            'angled' {Shape $ink 'M96 112 Q106 113 122 122 L120 128 Q104 122 96 112Z'}
            's-shaped' {Shape $ink 'M97 122 L116 113 L119 118 L111 121Z'}
            'flat' {Shape $ink 'M97 118 L119 118 L119 123 L103 122Z'}
            default {
                if($orc){Shape $ink 'M96 117 Q104 111 122 121 L120 126 Q104 118 96 117Z'}
                else{Shape $ink 'M98 118 Q106 113 120 120 L118 124 Q106 118 98 118Z'}
            }
        }
        if($female){$ctx.Pop()}
    }
}
function Lips($mood){
    if($side){
        $dx=if($orc -and $female){30}elseif($orc){32}else{29}
        $ctx.PushTransform([Windows.Media.TranslateTransform]::new($dx,0))
    }
    if(!$orc){$ctx.PushTransform([Windows.Media.ScaleTransform]::new(.8,.9,128,147))}
    switch($mood){
        'open' {
            Shape '341923' 'M117 152 Q128 150 139 152 Q139 163 128 164 Q117 163 117 152'
            Shape 'D97271' 'M121 160 Q128 156 135 160 Q128 164 121 160'
            Shape 'FFF2DF' 'M120 153 L136 153 L134 155 L122 155Z'
        }
        'smile' {Shape $ink 'M116 151 Q128 157 140 151 Q128 164 116 151'}
        'sad' {Shape $ink 'M117 158 Q128 147 139 158 Q128 154 117 158'}
        default {Shape $ink 'M116 155 Q127 152 140 154 Q135 157 116 155'}
    }
    if(!$orc){$ctx.Pop()}
    if($side){$ctx.Pop()}
}
foreach($species in 'Orc','Goliath'){
    $orc=$species -eq 'Orc'
    foreach($sex in 'Male','Female'){
        $female=$sex -eq 'Female'
        $model=if($female){"${species}F"}else{$species}
        foreach($dir in 'south','north','east'){
            $side=$dir -eq 'east'
            $back=$dir -eq 'north'
            Plate "$model/Face" {BigHead;if(!$back){Pupils;Lashes $false;Ridge 'normal';Lips 'normal'}}
            foreach($shape in 'normal','blush'){Plate "$species/Head/$sex/$shape" {BigHead}}
            if($back){continue}
            Plate "$model/StaticEyes" {Pupils;Lashes $false}
            Plate "$species/Eyeball/$sex/normal" {Pupils}
            Plate "$species/Lid/$sex/normal" {Lashes $false}
            Plate "$species/Lid/$sex/close" {Lashes $true}
            foreach($shape in 'normal','angled','flat','s-shaped'){Plate "$species/Brow/$sex/$shape" {Ridge $shape}}
            foreach($shape in 'normal','open','smile','sad'){Plate "$species/Mouth/$sex/$shape" {Lips $shape}}
        }
    }
}
