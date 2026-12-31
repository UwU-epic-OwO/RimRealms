# Rebuild the ancestry textures without installing any of the gallery mods.
param([switch]$Check)
$ErrorActionPreference='Stop'
$root=(Resolve-Path "$PSScriptRoot/../..").Path
$stage="$root/Tests/Profile/PortraitDraw/$([guid]::NewGuid().ToString('N'))"
$output="$root/Biotech/Ancestries/Textures/RimRealms"
& "$PSScriptRoot/Folk/Draw.ps1" -Destination $stage
& "$PSScriptRoot/Dragonborn/Draw.ps1" -Destination $stage
Add-Type -AssemblyName System.Drawing
foreach($entry in @('FolkStudy','Folk',380),@('StudyDragon','Dragonborn',37)){
    $source,$name,$count=$entry
    $dir="$stage/Textures/$source"
    $files=@(Get-ChildItem -LiteralPath $dir -Recurse -File -Filter '*.png')
    if($files.Count -ne $count){throw "Review $source coverage, found $($files.Count) of $count"}
    foreach($file in $files){
        $relative=[IO.Path]::GetRelativePath($dir,$file.FullName)
        $target="$output/$name/$relative"
        if(!$Check){
            New-Item -ItemType Directory -Force -Path (Split-Path $target)|Out-Null
            Copy-Item -LiteralPath $file.FullName -Destination $target
        }
        if((Get-FileHash -LiteralPath $target).Hash -ne (Get-FileHash -LiteralPath $file.FullName).Hash){
            throw "Drawing differs from $target"
        }
        $image=[Drawing.Bitmap]::FromFile($target)
        try{
            if($image.Width -ne 512 -or $image.Height -ne 512 -or ![Drawing.Image]::IsAlphaPixelFormat($image.PixelFormat)){
                throw "Expected a 512px square with alpha in $target"
            }
        }finally{$image.Dispose()}
    }
    if(@(Get-ChildItem -LiteralPath "$output/$name" -Recurse -File).Count -ne $count){throw "Unexpected files in $output/$name"}
    "PASS $name ($count textures)"
}
