# Run each variant in a fresh PowerShell process, with and without -WithVEF.
param([switch]$WithVEF,[string]$GameDir='D:\Steam\steamapps\common\RimWorld',
      [string]$WorkshopDir='D:\Steam\steamapps\workshop\content\294100')
$ErrorActionPreference='Stop'
$game=$GameDir
[void][Reflection.Assembly]::LoadFrom("$game\Assembly-CSharp.dll")
if($WithVEF){$provider=[Reflection.Assembly]::LoadFrom("$WorkshopDir\2023507013\1.7\Assemblies\VEF.dll")}
$a=[Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot/../Assemblies/RimDND.dll"))
if($a.GetReferencedAssemblies().Name -contains 'VEF'){throw 'Unexpected hard dependency'}
$opt=$a.GetType("RimDND.OptionalShields",$true)
$gear=[System.Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject([Verse.ThingWithComps])
$list=[System.Collections.Generic.List[Verse.ThingComp]]::new()
[Verse.ThingWithComps].GetField('comps','NonPublic,Instance').SetValue($gear,$list)
function Test-Detection([bool]$physical,[bool]$bubble){
 foreach($name in 'IsPhysical','IsBubble'){
 $expected=if($name -eq 'IsPhysical'){$physical}else{$bubble}
 if($opt.GetMethod($name,[Reflection.BindingFlags]'NonPublic,Static').Invoke($null,@($gear)) -ne $expected){throw "$name expected $expected"}
 }
}
Test-Detection $false $false
$list.Add([RimWorld.CompShield]::new())
Test-Detection $false $false
$list.Clear()
if($WithVEF){
 $comp=[Activator]::CreateInstance($provider.GetType("VEF.Apparels.CompShieldBubble"))
 [Verse.ThingComp].GetField('parent').SetValue($comp,$gear)
 $list.Add($comp)
 Test-Detection $false $true
 $list.Clear()
 $comp=[Activator]::CreateInstance($provider.GetType("VEF.Apparels.CompShield"))
 [Verse.ThingComp].GetField('parent').SetValue($comp,$gear)
 $list.Add($comp)
 $provider.GetType('VEF.Apparels.CompShield').GetField('equippedOffHand').SetValue($comp,$false)
 Test-Detection $false $false
 $provider.GetType('VEF.Apparels.CompShield').GetField('equippedOffHand').SetValue($comp,$true)
 Test-Detection $true $false
}
"PASS VEF=$WithVEF"
