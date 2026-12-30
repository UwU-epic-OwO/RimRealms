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
    # End the upper rim short of the brow and taper the fold into the cheek.
    Shape 'FFFDF9/E7C2C1' 'M93 133 C80 129 66 133 49 124 C55 135 70 143 81 146 Q89 153 95 145' $ink 3.9
    Shape 'BA777C' 'M91 137 Q81 132 61 130 Q73 137 81 139 Q86 146 91 143 Q86 139 91 137'
    Shape 'FFF7EF' 'M57 129 Q72 132 84 132 L90 135 Q69 133 57 129'
}
function Spade {
    # A double-curved, split barb with the point aimed away from the hip.
    Shape 'FAF5F5/B5A3B3' 'M42 112 Q49 95 27 78 Q26 92 11 102 Q23 99 28 115 L33 105Z' $ink 6
    Shape 'A48D9B' 'M29 89 L36 105 L31 101 L23 101Z'
}
function Tail($wave) {
    if($side){
        $stem='M162 159 C134 185 58 199 52 159 C47 126 89 127 78 93'
        $x=78;$y=93;$angle=0
    }elseif($back){
        $x=128+61*$wave
        $y=206-33*$wave*$wave
        $u=$x-22*$wave
        $v=113+15*$wave
        $j=$y-21+26*$wave*$wave
        $stem="M128 147 C$v 167 $u $j $x $y"
        $angle=185-80*$wave
    }else{
        $x=143+34*$wave
        $y=145+9*$wave
        $a=$x+21
        $b=$x-23
        $stem="M79 168 C78 197 104 197 $b 188 Q$a 174 $x $y"
        $angle=-14
    }
    Seam $ink $stem 17
    Seam 'E3D9DE' $stem 8.5
    if(!$side -and !$back){Seam 'E3D9DE' 'M80 161 Q78 168 80 174' 8.5}
    $ctx.PushTransform([Windows.Media.TranslateTransform]::new(($x-32),($y-101)))
    $ctx.PushTransform([Windows.Media.RotateTransform]::new($angle,32,101))
    Spade
    $ctx.Pop()
    $ctx.Pop()
}
foreach($dir in 'south','east','north'){
    $side=$dir -eq 'east'
    $back=$dir -eq 'north'
    Plate 'Elf' {
        if($side){
            $ctx.PushTransform([Windows.Media.TranslateTransform]::new(29,-2))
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
    if(!$side -and !$back){
        Plate 'TailRoot' {
            Seam $ink 'M132 136 Q77 130 79 168' 17
            Seam 'E3D9DE' 'M132 136 Q77 130 79 168' 8.5
        }
    }
    for($i=0;$i -le 12;$i++){Plate "Tail$i" {Tail (($i-6)/6.0)}}
    Plate 'Tusks' {
        if($side){
            Shape 'FFFEE6/DFBE92' 'M146 158 Q153 156 155 146 Q162 154 157 161 Q151 163 146 158Z' $ink 2.5
        }elseif(!$back){
            Both {Shape 'FFFEE8/DDBD92' 'M111 159 Q106 154 110 143 Q113 151 120 156 Q118 162 111 159Z' $ink 2.5}
        }
    }
    Plate 'TusksF' {
        if($side){
            Shape 'FFFEE6/DFBE92' 'M146 158 Q152 156 154 148 Q160 155 156 160 Q151 162 146 158Z' $ink 2
        }elseif(!$back){
            Both {Shape 'FFFEE8/DDBD92' 'M112 159 Q108 155 111 146 Q114 153 120 156 Q118 161 112 159Z' $ink 2}
        }
    }
    Plate 'MarksF' {
        if($side){
            Shape '392C42' 'M147 97 L152 95 L160 109 L156 113Z M125 114 L135 126 L139 141 L153 147 L147 151 L134 145Z'
        }elseif(!$back){
            Shape '392C42' 'M121 100 L128 88 L135 100 L128 113Z'
            Both {Shape '38283F' 'M96 119 L101 132 L101 141 L115 149 L109 152 L98 145Z'}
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
. "$PSScriptRoot/Faces.ps1"
