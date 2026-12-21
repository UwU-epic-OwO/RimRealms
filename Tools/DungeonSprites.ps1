# Directional pawn art for Bestiary. Shared palette, outlines and texture export.
function Coffer([bool]$open){
    $wood='AE7141/814329'
    $metal='626269'
    $brass='E8BA66'
    Shape $wood 'M32,111 L224,111 L224,206 Q224,214 213,214 L42,214 Q32,214 32,203Z'
    Seam '583622' 'M34,174 L222,174 M34,195 L222,195 M93,186 L125,186 M154,204 L178,204'
    Both {
        Shape $metal 'M48,126 H67 V214 H48Z' '483B39'
        Oval $brass 57 203 4 4
    }
    if($open){
        Shape '411F2B' 'M28,89 Q128,50 228,90 L224,153 Q134,204 32,151Z' '382128' 4
        Shape '8C3544' 'M45,147 Q121,112 209,146 Q133,191 45,147Z'
        Both {
            Shape 'F5E4C3' 'M36,145 L56,153 L46,120Z M63,156 L82,160 L72,139Z M86,162 L104,165 L100,145Z'
            Shape 'F8EAC7' 'M36,89 L60,91 L49,130Z M63,96 L85,99 L76,119Z M90,100 L110,100 L103,132Z'
        }
        Shape 'D46A71/A83552' 'M114,158 C166,129 130,197 173,195 Q212,193 213,171 C232,222 162,250 141,211 Q126,163 104,174Z' '562635' 3
        Seam '8E3544' 'M127,163 Q142,166 148,189'
        $ctx.PushTransform([Windows.Media.TranslateTransform]::new(0,-26))
    }
    Shape $wood 'M28,130 V87 Q29,54 61,54 H195 Q228,54 228,87 V130Z'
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
        Shape 'CD5569' 'M119,158 C202,103 204,235 241,170 C217,262 170,144 125,178Z' '542334'
        Shape 'B47441/744025' 'M24,122 Q31,80 88,44 Q112,24 134,46 L160,69 L80,154Z'
        Shape '615F62' 'M36,96 L59,76 L116,118 L102,132Z M66,145 L149,54 L160,69 L78,158Z M103,161 L120,163 L145,206 L124,210Z' '503C31'
        Oval 'E9A449' 132 87 13 14
        Oval $ink 134 87 4 11
    }else{Coffer (!$north)}
}
function GelatinousCube {
    Shape '77C8B3/387D77' 'M26,64 Q28,35 52,35 H202 Q229,37 230,65 L238,198 Q240,224 209,224 H46 Q14,222 18,197Z'
    Shape '9FE1BF' 'M34,57 Q39,41 61,41 H195 Q218,41 222,68 L195,85 H56 L32,70Z'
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
    Shape '557CC5A4' 'M29,70 Q122,99 217,76 L206,183 Q174,197 33,187Z'
    Seam 'C4F3D7' 'M37,110 L39,79 Q39,63 53,61 L96,61 M38,131 L38,145 M165,61 H182' 5
    Oval 'ACE2C0' 169 103 6 6
    Oval 'ACE2C0' 181 119 3 3
    Oval '97D4AC' 70 183 6 6
}
function Troll {
    $skin='90A079/627656'
    $dark='485639'
    $tuft='3D4740'
    $tooth='E7DBB9'
    if($side){
        Shape $skin 'M54,199 Q30,108 84,68 Q124,33 174,80 L178,171 Q129,229 54,199Z'
        Shape $tuft 'M60,105 L43,117 Q54,55 128,42 L113,31 Q155,23 195,79 L172,129Z'
        Shape $skin 'M147,65 Q183,43 205,83 L212,111 L225,136 Q242,180 182,175 Q141,170 138,123Z' $dark
        Shape '859568' 'M166,102 L102,79 Q129,133 158,126Z' $dark
        Shape '5E7351' 'M144,109 L122,94 L152,106Z'
        Shape 'A5AF7A' 'M195,112 Q223,105 239,137 Q244,150 218,145 L192,130Z' $dark
        Seam $dark 'M182,142 L218,154 M211,137 L219,141 M176,92 L210,103' 3
        Oval $ink 198 109 5 5
        Shape $tooth 'M183,155 Q172,135 183,119 Q184,140 198,152Z' '676449'
        Shape $skin 'M70,122 Q101,92 137,134 Q169,180 136,205 Q103,217 85,182Z' $dark
        Seam '64714B' 'M80,143 Q99,120 121,141 M115,193 L100,177'
    }else{
        Shape $skin 'M29,144 Q18,73 90,67 H166 Q237,73 227,144 L185,174 Q188,209 128,210 Q68,209 71,174Z'
        Both {
            Shape $skin 'M75,99 Q23,89 18,146 C11,216 76,225 78,179 L86,144Z' $dark
            Seam '61764D' 'M33,130 Q49,110 63,119 M29,165 L43,177 M36,159 L54,175'
            Shape '7E9160' 'M94,86 L28,60 Q48,115 86,121Z' $dark
            Shape '526747' 'M77,96 L45,75 L68,101Z'
        }
        Shape $tuft 'M61,92 Q42,45 104,32 L91,20 Q163,17 184,59 L194,40 Q205,74 186,117 H73Z'
        if($north){
            Shape $tuft 'M61,87 Q129,57 187,87 L176,146 L156,128 L136,164 L109,132 L100,147 L73,124Z'
            Seam '5A6553' 'M97,56 L80,83 M153,70 L163,88 M121,98 L134,124'
        }else{
            Shape $skin 'M71,85 L103,63 L93,78 L128,67 L163,78 L153,63 L185,85 L190,143 Q194,189 128,193 Q62,189 66,143Z' $dark
            Shape '929F6C' 'M70,146 Q128,126 186,146 L180,177 Q128,209 76,177Z'
            Seam $dark 'M75,151 Q128,144 181,151 M103,177 Q128,184 153,177' 3
            Both {
                Oval $ink 98 116 6 6
                Shape $tooth 'M87,157 Q70,143 79,124 Q85,143 101,151Z' '666544'
                Seam $dark 'M79,99 L112,109 M80,90 L96,94' 3
            }
            Shape 'A3B37A/81925F' 'M115,108 Q114,124 103,133 Q93,151 128,158 Q163,151 153,133 Q142,124 141,108' $dark
            Oval $dark 115 143 4 3
            Oval $dark 141 143 4 3
        }
    }
}
function DisplacerBeast {
    $fur='4D4D70/30304C'
    $light='797AA1'
    $eye='8FEDD9'
    if($side){
        Shape '34324D' 'M96,128 C-14,142 44,55 13,63 C3,42 41,44 44,78 Q48,114 96,109Z'
        Shape $fur 'M46,140 Q44,97 103,111 Q136,116 178,99 Q218,100 218,150 Q207,182 153,172 Q111,164 82,180 Q39,186 46,140Z'
        Shape $fur 'M174,113 L155,77 Q166,74 188,91 Q215,78 229,112 L244,125 L239,145 Q204,169 181,147Z'
        Shape $light 'M165,84 L186,98 L178,109Z M199,138 L237,130 Q246,152 218,147Z'
        Oval $eye 216 117 5 5
        Shape $ink 'M231,126 H244 L239,134Z'
        Seam $light 'M69,141 Q91,124 109,135 M122,138 L139,132'
        Shape '474665' 'M149,129 C120,74 76,99 74,52 L85,49 C85,76 144,65 162,126Z' '262538'
        Shape '635C86' 'M81,61 Q58,40 93,29 Q139,16 145,49 L124,42 L126,52 L110,46 L107,56Z' '29223A'
        Seam 'BDA4CC' 'M84,49 Q99,33 120,38'
    }else{
        ReverseBody {
            Shape $fur 'M128,32 C67,32 87,83 70,131 Q56,192 128,200 Q200,192 186,131 C169,83 189,32 128,32Z'
            Both {
                Shape '434260' 'M93,117 C87,56 19,27 26,132 L39,138 C35,59 72,77 78,136Z' '282535'
                Shape '675F88' 'M30,117 Q11,118 17,160 L28,198 L33,179 L40,188 L46,168 L51,175 Q58,132 30,117Z' '2C253F'
                Seam 'C7ABD8' 'M28,134 Q25,148 34,163 M34,131 Q44,144 41,152'
                Seam '706D8B' 'M104,63 L100,86 M93,114 L109,95'
            }
        }
        if($north){
            Shape '393756' 'M70,66 L56,25 L103,43 Q128,26 153,43 L200,25 L186,66 Q179,117 128,121 Q77,117 70,66Z'
            Seam '747299' 'M70,40 L88,52 M186,40 L168,52'
        }else{
            Shape $fur 'M76,174 L61,119 L101,143 Q128,127 155,143 L195,119 L180,174 Q173,222 128,225 Q83,222 76,174Z'
            Both {
                Shape '80759A' 'M71,132 L96,150 L82,161Z'
                Shape $eye 'M89,171 L113,180 Q103,192 89,171Z'
                Oval '6A6883' 117 201 13 10
            }
            Shape $ink 'M117,192 H139 L128,202Z'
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
        function Serpent($x,$y,$r){
            $ctx.PushTransform([Windows.Media.TranslateTransform]::new($x,$y))
            $ctx.PushTransform([Windows.Media.RotateTransform]::new($r))
            Shape $scale 'M-14,-10 Q-7,-49 -17,-85 Q-6,-96 10,-90 Q24,-42 14,-10Z'
            Seam $edge 'M-14,-10 Q-7,-49 -17,-85 M10,-90 Q24,-42 14,-10'
            Seam '88B19A' 'M-7,-52 L9,-56 M-8,-62 L6,-66'
            Shape $ridge 'M-19,-12 L-30,-43 L-12,-36 L0,-55 L13,-35 L29,-42 L19,-8Z' $edge
            if($side){
                Shape $scale 'M-18,-28 Q2,-44 17,-20 L14,22 L-12,24 L-21,13 L-15,-6Z' $edge
                Shape 'A5C199' 'M-14,-9 L-5,9 L-3,24 L-14,22 L-21,13Z'
                Oval 'F7CD69' 5 -15 5 6
                Oval $ink 6 -14 3 2
                Seam $edge 'M-8,18 L-9,2 M7,14 L7,17' 2
            }else{
                Shape $scale 'M-23,-17 Q-23,-38 0,-33 Q23,-38 23,-17 L16,18 Q0,28 -16,18Z' $edge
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
        if($side){
            Serpent 148 42 -98
            Serpent 203 78 -77
            Serpent 163 116 -80
            Serpent 218 144 -75
            Serpent 182 195 -57
        }else{
            Serpent 42 108 60
            Serpent 214 108 -60
            Serpent 67 174 29
            Serpent 189 174 -29
            Serpent 128 215 0
        }
    }
}
