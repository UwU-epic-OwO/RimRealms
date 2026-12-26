using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    SummonedPawn fey;
    bool HasFey=>fey is {Destroyed:false,Dead:false};
    internal bool OwnsFey(SummonedPawn pawn)=>fey==pawn;
    internal void ForgetFey(SummonedPawn pawn){
        if(OwnsFey(pawn))fey=null;
    }
    void ExposeFey(){
        Scribe_References.Look(ref fey,"rrFey");
    }
    bool SummonFey(){
        if(HasFey || !Caster.Spawned || Caster.Dead || Caster.Faction!=Faction.OfPlayer)return false;
        var map=Caster.Map;
        var cell=GenAdj.CellsAdjacent8Way(Caster).Where(c=>c.InBounds(map) && c.Standable(map) &&
            c.GetFirstPawn(map)==null && !c.Fogged(map) && GenSight.LineOfSight(Caster.Position,c,map,true))
            .DefaultIfEmpty(Caster.Position).First();
        fey=SummonedPawn.CallFey(Caster,cell);
        return HasFey;
    }
}
