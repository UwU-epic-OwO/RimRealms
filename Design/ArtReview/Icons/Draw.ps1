# Original vectors, all paths in 128 units. Icons are loaded by Def.iconPath.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase
. "$PSScriptRoot/../../../Tools/SpriteDrawing.ps1"
$root=(Resolve-Path "$PSScriptRoot/../../..").Path
$module="$root/Biotech/Ancestries"
$ink='000000'
$white='FFFFFF'
$outline=$false
function Icon($name,[scriptblock]$draw){
    $owner=if($name -like '*Blood'){$root}else{$module}
    $folder="$owner/Textures/UI/RimRealms/$category"
    New-Item -Type Directory -Force $folder|Out-Null
    $v=[Windows.Media.DrawingVisual]::new()
    $ctx=$v.RenderOpen()
    $ctx.PushTransform([Windows.Media.ScaleTransform]::new(($size/128),($size/128)))
    & $draw
    $ctx.Pop()
    $ctx.Close()
    SaveSprite $v $size $size "$folder/$name.png"
}
function Pair([scriptblock]$part){
    & $part
    $ctx.PushTransform([Windows.Media.ScaleTransform]::new(-1,1,64,64))
    & $part
    $ctx.Pop()
}
function Form($path,$tone='FFFFFF'){Shape $tone $path $ink $pen}
function Cut($path){Shape $ink $path}
function Beads {Pair {Oval $ink 49 68 8.5 8.5}}
function Scowl {Pair {Cut 'M36 58 Q43 60 60 65 Q58 77 47 74 Q39 72 36 58Z'}}
$size=64
$category='Xenotypes'
$pen=4.6
Icon Dragonborn {
    Form 'M64 22 Q77 22 84 28 Q96 26 112 8 Q110 31 94 46 L98 66 L108 62 Q104 77 89 84 Q80 107 64 113 Q48 107 39 84 Q24 77 20 62 L30 66 L34 46 Q18 31 16 8 Q32 26 44 28 Q51 22 64 22Z'
    Pair {
        Cut 'M27 29 Q50 42 57 57 Q39 51 27 29Z'
        Cut 'M36 57 L57 63 Q56 75 45 71 Q39 68 36 57'
        Cut 'M48 84 Q60 82 60 93 Q52 92 48 84'
    }
}
Icon Tiefling {
    Form 'M64 34 C81 34 101 45 97 66 Q94 94 64 111 Q34 94 31 66 C27 45 47 34 64 34Z'
    Pair {
        Form 'M47 59 C17 57 8 30 28 9 Q25 32 49 36 Q58 49 47 59Z'
        Cut 'M38 67 Q48 70 59 65 Q55 81 45 77Z'
    }
    Cut 'M55 87 Q64 92 77 84 Q66 100 55 87'
}
Icon Elf {
    Form 'M64 22 C86 22 96 34 95 54 Q103 55 121 46 Q115 70 91 76 Q85 96 64 108 Q43 96 37 76 Q13 70 7 46 Q25 55 33 54 Q32 22 64 22Z'
    Pair {Cut 'M38 58 Q44 62 58 63 Q55 75 45 71Z'}
}
Icon Dwarf {
    Form 'M27 62 Q22 22 64 22 Q106 22 101 62 L104 79 L88 100 L83 94 L75 112 L53 112 L45 94 L40 100 L24 79Z'
    Pair {Cut 'M32 49 Q42 43 60 51 L58 59 Q42 54 32 56Z';Oval $ink 48 66 8 6}
    Cut 'M31 85 Q41 85 53 77 Q61 73 64 77 Q67 73 75 77 Q87 85 97 85 Q83 94 64 84 Q45 94 31 85Z'
    Seam $ink 'M52 100 L76 100' 5
}
Icon Halfling {
    Form 'M30 59 Q25 37 41 34 Q47 20 63 26 Q76 18 86 33 Q103 34 98 57 Q110 69 95 76 Q91 102 64 102 Q37 102 33 76 Q18 69 30 59Z'
    Cut 'M31 54 Q43 62 52 49 Q65 60 75 47 Q86 55 98 51 L96 40 Q85 50 74 38 Q62 51 51 40 Q44 55 31 46Z'
    Beads
    Cut 'M49 82 Q64 90 79 82 Q64 102 49 82'
}
Icon Gnome {
    Form 'M64 24 Q96 24 96 57 Q105 55 114 35 Q125 73 94 80 Q82 99 64 104 Q46 99 34 80 Q3 73 14 35 Q23 55 32 57 Q32 24 64 24Z'
    Pair {Oval $ink 48 64 8 9;Cut 'M22 54 L32 63 L31 71Z'}
    Cut 'M53 81 Q64 71 75 81 Q64 91 53 81Z'
}
Icon Orc {
    Form 'M64 22 Q98 22 99 55 L115 48 Q111 70 99 75 L100 92 Q96 108 64 108 Q32 108 28 92 L29 75 Q17 70 13 48 L29 55 Q30 22 64 22Z'
    Scowl
    Seam $ink 'M38 87 Q64 81 90 87' 5
    Pair {Form 'M47 92 Q32 92 33 71 Q44 81 49 82 Q54 89 47 92Z'}
}
Icon Goblin {
    Form 'M64 30 Q90 30 94 50 Q105 50 123 32 Q119 71 93 77 Q78 103 64 104 Q50 103 35 77 Q9 71 5 32 Q23 50 34 50 Q38 30 64 30Z'
    Pair {Cut 'M15 49 L33 58 L31 68Z';Cut 'M35 55 L59 63 Q57 76 45 73 Q38 70 35 55'}
    Cut 'M64 63 L74 86 L54 86Z'
}
Icon Kobold {
    Form 'M64 29 Q78 29 86 35 L102 15 Q108 41 97 54 Q96 79 85 85 L84 96 Q80 107 64 107 Q48 107 44 96 L43 85 Q32 79 31 54 Q20 41 26 15 L42 35 Q50 29 64 29Z'
    Pair {Cut 'M36 53 Q48 60 58 58 Q55 74 46 70 Q40 68 36 53';Oval $ink 55 82 4 4}
    Cut 'M43 90 Q64 98 85 90 L79 98 Q64 102 49 98Z'
}
Icon Aasimar {
    Form 'M31 65 Q30 34 64 34 Q98 34 97 65 Q91 105 64 111 Q37 105 31 65Z'
    Pair {Cut 'M37 63 L44 65 L49 55 L53 65 L61 67 L53 71 L49 83 L45 72Z'}
    Form 'M20 24 A44 13 0 1 0 108 24 A44 13 0 1 0 20 24Z M36 24 A28 4 0 1 0 92 24 A28 4 0 1 0 36 24Z'
}
Icon Goliath {
    Form 'M25 54 Q25 17 64 17 Q103 17 103 54 L98 86 Q94 95 75 108 L53 108 Q34 95 30 86Z'
    Scowl
    Cut 'M64 25 L74 40 L64 55 L54 40Z'
    Pair {Cut 'M27 61 L39 79 L57 95 L41 89 L31 79Z'}
}

