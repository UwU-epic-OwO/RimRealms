using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

// Body rules shared by natural and conjured creatures. The caller owns orders,
// target policy, training, cooldowns and lifetime.
internal static class DragonBody
{
    internal static string Plumage(Pawn p,string wing){
        int gone=0,side=1;
        foreach(var part in p.RaceProps.body.AllParts){
            if(part.def.defName!=wing)continue;
            if(p.health.hediffSet.PartIsMissing(part))gone|=side;
            side<<=1;
        }
        return gone switch{1=>"_leftgone",2=>"_rightgone",3=>"_grounded",_=>""};
    }
    internal static bool SoundWings(Pawn p,string wing){
        if(p.health?.hediffSet is not HediffSet set)return false;
        int wings=0;
        foreach(var part in p.RaceProps.body.AllParts){
            if(part.def.defName!=wing)continue;
            if(set.PartIsMissing(part) || set.GetPartHealth(part)<part.def.GetMaxHealth(p)*.5f)return false;
            wings++;
        }
        return wings==2;
    }
    internal static bool Landing(Pawn p,IntVec3 c)=>p.Spawned && c.InBounds(p.Map) && c.InHorDistOf(p.Position,15) &&
        c.Standable(p.Map) && !c.Fogged(p.Map) && !c.Roofed(p.Map) && c.GetFirstPawn(p.Map)==null &&
        !c.ContainsStaticFire(p.Map) && GenSight.LineOfSight(p.Position,c,p.Map,true,cell=>!cell.Roofed(p.Map));
    internal static void Launch(Pawn p,IntVec3 c){
        var map=p.Map;
        p.pather.StopDead();
        CombatFeedback.Play(BattleCue.Dash,p.DrawPos,map);
        GenSpawn.Spawn(PawnFlyer.MakeFlyer(ThingDefOf.PawnFlyer,p,c,null,null),c,map);
    }
    internal static void Exhale(Pawn p,Pawn target,Pawn[] foes,int damage){
        var map=p.Map;
        var from=p.Position;
        var axis=target.Position-from;
        foreach(var foe in foes){
            if(!foe.Spawned || foe.Map!=map || !p.Spawned || p.Dead)continue;
            var to=foe.Position-from;
            int dot=axis.x*to.x+axis.z*to.z;
            if(dot<=0 || System.Math.Abs(axis.x*to.z-axis.z*to.x)>dot*.58f)continue;
            CombatFeedback.Play(BattleCue.Kindle,foe.DrawPos,map,false);
            using(TypedResistance.Spell(foe,p,DamageDefOf.Burn,"fireball"))
                foe.TakeDamage(new DamageInfo(DamageDefOf.Burn,damage,.35f,-1,p));
        }
    }
}

public sealed class SkywyrmProperties : CompProperties
{
    public SkywyrmProperties(){compClass=typeof(SkywyrmComp);}
}

