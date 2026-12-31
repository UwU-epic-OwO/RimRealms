# Copy a smoke-generated play scenario into a clean profile. Never edit the source.
param([Parameter(Mandatory)][string]$Source,[Parameter(Mandatory)][string]$SaveFolder)
$ErrorActionPreference='Stop'
$sourceFile=Get-Item -LiteralPath $Source
if($sourceFile.Extension -ne '.rws'){throw 'Expected a RimWorld save'}
$destination=Join-Path (Resolve-Path -LiteralPath $SaveFolder).Path $sourceFile.Name
$content=[IO.File]::ReadAllText($sourceFile.FullName)
# Only remove the known empty test components. The retail DLL has none of them.
foreach($type in 'GameProbe','GuideChecks','GoodberryChecks','FrontierChecks','FeatBrowserChecks','IndustryChecks'){
    $node='<li Class="RimDND.'+$type+'" />'
    if(!$content.Contains($node)){throw "Missing or nonempty test component $type"}
    $content=$content.Replace($node,'')
}
if($content -match 'Class="RimDND\.[^"]*(Checks|Probe)"'){throw 'Unexpected smoke component'}
$xml=[xml]$content
if($xml.savegame.meta.modIds.li -notcontains 'rimdnd.attributes'){throw 'Missing RimRealms'}
$stream=[IO.File]::Open($destination,[IO.FileMode]::CreateNew)
try{
    $bytes=[Text.Encoding]::UTF8.GetBytes($content)
    $stream.Write($bytes,0,$bytes.Length)
}finally{$stream.Dispose()}
Get-Item -LiteralPath $destination | Select-Object Name,Length
