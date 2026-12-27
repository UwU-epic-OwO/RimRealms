using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    Thing fieldGun;
    static ThingDef FieldGun=>ThingDef.Named("Turret_TacticalTurret");
    bool DeploymentKnown=>Discipline=="Artillerist" && ArtificerRank>=5 && ModsConfig.AnomalyActive &&
        !ExtendedCombat.Enabled && DefDatabase<ResearchProjectDef>.GetNamed("TurretPack").IsFinished;
    bool CanDeploy(IntVec3 cell){
        if(!DeploymentKnown || !fieldGun.DestroyedOrNull() || SlotsLeft(2)<1 ||
            Caster.WorkTagIsDisabled(WorkTags.Violent) || !VisibleAim(cell,12,false))return false;
        var map=Caster.Map;
        return cell.Standable(map) && !cell.Fogged(map) && !cell.ContainsStaticFire(map) &&
            !cell.GetThingList(map).Any(t=>t is Pawn or Building or Blueprint or Frame || t.def.category==ThingCategory.Item) &&
            GenConstruct.CanPlaceBlueprintAt(FieldGun,cell,Rot4.North,map,false);
    }
    bool DeployGun(IntVec3 cell,bool power){
        var gun=(Building_TurretGun)ThingMaker.MakeThing(FieldGun);
        gun.SetFaction(Caster.Faction);
        var tune=gun.GetComp<WorkTune>();
        tune.fieldExpiry=PowerTick+2500;
        tune.Install(power?Adjustment.Overpressure:Adjustment.Housing,null,5,false);
        GenSpawn.Spawn(gun,cell,Caster.Map);
        if(!gun.Spawned || gun.AttackVerb==null || !PayInvention()){
            if(!gun.Destroyed)gun.Destroy(DestroyMode.Vanish);
            return false;
        }
        fieldGun=gun;
        PaySlot(2);
        return true;
    }
    WorkTune CoverGun()=>ArtificerRank<15 || ExtendedCombat.Enabled?null:
        Caster.Map.listerBuildings.allBuildingsColonist.OfType<Building_TurretGun>()
            .Where(g=>g.Active && g.Position.InHorDistOf(Caster.Position,8) && g.GetComp<WorkTune>()?.Works==true)
            .OrderBy(g=>g.Position.DistanceToSquared(Caster.Position)).ThenBy(g=>g.thingIDNumber)
            .FirstOrDefault()?.GetComp<WorkTune>();
}

public sealed partial class WorkTune
{
    internal int fieldExpiry;
    internal Command Dismiss()=>new Command_Action{
        defaultLabel="RR_DismissField".Translate(),defaultDesc="RR_FieldTime".Translate(Math.Max(0,fieldExpiry-GenTicks.TicksGame).ToStringTicksToPeriod()),
        icon=parent.def.uiIcon,groupable=false,action=()=>{if(parent.Spawned)parent.Destroy(DestroyMode.Vanish);}
    };
}

// The real pack and its gun keep their native salvage rules. The conjured copy
// is identified on the building itself, including during kill and save/load.
[StaticConstructorOnStartup]
internal static class FieldLife
{
    static FieldLife(){
        if(!ModsConfig.AnomalyActive || ExtendedCombat.Enabled)return;
        var h=new Harmony("rimrealms.industry.field");
        h.Patch(AccessTools.Method(typeof(Building),"DeconstructibleBy"),
            postfix:new HarmonyMethod(typeof(FieldLife),nameof(Deconstruct)));
        foreach(var m in AccessTools.GetDeclaredMethods(typeof(GenLeaving)).Where(m=>m.Name=="DoLeavingsFor" &&
                m.GetParameters()[0].ParameterType==typeof(Thing)))
            h.Patch(m,prefix:new HarmonyMethod(typeof(FieldLife),nameof(Allow)));
    }
    static bool Allow(Thing __0)=>__0 is not Building_TurretGun g || !(g.GetComp<WorkTune>()?.fieldExpiry>0);
    static void Deconstruct(Building __instance,ref AcceptanceReport __result){
        if(!Allow(__instance))__result=false;
    }
}

public sealed class FieldDeadlines : GameComponent
{
    public FieldDeadlines(Game game){}
    readonly HashSet<WorkTune> guns=new();
    internal void Register(WorkTune t)=>guns.Add(t);
    public override void GameComponentTick(){
        if(guns.Count==0)return;
        guns.RemoveWhere(t=>{
            if(t.parent.Destroyed)return true;
            if(t.parent.Spawned && t.parent.Faction==Faction.OfPlayer && GenTicks.TicksGame<t.fieldExpiry &&
                t.parent.GetComp<CompMechPowerCell>()?.PowerTicksLeft>0)return false;
            t.parent.Destroy(DestroyMode.Vanish);
            return true;
        });
    }
}
