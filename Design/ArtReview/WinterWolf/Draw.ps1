# Local art study. Writes only to the sibling Pilot folder.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,PresentationFramework,WindowsBase
. "$PSScriptRoot/../../../Tools/SpriteDrawing.ps1"
$folder=Join-Path $PSScriptRoot Pilot
New-Item -ItemType Directory -Force $folder | Out-Null
$outline=$false
. "$PSScriptRoot/../../../Tools/CreaturePaint.ps1"
. "$PSScriptRoot/../../../Tools/WinterWolf.ps1"
foreach($dir in 'east','south','north'){
    $north=$dir -eq 'north'
    $visual=[Windows.Media.DrawingVisual]::new()
    $ctx=$visual.RenderOpen()
    $side=$dir -eq 'east'
    WinterWolf
    $ctx.Close()
    SaveSprite $visual 256 256 "$folder/WinterWolf_$dir.png"
}
