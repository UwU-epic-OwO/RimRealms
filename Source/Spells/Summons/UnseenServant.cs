using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    SummonedPawn unseenServant;
    bool HasServant=>unseenServant is {Destroyed:false,Dead:false};
    internal bool OwnsServant(SummonedPawn pawn)=>unseenServant==pawn;
    internal void ForgetServant(SummonedPawn pawn){
        if(OwnsServant(pawn))unseenServant=null;
    }
    void ExposeServant(){
        Scribe_References.Look(ref unseenServant,"rrUnseenServant");
    }
    bool SummonServant(){
        if(HasServant || !Caster.Spawned || Caster.Dead || Caster.Faction!=Faction.OfPlayer)return false;
        var map=Caster.Map;
        var cell=GenAdj.CellsAdjacent8Way(Caster).Where(c=>c.InBounds(map) && c.Standable(map) &&
            c.GetFirstPawn(map)==null && !c.Fogged(map) && GenSight.LineOfSight(Caster.Position,c,map,true))
            .DefaultIfEmpty(Caster.Position).First();
        unseenServant=SummonedPawn.Conjure(Caster,cell);
        return HasServant;
    }
}
