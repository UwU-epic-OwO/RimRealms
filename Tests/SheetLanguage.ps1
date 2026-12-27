param([string]$GameDir='D:\Steam\steamapps\common\RimWorld')
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
[void][Reflection.Assembly]::LoadFrom("$GameDir\Assembly-CSharp.dll")
$a=[Reflection.Assembly]::LoadFrom("$root\Assemblies\RimDND.dll")
function Read-GameLanguage($folder){
 $lang=[Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([Verse.LoadedLanguage])
 $lang.keyedReplacements=[Verse.LoadedLanguage].GetField('keyedReplacements').FieldType::new()
 foreach($file in Get-ChildItem "$root/Languages/$folder/Keyed/*.xml"){
  foreach($node in ([xml](Get-Content $file -Raw -Encoding utf8)).LanguageData.ChildNodes){
   if($node.Name -notlike 'RRText_*' -and $node.Name -notmatch '^RR_(Ratkin|Milira|Wolfein|Rabbie|Bun|Kiiro|Kurin|Miho|MoeLotl|Revia|Monolyn|Cinder)'){continue}
   $v=[Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([Verse.LoadedLanguage+KeyedReplacement])
   $v.value=$node.InnerText.Replace('\n',"`n")
   $lang.keyedReplacements.Add($node.Name,$v)
  }
 }
 return $lang
}
[Verse.LanguageDatabase]::defaultLanguage=Read-GameLanguage English
[Verse.LanguageDatabase]::activeLanguage=Read-GameLanguage ChineseSimplified
$display=$a.GetType('RimDND.DisplayText').GetMethod('Get')
$milestones=$a.GetType('RimDND.AttributeTab').GetMethod('Milestones',[Reflection.BindingFlags]'NonPublic,Static')
function Assert-Translated([string]$line){
 $result=$display.Invoke($null,@($line))
 if($result -cmatch '[a-zA-Z]{2,}'){throw "Untranslated: $result"}
 $result
}
foreach($family in 'Tiefling','Elf','Gnome','Aasimar','Orc','Dwarf','Human','Dragonborn','Tabaxi','Halfling','Goliath'){
 Assert-Translated $milestones.Invoke($null,@($family,'Cloud'))
}
foreach($line in 'Ember scales resist fire.','Ember scales resist poison.','Ember scales resist necrotic damage.','Allocate points (+2)','Requires a reusable focus worth 400 silver in reachable colony storage. 1 gold counts as 10 silver. Forbidden and reserved stacks are excluded.','Requires components worth 25 silver in reachable colony storage. 1 gold counts as 10 silver. Forbidden and reserved stacks are excluded.'){
 Assert-Translated $line
}
$origin=$a.GetType('RimDND.OriginComp')
$flags=[Reflection.BindingFlags]'NonPublic,Static'
$paths=$origin.GetField('paths',$flags).GetValue($null)
$describe=$origin.GetMethod('HeritageText',$flags)
$allies=$origin.GetField('alliedPaths',$flags).GetValue($null)
foreach($family in @($paths.Keys)+@($allies.Keys)){
 if($allies.ContainsKey($family)){
  Assert-Translated $family | Out-Null
  # Provider powers use live Verse keyed strings instead of milestone templates.
  foreach($suffix in 'Traits','Power','Auto','Effect'){
   $key="RR_$family$suffix"
   $value=[Verse.LanguageDatabase]::activeLanguage.keyedReplacements[$key].value
   if(!$value -or $value -cmatch '[a-zA-Z]{2,}'){throw "Missing Chinese provider text for $key"}
  }
  continue
 }
 foreach($path in $paths[$family]){
  Assert-Translated $milestones.Invoke($null,@($family,$path)) | Out-Null
  # Dragonborn also uses live Verse.Translate keys for the breath geometry.
  if($family -ne 'Dragonborn'){Assert-Translated $describe.Invoke($null,@($family,$path)) | Out-Null}
 }
}
foreach($element in 'cold','acid','fire','lightning','poison'){
 Assert-Translated "Ember scales resist $element. With the breath gene, exhale the same element." | Out-Null
}
foreach($line in '2 ability points left','Abilities   +2','Raise Dexterity by 1','Apply 2 points','Mage Armor · 123s','Sharp 106%   ·   Blunt 45%   ·   Heat 54%','TELEPORTATION CIRCLE'){
 Assert-Translated $line | Out-Null
}
'PASS ancestry paths, spell materials, active effects and ability points'
