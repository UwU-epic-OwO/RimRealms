using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    bool Traveller(Pawn p)=>p!=Caster && Friendly(p) && (p.Drafted || p.Downed) && !DragonRiding.Occupied(p) && InSight(Caster,p,4);
    bool ChooseParty(int rank){
        var party=Caster.Map.mapPawns.AllPawnsSpawned.Where(Traveller)
            .OrderByDescending(p=>p.Downed).ThenBy(p=>p.Position.DistanceToSquared(Caster.Position)).Take(8).ToArray();
        if(party.Length==0)return false;
        string names=string.Join(", ",party.Select(p=>p.LabelShortCap.ToString()));
        Find.WindowStack.Add(ChoiceMenu.Create(new List<FloatMenuOption>{
            new(DisplayText.Get("Travel alone"),()=>AimLanding("teleport",rank,null)),
            new(DisplayText.Get("Bring "+names),()=>AimLanding("teleport",rank,null,party))
        }));
        return true;
    }
    IEnumerable<IntVec3> Arrivals(IntVec3 center,float radius,bool includeCenter){
        var map=Caster.Map;
        return GenRadial.RadialCellsAround(center,radius,includeCenter).Where(c=>
            FieldReaches(center,c,map) && c.Standable(map) && !SealedArrival(map,c) && !c.Fogged(map) &&
            !c.ContainsStaticFire(map) && c.GetFirstPawn(map)==null);
    }
    IntVec3[] PartyLandings(IList<Pawn> party,IntVec3 center){
        if(!Caster.Spawned || !center.InBounds(Caster.Map) || party.Count is <1 or >8 ||
            party.Distinct().Count()!=party.Count || !party.All(Traveller))return null;
        var cells=Arrivals(center,3,false).Take(party.Count).ToArray();
        return cells.Length==party.Count?cells:null;
    }
    static void Transport(Pawn p,IntVec3 landing,bool endJob=true){
        CombatFeedback.Play(BattleCue.Haste,p.DrawPos,p.Map,false);
        DragonRiding.Teleport(p,landing,endJob);
        CombatFeedback.Play(BattleCue.Dash,p.DrawPos,p.Map);
    }
    // Martial shoves and pulls also use Transport. Only an actual spell crossing
    // leaves portal marks. A group shares the primary traveller's sound.
    static void TravelBySpell(string id,Pawn p,IntVec3 landing,bool audible=true,bool endJob=true){
        var map=p.Map;
        var from=p.Position;
        bool visible=SpellBursts.VisibleTraveller(p);
        DragonRiding.Teleport(p,landing,endJob);
        if(visible && p.Map==map && SpellBursts.VisibleTraveller(p))
            SpellBursts.Cross(map,from,p.Position,id,audible);
    }
    IntVec3 GateExit(SpellField gate,Pawn p){
        if(gate==null || gate!=focusField || gate.id!="gate" || !Ready || PowerTick>=gate.end ||
            !Friendly(p) || p.TryGetComp<OriginComp>()?.CastingSpell==true)return IntVec3.Invalid;
        var map=Caster.Map;
        var a=gate.gateOrigin;
        var b=gate.center;
        if(!a.InBounds(map) || !b.InBounds(map) || !a.Standable(map) || !b.Standable(map))return IntVec3.Invalid;
        if(p.Position.InHorDistOf(b,1.5f))(a,b)=(b,a);
        if(SealedArrival(map,a) || SealedArrival(map,b) || !p.Position.InHorDistOf(a,1.5f) || !FieldReaches(a,p.Position,map))return IntVec3.Invalid;
        return Arrivals(b,1.5f,true).DefaultIfEmpty(IntVec3.Invalid).First();
    }
    bool Traverse(SpellField gate,Pawn p){
        var exit=GateExit(gate,p);
        if(!exit.IsValid)return false;
        TravelBySpell("gate",p,exit);
        return true;
    }
    CombatAction GateCommand(SpellField gate)=>new CombatAction{
        Name="Traverse Gate",Id="traverseGate",Icon=154,Rank=gate.rank,Kind=TrayKind.Spells,CanAuto=false,
        Count="Free   ·   "+Remaining(gate.end),
        Description="Choose yourself or an ally within 1.5 cells of either portal to cross. Downed allies can cross too.",
        Use=()=>Find.Targeter.BeginTargeting(new TargetingParameters{
            canTargetPawns=true,canTargetBuildings=false,validator=t=>GateExit(gate,t.Thing as Pawn).IsValid
        },t=>Traverse(gate,t.Thing as Pawn))
    };
}
