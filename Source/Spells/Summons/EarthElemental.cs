using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    SummonedPawn earth;
    bool HasEarth=>earth is {Destroyed:false,Dead:false};
    internal bool OwnsEarth(SummonedPawn pawn)=>earth==pawn;
    internal void ForgetEarth(SummonedPawn pawn){
        if(OwnsEarth(pawn))earth=null;
    }
    void ExposeEarth(){
        Scribe_References.Look(ref earth,"rrEarth");
    }
    bool SummonEarth(){
        if(HasEarth || !Caster.Spawned || Caster.Dead || Caster.Faction!=Faction.OfPlayer)return false;
        var map=Caster.Map;
        var cell=GenAdj.CellsAdjacent8Way(Caster).Where(c=>c.InBounds(map) && c.Standable(map) &&
            c.GetFirstPawn(map)==null && !c.Fogged(map) && GenSight.LineOfSight(Caster.Position,c,map,true))
            .DefaultIfEmpty(Caster.Position).First();
        earth=SummonedPawn.CallEarth(Caster,cell);
        return HasEarth;
    }
}
