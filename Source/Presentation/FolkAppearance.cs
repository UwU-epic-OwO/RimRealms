using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

// Resolve the drawing at render time. No saved head, hair, beard or gene changes.
[StaticConstructorOnStartup]
internal static class FolkAppearance
{
    internal const string Root="RimRealms/Folk/";
    static readonly Dictionary<string,HeadTypeDef> heads=new();
    static FolkAppearance(){
        if(!ModsConfig.BiotechActive)return;
        foreach(var head in DefDatabase<HeadTypeDef>.AllDefsListForReading)
            if(Ancestry.Native(head) && head.defName.StartsWith("RR_Head",StringComparison.Ordinal))
                heads.Add(head.defName.Substring(7),head);
        if(heads.Count==0)return;
        var h=new Harmony("rimrealms.folk");
        h.Patch(AccessTools.Method(typeof(HeadTypeDef),"GetGraphic"),prefix:new HarmonyMethod(typeof(FolkAppearance),nameof(Graphic)));
        h.Patch(AccessTools.Method(typeof(PawnRenderNodeWorker),"OffsetFor"),postfix:new HarmonyMethod(typeof(FolkAppearance),nameof(Fit)));
        h.Patch(AccessTools.Method(typeof(PawnGenerator),"GenerateBodyType"),postfix:new HarmonyMethod(typeof(FolkAppearance),nameof(Body)));
        FolkAnimation.Install(h);
    }
    internal static string Race(Pawn p)=>p?.def==ThingDefOf.Human && p.genes is {hybrid:false,UniqueXenotype:false} genes &&
        Ancestry.Native(genes.Xenotype) ? genes.Xenotype.defName : null;

    internal static string Head(Pawn p){
        if(Race(p) is not string race || p.DevelopmentalStage!=DevelopmentalStage.Adult)return null;
        string kind=race switch{
            "RR_Orc"=>p.gender==Gender.Female?"OrcF":"Orc",
            "RR_Goliath"=>p.gender==Gender.Female?"GoliathF":"Goliath",
            "RR_Dwarf"=>"Dwarf","RR_Gnome"=>"Gnome","RR_Halfling"=>"Halfling",
            "RR_Kobold"=>"Kobold","RR_Goblin"=>"Goblin","RR_Dragonborn"=>"Dragonborn",_=>null
        };
        return kind!=null && heads.TryGetValue(kind,out var head) && p.genes.HasActiveGene(head.requiredGenes[0])?kind:null;
    }
    static bool Graphic(HeadTypeDef __instance,Pawn __0,Color __1,ref Graphic_Multi __result){
        if(Head(__0) is not string kind || heads[kind]==__instance)return true;
        __result=heads[kind].GetGraphic(__0,__1);
        return false;
    }
    static void Body(Pawn __0){
        if(__0?.story==null || Race(__0) is not string race || __0.DevelopmentalStage!=DevelopmentalStage.Adult)return;
        var current=__0.story.bodyType;
        if(current!=BodyTypeDefOf.Female && current!=BodyTypeDefOf.Male && current!=BodyTypeDefOf.Thin &&
            current!=BodyTypeDefOf.Fat && current!=BodyTypeDefOf.Hulk)return;
        var standard=__0.gender==Gender.Female?BodyTypeDefOf.Female:BodyTypeDefOf.Male;
        __0.story.bodyType=race switch{
            "RR_Elf" when current==BodyTypeDefOf.Hulk || current==BodyTypeDefOf.Fat=>standard,
            "RR_Gnome" or "RR_Halfling" when current==BodyTypeDefOf.Hulk=>standard,
            "RR_Dwarf" when current==BodyTypeDefOf.Thin=>standard,
            "RR_Orc" or "RR_Goliath"=>BodyTypeDefOf.Hulk,_=>current
        };
    }
    static void Fit(PawnRenderNode __0,PawnDrawParms __1,ref Vector3 __result){
        FolkEyeFit.Align(__0,__1,ref __result);
        if(__0.apparel?.def.defName=="Apparel_SimpleHelmet")
            __result.z+=Head(__1.pawn) switch{
                "Dragonborn"=>.13f,"Dwarf" or "Goblin" or "Kobold"=>.115f,
                "Orc" or "OrcF" or "Goliath" or "GoliathF"=>.10f,_=>0f
            };
    }
    internal static string Part(Pawn p,string gene)=>(Race(p),gene) switch{
        ("RR_Elf","Ears_Pointed")=>"Elf",
        ("RR_Gnome","Ears_Pointed")=>"Gnome",
        ("RR_Tiefling","Headbone_MiniHorns")=>p.GetComp<OriginComp>()?.Lineage("Tiefling") switch{
            "Abyssal"=>"Ram","Chthonic"=>"Sweep",_=>"Horns"
        },
        ("RR_Tiefling","Tail_Smooth")=>"Tail",
        ("RR_Orc","RR_Tusks")=>p.gender==Gender.Female?"TusksF":"Tusks",
        ("RR_Goliath","RR_Marks")=>p.gender==Gender.Female?"MarksF":"Marks",
        ("RR_Aasimar","RR_Halo")=>"Halo",_=>null
    };
}

