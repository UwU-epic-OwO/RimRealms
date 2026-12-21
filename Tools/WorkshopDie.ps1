# Run with Windows PowerShell 5.1
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/.."
$dir=New-Item Tests/Profile/WorkshopDie -ItemType Directory -Force
Add-Type -Path "$PSScriptRoot/WorkshopDie.cs" -ReferencedAssemblies System.Drawing
[WorkshopDie]::Render((Resolve-Path About/Preview.png).Path,$dir.FullName)
ffmpeg -v error -y -framerate 16 -t 4 -i "$dir/f%03d.png" -filter_complex 'scale=448:252:flags=lanczos,split[p][q];[p]palettegen=max_colors=208[pal];[q][pal]paletteuse=dither=none:diff_mode=rectangle' -loop 0 Design/Workshop/RimRealms.gif
if ($LASTEXITCODE -or (Get-Item Design/Workshop/RimRealms.gif).Length -ge 1000000) { throw 'Check GIF size and encoding' }
