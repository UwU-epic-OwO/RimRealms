using System;
using System.Linq;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    enum MindOrder { Hunt, Move, Attack, Equip, Hold }
    MindOrder order;
    Thing orderTarget;
    IntVec3 orderCell;
    bool attract,nextAttract,sleepGaze,nextSleepGaze,allyGuard;
    int gazeNext;
    void ExposeOrders(){
        Scribe_Values.Look(ref order,"rrMindOrder");
        Scribe_References.Look(ref orderTarget,"rrMindTarget");
        Scribe_Values.Look(ref orderCell,"rrMindCell");
        Scribe_Values.Look(ref attract,"rrAttract");
        Scribe_Values.Look(ref nextAttract,"rrChooseAttract");
        Scribe_Values.Look(ref sleepGaze,"rrSleepGaze");
        Scribe_Values.Look(ref nextSleepGaze,"rrChooseGaze");
        Scribe_Values.Look(ref gazeNext,"rrGazeNext");
        Scribe_Values.Look(ref allyGuard,"rrAllyGuard");
    }
    bool AimMindChoice(string id,int rank){
        void Choose(string a,string b,Action<bool> pick){
            void Begin(bool alt){if(CastingSpell)return;pick(alt);if(id=="planarAlly")AimGround(id,rank);else if(ControlGroundCast(id))AimControlAtPoint(id,rank);else AimSpell(id,rank);}
            Find.WindowStack.Add(ChoiceMenu.Create(new(){new FloatMenuOption(DisplayText.Get(a),()=>Begin(false)),new FloatMenuOption(DisplayText.Get(b),()=>Begin(true))}));
        }
        switch(id){
            case "antipathy":Choose("Antipathy · flee from you","Sympathy · approach you",v=>nextAttract=v);return true;
            case "eyebite":Choose("Panic · flee and lose accuracy","Slumber · wake on taking damage",v=>nextSleepGaze=v);return true;
            case "planarAlly":Choose("Healer · three days of service","Champion · one day of service",v=>allyGuard=v);return true;
            default:return false;
        }
    }
    bool DrivesBody=>Domination(controlId) || controlId=="magicJar";
    internal bool Directed(Pawn p)=>DrivesBody && controlEnd>PowerTick && IsControlling(p) && OwnedMind(p);
    bool OrdersFear(string id)=>FearSpell(id) && !(id=="antipathy" && attract || id=="eyebite" && sleepGaze);
    static bool Wearable(Pawn p,Thing t)=>t?.Spawned==true && t.Map==p.Map && p.RaceProps.Humanlike &&
        !t.Position.Fogged(p.Map) && !t.IsBurning() && p.equipment!=null && (p.equipment.Primary==null || CanDropWeapon(p)) &&
        (t is Apparel ? p.apparel!=null && ApparelUtility.HasPartsToWear(p,t.def) :
        t.def.IsWeapon && t.def.equipmentType==EquipmentType.Primary && !EquipmentUtility.IsBondedTo((ThingWithComps)t,p)) &&
        p.CanReserveAndReach(t,PathEndMode.Touch,Danger.Deadly);
    bool Quarry(Pawn p,Pawn foe)=>foe!=p && foe?.Spawned==true && foe.Map==p.Map && !foe.Downed &&
        !foe.Dead && foe.HostileTo(Caster) && !foe.Position.Fogged(p.Map) && !foe.IsPsychologicallyInvisible();
    internal Job DirectedJob(Pawn p,CombatMind mind){
        if(mind.until<=PowerTick || Caster.Map!=p.Map || !Caster.Spawned)return null;
        if(mind.drawNear && !p.Position.InHorDistOf(Caster.Position,2) && p.CanReach(Caster,PathEndMode.Touch,Danger.Some)){
            var draw=JobMaker.MakeJob(JobDefOf.Goto,Caster);
            draw.expiryInterval=120;
            return draw;
        }
        if(!Directed(p))return null;
        if(order==MindOrder.Move && p.Position!=orderCell && orderCell.InBounds(p.Map) && p.CanReach(orderCell,PathEndMode.OnCell,Danger.Deadly))
            return JobMaker.MakeJob(JobDefOf.Goto,orderCell);
        if(order==MindOrder.Equip && Wearable(p,orderTarget)){
            var job=JobMaker.MakeJob(orderTarget is Apparel?JobDefOf.Wear:JobDefOf.Equip,orderTarget);
            order=MindOrder.Hunt;
            orderTarget=null;
            return job;
        }
        if(order is not (MindOrder.Attack or MindOrder.Hunt))return null;
        var enemy=order==MindOrder.Attack?orderTarget as Pawn:p.Map.mapPawns.AllPawnsSpawned
            .Where(q=>Quarry(p,q) && InSight(p,q,18)).OrderBy(q=>q.Position.DistanceToSquared(p.Position)).FirstOrDefault();
        if(!Quarry(p,enemy))return null;
        var verb=p.TryGetAttackVerb(enemy,true);
        if(verb!=null && !verb.verbProps.IsMeleeAttack && verb.CanHitTarget(enemy)){
            var shot=JobMaker.MakeJob(JobDefOf.AttackStatic,enemy);
            shot.verbToUse=verb;shot.maxNumStaticAttacks=1;shot.expiryInterval=300;
            return shot;
        }
        if(!p.kindDef.canMeleeAttack || !p.CanReach(enemy,PathEndMode.Touch,Danger.Deadly))return null;
        var strike=JobMaker.MakeJob(JobDefOf.AttackMelee,enemy);
        strike.killIncappedTarget=false;strike.maxNumMeleeAttacks=2;strike.expiryInterval=240;
        return strike;
    }
    void GiveOrder(Pawn p,MindOrder mode,Thing thing=null,IntVec3 cell=default){
        if(!Directed(p) || !p.Spawned || p.Map!=Caster.Map)return;
        order=mode;orderTarget=thing;orderCell=cell;
        p.jobs.StopAll();
    }
    IEnumerable<Gizmo> Orders(){
        if(!Caster.Spawned || Caster.Faction!=Faction.OfPlayer)yield break;
        if(zoneId=="arcaneHand")yield return HandCommand();
        if(!DrivesBody || entranced?.FirstOrDefault()?.pawn is not Pawn p || !Directed(p))yield break;
        yield return new Command_Action{defaultLabel=DisplayText.Get("Direct "+p.LabelShort),defaultDesc=DisplayText.Get("Give orders through the bond. Current order · "+order),
            icon=DivineArt.Icon(69),groupable=false,action=()=>{
                var list=new List<FloatMenuOption>{
                    new(DisplayText.Get("Hunt nearby enemies"),()=>GiveOrder(p,MindOrder.Hunt)),
                    new(DisplayText.Get("Hold position"),()=>GiveOrder(p,MindOrder.Hold)),
                    new(DisplayText.Get("Move"),()=>Find.Targeter.BeginTargeting(new TargetingParameters{canTargetLocations=true,canTargetBuildings=false,canTargetPawns=false,
                        validator=t=>p.Spawned && t.Map==p.Map && t.Cell.Standable(p.Map) && !t.Cell.Fogged(p.Map) && p.CanReach(t.Cell,PathEndMode.OnCell,Danger.Deadly)},
                        t=>GiveOrder(p,MindOrder.Move,null,t.Cell))),
                    new(DisplayText.Get("Attack"),()=>Find.Targeter.BeginTargeting(new TargetingParameters{canTargetPawns=true,canTargetBuildings=false,
                        validator=t=>Quarry(p,t.Thing as Pawn)},t=>GiveOrder(p,MindOrder.Attack,t.Thing)))};
                if(p.RaceProps.Humanlike)list.Add(new(DisplayText.Get("Equip or wear"),()=>Find.Targeter.BeginTargeting(new TargetingParameters{
                    canTargetItems=true,mapObjectTargetsMustBeAutoAttackable=false,canTargetPawns=false,canTargetBuildings=false,validator=t=>Wearable(p,t.Thing)},t=>GiveOrder(p,MindOrder.Equip,t.Thing))));
                Find.WindowStack.Add(ChoiceMenu.Create(list));
            }};
    }
    void GazeAgain(){
        if(PowerTick<gazeNext)return;
        gazeNext=PowerTick+360;
        var foe=PrayerEnemies(Caster,18).FirstOrDefault(q=>!IsControlling(q) && ControlTarget("eyebite",q));
        if(foe==null || foe.GetComp<OriginComp>() is not OriginComp subject)return;
        bool affected=subject.AffectMind(Caster,!sleepGaze,controlEnd-PowerTick,controlDC,"Eyebite");
        SpellBursts.MindAt("eyebite",foe,Caster,!affected,alternate:sleepGaze);
        CombatFeedback.Play(ControlCue("eyebite",true,!affected),foe.DrawPos,foe.Map,particles:false,gain:.7f);
        if(!affected)return;
        entranced.Add(new Entranced{pawn=foe,retry=PowerTick+subject.RetryTicks,damageAtStart=subject.controlWounds});
    }
}

[StaticConstructorOnStartup]
static class PossessionConsequences
{
    static PossessionConsequences(){
        new Harmony("rimrealms.possession").Patch(AccessTools.Method(typeof(PawnDiedOrDownedThoughtsUtility),"TryGiveThoughts",
            new[]{typeof(Pawn),typeof(DamageInfo?),typeof(PawnDiedOrDownedThoughtsKind)}),
            prefix:new HarmonyMethod(typeof(PossessionConsequences),nameof(Allow)));
    }
    static bool Allow(Pawn __0,DamageInfo? __1,PawnDiedOrDownedThoughtsKind __2){
        bool Bound(Pawn p)=>p?.MentalState is CombatMind mind && mind.causedByPawn?.GetComp<OriginComp>()?.Directed(p)==true;
        return __2!=PawnDiedOrDownedThoughtsKind.Died || !(Bound(__0) || Bound(__1?.Instigator as Pawn));
    }
}
