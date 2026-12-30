using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    bool haloEnabled;
    Map haloMap;
    IntVec3 haloAt;
    int haloHandle,haloRadius;
    bool LanternActive=>PersonalFolk("Monolyn") && HasHeritage("Monolyn");
    internal bool HaloLit=>haloMap!=null;
    bool Expresses(string id){
        if(!Heritage.NativeEnabled || Caster.genes==null)return false;
        foreach(var gene in Caster.genes.GenesListForReading)
            if(gene.def.defName==id && gene.Active)return true;
        return false;
    }
    internal bool HasHalo=>HasHeritage("Aasimar") && Expresses("RR_Halo");
    internal void ClearHalo(){
        if(haloMap==null)return;
        haloMap.glowGrid.DeregisterCustomGlower(haloHandle);
        haloMap=null;
    }
    internal void UpdateHalo(){
        if(!Caster.Spawned || Caster.Dead || !(LanternActive || haloEnabled && HasHalo || LampActive) ||
            Caster.IsPsychologicallyInvisible() || Controlled(Condition.Veiled)){
            ClearHalo();
            return;
        }
        int radius=LanternActive?6:haloEnabled && HasHalo?5:4;
        if(haloMap==Caster.Map && haloAt==Caster.Position && haloRadius==radius)return;
        haloRadius=radius;
        ClearHalo();
        haloAt=Caster.Position;
        haloHandle=Caster.Map.glowGrid.RegisterCustomGlower(haloAt,haloRadius,new ColorInt(220,191,128));
        haloMap=Caster.Map;
    }
    internal int ScaleClimate(bool cold){
        if(HasForm || !Expresses("RR_EmberScales"))return 0;
        if(HasHeritage("Tiefling"))return !cold && Lineage("Tiefling")=="Infernal"?10:0;
        if(!HasHeritage("Dragonborn"))return 0;
        return GiantResistance switch{
            DamageFamily.Cold when cold=>-20,DamageFamily.Fire when !cold=>15,_=>0
        };
    }
}

public sealed class BurrowerPart : StatPart
{
    readonly GeneDef gene=DefDatabase<GeneDef>.GetNamed("RR_Burrower");
    bool Applies(StatRequest req)=>req.Thing is Pawn p && p.Spawned && p.genes?.HasActiveGene(gene)==true &&
        p.Position.GetRoof(p.Map)?.isThickRoof==true;
    public override void TransformValue(StatRequest req,ref float val){
        if(Applies(req))val*=1.2f;
    }
    public override string ExplanationPart(StatRequest req)=>Applies(req)?gene.LabelCap+"  +20%":null;
}

public sealed class ScaleClimatePart : StatPart
{
    int Adjustment(StatRequest req)=>req.Thing is Pawn p && p.def==ThingDefOf.Human &&
        p.GetComp<OriginComp>() is {} c?c.ScaleClimate(parentStat==StatDefOf.ComfyTemperatureMin):0;
    public override void TransformValue(StatRequest req,ref float val)=>val+=Adjustment(req);
    public override string ExplanationPart(StatRequest req){
        int change=Adjustment(req);
        return change==0?null:"RR_ScaleClimate".Translate().ToString()+"  "+change.ToString("+0;-0")+" °C";
    }
}