public sealed class SkywyrmComp : ThingComp
{
    internal const string Race="RimRealms_WildSkywyrm";
    Pawn Wyrm=>(Pawn)parent;
    int Stage=>Wyrm.ageTracker.CurLifeStageIndex;
    internal static float PowerFactor(Pawn p)=>p.ageTracker.CurLifeStageIndex switch{0=>.25f,1=>.6f,_=>1f};
    int Range=>Stage<2?6:9;
    int Damage=>Stage<2?12:24;
    int flightDue,breathDue,scan;
    string lastWings;
    internal bool manualOnly;
    bool Tame=>Wyrm.Faction==Faction.OfPlayer;
    bool Trained(TrainableDef skill)=>Wyrm.training?.HasLearned(skill)==true;
    bool Busy=>!Wyrm.Spawned || Wyrm.Dead || Wyrm.Downed || !Wyrm.Awake() || Wyrm.stances.stunner.Stunned ||
        Wyrm.carryTracker?.CarriedThing!=null || Wyrm.GetComp<OriginComp>()?.HasForm==true;
    internal bool Wings=>DragonBody.SoundWings(Wyrm,"RR_DrakeWing");
    internal bool BreathOrgans{
        get{
            var set=Wyrm.health.hediffSet;
            int n=0;
            foreach(var part in Wyrm.RaceProps.body.AllParts){
                if(part.def.defName is not ("AnimalJaw" or "RR_FlameSac"))continue;
                if(set.PartIsMissing(part) || set.GetPartHealth(part)<part.def.GetMaxHealth(Wyrm)*.5f)return false;
                n++;
            }
            return n==2;
        }
    }
    static string Wait(int due)=>due<=GenTicks.TicksGame?null:"Ready in "+((due-GenTicks.TicksGame+59)/60)+"s";
    internal string FlightBlock=>Stage<2?"Requires adulthood":!Wings?"Each wing needs at least half health":
        !Tame || !Trained(TrainableDefOf.Obedience)?"Requires Guard training":
        Busy || Wyrm.InMentalState || Wyrm.stances.FullBodyBusy || !Wyrm.health.capacities.CapableOf(PawnCapacityDefOf.Moving)?
        "Cannot fly now":Wyrm.Position.Roofed(Wyrm.Map)?"Move outdoors":Wait(flightDue);
    internal string BreathBlock=>Stage==0?"Too young":!BreathOrgans?"Jaw and flame sac need at least half health":
        Tame && !Trained(TrainableDefOf.Release)?"Requires Attack training":
        Busy || Tame && Wyrm.InMentalState?"Cannot breathe fire now":Wait(breathDue);
    public override void PostExposeData(){
        Scribe_Values.Look(ref flightDue,"rrWyrmFlight");
        Scribe_Values.Look(ref breathDue,"rrWyrmBreath");
        Scribe_Values.Look(ref manualOnly,"rrWyrmManual");
    }
    internal IEnumerable<(string key,string value)> Details(){
        yield return ("Flight",FlightBlock??"Soar · 15 cells outdoors");
        yield return ("Fire breath",BreathBlock??(Damage+" damage · "+Range+" cells · "+(Tame && manualOnly?"Manual":"Combat")));
        yield return ("Maturity",Stage switch{0=>"Breath at age 1 · Flight at age 3",1=>"Full breath and flight at age 3",_=>"Adult"});
    }
    internal bool Fly(IntVec3 c){
        if(FlightBlock!=null || !DragonBody.Landing(Wyrm,c) || c.IsForbidden(Wyrm))return false;
        flightDue=GenTicks.TicksGame+360;
        DragonBody.Launch(Wyrm,c);
        return true;
    }
    bool Valid(Pawn t)=>t!=null && t!=Wyrm && t.Spawned && t.Map==Wyrm.Map && !t.Downed && !t.Dead &&
        t.HostileTo(Wyrm) && t.Position.InHorDistOf(Wyrm.Position,Range) && t.Position!=Wyrm.Position &&
        GenSight.LineOfSight(Wyrm.Position,t.Position,Wyrm.Map,true);
    internal bool Fire(Pawn t){
        if(BreathBlock!=null || !Valid(t))return false;
        breathDue=GenTicks.TicksGame+360;
        var targets=Wyrm.Map.mapPawns.AllPawnsSpawned.Where(Valid).ToArray();
        CombatFeedback.Play(BattleCue.Kindle,Wyrm.DrawPos,Wyrm.Map,false);
        DragonBody.Exhale(Wyrm,t,targets,Damage);
        return true;
    }
    public override void CompTickInterval(int delta){
        if(!Wyrm.Spawned || (scan-=delta)>0)return;
        scan=30;
        var now=DragonBody.Plumage(Wyrm,"RR_DrakeWing");
        if(lastWings!=now){
            lastWings=now;
            Wyrm.Drawer.renderer.SetAllGraphicsDirty();
        }
        if(Tame && manualOnly || Wyrm.mindState?.enemyTarget is not Pawn foe)return;
        Fire(foe);
    }
    public override IEnumerable<Gizmo> CompGetGizmosExtra(){
        if(!Tame || !Wyrm.Spawned || Wyrm.GetComp<OriginComp>()?.HasForm==true)yield break;
        var flight=new Command_Action{
            defaultLabel="Soar",defaultDesc="Direct an adult skywyrm with Guard training to fly up to 15 cells outdoors. Both wings must be healthy. Recharges in 6 seconds.",
            icon=DivineArt.Icon(67),groupable=false,
            action=()=>Find.Targeter.BeginTargeting(new TargetingParameters{
                canTargetLocations=true,canTargetPawns=false,canTargetBuildings=false,
                validator=t=>Wyrm.Spawned && t.Map==Wyrm.Map && DragonBody.Landing(Wyrm,t.Cell) && !t.Cell.IsForbidden(Wyrm)
            },t=>Fly(t.Cell),t=>{if(Wyrm.Spawned)GenDraw.DrawRadiusRing(Wyrm.Position,15);})
        };
        if(FlightBlock is string f)flight.Disable(f);
        yield return flight;
        var breath=new Command_Action{
            defaultLabel="Dragon breath",defaultDesc=$"Choose a hostile pawn. Enemies in a {Range}-cell cone take {Damage} fire damage. Requires Attack training, a working jaw and a flame sac. Recharges in 6 seconds.",
            icon=DivineArt.Icon(68),groupable=false,
            action=()=>Find.Targeter.BeginTargeting(new TargetingParameters{
                canTargetPawns=true,canTargetBuildings=false,validator=t=>Wyrm.Spawned && Valid(t.Thing as Pawn)
            },t=>{if(Tame)Fire(t.Pawn);},t=>{if(Wyrm.Spawned)GenDraw.DrawRadiusRing(Wyrm.Position,Range);})
        };
        if(BreathBlock is string b)breath.Disable(b);
        yield return breath;
        if(Stage>0 && Trained(TrainableDefOf.Release))yield return new Command_Toggle{
            defaultLabel="Auto breath",defaultDesc="Use fire breath against the skywyrm’s current enemy. Turn off to aim every breath yourself.",
            icon=DivineArt.Icon(68),isActive=()=>!manualOnly,toggleAction=()=>manualOnly=!manualOnly
        };
    }
}
