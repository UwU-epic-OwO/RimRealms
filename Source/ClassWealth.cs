using RimWorld;
using Verse;

namespace RimDND;

// Friendly class levels add market value. WealthWatcher already includes that value
// in colony wealth, so vanilla storyteller threat selection naturally sees it.
public sealed class ClassWealthPart : StatPart
{
    OriginComp Classed(StatRequest req)=>req.Thing is Pawn p && p.Faction==Faction.OfPlayer &&
        p is not SummonedPawn && p.RaceProps.Humanlike && !p.IsPrisoner && !p.IsQuestLodger() &&
        (p.HostFaction==null || p.IsSlaveOfColony) &&
        p.GetComp<OriginComp>() is OriginComp c && c.Active?c:null;
    public override void TransformValue(StatRequest req,ref float val){
        if(Classed(req) is OriginComp c)val*=(float)c.ClassWealthMultiplier;
    }
    public override string ExplanationPart(StatRequest req)=>Classed(req) is OriginComp c?
        "RR_ClassWealth".Translate().ToString()+c.ClassWealthMultiplier.ToString("0.##"):null;
}
