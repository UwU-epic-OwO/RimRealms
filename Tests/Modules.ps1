# Legacy packages carry notices only. Both sets of gameplay assets ship in Core.
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
foreach($id in 'Ancestors','Bestiary'){
    $bridge="$root/Addons/RimRealms$id"
    $meta=([xml](Get-Content "$bridge/About/About.xml" -Raw)).ModMetaData
    if($meta.packageId -cne "rimrealms.$($id.ToLowerInvariant())" -or $meta.modDependencies.li.packageId -notcontains 'rimdnd.attributes' -or
       (Get-ChildItem $bridge -Directory | Where-Object Name -notin 'About','Languages')){throw "Unexpected legacy module content in $id"}
    $key=if($id -eq 'Ancestors'){'RR_AncestriesMigration'}else{'RR_BestiaryMigration'}
    foreach($lang in 'English','ChineseSimplified'){
        $notice=[xml](Get-Content "$bridge/Languages/$lang/Keyed/Migration.xml" -Raw)
        if(!$notice.LanguageData.$key){throw "Missing $lang migration notice for $id"}
    }
}
$folders=[xml](Get-Content "$root/LoadFolders.xml" -Raw)
if(!$folders.SelectSingleNode('//li[@IfModActive="ludeon.rimworld.biotech" and text()="Biotech/Ancestries"]')){throw 'Unconditional ancestry assets'}
if(!$folders.SelectSingleNode('//li[not(@*) and text()="Bestiary"]')){throw 'Bestiary must load without DLC'}
# RimWorld resolves XML by relative path within a mod. Two active folders
# with the same path silently shadow one another, even for distinct defNames.
foreach($biotech in $false,$true){
    $paths=@{}
    foreach($folder in $folders.SelectNodes('//li')){
        if(($folder.IfModActive -and !$biotech) -or ($folder.IfModNotActive -and $biotech)){continue}
        $base=if($folder.InnerText -eq '/'){$root}else{Join-Path $root $folder.InnerText}
        foreach($dir in 'Defs','Patches','Languages'){
            if(!(Test-Path "$base/$dir")){continue}
            foreach($xml in Get-ChildItem "$base/$dir" -Recurse -File -Filter '*.xml'){
                $key=[IO.Path]::GetRelativePath($base,$xml.FullName)
                if($paths.ContainsKey($key)){throw "Overlapping XML paths: $($paths[$key]) and $($xml.FullName)"}
                $paths[$key]=$xml.FullName
            }
        }
    }
}
foreach($pack in 'Biotech/Ancestries','Bestiary'){
    $path=Join-Path $root $pack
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
        if($defs.SelectSingleNode('/Defs/RimDND.CreatureProfileDef[not(packageId="rimdnd.attributes")]')){
            throw "Stale profile owner in $xmlFile"
        }
        foreach($def in $defs.SelectNodes('/Defs/*[defName]')){
            $prefix=$def.LocalName+'.'+$def.defName+'.'
            foreach($node in $def.SelectNodes('label|description|descriptionShort|arrivedLetter|letterLabel|letterText|tools/li/label|questDescriptionRules/rulesStrings|.//customLabel')){
                $parts=@()
                for($current=$node;$current -ne $def;$current=$current.ParentNode){
                    $name=$current.LocalName
                    if($name -eq 'li' -and $current.ParentNode.LocalName -eq 'tools'){$name=$current.label.Replace(' ','_')}
                    elseif($name -eq 'li'){$name=[string]([array]::IndexOf(@($current.ParentNode.SelectNodes('li')),$current))}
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
