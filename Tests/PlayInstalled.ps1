# Interactive smoke check of the already installed build. Never replaces a
# mod, a game binary, a Workshop item or the player's normal ModsConfig.xml.
[CmdletBinding(SupportsShouldProcess)]
param(
    [string]$GameDir='D:\Steam\steamapps\common\RimWorld',
    [ValidateSet('Core','Ancestries','Bestiary','Both')][string]$Profile='Core',
    [switch]$QuickTest,
    [switch]$WithVEF,
    [switch]$Interactive
)
$ErrorActionPreference='Stop'
$game=(Resolve-Path -LiteralPath $GameDir).Path
$exe=Join-Path $game 'RimWorld.exe'
$version=(Get-Content -LiteralPath "$game/Version.txt" -First 1).Trim()
if(!(Test-Path -LiteralPath $exe -PathType Leaf) -or $version -notlike '1.7.*'){throw 'Select a RimWorld 1.7 installation.'}
$path=Join-Path $PSScriptRoot "Profile/Installed/$Profile"
foreach($dir in 'Profile','Profile/Installed',"Profile/Installed/$Profile","Profile/Installed/$Profile/Config"){
    $folder=Join-Path $PSScriptRoot $dir
    if((Test-Path -LiteralPath $folder) -and ((Get-Item -LiteralPath $folder).Attributes -band [IO.FileAttributes]::ReparsePoint)){
        throw "The test profile cannot point to another folder: $folder"
    }
}
$config=Join-Path $path 'Config/ModsConfig.xml'
$workshop=Join-Path (Split-Path (Split-Path $game)) 'workshop/content/294100'
$available=@{}
foreach($dir in "$game/Mods",$workshop){
    if(!(Test-Path -LiteralPath $dir)){continue}
    foreach($mod in Get-ChildItem -LiteralPath $dir -Directory){
        $meta=Join-Path $mod.FullName 'About/About.xml'
        if(!(Test-Path -LiteralPath $meta)){continue}
        try{$id=([xml](Get-Content -LiteralPath $meta -Raw)).ModMetaData.packageId}catch{continue}
        if($id -and !$available.ContainsKey($id)){$available[$id]=$mod.FullName}
    }
}
$ids=@('brrainz.harmony','ludeon.rimworld')
if($Profile -in 'Ancestries','Both'){$ids+='ludeon.rimworld.biotech'}
$vefId='oskarpotocki.vanillafactionsexpanded.core'
# A previously installed Core (through v0.3.1) still needs its declared dependencies.
if($available.ContainsKey('rimdnd.attributes')){
    $about=Join-Path $available['rimdnd.attributes'] 'About/About.xml'
    $installedDeps=([xml](Get-Content -LiteralPath $about -Raw)).ModMetaData.modDependencies.li.packageId
}
if($WithVEF -or $installedDeps -contains $vefId){$ids+=$vefId}
$ids+='rimdnd.attributes'
if($Profile -in 'Ancestries','Both'){$ids+='rimrealms.ancestors'}
if($Profile -in 'Bestiary','Both'){$ids+='rimrealms.bestiary'}
foreach($id in $ids){
    if(!$id.StartsWith('ludeon.') -and !$available.ContainsKey($id)){throw "Missing installed mod: $id. No game files were changed."}
}
$local=Join-Path $PSScriptRoot '../Assemblies/RimDND.dll'
$installed=Join-Path $available['rimdnd.attributes'] 'Assemblies/RimDND.dll'
if((Test-Path -LiteralPath $local) -and (!(Test-Path -LiteralPath $installed) -or
   (Get-FileHash -LiteralPath $installed).Hash -ne (Get-FileHash -LiteralPath $local).Hash)){
    Write-Warning 'Installed Core differs from this checkout. This launcher tests the installed version only.'
}
if(!$PSCmdlet.ShouldProcess($exe,"Open installed $Profile using $path")){return}
if(!$Interactive){throw 'Use -Interactive to open the game for manual playtesting, or -WhatIf to check prerequisites.'}
if(Get-Process RimWorld -ErrorAction SilentlyContinue){throw 'RimWorld is already running.'}
if(!(Test-Path -LiteralPath $config)){
    New-Item -ItemType Directory -Path (Split-Path $config) -Force|Out-Null
    $xml=[xml]'<ModsConfigData><version/><activeMods/><knownExpansions/></ModsConfigData>'
    $xml.SelectSingleNode('//version').InnerText=$version
    foreach($id in $ids){
        $li=$xml.CreateElement('li');$li.InnerText=$id
        $xml.SelectSingleNode('//activeMods').AppendChild($li)|Out-Null
    }
    foreach($dlc in 'Royalty','Ideology','Biotech','Anomaly','Odyssey'){
        if(Test-Path -LiteralPath "$game/Data/$dlc/About/About.xml"){
            $li=$xml.CreateElement('li');$li.InnerText='ludeon.rimworld.'+$dlc.ToLowerInvariant()
            $xml.SelectSingleNode('//knownExpansions').AppendChild($li)|Out-Null
        }
    }
    $xml.Save($config)
}
$arguments=@('-savedatafolder="'+$path+'"')
if($QuickTest){$arguments+='-quicktest'}
Start-Process -FilePath $exe -WorkingDirectory $game -ArgumentList $arguments -WindowStyle Normal
