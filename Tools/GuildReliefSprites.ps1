# Original siege equipment, drawn from the same angle as the crypt props.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase
. "$PSScriptRoot/SpriteDrawing.ps1"
$folder=Join-Path (Split-Path $PSScriptRoot) 'Textures/Things/Guild'
New-Item -ItemType Directory -Force -Path $folder | Out-Null
$ink='211A1A'
$wood='E5A257/854832'
$metal='DBE1DF/556674'
foreach($name in 'GuildWagon','BoltThrower'){
    $visual=[Windows.Media.DrawingVisual]::new()
    $ctx=$visual.RenderOpen()
    Oval '60000000' 128 206 94 22
    if($name -eq 'GuildWagon'){
        Shape $wood 'M54,62 H202 V183 H54 Z' $ink 9
        Both {
            Seam $ink 'M90,161 L76,235' 18
            Seam $wood 'M90,161 L76,235' 9
            Shape '614031/422929' 'M32,80 Q49,44 66,80 V181 Q49,220 32,181 Z' $ink 8
            Seam 'A0876B' 'M35,103 H63 M35,129 H63 M35,155 H63' 6
        }
        Shape '9D5734/67321E' 'M61,120 H195 V198 H61 Z' $ink 8
        Seam '532D23' 'M66,166 H191 M66,183 H191' 5
        Shape 'FDF2CB/CBA772' 'M47,129 V59 C58,4 198,4 209,59 V129 C189,161 67,161 47,129 Z' $ink 9
        Seam '88563C' 'M48,97 C74,59 180,59 209,97 M48,65 C74,27 180,27 209,65' 6
        Both {
            Shape $metal 'M62,129 L83,137 V200 H62 Z' $ink 5
            Oval $ink 73 179 4 4
        }
        Shape '309EAC/145675' 'M99,116 H157 V176 L128,197 L99,176 Z' $ink 6
        Shape 'FFEB9A' 'M128,127 L135,149 L148,154 L135,159 L128,181 L121,159 L108,154 L121,149 Z'
    }else{
        Both {
            Shape $wood 'M101,107 L128,121 L88,219 L51,207 Z' $ink 9
            Seam $metal 'M64,186 L95,199' 12
            Shape $wood 'M119,137 V63 C62,65 39,77 14,153 C42,114 63,101 119,107 Z' $ink 8
            Seam '743822' 'M32,117 Q58,74 110,85' 5
            Seam $ink 'M15,151 L128,211' 9
            Seam 'F9E4AF' 'M15,151 L128,211' 4
            Shape $metal 'M57,83 L76,73 L87,103 L67,109 Z' $ink 4
        }
        Shape $wood 'M107,59 H149 V222 H107 Z' $ink 8
        Shape $metal 'M98,97 H158 V119 H98 Z M97,166 H159 V184 H97 Z' $ink 5
        Seam $ink 'M128,48 V196' 15
        Seam 'FBE6BA' 'M128,48 V196' 6
        Shape $metal 'M128,12 L153,70 L128,58 L103,70 Z' $ink 6
        Shape 'D94E2E/C92E12' 'M126,192 L111,175 L111,203 L126,217 L145,203 L145,175 Z' $ink 5
    }
    $ctx.Close()
    SaveSprite $visual 256 256 "$folder/$name.png"
}