$size=128
$category='Genes'
$pen=5.4
function Bust($x=64,$y=38,$scale=1){
    $ctx.PushTransform([Windows.Media.TranslateTransform]::new($x,$y))
    $ctx.PushTransform([Windows.Media.ScaleTransform]::new($scale,$scale))
    Form 'M-21 -4 Q-22 -22 0 -22 Q22 -22 21 -4 C20 13 17 23 0 23 C-17 23 -20 13 -21 -4Z'
    $ctx.Pop()
    $ctx.Pop()
}
Icon Small {
    Form 'M48 69 C40 83 42 105 50 109 Q64 114 78 109 C86 105 88 83 80 69Z'
    Bust 64 57 .92
    Pair {Form 'M21 39 H31 V58 H37 L26 72 L15 58 H21Z'}
}
Icon Stocky {
    Form 'M40 50 Q21 56 21 78 L26 101 Q33 111 64 111 Q95 111 102 101 L107 78 Q107 56 88 50Z'
    Bust 64 42 1.04
}
Icon Burly {
    Form 'M37 40 C14 41 7 59 13 74 L29 80 Q36 85 39 105 Q64 114 89 105 Q92 85 99 80 L115 74 C121 59 114 41 91 40Z'
    Bust 64 35 .97
    Pair {Cut 'M32 58 Q30 74 44 83 L33 79Z'}
}
Icon Tall {
    Form 'M42 47 Q32 51 35 69 L45 110 Q64 118 83 110 L93 69 Q96 51 86 47Z'
    Bust 64 32 .89
    Pair {Form 'M15 82 V60 H10 L20 45 L30 60 H25 V82Z'}
}

