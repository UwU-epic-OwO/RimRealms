# Original attachments for the disposable ancestry study.
param([Parameter(Mandatory)][string]$Destination)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase
. "$PSScriptRoot/../../../Tools/SpriteDrawing.ps1"
. "$PSScriptRoot/../PortraitPaint.ps1"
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
    # Root landmarks in the 256-unit drawing space. Keep them independent
    # of the tip so the ear covers the original lobe in every rotation.
    if($side){
        # Profile from (124,134) to (124,152).
        Shape 'FFFDF9/EACCC6' 'M127 134 Q122 129 110 132 L81 127 Q99 153 127 153Z'
        Shape $ink 'M125 135 C117 129 99 135 82 125 Q77 123 80 129 Q96 154 122 154 L126 151 C104 150 92 139 85 130 Q95 135 113 134Z'
        Shape 'BD8183' 'M123 145 Q117 136 94 135 Q104 144 119 147 Q116 143 123 145'
        Shape 'FFF7EC' 'M91 133 Q105 135 117 135 L120 138 Q101 136 91 133'
    }elseif($back){
        Shape 'FFF8F3/D4ABAC' 'M97 135 Q83 131 55 128 Q72 153 101 154' $ink 4
        Shape 'FFF8EF' 'M62 131 L91 135 L92 137Z'
    }else{
        # Close the rim along the temple so the fill cannot mask the head contour.
        Shape 'FFFDF9/E9C8C3' 'M90 132 C80 130 73 135 56 125 C65 142 79 153.5 96.5 153.5 Q91 142 90 132Z' $ink 4.3
        Shape 'BB7D80' 'M89 140 C82 134 76 136 65 132 Q77 144 88 147 Q82 141 89 140'
        Shape 'FFF7EF' 'M64 131 Q74 134 82 134 L87 137 Q76 135 64 131'
    }
}
# Neutral underlay for NL's own expression layers when it has no earless head.
function ElfHead {
    if($side){
        Shape 'FFFFFF/F5E8E6' 'M87 123 Q85 82 127 82 C156 82 171 101 165 129 L162 144 L166 149 Q164 161 150 169 Q133 169 118 154 Q90 152 87 123Z' $ink 5.5
        Shape 'DECCCE' 'M91 116 Q99 142 120 146 Q132 162 150 166 Q134 165 120 151 Q93 148 91 116'
    }else{
        Shape 'FFFFFF/F7EDEA' 'M91 120 C90 92 105 81 128 81 C151 81 166 92 165 120 L159 147 C156 159 134 169 128 169 C122 169 100 159 97 147Z' $ink 5.5
        Both {Shape 'E7D5D4' 'M94 117 Q100 155 128 166 Q105 159 100 146Z'}
        if(!$back){Shape 'CEACAB' 'M126 150 L128 148 L130 150 L128 152Z'}
    }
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
    foreach($shape in 'normal','blush'){Plate "ElfHead/Unisex/$shape" {ElfHead}}
    Plate 'Elf' {
        if($side){Ear}else{Both {Ear}}
    }
    Plate 'Gnome' {
        if($side){$ctx.PushTransform([Windows.Media.TranslateTransform]::new(27,0))}
        Both {
            Shape 'FFF9ED/E2B9BA' 'M97 130 C87 129 80 122 74 108 C66 123 76 147 89 148 Q96 149 98 142' $ink 4
            Shape 'AB6868' 'M93 134 Q80 131 75 119 Q76 134 85 138 Q82 143 91 143 Q87 139 93 134'
            Shape 'FFE6CD' 'M75 116 Q78 124 86 130 Q76 127 75 116'
        } $true (!$side)
        if($side){$ctx.Pop()}
    }
    Plate 'Horns' {
        if($side){
            Shape 'B37960/423341' 'M156 111 C121 95 128 74 146 49 Q138 78 165 93 Q170 103 156 111Z' $ink 4
            Shape 'E8B190' 'M139 66 Q133 88 155 101 Q129 90 139 66Z'
            Seam '322330' 'M146 103 Q156 102 160 92' 2.7
        }else{
            Both {
                Shape 'B37960/423341' 'M105 111 C80 105 76 78 93 49 Q87 78 112 91 Q118 103 105 111Z' $ink 4
                Shape 'E8B190' 'M87 68 Q84 92 102 103 Q81 95 87 68Z'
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
            Shape '392C42' 'M147 97 L152 95 L160 109 L156 113Z M125 114 Q134 120 136 129 Q138 143 153 147 L147 151 Q134 148 132 138Z'
        }elseif(!$back){
            Shape '392C42' 'M121 100 L128 88 L135 100 L128 113Z'
            Both {Shape '38283F' 'M96 119 Q102 129 101 139 Q104 145 115 149 L109 152 Q95 146 97 139Z'}
        }
    }
    Plate 'Marks' {
        if($side){
            Shape '31273A' 'M146 96 L152 92 L161 110 L156 114Z'
            Shape '2C2135' 'M121 112 Q133 119 135 130 Q137 143 154 149 L148 153 Q132 149 129 139Z'
            Shape '51415C' 'M116 132 Q123 144 141 151 L134 154 Q119 149 116 132Z'
        }elseif(!$back){
            Shape '31273A' 'M119 99 L128 86 L137 99 L128 115Z'
            Both {
                Shape '2C2135' 'M95 117 Q101 127 100 138 Q102 145 116 151 L110 155 Q94 148 96 140Z'
                Shape '52405A' 'M101 153 Q106 157 110 158 L106 161Z'
            }
        }
    }
    Plate 'Halo' {
        if(!$back){
            if($side){$ctx.PushTransform([Windows.Media.TranslateTransform]::new(41,0))}
            Both {
                Shape 'B4782A' 'M101 146 Q106 149 115 148 Q109 151 108 156 Q107 151 101 146Z'
                Shape 'FFF2B1' 'M103 147 L107 149 L114 149 L109 150 L108 154 L107 150Z'
            } $true (!$side)
            if($side){$ctx.Pop()}
        }
        $ctx.DrawEllipse($null,[Windows.Media.Pen]::new((Paint '674222'),7),[Windows.Point]::new(128,50),36,7)
        $ctx.DrawEllipse($null,[Windows.Media.Pen]::new((Paint 'FFCF53'),4),[Windows.Point]::new(128,50),36,7)
        Seam 'FFF9BD' 'M96 52 Q125 60 151 55' 1.8
        Shape 'FFF9C5' 'M155 42 Q155 50 163 51 Q155 52 155 60 Q154 52 147 51 Q154 50 155 42Z'
    }
}
. "$PSScriptRoot/Faces.ps1"
. "$PSScriptRoot/ForgeArt.ps1"
. "$PSScriptRoot/KinArt.ps1"
