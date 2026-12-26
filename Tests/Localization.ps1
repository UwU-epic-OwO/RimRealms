$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
function Read-LanguageMap([string]$directory) {
    $map=[Collections.Generic.Dictionary[string,string]]::new([StringComparer]::Ordinal)
    foreach($file in Get-ChildItem $directory -Filter '*.xml' -Recurse){
        $data=[xml](Get-Content $file.FullName -Raw -Encoding utf8)
        foreach($node in $data.LanguageData.ChildNodes){
            if($node.NodeType -ne 'Element'){continue}
            if([string]::IsNullOrWhiteSpace($node.InnerText)){throw "Empty $($node.Name)"}
            $map.Add(($file.Directory.Name+"."+$node.Name),$node.InnerText)
        }
    }
    return $map
}
$english=Read-LanguageMap "$root/Languages/English/Keyed"
$chinese=Read-LanguageMap "$root/Languages/ChineseSimplified/Keyed"
if($english.Count -ne $chinese.Count){throw 'Keyed language counts differ'}
foreach($id in $english.Keys){
    if(!$chinese.ContainsKey($id)){throw "Missing translation of $id"}
    $pattern='\{\d+\}'
    $en=[regex]::Matches($english[$id],$pattern).Value | Sort-Object
    $cn=[regex]::Matches($chinese[$id],$pattern).Value | Sort-Object
    if(($en -join ' ') -cne ($cn -join ' ')){throw "Substitution mismatch for $id"}
}
$rules=Get-Content "$root/Source/Core/SetupRules.cs" -Raw -Encoding utf8
$helpKeys=[regex]::Matches($rules,'RRHelp_\w+').Value | Sort-Object -Unique
foreach($key in $helpKeys){
    if(!$english.ContainsKey("Keyed.$key")){throw "Missing settings help for $key"}
}
foreach($control in [regex]::Matches($rules,'(?:Select|Toggle|Sources)\("([^"]+)"')){
    if(!$control.Groups[1].Value.StartsWith('RRHelp_')){throw "Missing tooltip on $($control.Value)"}
}
foreach($key in $english.Keys){
    if($key.StartsWith('Keyed.RRHelp_') -and $key.Substring(6) -cnotin $helpKeys){throw "Unused tooltip $key"}
}
"PASS $($helpKeys.Count) bilingual settings tips"
$defs=Read-LanguageMap "$root/Languages/ChineseSimplified/DefInjected"
$genes=Read-LanguageMap "$root/Biotech/Languages/ChineseSimplified/DefInjected"
if(!$defs.Count -or !$genes.Count){throw 'Missing DefInjected strings'}
$folders=[xml](Get-Content "$root/LoadFolders.xml" -Raw)
if(!$folders.SelectSingleNode('//li[@IfModActive="ludeon.rimworld.biotech" and text()="Biotech"]')){throw 'Biotech translations must be conditional'}
"PASS $($english.Count) matching English and Chinese keys, substitution tokens, $($defs.Count) base and $($genes.Count) optional translations"
