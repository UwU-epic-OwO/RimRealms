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
function Assert-TranslationPairs($module,$english,$chinese) {
    if($english.Count -ne $chinese.Count){throw "Keyed language counts differ in $module"}
    $fragments=[Collections.Generic.Dictionary[string,string]]::new([StringComparer]::Ordinal)
    foreach($id in $english.Keys){
        if(!$chinese.ContainsKey($id)){throw "Missing translation of $id"}
        $pattern='\{[0-9]+(?:,[^}:]+)?(?::[^}]+)?\}'
        $en=[regex]::Matches($english[$id],$pattern).Value | Sort-Object
        $cn=[regex]::Matches($chinese[$id],$pattern).Value | Sort-Object
        if(($en -join ' ') -cne ($cn -join ' ')){throw "Substitution mismatch for $id"}
        # Compare values as a multiset. Chinese often reverses "from" and "to".
        $percent='(?:[0-9]+(?:\.[0-9]+)?|\{[0-9]+\})?%'
        $enRates=[regex]::Matches($english[$id],$percent).Value | Sort-Object
        $cnRates=[regex]::Matches($chinese[$id],$percent).Value | Sort-Object
        if(($enRates -join ' ') -cne ($cnRates -join ' ')){throw "Percentage mismatch for $id"}
        # Only RRText_ uses English as its lookup key. Direct keys may
        # intentionally distinguish a spell from a school with the same name.
        if($id.StartsWith('Keyed.RRText_')){
            $phrase=$english[$id]
            if($fragments.ContainsKey($phrase) -and $fragments[$phrase] -cne $chinese[$id]){
                throw "Conflicting fragment translations for $id ($phrase)"
            }
            $fragments[$phrase]=$chinese[$id]
        }
    }
    "PASS $module bilingual keys and arguments ($($english.Count))"
}
Assert-TranslationPairs Core $english $chinese
$guide=Get-Content "$root/Source/UI/Guide.cs" -Raw
$chapterBlock=[regex]::Match($guide,'(?s)string\[\] Chapters\s*=\s*\{([^}]+)\}').Groups[1].Value
$chapters=[regex]::Matches($chapterBlock,'"([A-Za-z]+)"') | ForEach-Object { $_.Groups[1].Value }
if(!$chapters -or ($chapters | Sort-Object -Unique).Count -ne $chapters.Count){throw 'Missing or duplicate guide chapter IDs'}
foreach($id in $chapters){
    $key="Keyed.RR_Guide_$id"
    foreach($language in $english,$chinese){
        if(!$language[$key]){throw "Missing guide title $id"}
        $lines=$language[$key+'Text'] -split '\\n'
        if($lines.Count -ne 6){throw "Expected three guide sections for $id"}
        for($i=0;$i -lt $lines.Count;$i++){
            if(!$lines[$i].Trim('#',' ').Length -or $lines[$i].StartsWith('#') -ne ($i%2 -eq 0)){
                throw "Check guide heading and body in $id at line $i"
            }
        }
    }
}
"PASS $($chapters.Count) bilingual guide chapters"
$known=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
foreach($key in $english.Keys){[void]$known.Add($key)}
foreach($module in @(Get-Item "$root/Biotech/Ancestries","$root/Bestiary","$root/WithoutBiotech") + @(Get-ChildItem "$root/Addons" -Directory)){
    $folder=Join-Path $module.FullName 'Languages'
    if(!(Test-Path "$folder/English/Keyed")){continue}
    $en=Read-LanguageMap "$folder/English/Keyed"
    $zh=Read-LanguageMap "$folder/ChineseSimplified/Keyed"
    Assert-TranslationPairs $module.Name $en $zh
    foreach($key in $en.Keys){[void]$known.Add($key)}
}
# A literal key can be absent in both languages. Dynamic keys and English
# fragment lookups still require a runtime check with real parameters.
$direct=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
foreach($file in Get-ChildItem "$root/Source" -Recurse -Filter '*.cs'){
    $code=Get-Content $file.FullName -Raw -Encoding utf8
    foreach($match in [regex]::Matches($code,'"(RR\w+|RimDND_\w+|RimRealms_\w+)"\s*\.Translate\(')){
        $key=$match.Groups[1].Value
        if(!$known.Contains("Keyed.$key")){throw "Missing literal translation $key in $($file.Name)"}
        [void]$direct.Add($key)
    }
}
"PASS $($direct.Count) literal translation references"
$rules=Get-Content "$root/Source/Core/SetupRules.cs" -Raw -Encoding utf8
$rules+="`n"+(Get-Content "$root/Source/UI/RaidSettings.cs" -Raw -Encoding utf8)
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
