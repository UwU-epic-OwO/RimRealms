# Validate both optional mods against their own Def and translation trees.
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
foreach($pack in 'RimRealmsAncestors','RimRealmsBestiary'){
    $path=Join-Path $root "Addons/$pack"
    $meta=[xml](Get-Content "$path/About/About.xml" -Raw -Encoding utf8)
    $deps=$meta.ModMetaData.modDependencies.li.packageId
    if($deps -notcontains 'rimdnd.attributes' -or
       (($deps -contains 'ludeon.rimworld.biotech') -ne ($pack -eq 'RimRealmsAncestors'))){throw "$pack prerequisites"}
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
