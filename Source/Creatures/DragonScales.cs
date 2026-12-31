using System;
using RimWorld;
using Verse;

namespace RimDND;

// Use the active game's material and quality rules, including CE units.
// The scales are a natural armor floor, never a second layer of plate.
internal sealed class DragonScales : StatPart
{
    static readonly Lazy<ThingDef> plate=new(()=>ThingDef.Named("Apparel_PlateArmor"));
    float? rating;
    internal static bool Adult(Pawn p)=>p?.def!=null && SkywyrmComp.IsNative(p) && p.ageTracker?.CurLifeStageIndex>=2;
    internal static float Health(Pawn p)=>Adult(p)?p.GetComp<MonsterCombat>()?.rank switch{
        MonsterRank.Boss=>6.75f,MonsterRank.Elite=>4f,_=>2.25f}:1f;
    internal static void Register(){
        foreach(var stat in new[]{StatDefOf.ArmorRating_Sharp,StatDefOf.ArmorRating_Blunt,StatDefOf.ArmorRating_Heat,StatDefOf.Flammability,StatDefOf.ToxicResistance}){
            stat.parts=stat.parts==null?new():new(stat.parts);
            stat.parts.Add(new DragonScales{parentStat=stat});
        }
    }
    float? Floor(StatRequest req){
        if(req.Thing is not Pawn p || !Adult(p))return null;
        if(parentStat==StatDefOf.ToxicResistance)return p.def.defName==SkywyrmComp.Venom?1f:null;
        if(parentStat==StatDefOf.Flammability)return p.def.defName==SkywyrmComp.Race?0f:null;
        return rating??=parentStat.Worker.GetValue(StatRequest.For(plate.Value,ThingDefOf.Steel,QualityCategory.Masterwork),true);
    }
    public override void TransformValue(StatRequest req,ref float val){
        if(Floor(req) is float f)val=parentStat==StatDefOf.Flammability?0:Math.Max(val,f);
    }
    public override string ExplanationPart(StatRequest req)=>Floor(req) is float f?
        (parentStat==StatDefOf.Flammability || parentStat==StatDefOf.ToxicResistance?"RR_DragonElement":"RR_DragonScales").Translate(parentStat.ValueToString(f)).ToString():null;
}
