param([string]$Destination)
# Register study-only choices with zero random weight. Keep shared genes intact.
$heads=@()
$faces=@()
$patches=@()
foreach($kind in 'Dwarf','Duergar','Goblin','Kobold','Gnome','Halfling'){
    $smallHead=$kind -in 'Gnome','Halfling'
    $gene=if($kind -in 'Dwarf','Duergar'){'RR_Stocky'}else{'RR_Small'}
    if($kind -in 'Dwarf','Goblin'){
        $patches+='<Operation Class="PatchOperationAdd"><xpath>Defs/GeneDef[defName="'+$gene+'"]</xpath><value><renderNodeProperties/></value></Operation>'
    }
    $heads+=@"
  <HeadTypeDef ParentName="AverageBase">
    <defName>Study_RR_$kind</defName>
    <graphicPath>FolkStudy/$kind/Face</graphicPath>
    <randomChosen>false</randomChosen>
    <requiredGenes><li>$gene</li></requiredGenes>
  </HeadTypeDef>
"@
    foreach($part in 'Head','Brow','Lid','Eyeball','Mouth'){
        if($smallHead -and $part -ne 'Head'){continue}
        $shader=switch($part){
            Head {'<shader>Map/CutoutSkin</shader><shaderColorOverride>Map/CutoutSkinOverride</shaderColorOverride>'}
            Eyeball {'<shader>Map/Transparent</shader><colorMode>whiteColor</colorMode><minColor>RGB(1,1,1)</minColor><maxColor>RGB(1,1,1)</maxColor>'}
            default {'<shader>Map/Transparent</shader>'}
        }
        $faces+=@"
  <FacialAnimation.${part}TypeDef>
    <defName>Study$kind$part</defName>
    <texPath>FolkStudy/$kind/$part</texPath>
    <probability>0</probability><enableUnisexTexPath>true</enableUnisexTexPath>
    $shader
  </FacialAnimation.${part}TypeDef>
"@
    }
    foreach($part in 'Trim','StaticEyes'){
        if($smallHead -and $part -eq 'Trim'){continue}
        $worker=if($part -eq 'Trim'){'ForgeTrim'}else{'NoAnimationEyes'}
        # Below Core's gene eyes (54) and artificial eyes (56).
        $layer=if($part -eq 'Trim'){68}else{53}
        $patches+=@"
  <Operation Class="PatchOperationAdd">
    <xpath>Defs/GeneDef[defName="$gene"]/renderNodeProperties</xpath>
    <value>
      <li>
        <nodeClass>PawnRenderNode_AttachmentHead</nodeClass>
        <workerClass>PawnRenderNodeWorker_FlipWhenCrawling</workerClass>
        <parentTagDef>Head</parentTagDef>
        <texPath>FolkStudy/$kind/$part</texPath>
        <subworkerClasses><li>$worker</li></subworkerClasses>
        <color>(255,255,255)</color><rotDrawMode>Fresh</rotDrawMode>
        <baseLayer>$layer</baseLayer>
      </li>
    </value>
  </Operation>
"@
    }
}
"<Defs>$heads</Defs>"|Set-Content "$Destination/Defs/ForgeHeads.xml"
"<Defs>$faces</Defs>"|Set-Content "$Destination/FA/Defs/Forge.xml"
@"
<Patch>
  <Operation Class="PatchOperationConditional">
    <xpath>Defs/GeneDef[defName="Brow_Heavy"]/renderNodeProperties/li</xpath>
    <match Class="PatchOperationAdd">
      <xpath>Defs/GeneDef[defName="Brow_Heavy"]/renderNodeProperties/li</xpath>
      <value><subworkerClasses><li>OriginalBrow</li></subworkerClasses></value>
    </match>
  </Operation>
  $patches
</Patch>
"@|Set-Content "$Destination/Patches/Forge.xml"
