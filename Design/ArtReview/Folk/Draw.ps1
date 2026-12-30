# Original attachments for the disposable ancestry study.
param([Parameter(Mandatory)][string]$Destination)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase
. "$PSScriptRoot/../../../Tools/SpriteDrawing.ps1"
$ink='17101B'
function Plate($name,[scriptblock]$draw){
    $v=[Windows.Media.DrawingVisual]::new()
    $ctx=$v.RenderOpen()
    $ctx.PushTransform([Windows.Media.ScaleTransform]::new(2,2))
    & $draw
    $ctx.Pop()
    $ctx.Close()
    $path="$Destination/Textures/FolkStudy/$name`_$dir.png"
    New-Item -Type Directory -Force (Split-Path $path)|Out-Null
    SaveSprite $v 512 512 $path
}
function Ear {
    # A soft inner fold. Leave the base open where it meets the cheek.
    Shape 'FFFDF9/DFB7BE' 'M94 129 C81 123 62 126 39 118 C42 124 60 135 76 139 Q86 151 94 141' $ink 4.2
    Shape 'BB797F' 'M88 132 Q76 128 54 124 Q66 131 78 134 Q82 142 88 138 Q82 135 88 132'
    Shape 'FFF7EF' 'M51 123 Q68 126 80 127 L87 130 Q63 127 51 123'
}
function Spade {
    # A double-curved, split barb with the point aimed away from the hip.
    Shape 'FAF5F5/B5A3B3' 'M42 112 Q49 95 27 78 Q26 92 11 102 Q23 99 28 115 L33 105Z' $ink 6
    Shape 'A48D9B' 'M29 89 L36 105 L31 101 L23 101Z'
}
function Tail {
    if($side){
        $stem='M162 159 C134 185 58 199 52 159 C47 126 89 127 78 93'
    }else{
        $stem='M129 154 C102 180 26 184 20 150 C15 127 42 127 32 101'
    }
    Seam $ink $stem 19
    Seam 'DCD2D7' $stem 9
    if($side){
        $ctx.PushTransform([Windows.Media.TranslateTransform]::new(46,-8))
        Spade
        $ctx.Pop()
    }else{Spade}
}
foreach($dir in 'south','east','north'){
    $side=$dir -eq 'east'
    $back=$dir -eq 'north'
    Plate 'Elf' {
        if($side){
            $ctx.PushTransform([Windows.Media.TranslateTransform]::new(33,0))
            Ear
            $ctx.Pop()
        }else{Both {Ear}}
    }
    Plate 'Gnome' {
        if($side){$ctx.PushTransform([Windows.Media.TranslateTransform]::new(27,0))}
        Both {
            Shape 'FFF9ED/E2B9BA' 'M98 130 Q88 128 72 116 Q70 129 84 140 Q93 147 98 140' $ink 4
            Shape 'B17576' 'M92 133 L80 126 Q84 135 91 138Z'
        } $true (!$side)
        if($side){$ctx.Pop()}
    }
    Plate 'Horns' {
        if($side){
            Shape 'A47B75/423341' 'M156 111 Q132 100 135 83 Q136 73 148 61 Q144 84 165 93 Q170 103 156 111Z' $ink 4
            Shape 'E8B190' 'M142 74 Q137 93 155 101 Q142 97 139 88Z'
            Seam '322330' 'M146 103 Q156 102 160 92' 2.7
        }else{
            Both {
                Shape '9E796F/423341' 'M105 111 C85 106 77 87 90 60 Q92 82 112 91 Q118 103 105 111Z' $ink 4
                Shape 'E8B190' 'M88 74 Q87 94 102 103 Q85 95 88 74Z'
                Seam '35242B' 'M95 104 Q105 101 109 91' 2.6
            }
        }
    }
    Plate 'Tail' {Tail}
    Plate 'Tusks' {
        if($side){
            Shape 'FFFEE6/DFBE92' 'M151 164 Q158 158 159 152 Q164 161 160 166 Q154 168 151 164Z' $ink 2.5
        }elseif(!$back){
            Both {Shape 'FFFEE8/DDBD92' 'M115 166 Q111 162 114 153 Q116 159 122 164 Q121 168 115 166Z' $ink 2.5}
        }
    }
    Plate 'Marks' {
        if($side){
            Shape '31273A' 'M146 96 L152 92 L161 110 L156 114Z'
            Shape '2C2135' 'M121 112 L134 124 L138 142 L154 149 L148 153 L131 146Z'
            Shape '51415C' 'M116 132 L131 146 L141 151 L134 154 L121 145Z'
        }elseif(!$back){
            Shape '31273A' 'M119 99 L128 86 L137 99 L128 115Z'
            Both {
                Shape '2C2135' 'M95 117 L100 131 L99 141 L116 151 L110 155 L96 147Z'
                Shape '52405A' 'M101 153 L110 158 L106 161 L102 158Z'
            }
        }
    }
    Plate 'Halo' {
        $ctx.DrawEllipse($null,[Windows.Media.Pen]::new((Paint '674222'),7),[Windows.Point]::new(128,50),36,7)
        $ctx.DrawEllipse($null,[Windows.Media.Pen]::new((Paint 'FFCF53'),4),[Windows.Point]::new(128,50),36,7)
        Seam 'FFF9BD' 'M96 52 Q125 60 151 55' 1.8
        Shape 'FFF9C5' 'M155 42 Q155 50 163 51 Q155 52 155 60 Q154 52 147 51 Q154 50 155 42Z'
    }
}
