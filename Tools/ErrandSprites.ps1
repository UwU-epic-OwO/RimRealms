# Original marks for the four counterfeit seals and two road objectives.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore
. "$PSScriptRoot/SpriteDrawing.ps1"
$root=Join-Path $PSScriptRoot '../Textures/Things/Guild/Errands'
New-Item -ItemType Directory -Force -Path $root | Out-Null
$outline=$false
function Write-GuildMark($name,[scriptblock]$draw){
    $visual=[Windows.Media.DrawingVisual]::new()
    $ctx=$visual.RenderOpen()
    Oval '70000000' 128 218 104 26
    & $draw
    $ctx.Close()
    SaveSprite $visual 256 256 "$root/$name.png"
}
foreach($name in 'SunTower','MoonWave','SunWave','MoonTower'){
    Write-GuildMark $name {
        if($name -in 'SunTower','MoonWave'){
            Oval '1F101E' 128 126 120 120
            Oval 'FFDB83/AE6129' 128 124 112 112
            Oval '204568/151735' 128 124 97 97
        }else{
            Shape 'FFDB83/AE6129' 'M17,13 H239 V235 H17 Z' '1F101E' 10
            Shape '204568/151735' 'M35,31 H221 V217 H35 Z'
        }
        if($name.StartsWith('Sun')){
            Shape 'FFBA38' 'M128,31 L140,55 165,45 156,71 184,83 156,95 165,121 140,111 128,135 116,111 91,121 100,95 72,83 100,71 91,45 116,55Z'
            Oval 'FFF9B1' 128 83 28 28
        }else{
            Shape 'FFF4CC' 'M129,37 A47,47 0 1 0 177,97 Q122,112 129,37Z'
            Shape 'FFCF6D' 'M157,41 L164,54 178,61 164,67 157,81 150,67 137,61 150,54Z'
        }
        if($name.EndsWith('Tower')){
            Shape 'FDE4BA/E8AE64' 'M79,136 H98 V149 H116 V136 H140 V149 H158 V136 H177 V160 L165,169 V202 H141 V187 A13,12 0 1 0 115,187 V202 H91 V169 L79,160Z'
        }else{
            Shape 'CBFFF4/4AACE8' 'M54,170 Q73,168 92,150 Q129,116 171,150 Q118,139 129,170 Q137,189 154,177 Q175,159 203,171 Q190,174 173,189 Q140,216 107,193 Q78,174 54,170Z'
        }
    }
}
Write-GuildMark 'Rockfall' {
    Shape '766E67/343135' 'M12,199 L19,130 63,92 83,28 155,21 199,88 239,137 247,201 179,229 88,222Z' '221F25' 11
    Seam '29262A' 'M63,92 L113,112 155,21 M113,112 L88,222 M99,180 L170,112 199,88 M170,112 L208,211' 10
    Shape 'C4AF97' 'M84,32 L149,25 120,73 66,90 Z M21,132 L55,102 98,119 58,158Z M171,106 L197,96 229,138 214,146Z'
    Seam 'D39555' 'M58,205 L163,127 M77,116 L164,211' 24
    Seam 'FFE191' 'M58,201 L162,123 M78,110 L165,204' 6
}
Write-GuildMark 'Waypost' {
    Shape '987052/624335' 'M107,17 H141 V211 H107 Z M69,199 H181 L201,228 H48 Z' '241621' 10
    Shape 'FFE197/B88046' 'M27,54 L169,44 229,83 171,125 27,134Z' '281828' 11
    Seam '4F2E20' 'M54,93 L175,84 M147,68 L179,84 149,106' 13
}