public sealed class OriginalFolkArt : PawnRenderSubWorker
{
    public override bool CanDrawNowSub(PawnRenderNode node,PawnDrawParms parms)=>FolkAppearance.Part(parms.pawn,node.gene?.def.defName)==null;
}
public sealed class NewFolkArt : PawnRenderSubWorker
{
    public override bool CanDrawNowSub(PawnRenderNode node,PawnDrawParms parms)=>
        FolkAppearance.Part(parms.pawn,node.gene?.def.defName) is string part && node.Props.texPath==FolkAppearance.Root+part;
}
public sealed class NoAnimationEyes : PawnRenderSubWorker
{
    public override bool CanDrawNowSub(PawnRenderNode node,PawnDrawParms parms)=>
        !FolkAnimation.Active && FolkAppearance.Head(parms.pawn) is string head && node.Props.texPath==FolkAppearance.Root+head+"/StaticEyes";
}
public sealed class ForgeTrim : PawnRenderSubWorker
{
    internal static bool Beard(Pawn p)=>p.style?.beardDef is {} beard && beard!=BeardDefOf.NoBeard;
    public override bool CanDrawNowSub(PawnRenderNode node,PawnDrawParms parms)=>
        FolkAppearance.Head(parms.pawn) is string head && (head!="Dwarf" || Beard(parms.pawn)) &&
        node.Props.texPath==FolkAppearance.Root+head+"/Trim";
}
public sealed class OriginalBrow : PawnRenderSubWorker
{
    public override bool CanDrawNowSub(PawnRenderNode node,PawnDrawParms parms)=>FolkAppearance.Head(parms.pawn) is not ("Dwarf" or "Goblin" or "Kobold");
}
public sealed class DragonVisor : PawnRenderSubWorker
{
    public override bool CanDrawNowSub(PawnRenderNode node,PawnDrawParms parms)=>FolkAppearance.Head(parms.pawn)=="Dragonborn" &&
        PawnRenderNodeWorker_Apparel_Head.HeadgearVisible(parms) && parms.pawn.apparel.WornApparel.Any(a=>a.def.defName=="Apparel_PowerArmorHelmet");
}
public sealed class FolkHair : PawnRenderSubWorker
{
    public override bool CanDrawNowSub(PawnRenderNode node,PawnDrawParms parms)=>FolkAppearance.Head(parms.pawn) switch{
        "Dragonborn" or "Kobold"=>false,"Dwarf" or "Goblin"=>node is not PawnRenderNode_Beard,_=>true
    };
}
public sealed class DragonRidges : PawnRenderSubWorker
{
    public override bool CanDrawNowSub(PawnRenderNode node,PawnDrawParms parms)=>FolkAppearance.Head(parms.pawn)!="Dragonborn";
}
public sealed class SpadeTail : PawnRenderNode
{
    public SpadeTail(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree) : base(pawn, props, tree)
    {
    }

    protected override IEnumerable<Graphic> GraphicsFor(Pawn pawn)
    {
        for (int i = 0; i <= 12; i++)
            yield return GraphicDatabase.Get<Graphic_Multi>("RimRealms/Folk/Tail" + i, ShaderFor(pawn), Vector2.one, ColorFor(pawn));
    }
}

public sealed class SpadeMotion : PawnRenderNodeWorker_AttachmentBody
{
    protected override Graphic GetGraphic(PawnRenderNode node, PawnDrawParms parms)
    {
        if (node.Graphics.Count < 13)
            return base.GetGraphic(node, parms);
        var pawn = parms.pawn;
        if (parms.Portrait || parms.dead || parms.facing.IsHorizontal)
            return node.Graphics[6];
        int tick = Find.TickManager.TicksGame;
        var frame = (int)Math.Round(6 + 6 * Math.Sin((tick + pawn.thingIDNumber * 13L) * Math.PI / 90));
        return node.Graphics[frame];
    }
}

public sealed class SkipDuplicateJaw : PawnRenderSubWorker
{
    public override bool CanDrawNowSub(PawnRenderNode node, PawnDrawParms parms) => FolkAppearance.Head(parms.pawn) is not ("Orc" or "OrcF");
}

public sealed class TailRoot : PawnRenderSubWorker
{
    public override bool CanDrawNowSub(PawnRenderNode node, PawnDrawParms parms) => FolkAppearance.Part(parms.pawn, node.gene?.def.defName) == "Tail";
}
internal static class FolkEyeFit
{


    public static void Align(PawnRenderNode node, PawnDrawParms parms, ref Vector3 offset)
    {
        // NL replaces organic eyes, but the bionic plate still uses the Core anchor.
        if (node.Props is not PawnRenderNodeProperties_Eye || parms.facing == Rot4.North ||
            (FolkAnimation.Active && node.hediff?.def.defName != "BionicEye"))
            return;
        var head = FolkAppearance.Head(parms.pawn);
        (int front, int profile, int y) = head switch
        {
            "Dragonborn" => (107,148,122),
            "Gnome" or "Halfling" => (111,153,135),
            "Orc" or "OrcF" or "Goliath" or "GoliathF" => (111,154,133),
            "Dwarf" => (109,153,132),
            "Goblin" => (109,152,132),
            "Kobold" => (109,144,132),
            _ => (0,0,0)
        };
        if (y == 0) return;
        const float unit = 1.5f / 256;
        bool side = parms.facing != Rot4.South;
        bool left = side ? parms.facing == Rot4.West :
            (node.bodyPart?.woundAnchorTag ?? node.Props.anchorTag) == "RightEye";
        // The lens is off-center in Core's BionicEye plate. Compare the lens
        // itself with the untreated pupil, independently of the outer casing.
        bool bionic = node.hediff?.def.defName == "BionicEye";
        float dx = side ? (profile - 128) * unit - .15f : (128 - front) * unit - .095f;
        if (bionic) dx += side ? -.034f : .018f;
        offset.x += left ? -dx : dx;
        offset.z += (128 - y) * unit + (side ? .09f : .07f);
        if (bionic) offset.z += side ? -.012f : .004f;
    }
}
