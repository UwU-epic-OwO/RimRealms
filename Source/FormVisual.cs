using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

// Only this pawn's transient graphics graph changes. Keep the original nodes in
// the tree so apparel, genes and wounds can continue to resolve their tags.
public sealed class HiddenBodyWorker : PawnRenderNodeWorker
{
    public override bool CanDrawNow(PawnRenderNode node,PawnDrawParms parms)=>false;
}

internal sealed class BorrowedBodyNode : PawnRenderNode
{
    readonly Graphic sprite;
    public BorrowedBodyNode(Pawn pawn,PawnRenderTree tree,Graphic sprite,Vector2 size,float layer,DrawData offset)
        :base(pawn,new PawnRenderNodeProperties{
            debugLabel="RimRealms · form",overrideMeshSize=size,baseLayer=layer,drawData=offset,
            skipFlag=RenderSkipFlagDefOf.None,workerClass=typeof(PawnRenderNodeWorker)
        },tree){this.sprite=sprite;}

    public override Graphic GraphicFor(Pawn pawn)=>sprite;
}

public sealed partial class OriginComp
{
    void RefreshFormVisual()=>Caster.Drawer?.renderer?.SetAllGraphicsDirty();

    // Drawers that run after the render tree cannot see HiddenBodyWorker.
    internal bool ReplacesPawnArt=>Replacement(out _,out _,out _);
    bool Replacement(out bool disguised,out bool wolf,out string spirit){
        disguised=wolf=false;
        spirit=null;
        if(Caster.Dead)return false;
        if(HasForm)return true;
        if(Caster is SummonedPawn {NativeSpiritBody:true})return false;
        disguised=Caster.RaceProps.Humanlike && (HasBoon("disguiseSelf") || HasBoon("seeming"));
        wolf=parent is SummonedPawn {SpiritId:"beast",RaceProps.Humanlike:true};
        spirit=parent is SummonedPawn pawn && pawn.Aspect!="beast"?pawn.Aspect:null;
        return disguised || wolf || spirit!=null;
    }

    public override List<PawnRenderNode> CompRenderNodes(){
        if(!Replacement(out var disguised,out var wolf,out var spirit))return null;
        var tree=Caster.Drawer?.renderer?.renderTree;
        var root=tree?.rootNode;
        if(root?.children==null || root.children.Length==0 || root.children[0] is BorrowedBodyNode)return null;
        var nodes=new List<PawnRenderNode>();
        void Add(Graphic g,Vector2 size,float layer,DrawData offset=null){
            if(g!=null)nodes.Add(new BorrowedBodyNode(Caster,tree,g,size,layer,offset){parent=root});
        }
        static DrawData Offset(float x,float z)=>DrawData.NewWithData(
            new DrawData.RotationalData{offset=new Vector3(0,0,z)},
            new DrawData.RotationalData{rotation=Rot4.East,offset=new Vector3(x,0,z)},
            new DrawData.RotationalData{rotation=Rot4.West,offset=new Vector3(-x,0,z)});
        if(spirit!=null){
            var size=Vector2.one*(spirit switch{
                "dragon"=>2.6f,"earth"=>1.88f,"construct" or "celestial" or "fiend"=>1.72f,"fey"=>1.35f,_=>1.48f
            });
            Add(GraphicDatabase.Get<Graphic_Multi>("Things/RimRealms/Spirits/"+(spirit=="simulacrum"?"aberration":spirit),
                ShaderDatabase.Cutout,size,spirit=="simulacrum"?new Color(.55f,.9f,1f):Color.white),size,0);
        }
        else if(IsMist){
            var cloud=GraphicDatabase.Get<Graphic_Single>("Things/Gas/GasCloudThickA",ShaderDatabase.Transparent,
                Vector2.one,new Color(.42f,.77f,.93f,.88f));
            var core=GraphicDatabase.Get<Graphic_Single>("Things/Mote/Smoke",ShaderDatabase.Transparent,
                Vector2.one,new Color(.88f,.97f,1f,.96f));
            Add(cloud,new Vector2(1.95f,1.42f),0);
            Add(core,new Vector2(1.22f,1.42f),2,Offset(0,.11f));
        }
        else if(disguised || FormRace?.race?.Humanlike==true){
            bool female=disguised?Caster.gender!=Gender.Female:Caster.gender==Gender.Female;
            string sex=female?"Female":"Male";
            var size=Vector2.one*1.5f;
            var head=Offset(female?.1f:.04f,.34f);
            Graphic Human(string path,Color color)=>GraphicDatabase.Get<Graphic_Multi>(
                "Things/Pawn/Humanlike/"+path,ShaderDatabase.Cutout,size,color);
            Add(Human("Apparel/Robe/Robe_"+sex,disguised?new Color(.57f,.29f,.66f):new Color(.34f,.54f,.62f)),size,0);
            Add(Human($"Heads/{sex}/{sex}_Average_Normal",new Color(.91f,.72f,.56f)),size,50,head);
            Add(Human(female?"Hairs/Princess":"Hairs/Gaston",new Color(.22f,.19f,.28f)),size,60,head);
        }
        else{
            var stages=(wolf?DefDatabase<ThingDef>.GetNamed("Wolf_Timber"):FormRace)?.race?.AnyPawnKind?.lifeStages;
            if(stages==null || stages.Count==0)return null;
            var adult=stages[stages.Count-1];
            var data=Caster.gender==Gender.Female?adult.femaleGraphicData??adult.bodyGraphicData:adult.bodyGraphicData;
            if(data==null)return null;
            Add(data.Graphic,data.drawSize,0);
        }
        if(nodes.Count==0)return null;
        var hidden=new PawnRenderNode_Parent(Caster,new PawnRenderNodeProperties_Parent{
            debugLabel="RimRealms · original body",workerClass=typeof(HiddenBodyWorker)
        },tree){parent=root,children=root.children};
        foreach(var child in hidden.children)child.parent=hidden;
        nodes.Add(hidden);
        root.children=nodes.ToArray();
        return null;
    }
}
