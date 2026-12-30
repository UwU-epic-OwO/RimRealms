# Directional pawn art for Bestiary. Shared palette, outlines and texture export.
function Coffer([bool]$open){
    $wood='AE7141/814329'
    $metal='626269'
    $brass='E8BA66'
    Shape $wood 'M32,111 L224,111 L224,206 Q224,214 213,214 L42,214 Q32,214 32,203Z'
    Seam '583622' 'M34,174 L222,174 M34,195 L222,195 M93,186 L125,186 M154,204 L178,204'
    Both {
        Shape $metal 'M48,126 H67 V214 H48Z' '483B39'
        Seam '382A28' 'M49,205 H67' 3
    }
    if($open){
        Shape '291827' 'M28,89 Q128,50 228,90 L224,153 Q134,204 32,151Z' '382128' 4
        Shape '8C3544' 'M45,147 Q121,112 209,146 Q133,191 45,147Z'
        Both {
            Shape 'F5E4C3' 'M36,145 L56,153 L46,120Z M63,156 L82,160 L72,139Z M86,162 L104,165 L100,145Z'
            Shape 'F8EAC7' 'M36,89 L60,91 L49,130Z M63,96 L85,99 L76,119Z M90,100 L110,100 L103,132Z'
        }
        Shape 'C16368/902542' 'M114,158 C166,129 130,197 173,195 Q212,193 213,171 C232,222 162,250 141,211 Q126,163 104,174Z' $ink 5
        Seam '8E3544' 'M127,163 Q142,166 148,189'
        $ctx.PushTransform([Windows.Media.TranslateTransform]::new(0,-26))
    }
    Part $wood 'M28,130 V87 Q29,54 61,54 H195 Q228,54 228,87 V130Z'
    Seam '6B3925' 'M32,80 H224 M31,103 H224 M88,67 H125 M149,90 H176'
    Both {
        Shape $metal 'M47,130 V87 Q47,62 63,54 H81 Q67,70 67,90 V130Z' '493B34'
        Oval $brass 57 92 4 4
    }
    Shape $metal 'M28,114 H228 V130 H28Z' '463937'
    if(!$north){
        Shape $brass 'M106,105 Q128,98 150,105 V133 L128,149 L106,133Z' '5F3F2A' 3
        if($open){
            Oval 'F38825' 128 121 16 15
            Oval $ink 128 121 5 14
        }else{
            Oval $ink 128 119 6 6
            Shape $ink 'M126,119 H130 L134,134 H122Z'
        }
    }
    if($open){$ctx.Pop()}
}
function Chest { Coffer $false }
function Mimic {
    if($side){
        Shape '83472D' 'M58,138 L182,133 L217,196 L88,215 Q58,205 58,138Z'
        Shape '452132' 'M75,108 L142,48 L168,152 L212,156 L194,182 L86,163Z'
        Shape 'F6E7CB' 'M150,78 L180,82 L157,97Z M158,105 L183,111 L163,123Z M151,166 L159,131 L172,171Z M179,165 L186,128 L204,158Z'
        Shape 'CD5569' 'M119,158 C202,103 204,235 241,170 C217,262 170,144 125,178Z' $ink 4
        Part 'B47441/744025' 'M24,122 Q31,80 88,44 Q112,24 134,46 L160,69 L80,154Z'
        Shape '615F62' 'M36,96 L59,76 L116,118 L102,132Z M66,145 L149,54 L160,69 L78,158Z M103,161 L120,163 L145,206 L124,210Z' '503C31'
        Oval 'E9A449' 132 87 13 14
        Oval $ink 134 87 4 11
    }else{Coffer (!$north)}
}
function GelatinousCube {
    Shape '77C8B3/387D77' 'M26,64 Q28,35 52,35 H202 Q229,37 230,65 L238,198 Q240,224 209,224 H46 Q14,222 18,197Z'
    Shape '8AD4B5' 'M34,57 Q39,41 61,41 H195 Q218,41 222,68 L195,85 H56 L32,70Z'
    Shape '448D81' 'M224,76 L201,94 L202,194 L229,210 Q236,207 232,177Z'
    Shape '529887' 'M30,210 L60,184 L196,190 L224,213 Q109,226 30,210Z'
    if($side){$ctx.PushTransform([Windows.Media.ScaleTransform]::new(-1,1,128,128))}
    $ctx.PushTransform([Windows.Media.RotateTransform]::new(22,120,137))
    Shape 'B5D4AF' 'M70,137 Q47,106 69,89 Q99,65 122,94 Q137,115 115,134 L115,151 H78 L78,137Z' '579481'
    Oval '497B68' 81 114 8 9
    Oval '497B68' 111 114 8 9
    Seam '679382' 'M95,124 L92,130 M89,144 V150 M101,144 V150' 3
    Shape 'B1D1A7' 'M125,167 Q115,177 112,167 Q105,159 117,155 Q119,142 129,149 L171,136 Q176,123 184,131 Q196,137 188,145 Q192,158 179,155 L174,150Z'
    $ctx.Pop()
    if($side){$ctx.Pop()}
    Shape '7372BEA0' 'M29,70 Q122,99 217,76 L206,183 Q174,197 33,187Z'
    Airbrush 'AFE4C1' 85 67 54 22 0.57
    Shape 'B4E6C4' 'M38,92 Q31,50 76,59 Q42,59 38,92Z'
    Oval 'ACE2C0' 169 103 6 6
    Oval 'ACE2C0' 181 119 3 3
    Airbrush '236563' 150 196 57 22
}
function Troll {
    $skin='90A079/627656'
    $dark='485639'
    $tuft='3D4740'
    $tooth='E7DBB9'
    if($side){
        Shape $skin 'M54,199 Q30,108 84,68 Q124,33 174,80 L178,171 Q129,229 54,199Z'
        Shape $tuft 'M60,105 L43,117 Q54,55 128,42 L113,31 Q155,23 195,79 L172,129Z'
        Airbrush '566346' 97 150 44 51
        Part $skin 'M142,64 Q180,38 206,81 L213,111 L227,136 C243,171 222,186 182,181 Q140,176 132,123Z'
        Shape '859568' 'M166,102 L102,79 Q129,133 158,126Z' $dark
        Shape '5E7351' 'M144,109 L122,94 L152,106Z'
        Shape 'A5AF7A' 'M195,112 Q223,105 239,137 Q244,150 218,145 L192,130Z' $dark
        Seam $dark 'M180,146 Q203,157 219,156 M211,137 L219,141 M176,91 L210,101' 3
        Lid 198 107 1.14
        Shape $tooth 'M181,158 Q169,138 182,118 Q183,141 198,154Z' '676449'
        Part $skin 'M58,129 Q87,84 124,117 Q147,147 123,177 L108,206 L113,226 L67,231 L55,214 L67,181Z'
        Shape '536440' 'M62,133 Q70,183 95,178 L76,214 L108,206 L111,224 L68,228 L58,213 L70,183Z'
        Seam '64714B' 'M80,143 Q99,120 121,141 M115,193 L100,177'
    }else{
        Shape $skin 'M29,144 Q18,73 90,67 H166 Q237,73 227,144 L185,174 Q188,209 128,210 Q68,209 71,174Z'
        Both {
            Part $skin 'M75,81 Q25,55 17,121 Q10,153 36,181 L26,218 L41,234 L78,228 L76,200 L69,181 L86,144Z'
            Shape '506344' 'M25,153 Q43,178 66,160 L59,187 L72,202 L74,225 L42,231 L29,218 L39,180Z'
            Seam '61764D' 'M33,130 Q49,110 63,119 M29,165 L43,177 M36,159 L54,175'
            Shape '7E9160' 'M94,86 L28,60 Q48,115 86,121Z' $dark
            Shape '526747' 'M77,96 L45,75 L68,101Z'
        }
        $ctx.PushTransform([Windows.Media.TranslateTransform]::new(0,18))
        Shape $tuft 'M65,92 Q46,53 106,39 L95,27 Q163,22 182,63 L192,45 Q201,77 183,117 H73Z'
        if($north){
            Shape $tuft 'M61,87 Q129,57 187,87 L176,146 L156,128 L136,164 L109,132 L100,147 L73,124Z'
            Seam '5A6553' 'M97,56 L80,83 M153,70 L163,88 M121,98 L134,124'
        }else{
            Part $skin 'M71,85 L103,63 L93,78 L128,67 L163,78 L153,63 L185,85 L190,143 Q194,189 128,193 Q62,189 66,143Z'
            Shape '929F6C' 'M70,146 Q128,126 186,146 L180,177 Q128,209 76,177Z'
            Seam $dark 'M75,151 Q128,144 181,151 M103,177 Q128,184 153,177' 3
            Both {
                Lid 98 116 1.2
                Shape $tooth 'M87,157 Q70,143 79,124 Q85,143 101,151Z' '666544'
                Seam $dark 'M79,99 L112,109 M80,90 L96,94' 3
            }
            Shape 'A3B37A/81925F' 'M115,108 Q114,124 103,133 Q93,151 128,158 Q163,151 153,133 Q142,124 141,108' $dark
            Oval $dark 115 143 4 3
            Oval $dark 141 143 4 3
        }
        $ctx.Pop()
    }
}
function DisplacerBeast {
    $fur='4D4D70/30304C'
    $light='797AA1'
    $eye='8FEDD9'
    if($side){
        # Slim, separate tail. Two paddles above the back at different depths.
        Seam $ink 'M73,128 C14,168 41,89 13,106' 16
        Seam '484568' 'M73,128 C14,168 41,89 13,106' 7
        Part '403D5C' 'M149,117 Q102,42 158,29 L163,38 Q126,54 164,111Z' 4
        Part '76668D' 'M149,34 Q152,8 188,16 L212,32 L197,33 L203,44 L185,40 L184,49 Q160,39 149,34Z' 4
        $body='M54,153 C53,127 68,103 93,107 C135,117 154,88 184,98 Q218,108 205,159 Q198,199 171,188 Q129,161 107,166 C88,167 90,194 68,185 Q54,181 54,153Z'
        Shape $fur $body
        Shape '29273E' 'M56,152 Q77,171 101,152 Q132,143 164,155 L201,148 Q198,197 172,186 Q129,159 107,164 C88,166 90,191 68,183 Q56,179 56,152Z'
        Glaze $body '8780A2' 96 130 59 36 0.65
        Glaze $body '1A192F' 158 162 70 40
        Glaze $body '69688C' 74 171 22 25
        # Keep the ear below the far paddle. Carry the cheek down into the jaw.
        Part $fur 'M173,128 Q158,110 160,68 L191,85 Q198,82 204,83 L216,70 L218,92 Q232,100 233,119 L245,126 C249,148 230,159 209,155 L193,151 L175,161 L180,146 L161,145Z'
        Shape $light 'M167,80 L190,96 L174,105Z'
        Airbrush '77769B' 193 107 28 21 .7
        Shape '807996' 'M200,139 Q215,122 241,129 Q244,148 220,151Z'
        Shape $eye 'M200,106 Q211,112 222,109 Q218,125 208,118Z'
        Shape $ink 'M230,124 L245,126 L241,134 L233,132Z M216,143 Q232,146 236,133 Q234,149 216,143Z'
        Feather 4 {Shape '201F37' 'M124,113 L152,124 Q145,142 124,113Z'}
        Part '514E74' 'M139,129 C116,75 53,108 53,61 L64,60 C72,87 143,65 153,123Z' 4
        Part '796A90' 'M56,74 Q33,52 67,34 Q97,21 120,52 L103,49 L104,60 L89,55 L87,65Z' 4
        Seam 'BDA4CC' 'M59,59 Q70,40 95,43' 3
    }else{
        ReverseBody {
            Seam $ink 'M131,42 Q118,8 90,17 Q77,22 89,28' 15
            Seam '484568' 'M131,42 Q118,8 90,17 Q77,22 89,28' 6
            Shape $fur 'M128,32 C67,32 87,83 70,131 Q56,192 128,200 Q200,192 186,131 C169,83 189,32 128,32Z'
            Both {Airbrush '28263D' 98 109 15 34 0.76}
            Both {
                Part '434260' 'M93,117 C87,56 19,27 26,132 L39,138 C35,59 72,77 78,136Z' 4
                Part '675F88' 'M30,117 Q11,118 17,160 L28,198 L33,179 L40,188 L46,168 L51,175 Q58,132 30,117Z' 4
                Seam 'C7ABD8' 'M28,134 Q25,148 34,163 M34,131 Q44,144 41,152'
                Seam '706D8B' 'M104,63 L100,86 M93,114 L109,95'
            }
        }
        if($north){
              Part '393756' 'M79,66 L70,30 L106,46 Q128,32 150,46 L186,30 L177,66 Q172,115 128,118 Q84,115 79,66Z'
              Seam '747299' 'M81,44 L96,54 M175,44 L160,54'
        }else{
            Part $fur 'M83,174 L71,126 L105,145 Q128,132 151,145 L185,126 L173,174 Q166,214 128,218 Q90,214 83,174Z'
            Airbrush '77769B' 128 163 34 24
            Both {
                Shape '80759A' 'M79,138 L101,151 L88,161Z'
                Shape $eye 'M94,168 L115,176 Q106,190 94,168Z'
                Oval '6A6883' 118 197 12 9
            }
            Shape $ink 'M118,189 H138 L128,198Z'
        }
    }
}
function Hydra {
    $scale='529086/305A57'
    $ridge='C58744'
    $edge='273E40'
    ReverseBody {
        Shape $scale 'M97,77 Q56,19 12,48 Q27,17 81,25 Q127,31 150,76Z'
        Oval $scale 109 111 71 66
        Seam '93BE9C' 'M66,69 Q77,51 98,59 M76,81 Q92,64 109,74 M99,87 L117,83'
        # Sweep every neck into the same shoulder. Draw heads after all necks
        # so the near neck cannot cover the far eyes.
        function Serpent($x,$y,$r){
            if($necks){
                $arc="M101,112 Q$x,112 $x,$y"
                if($side){$arc="M92,105 Q95,$y $x,$y"}
                Seam $ink $arc 32
                Seam '43746C' $arc 24
                Seam '568D83' $arc 9
                return
            }
            $ctx.PushTransform([Windows.Media.TranslateTransform]::new($x,$y))
            $ctx.PushTransform([Windows.Media.RotateTransform]::new($r))

            Part $ridge 'M-17,-12 L-22,-34 L-6,-28 L0,-40 L15,-25 L21,-31 L17,-8Z' 3
            if($side){
                Part $scale 'M-18,-28 Q2,-44 17,-20 L14,22 L-12,24 L-21,13 L-15,-6Z' 4
                Shape 'A5C199' 'M-14,-9 L-5,9 L-3,24 L-14,22 L-21,13Z'
                Oval 'F7CD69' 5 -15 5 6
                Oval $ink 6 -14 3 2
                Seam $edge 'M-8,18 L-9,2 M7,14 L7,17' 2
            }else{
                Part $scale 'M-23,-17 Q-23,-38 0,-33 Q23,-38 23,-17 L16,18 Q0,28 -16,18Z' 4
                if(!$north){
                    foreach($sign in -1,1){
                        $ctx.PushTransform([Windows.Media.ScaleTransform]::new($sign,1))
                        Oval 'F7CD69' 13 -10 5 6
                        Oval $ink 13 -10 2 4
                        Oval $edge 8 12 2 2
                        $ctx.Pop()
                    }
                }else{Seam '86B395' 'M-12,-13 L0,-23 L12,-13'}
            }
            $ctx.Pop()
            $ctx.Pop()
        }
        foreach($necks in $true,$false){
            if($side){
                Serpent 131 38 -110
                Serpent 216 74 -93
                Serpent 141 112 -87
                Serpent 216 152 -80
                Serpent 165 208 -55
            }else{
                Serpent 40 104 62
                Serpent 215 124 -62
                Serpent 61 172 30
                Serpent 186 186 -26
                Serpent 116 218 5
            }
        }
    }
}
