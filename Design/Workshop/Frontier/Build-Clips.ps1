$ErrorActionPreference='Stop'
$dst="Design/Workshop/Frontier"
$src="Tests/Profile/Frontier"
$out="Tests/Profile/WPBuild"
function Write-FolioGif($name,$filters,$argsIn,[switch]$Live) {
  $palette=if($Live){'max_colors=112:stats_mode=full:reserve_transparent=1'}else{'stats_mode=full:reserve_transparent=1'}
  $dither=if($Live){'none'}else{'bayer:bayer_scale=3'}
  & ffmpeg -hide_banner -loglevel error -y @argsIn -filter_complex "$filters,split[clip][colors];[colors]palettegen=$palette[palette];[clip][palette]paletteuse=dither=${dither}:diff_mode=rectangle" -loop 0 "$dst/$name.gif"
  if($LASTEXITCODE){throw $name}
  (Get-Item "$dst/$name.gif").Length
}
function Write-Sequence($name,$filter,$sequence) {
    $list=foreach($v in $sequence){
        "file '"+(Resolve-Path -LiteralPath $v[0]).Path.Replace('\','/')+"'"
        "duration "+$v[1]
    }
    $list+=$list[-2]
    Set-Content -LiteralPath "$out/frames.txt" -Value $list -Encoding utf8NoBOM
    Write-FolioGif $name $filter @('-f','concat','-safe','0','-i',"$out/frames.txt",'-fps_mode','vfr')
}
foreach($lang in 'en','zh'){
  $local=$lang -eq 'zh'
  $suffix=if($local){'-ZH'}else{'-EN'}
  $page=if($local){"$src/WPfeatZH"}else{"$src/WPfeat"}
  $prefix="$out/$lang"
  Write-Sequence "Kin$suffix" "scale=840:-2:flags=lanczos" @(
     @("${prefix}02-Lineages.png",2.2),@("${prefix}face45.png",1.2),@("${prefix}face53.png",0.72),@("${prefix}face18.png",1.2),@("${prefix}02-Lineages.png",1.2),@("${prefix}face80.png",1.6),@("${prefix}face96.png",1.2),@("${prefix}face80.png",1.2))
  Write-Sequence "Creatures$suffix" "scale=820:-2:flags=lanczos" @(
     @("${prefix}beast1.png",2.2),@("${prefix}03-Bestiary.png",2.1),@("${prefix}beast2.png",1.3),@("${prefix}03-Bestiary.png",1.6))
  Write-Sequence "Feats$suffix" "crop=1410:950:256:19,scale=900:-2:flags=lanczos" @(
     @("$page/Review.png",1.3),@("$page/Grid.png",2.2),@("$page/Filter.png",2.6),@("$page/Staged.png",2.1))
  Write-Sequence "Welcome$suffix" "scale=800:-2:flags=lanczos" @(
     @("${prefix}00-Frontier.png",2.4),@("${prefix}cover45.png",1.2),@("${prefix}cover96.png",1.3),@("${prefix}cover80.png",1.9))
}
Write-FolioGif -Live "Skywyrm" "trim=end_frame=91,fps=12.5,crop=1060:544:430:238,scale=568:-2:flags=bicubic,hqdn3d=6:4:6:4" @('-framerate',20,'-start_number',5,'-i',"$src/WPSky/shot%05d.png")
Write-FolioGif -Live "Tail" "trim=end_frame=41,fps=12.5,crop=842:448:539:282,scale=524:-2:flags=bicubic,hqdn3d=6:4:6:4" @('-framerate',18,'-start_number',256,'-i',"$src/WPSky/shot%05d.png")

foreach($lang in 'EN','ZH'){
  $zh=$lang -eq 'ZH'
  $gallery=if($zh){"$dst/Gallery-ZH"}else{"$dst/Gallery"}
  $v=if($zh){'WPVaultB'}else{'WPEVault'}
  $p=if($zh){'WPfeatZH'}else{'WPfeat'}
  & ffmpeg -v error -y -i "$src/$v/board.png" -vf "crop=1360:906:280:38" -frames:v 1 -q:v 2 "$gallery/08-Briefing.jpg"
  & ffmpeg -v error -y -i "$src/$p/Filter.png" -vf "crop=1410:950:256:19" -frames:v 1 -q:v 2 "$gallery/09-Feat-browser.jpg"
  & ffmpeg -v error -y -i "$src/WPSky/shot00018.png" -vf "crop=1260:614:330:193" -frames:v 1 -q:v 2 "$gallery/10-Breath.jpg"
  if($LASTEXITCODE){throw 'Still export failed'}
}
