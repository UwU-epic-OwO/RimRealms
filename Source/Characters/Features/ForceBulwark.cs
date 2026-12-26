using System;
using RimWorld;
using Verse;

namespace RimDND;
public sealed partial class OriginComp
{
    const string BulwarkId="psiBulwark";
    const int BulwarkCost=24, BulwarkReach=20;
    int bulwarkDue;
    static ThingDef BulwarkDef=>ThingDef.Named("RR_ForceBulwark");
    static float BulwarkRadius=>BulwarkDef.GetCompProperties<CompProperties_ProjectileInterceptor>().radius;
    string BulwarkProblem()=>!PsiWarrior || Fighter<15 || CastingSpell?"Unavailable":
        bulwarkDue>PowerTick?"Recovering "+Remaining(bulwarkDue):PsiProblem(BulwarkCost);
    bool BulwarkCell(IntVec3 cell){
        if(!Caster.Spawned || !cell.InBounds(Caster.Map) || cell.Fogged(Caster.Map) ||
            !cell.Walkable(Caster.Map) || !cell.InHorDistOf(Caster.Position,BulwarkReach) ||
            cell!=Caster.Position && !GenSight.LineOfSight(Caster.Position,cell,Caster.Map,true))return false;
        foreach(var t in Caster.Map.listerThings.ThingsInGroup(ThingRequestGroup.ProjectileInterceptor))
            if(t.def==BulwarkDef && t.Position.InHorDistOf(cell,BulwarkRadius))return false;
        return true;
    }
    bool DeployBulwark(IntVec3 cell){
        if(BulwarkProblem()!=null || !BulwarkCell(cell) || !SpendPsi(BulwarkCost))return false;
        // A neutral boundary catches friendly fire coming in from outside as well.
        GenSpawn.Spawn(BulwarkDef,cell,Caster.Map);
        bulwarkDue=PowerTick+1800;
        CombatFeedback.Play(BattleCue.Block,cell.ToVector3Shifted(),Caster.Map,true);
        return true;
    }
    CombatAction BulwarkAction(){
        var h=Heat;
        string cost=h!=null?$"{HeatCost(BulwarkCost):0.#} neural heat. Cooling {h.RecoveryRate:0.##}/s.":
            "1 shared psionic die. Each returns after 6 colony hours.";
        return new CombatAction{
            Id=BulwarkId,Name="Bulwark of Force",Icon=FeatureArt.Armor,Kind=TrayKind.Martial,
            Description="Raise a 5-cell shield within 20 cells for 12 seconds. Incoming shots from either side stop at the edge. Shots from inside, overhead fire and melee pass through. Protective Field also reaches 20 cells."+"\nCost  ·  "+cost+"\n30s cooldown.",
            Policy="Raise the shield around yourself when 3 / 2 / 1 visible enemies threaten you with ranged weapons outside the shield.",CanReserve=true,Disabled=BulwarkProblem(),
            Count=bulwarkDue>PowerTick?Remaining(bulwarkDue):h!=null?$"{Math.Max(0,h.MaxEntropy-h.EntropyValue):0} free":$"{Charges("psionic",DiceLimit)}/{DiceLimit}",
            Use=()=>Find.Targeter.BeginTargeting(new TargetingParameters{
                canTargetLocations=true,canTargetPawns=false,canTargetBuildings=false,
                validator=t=>t.Map==Caster.Map && BulwarkCell(t.Cell)
            },t=>DeployBulwark(t.Cell),highlightAction:null,targetValidator:null,onUpdateAction:t=>{
                if(!Caster.Spawned || Caster.Map!=Find.CurrentMap)return;
                GenDraw.DrawRadiusRing(Caster.Position,BulwarkReach);
                if(t.IsValid && t.Cell.InBounds(Caster.Map))GenDraw.DrawRadiusRing(t.Cell,BulwarkRadius);
            })
        };
    }
    bool AutoBulwark(){
        if(!PsiWarrior || Fighter<15 || bulwarkDue>PowerTick ||
            !HostileAdventurer && !Auto(BulwarkId,1,LastPsi(BulwarkCost)) || BulwarkProblem()!=null)return false;
        int need=HostileAdventurer?2:4-(int)Mode(BulwarkId);
        foreach(var foe in Caster.Map.mapPawns.AllPawnsSpawned){
            if(foe.Downed || foe.Dead || !foe.Awake() || foe.stances?.stunner?.Stunned==true || foe.equipment?.Primary?.def.IsRangedWeapon!=true ||
                !foe.HostileTo(Caster) || foe.Position.InHorDistOf(Caster.Position,BulwarkRadius) ||
                foe.Position.Fogged(Caster.Map) || !InSight(Caster,foe,30))continue;
            if(--need<=0)return DeployBulwark(Caster.Position);
        }
        return false;
    }
}
