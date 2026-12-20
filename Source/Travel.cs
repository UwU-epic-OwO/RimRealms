using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    bool Traveller(Pawn p)=>p!=Caster && Friendly(p) && (p.Drafted || p.Downed) && InSight(Caster,p,4);
    bool ChooseParty(int rank){
        var party=Caster.Map.mapPawns.AllPawnsSpawned.Where(Traveller)
            .OrderByDescending(p=>p.Downed).ThenBy(p=>p.Position.DistanceToSquared(Caster.Position)).Take(8).ToArray();
        if(party.Length==0)return false;
        string names=string.Join(", ",party.Select(p=>p.LabelShortCap.ToString()));
        Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption>{
            new("Travel alone",()=>AimLanding("teleport",rank,null)),
            new("Bring "+names,()=>AimLanding("teleport",rank,null,party))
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
        p.Position=landing;
        p.Notify_Teleported(endJob);
        CombatFeedback.Play(BattleCue.Dash,p.DrawPos,p.Map);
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
        Transport(p,exit);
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
    void DrawGate(SpellField gate,Map map){
        EnsurePortals(gate,map);
        if(PowerTick<gate.nextVisual)return;
        gate.nextVisual=PowerTick+12;
        if(map!=Find.CurrentMap)return;
        Ring(gate.gateOrigin,1);
        Ring(gate.center,-1);
        void Ring(IntVec3 cell,int sign){
            if(!cell.InBounds(map) || cell.Fogged(map) || !Find.CameraDriver.CurrentViewRect.ExpandedBy(3).Contains(cell))return;
            for(int i=0;i<16;i++){
                float angle=i*22.5f+sign*PowerTick*.3f;
                var pos=cell.ToVector3Shifted()+Vector3Utility.FromAngleFlat(angle)*1.22f;
                var spark=FleckMaker.GetDataStatic(pos,map,FleckDefOf.LightningGlow,1f);
                spark.instanceColor=i%4==0?new Color(1,.85f,.45f):new Color(.44f,.81f,1);
                spark.exactScale=new Vector3(.15f,1f,i%4==0?1.3f:.78f);
                spark.rotation=angle+(i%4==0?0:90);
                map.flecks.CreateFleck(spark);
            }
        }
    }
}
