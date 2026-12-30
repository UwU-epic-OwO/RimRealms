# Keep the Elf head free of human ear lobes. The pointed ear bridges the open temple.
function SoftHead {
    if($elf){
        if($side){
            Shape 'FFFFFF/F5E8E7' 'M90 118 Q88 78 127 78 Q165 78 165 116 L163 134 L166 141 L162 145 Q164 172 153 173 Q135 170 118 150 Q90 148 90 118Z' $ink 5
            Shape 'DDC6C9' 'M97 122 Q111 148 153 170 Q144 171 121 148 Q98 144 97 122'
        }else{
            Shape 'FFFFFF/F5E8E7' 'M91 120 Q88 77 128 77 Q168 77 165 120 L163 141 C161 157 138 175 128 175 C118 175 95 157 93 141Z' $ink 5
            Both {Shape 'E2CBCC' 'M94 123 Q99 157 128 173 Q115 170 101 153 Q94 142 94 123'}
        }
        return
    }
    if($side){
        Shape 'FFFFFF/EAE2E4' 'M88 119 Q85 78 127 78 Q162 78 165 114 L163 132 L168 142 L163 146 Q166 161 156 167 Q141 167 118 150 Q90 148 88 119Z' $ink 5.5
        Shape 'C6B9BE' 'M92 115 Q105 142 134 145 L128 149 Q137 159 156 164 Q142 165 119 148 Q95 145 92 115'
        Shape '9D878F' 'M158 143 L167 142 L163 146Z'
        if($orc){
            Shape 'FFFAF7/CAB3B4' 'M125 133 Q110 130 89 116 Q97 139 116 144 Q123 145 124 141' $ink 3.5
            Shape 'A4787D' 'M116 135 L100 126 L113 139Z'
        }else{Shape 'F6F2EF' 'M122 131 Q108 124 109 138 Q113 148 123 146' '584F55' 3}
    }else{
        Shape 'FFFFFF/EEE4E6' 'M89 121 Q86 78 128 78 Q170 78 167 121 L165 141 Q163 155 141 166 Q128 172 115 166 Q93 155 91 141Z' $ink 5.5
        Both {
            Shape 'CFC0C5' 'M92 116 Q97 137 106 143 L100 145 Q106 158 125 167 Q109 162 96 147Z'
            if($orc){
                Shape 'FFFDF9/C5B5B4' 'M96 130 Q86 127 74 116 Q78 138 93 144 L97 141' $ink 3.6
                if(!$back){Shape 'A37D81' 'M91 134 L81 127 L90 140Z'}
            }
            if(!$back){Shape 'D0C1C6' 'M99 123 L121 127 L115 136 L101 137Z'}
        }
        if(!$back){
            if($orc){
                Shape 'FFFBF2' 'M126 136 L130 136 L137 144 L128 148 L119 144Z'
                Shape '97777A' 'M119 144 Q128 142 137 144 L132 148 L124 148Z'
                Both {Shape '523D45' 'M120 144 L125 145 L125 147Z'}
            }else{Shape 'A9949D' 'M127 138 L125 144 L133 144 L129 147 L124 145Z'}
        }
    }
}
# Both paths use the same head, eyes and mouth coordinates.
function BigHead {
    if($female -or $elf){SoftHead;return}
    if($orc){
        if($side){
            Shape 'FFFEFD/E1DBDA' 'M87 123 C80 93 101 78 128 79 Q159 78 165 112 L169 125 L166 130 L174 144 L169 149 Q176 168 160 172 L135 171 L118 154 L98 148Z' '100E12' 6
            Shape 'AE9FA3' 'M91 113 Q97 139 129 136 L141 146 L162 149 L139 150 L127 146 L136 162 L161 169 L135 168 L119 151 L100 146Z'
            Shape 'B7A9AB' 'M133 121 L166 124 L160 139 L145 142Z'
            Shape 'FBF9F5' 'M166 130 L173 144 L157 144 L160 137Z'
            Shape '78636A' 'M156 143 L171 143 L166 147 L159 147Z'
            Shape 'FFFAF7/BFB4B4' 'M125 133 Q111 129 89 114 Q94 136 113 144 Q121 147 124 142' $ink 3.7
            Shape '9E787C' 'M116 135 L99 125 L112 139Z'
        }else{
            Shape 'FFFEFC/E9DFE0' 'M88 126 Q81 78 128 78 Q175 78 168 126 L166 152 Q165 162 145 172 Q128 175 111 172 Q91 162 90 152Z' '101012' 6
            Both {
                Shape 'BCAEB0' 'M91 109 L100 137 L113 145 L100 148 L111 164 L128 171 L111 169 L94 155Z'
                Shape 'FFFDF9/C5B5B4' 'M95 129 L73 116 Q76 139 91 144 L96 141' $ink 3.8
                if(!$back){
                    Shape 'A37D81' 'M90 133 L81 127 L89 140Z'
                    Shape 'B7A8A5' 'M93 119 L123 125 L116 140 L101 141Z'
                    Shape 'FFFCF8' 'M100 147 L115 142 L109 149Z'
                }
            }
            if(!$back){
                Shape 'FFFBF2' 'M124 133 L132 133 L140 145 L128 149 L116 145Z'
                Shape '8D7478' 'M116 144 Q128 142 140 144 L134 149 L122 149Z'
                Both {Shape '4D3C44' 'M118 145 L124 145 L125 148Z'}
                Shape 'D0BFBE' 'M116 163 Q128 166 140 163 L136 167 L120 167Z'
            }
        }
    }elseif($side){
        Shape 'FFFFFF/E9E5E4' 'M87 118 Q84 78 126 77 Q162 77 165 114 L163 131 L168 142 L163 146 L164 162 L155 170 L135 167 L118 151 Q88 149 87 118Z' '0E0F16' 6
        Shape 'C2BDC1' 'M92 112 L123 137 L141 148 L130 149 L137 161 L156 167 L136 165 L118 148 Q94 146 92 112Z'
        Shape 'F6F2EF' 'M122 131 Q108 124 109 138 Q113 148 123 146' '584F55' 3
        Shape 'A6979B' 'M143 127 L161 123 L156 139 L145 138Z M160 140 L167 142 L163 146Z'
    }else{
        Shape 'FFFFFF/E6E3E5' 'M88 120 Q87 78 128 77 Q169 78 168 120 L165 144 L153 160 L138 170 L118 170 L103 160 L91 144Z' '0E0F16' 6
        Both {
            Shape 'B9B2BD' 'M92 112 L102 145 L122 168 L104 157 L94 143Z'
            if(!$back){
                Shape 'B9AFB7' 'M98 124 L120 127 L116 137 L105 140Z'
                Shape 'FAF6F3' 'M104 142 L119 137 L111 146Z'
            }
        }
        if(!$back){Shape '93858E' 'M126 136 L124 144 L134 144 L129 148 L123 146Z'}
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
        if($female -or $elf){
            Shape '211624' 'M100 128 Q108 122 119 130 Q118 141 110 141 Q101 140 100 128'
            Shape 'FFFAF5' 'M102 130 Q110 125 118 131 Q115 142 105 137Z'
            $tone=if($orc){'EFA245'}elseif($elf){'57B39D'}else{'85C5E5'}
            Oval '231728' 110.5 133 6 7
            Oval $tone 110.5 135 4.6 4.5
            Oval '312038' 110.5 132 3.5 5
            Oval 'FFFFFC' 113 130 1.9 1.9
            Oval 'FFFFFC' 108 136 0.8 0.8
            return
        }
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
        elseif($elf -and !$female){Shape $ink 'M99 126 Q110 122 120 130 Q110 127 101 131Z'}
        elseif($female -or $elf){Shape $ink 'M96 124 Q99 127 103 126 Q113 123 120 131 Q110 126 103 131 L103 135 Q99 132 96 124'}
        else{Shape $ink 'M98 125 Q108 124 120 130 L117 132 Q104 128 98 125'}
    }
}
function Ridge($mood){
    EyePair {
        if($female -or $elf){
            switch($mood){
                'angled' {Shape $ink 'M98 115 Q105 112 121 122 L119 125 Q106 117 98 115'}
                's-shaped' {Shape $ink 'M98 122 Q112 119 119 114 L118 119Z'}
                'flat' {Shape $ink 'M98 119 Q110 117 119 118 L119 121Z'}
                default {Shape $ink 'M98 120 Q103 114 110 116 L120 119 L119 122 Q106 116 98 120'}
            }
            return
        }
        switch($mood){
            'angled' {Shape $ink 'M96 112 L122 122 L120 128 L104 121Z'}
            's-shaped' {Shape $ink 'M97 122 L116 113 L119 118 L111 121Z'}
            'flat' {Shape $ink 'M97 118 L119 118 L119 123 L103 122Z'}
            default {
                if($orc){Shape $ink 'M96 116 L105 115 L122 121 L120 126 L105 120Z'}
                else{Shape $ink 'M98 118 L106 116 L120 120 L118 124Z'}
            }
        }
    }
}
function Lips($mood){
    if($side){
        $dx=if($orc -and !$female){32}else{29}
        $ctx.PushTransform([Windows.Media.TranslateTransform]::new($dx,0))
    }
    if(!$orc -or $female){$ctx.PushTransform([Windows.Media.ScaleTransform]::new(.8,.9,128,147))}
    if($elf -and !$female -and $mood -eq 'normal'){
        Shape $ink 'M120 153 Q128 155 136 153 Q129 158 120 153'
    }elseif(($female -or $elf) -and $mood -eq 'normal'){
        Shape '532934' 'M118 152 Q125 153 128 151 Q134 153 138 152 Q129 158 118 152'
    }else{switch($mood){
        'open' {
            Shape '341923' 'M117 152 Q128 150 139 152 Q139 163 128 164 Q117 163 117 152'
            Shape 'D97271' 'M121 160 Q128 156 135 160 Q128 164 121 160'
            Shape 'FFF2DF' 'M120 153 L136 153 L134 155 L122 155Z'
        }
        'smile' {Shape $ink 'M116 151 Q128 157 140 151 Q128 164 116 151'}
        'sad' {Shape $ink 'M117 158 Q128 147 139 158 Q128 154 117 158'}
        default {Shape $ink 'M116 155 Q127 152 140 154 Q135 157 116 155'}
    }}
    if(!$orc -or $female){$ctx.Pop()}
    if($side){$ctx.Pop()}
}
foreach($species in 'Orc','Goliath','Elf'){
    $orc=$species -eq 'Orc'
    $elf=$species -eq 'Elf'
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
            if($elf){continue}
            Plate "$species/Eyeball/$sex/normal" {Pupils}
            Plate "$species/Lid/$sex/normal" {Lashes $false}
            Plate "$species/Lid/$sex/close" {Lashes $true}
            foreach($shape in 'normal','angled','flat','s-shaped'){Plate "$species/Brow/$sex/$shape" {Ridge $shape}}
            foreach($shape in 'normal','open','smile','sad'){Plate "$species/Mouth/$sex/$shape" {Lips $shape}}
        }
    }
}