function Mask {
    Form 'M28 60 C27 36 43 24 64 24 C85 24 101 36 100 60 Q97 104 64 104 Q31 104 28 60Z'
}
Icon Halo {
    $ctx.PushTransform([Windows.Media.ScaleTransform]::new(.83,.83,64,120))
    Mask
    Pair {Oval 'AFAFAF' 49 67 8 8}
    $ctx.Pop()
    Form 'M15 30 C15 7 113 7 113 30 C113 53 15 53 15 30Z M33 30 C33 39 95 39 95 30 C95 21 33 21 33 30Z' 'EED382'
}
Icon Tusks {
    Form 'M22 54 Q64 72 106 54 L99 92 Q64 106 29 92Z' 'B2B2B2'
    Pair {Form 'M46 86 C21 85 13 54 23 24 Q31 54 51 64 Q60 79 46 86Z'}
}
Icon Crest {
    Form 'M25 66 Q27 32 64 32 Q101 32 103 66 L87 96 H74 Q64 83 54 96 H41Z' 'B3B3B3'
    Pair {
        Form 'M50 75 Q13 64 12 20 Q25 40 48 45 Q67 50 50 75Z'
        Shape 'B2B2B2' 'M24 44 Q42 58 53 55 L49 69 Q34 61 24 44Z'
    }
}
Icon Marks {
    Mask
    Shape '767381' 'M64 30 L75 45 L64 61 L53 45Z'
    Pair {
        Shape '767381' 'M32 57 L44 66 L46 75 L62 91 L44 84 Q32 70 32 57'
        Oval 'B2B2B2' 51 65 6 6
    }
}
Icon EmberScales {
    Form 'M40 58 Q64 47 88 58 L87 86 Q81 100 64 111 Q47 100 41 86Z' 'A46140'
    Pair {Form 'M19 31 Q37 21 55 31 L56 58 Q52 73 37 84 Q22 73 18 58Z' 'CB8552'}
    Form 'M39 24 Q64 12 89 24 C90 49 83 63 64 76 C45 63 38 49 39 24Z' 'F0AE78'
    Shape 'B36B43' 'M46 33 Q51 54 77 52 L64 68 Q48 57 46 33'
}
function BloodDrop {
    Form 'M64 13 C55 37 28 55 28 77 A36 36 0 0 0 100 77 C100 55 73 37 64 13Z' 'A74C45'
    Shape 'CB7061' 'M64 24 Q31 64 36 78 Q39 94 52 98 Q43 73 64 24Z'
}
Icon fiendBlood {
    BloodDrop
    Pair {Form 'M54 78 C24 76 11 50 17 28 Q28 49 52 52 Q64 58 54 78Z' 'F3B57F'}
}
Icon celestialBlood {
    BloodDrop
    Shape 'FFF3BB' 'M64 42 Q66 70 91 73 Q66 75 64 102 Q61 75 37 73 Q61 70 64 42Z'
    Form 'M20 32 C20 9 108 9 108 32 C108 55 20 55 20 32Z M38 32 C38 40 90 40 90 32 C90 24 38 24 38 32Z' 'F0D17F'
}
Icon aberrationBlood {
    Form 'M26 76 C9 67 15 42 29 40 Q32 19 51 24 Q63 11 77 24 Q96 20 99 42 C119 49 116 75 99 80 Q81 87 87 107 Q63 104 58 88 Q32 93 26 76Z' '9688AD'
    Form 'M24 60 Q63 13 104 60 Q63 106 24 60Z' 'D7D1E2'
    Oval '493B60' 64 60 17 19
    Cut 'M64 43 Q75 61 64 77 Q53 61 64 43Z'
}
foreach($level in 1..4){
    Icon "MetabolicAdaptation$level" {
        Form 'M39 16 H56 V35 Q67 22 83 25 C117 31 106 90 65 87 Q35 78 34 94 L19 91 Q22 62 42 64 Q55 65 49 52 Q37 46 39 16Z' '888888'
        Shape 'B7B7B7' 'M63 35 C111 10 112 85 58 80 Q96 65 78 39Z'
        Shape 'DEDA79' 'M64 40 L56 60 H68 L63 76 L84 52 H72 L79 40Z'
        for($k=0;$k -lt $level;$k++){
            $ctx.PushTransform([Windows.Media.TranslateTransform]::new((64+($k-($level-1)/2)*20),103))
            Form 'M-7 -6 H7 V6 H-7Z' 'DED96E'
            $ctx.Pop()
        }
    }
}
