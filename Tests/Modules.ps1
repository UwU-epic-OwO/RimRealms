# The old package supplies a migration notice only. Core loads the same assets through Biotech.
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$bridge="$root/Addons/RimRealmsAncestors"
$meta=([xml](Get-Content "$bridge/About/About.xml" -Raw)).ModMetaData
if($meta.packageId -ne 'rimrealms.ancestors' -or $meta.modDependencies.li.packageId -notcontains 'rimdnd.attributes' -or
   (Get-ChildItem $bridge -Directory | Where-Object Name -notin 'About','Languages')){throw 'Unexpected legacy module content'}
foreach($lang in 'English','ChineseSimplified'){
    $notice=[xml](Get-Content "$bridge/Languages/$lang/Keyed/Migration.xml" -Raw)
    if(!$notice.LanguageData.RR_AncestriesMigration){throw "Missing $lang migration notice"}
}
$folders=[xml](Get-Content "$root/LoadFolders.xml" -Raw)
if(!$folders.SelectSingleNode('//li[@IfModActive="ludeon.rimworld.biotech" and text()="Biotech/Ancestries"]')){throw 'Unconditional ancestry assets'}
foreach($pack in 'Biotech/Ancestries','Addons/RimRealmsBestiary'){
    $path=Join-Path $root $pack
    if($pack -like 'Addons/*'){
        $deps=([xml](Get-Content "$path/About/About.xml" -Raw)).ModMetaData.modDependencies.li.packageId
        if($deps -notcontains 'rimdnd.attributes' -or $deps -contains 'ludeon.rimworld.biotech'){throw "$pack prerequisites"}
    }
    if(Test-Path "$path/Assemblies"){throw "$pack duplicates the Core assembly"}
    $en=@{};$zh=@{};$injected=@{}
    foreach($set in 'English/Keyed','ChineseSimplified/Keyed','ChineseSimplified/DefInjected'){
        $target=if($set -eq 'English/Keyed'){$en}elseif($set -eq 'ChineseSimplified/Keyed'){$zh}else{$injected}
        foreach($xmlFile in Get-ChildItem "$path/Languages/$set" -Recurse -Filter *.xml){
            $lang=[xml](Get-Content $xmlFile.FullName -Raw -Encoding utf8)
            foreach($node in $lang.LanguageData.ChildNodes){
                if($node.NodeType -ne 'Element'){continue}
                if(!$node.InnerText.Trim()){throw "Empty $($node.Name)"}
                $target.Add(($xmlFile.Directory.Name+'.'+$node.Name),$node.InnerText)
            }
        }
    }
    function Test-Placeholders($a,$b,$key){
        $pattern='\{[\w]+\}|\[[\w]+\]'
        $left=[regex]::Matches($a,$pattern).Value|Sort-Object
        $right=[regex]::Matches($b,$pattern).Value|Sort-Object
        if(($left -join ' ') -cne ($right -join ' ')){throw "Substitution mismatch $key"}
    }
    if(!$en.Count -or $en.Count -ne $zh.Count){throw "$pack keyed language counts differ"}
    foreach($key in $en.Keys){
        if(!$zh.ContainsKey($key)){throw "Missing $key"}
        Test-Placeholders $en[$key] $zh[$key] $key
    }
    $fields=0
    foreach($xmlFile in Get-ChildItem "$path/Defs" -Recurse -Filter *.xml){
        $defs=[xml](Get-Content $xmlFile.FullName -Raw -Encoding utf8)
        if($pack -eq 'Biotech/Ancestries' -and $defs.SelectSingleNode('/Defs/RimDND.CreatureProfileDef[packageId!="rimdnd.attributes"]')){
            throw "Stale profile owner in $xmlFile"
        }
        foreach($def in $defs.SelectNodes('/Defs/*[defName]')){
            $prefix=$def.LocalName+'.'+$def.defName+'.'
            foreach($node in $def.SelectNodes('label|description|descriptionShort|arrivedLetter|letterLabel|letterText|questDescriptionRules/rulesStrings|.//customLabel')){
                $parts=@()
                for($current=$node;$current -ne $def;$current=$current.ParentNode){
                    $name=$current.LocalName
                    if($name -eq 'li'){$name=[string]([array]::IndexOf(@($current.ParentNode.SelectNodes('li')),$current))}
                    $parts=@($name)+$parts
                }
                $key=$prefix+($parts -join '.')
                if(!$injected.ContainsKey($key)){throw "Missing $key"}
                Test-Placeholders $node.InnerText $injected[$key] $key
                $fields++
            }
        }
    }
    if(!$fields -or $fields -ne $injected.Count){throw "$pack unmatched DefInjected keys: $fields / $($injected.Count)"}
    "PASS $pack — $fields translated fields, $($en.Count) bilingual keys"
}
