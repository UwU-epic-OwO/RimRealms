$ErrorActionPreference='Stop'
$out=Join-Path $PSScriptRoot 'Loops'
New-Item -ItemType Directory -Force -Path $out | Out-Null
function Write-GalleryLoop($name,$source,$filter) {
    $target=Join-Path $out "$name.gif"
    & ffmpeg -loglevel error -y -i "$PSScriptRoot/$source.gif" -filter_complex "$filter,split[a][b];[a]palettegen=max_colors=80:stats_mode=diff[p];[b][p]paletteuse=dither=none:diff_mode=rectangle" -loop 0 $target
    if($LASTEXITCODE){throw $name}
    if((Get-Item -LiteralPath $target).Length -ge 950000){throw "Oversize gallery loop $name"}
    "$name $((Get-Item -LiteralPath $target).Length)"
}
Write-GalleryLoop '08-Fireball' '../Media/fireball' 'fps=12'
Write-GalleryLoop '10-Breath' 'Skywyrm' 'trim=end=2.4,crop=444:260:58:12,fps=10,hqdn3d=4:3:6:4'
Write-GalleryLoop '07-Wild-Shape' '../Media/bear' 'crop=352:252:120:8,fps=9,hqdn3d=7:5:10:8'
Write-GalleryLoop '09-Healing' '../Media/healing' 'fps=12,hqdn3d=3:2:5:4'
Write-GalleryLoop '06-Arcane-Gate' '../Media/gate' 'fps=9,scale=456:-2:flags=area,hqdn3d=7:5:10:8'
