using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

[StaticConstructorOnStartup]
public sealed partial class MonsterCombat : ThingComp
{
    static MonsterCombat(){
        var h=new Harmony("rimrealms.monsters");
        var after=new HarmonyMethod(typeof(MonsterCombat),nameof(AfterSwing));
        h.Patch(AccessTools.DeclaredMethod(typeof(Verb_MeleeAttack),"TryCastShot"),postfix:after);
        if(ExtendedCombat.Enabled && AccessTools.TypeByName("CombatExtended.Verb_MeleeAttackCE") is {} ce &&
            AccessTools.DeclaredMethod(ce,"TryCastShot") is {} shot)h.Patch(shot,postfix:after);
    }
    static void AfterSwing(Verb __instance){
        if(__instance.tool!=null && __instance.CurrentTarget.Thing is Pawn victim)
            __instance.CasterPawn?.GetComp<MonsterCombat>()?.Begin(victim,__instance.tool.linkedBodyPartsGroup?.defName);
    }

    internal MonsterRank rank;
    internal int headTick,lastJaw;
    internal bool posed;
    internal int swings,wings,tails,breaths;
    Pawn Actor=>(Pawn)parent;
    Anatomy Body=>MonsterProfile.For(parent.def).Body;
    int pending,next,lockUntil,specialDue,impact,scan;
    bool wing;
    Pawn focus;
    int launchAt,flightReady,motionEnd;
    internal const int StrikeTicks=18;
    internal bool InMotion=>GenTicks.TicksGame<motionEnd || impact!=0 || launchAt!=0 || pending!=0;
    internal void HoldPose(IntVec3 cell,int ticks){
        motionEnd=GenTicks.TicksGame+ticks;
        var p=Actor;
        p.rotationTracker.FaceCell(cell);
        // Preserve a longer ordinary attack recovery, including a CE cooldown.
        int wait=Math.Max(ticks,(p.stances.curStance as Stance_Cooldown)?.ticksLeft??0);
        p.stances.SetStance(new Stance_Cooldown(wait,cell,null));
    }
    bool rallied;
    internal int flights,pushes;
    internal int spinUntil;
    const string Bite="Teeth", Left="FrontLeftPaw", Right="FrontRightPaw", Hands="Hands", Tail="RR_DrakeTail";
    static readonly string[] groups={Bite,Bite,Bite,Bite,Bite,Left,Right,Hands,Hands,Tail};

    public override void PostExposeData(){
        Scribe_Values.Look(ref rank,"rrMonsterRank");
        Scribe_Values.Look(ref pending,"rrFollowups");
        Scribe_Values.Look(ref next,"rrNextStrike");
        Scribe_Values.Look(ref lockUntil,"rrStrikeLock");
        Scribe_Values.Look(ref specialDue,"rrDragonReady");
        Scribe_Values.Look(ref impact,"rrSweepTick");
        Scribe_Values.Look(ref flightReady,"rrWyrmFlightReady");
        Scribe_Values.Look(ref motionEnd,"rrMonsterMotion");
        Scribe_Values.Look(ref launchAt,"rrWingLeap");
        Scribe_Values.Look(ref rallied,"rrWyrmRally");
        Scribe_Values.Look(ref wing,"rrWing");
        Scribe_References.Look(ref focus,"rrPrey");
    }
    internal bool Ready=>Actor.Spawned && !Actor.Dead && !Actor.Downed && Actor.Awake() &&
        Actor.ageTracker.Adult && !Actor.stances.stunner.Stunned && Actor.GetComp<OriginComp>()?.HasForm!=true &&
        (Actor.Faction!=Faction.OfPlayer || Actor.training?.HasLearned(TrainableDefOf.Release)==true);

    internal static bool VisibleEnemy(Pawn actor,Pawn p,float range)=>p!=null && p!=actor && p.Spawned &&
        p.Map==actor.Map && !p.Dead && !p.Downed && !p.IsPrisoner && p.Position.InHorDistOf(actor.Position,range) &&
        actor.HostileTo(p) && !p.IsPsychologicallyInvisible() && p.GetComp<OriginComp>()?.Controlled(Condition.Veiled)!=true &&
        GenSight.LineOfSight(actor.Position,p.Position,actor.Map,true);

    bool Enemy(Pawn p,float range)=>VisibleEnemy(Actor,p,range);
    internal static Pawn AttackTarget(Pawn p)=>p.TargetCurrentlyAimingAt.Thing as Pawn ??
        ((p.CurJobDef==JobDefOf.AttackMelee || p.CurJobDef==JobDefOf.AttackStatic)?p.CurJob.targetA.Thing as Pawn:null) ??
        p.mindState?.enemyTarget as Pawn;

    // Only idle, trained companions. Leave riders, handlers, queued orders and wild behavior alone.
    int nextDefense;
    void Defend(int now){
        if(now<nextDefense || Actor.Faction!=Faction.OfPlayer)return;
        nextDefense=now+30;
        if(!Ready || Actor.Drafted || Actor.InMentalState || Actor.stances.FullBodyBusy || Actor.jobs.jobQueue.Count!=0 ||
            Actor.CurJob?.playerForced==true || (Actor.CurJobDef!=JobDefOf.GotoWander && Actor.CurJobDef!=JobDefOf.Wait_Wander) ||
            Actor.carryTracker?.CarriedThing!=null || Find.Targeter.IsTargeting && Find.Selector.IsSelected(Actor))return;
        Pawn nearest=null;
        int distance=int.MaxValue;
        foreach(var foe in Actor.Map.mapPawns.AllPawnsSpawned){
            int d=Actor.Position.DistanceToSquared(foe.Position);
            if(d>=distance || !Enemy(foe,9) || foe.Position.IsForbidden(Actor) ||
                !Actor.CanReach(foe,PathEndMode.Touch,Danger.Some))continue;
            nearest=foe;
            distance=d;
        }
        if(nearest==null)return;
        var attack=JobMaker.MakeJob(JobDefOf.AttackMelee,nearest);
        attack.expiryInterval=120;
        Actor.jobs.StartJob(attack,JobCondition.InterruptForced);
    }

    bool Working(int slot){
        int index=0;
        foreach(var part in Actor.RaceProps.body.AllParts){
            if(part.groups?.Any(g=>g.defName==groups[slot])!=true)continue;
            if(Body==Anatomy.Heads && part.def.defName!="AnimalJaw")continue;
            if((Body==Anatomy.Heads || groups[slot]==Hands) && index++!=(slot==8?1:slot==7?0:slot))continue;
            if(!Actor.health.hediffSet.PartIsMissing(part))return true;
        }
        return false;
    }
    static int First(int mask){
        for(int i=0;i<groups.Length;i++)if((mask&(1<<i))!=0)return i;
        return -1;
    }

    // The original vanilla swing consumes one slot, including when it misses.
    internal bool Begin(Pawn prey,string primary){
        int now=GenTicks.TicksGame;
        if(now<lockUntil || !Ready || !Enemy(prey,1.5f))return false;
        int mask=Body switch{
            Anatomy.Heads=>31,
            Anatomy.Hands=>1|1<<7|1<<8,
            Anatomy.Beak=>1|(Working(5) && (primary!=Right || !Working(6))?1<<5:1<<6),
            Anatomy.Lashes=>1<<5|1<<6,
            Anatomy.Wyrm=>1|1<<5|1<<6,
            _=>0};
        int used=-1;
        for(int i=0;i<groups.Length;i++){
            if((mask&(1<<i))==0)continue;
            if(!Working(i))mask&=~(1<<i);
            else if(used<0 && groups[i]==primary)used=i;
        }
        if(used<0)used=First(mask);
        if(used>=0)mask&=~(1<<used);
        lockUntil=now+36;
        if(Body==Anatomy.Wyrm)motionEnd=now+StrikeTicks;
        MonsterSigns.Swing(Actor,prey,primary,Body==Anatomy.Heads?used:-1);
        pending=mask;
        focus=mask==0?null:prey;
        next=now+(Body==Anatomy.Wyrm?StrikeTicks:10);
        return mask!=0;
    }
    int Radius=>wing?4:3;
    void Sweep(int now){
        if(Actor.Faction==Faction.OfPlayer || !Actor.HostileTo(Faction.OfPlayer))return;
        if(launchAt>0 && now>=launchAt){
            launchAt=0;
            if(Leap()){
                flightReady=now+480;
                return;
            }
        }
        if(impact>0){
            if(now<impact)return;
            impact=0;
            if(wing?!Actor.GetComp<SkywyrmComp>().Wings:!Working(9))return;
            var victims=Actor.Map.mapPawns.AllPawnsSpawned.Where(p=>Enemy(p,Radius)).ToArray();
            HoldPose(Actor.Position+Actor.Rotation.FacingCell,StrikeTicks);
            MonsterSigns.Sweep(Actor,wing,Radius,false);
            if(wing)wings++;else tails++;
            foreach(var p in victims){
                if(!Ready)break;
                if(!Enemy(p,Radius))continue;
                var stats=Actor.GetComp<OriginComp>().Read();
                int bonus=WeaponBonuses.Flat(stats,WeaponFamily.Melee);
                var hit=new DamageInfo(DamageDefOf.Blunt,(wing?10:18)+bonus/2,.22f+WeaponBonuses.Penetration(stats,WeaponFamily.Melee),-1,Actor);
                ExtendedCritical.BorrowedStrike(Actor,p,hit);
                if(p.Spawned && !p.Dead && !p.Downed && Ready){
                    Push(p,wing?3:2);
                    p.stances.stagger.StaggerFor(wing?45:24,.45f);
                }
            }
            if(wing && victims.Length>=2 && now>=flightReady)launchAt=now+StrikeTicks;
            return;
        }
        if(now<scan || InMotion || Actor.stances.curStance is Stance_Busy and not Stance_Cooldown)return;
        scan=now+12;
        if(!rallied && rank==MonsterRank.Boss && Actor.health.hediffSet.PainTotal>=.45f){
            rallied=true;
            specialDue=now;
            wing=false;
        }
        if(now<specialDue)return;
        int close=0,near=0;
        foreach(var p in Actor.Map.mapPawns.AllPawnsSpawned)if(Enemy(p,4)){
            near++;
            if(p.Position.InHorDistOf(Actor.Position,3))close++;
        }
        if(near==0)return;
        bool canWing=Actor.GetComp<SkywyrmComp>().Wings;
        wing=canWing && (close==0 || near>close || !Working(9) || close>1 && !wing);
        if(!wing && (close==0 || !Working(9)))return;
        impact=now+24;
        HoldPose(Actor.Position+Actor.Rotation.FacingCell,24+StrikeTicks);
        specialDue=now+(rank switch{MonsterRank.Elite=>180,MonsterRank.Boss=>120,_=>240});
        MonsterSigns.Sweep(Actor,wing,Radius,true);
    }

    public override void CompTickInterval(int delta){
        if(!Actor.Spawned)return;
        int now=GenTicks.TicksGame;
        Defend(now);
        if(pending==0 && Body!=Anatomy.Wyrm)return;
        if(!Ready){pending=impact=launchAt=0;focus=null;return;}
        if(Body==Anatomy.Wyrm)Sweep(now);
        if(!Actor.Spawned || pending==0 || now<next)return;
        int slot=First(pending);
        if(slot<0){pending=0;return;}
        pending&=~(1<<slot);
        next=now+(Body==Anatomy.Wyrm?StrikeTicks:10);
        var victim=focus;
        if(pending==0)focus=null;
        if(!Working(slot))return;
        if(Body==Anatomy.Heads && (!Enemy(victim,1.5f) || slot%2==0)){
            var nearby=Actor.Map.mapPawns.AllPawnsSpawned.Where(p=>Enemy(p,1.5f)).ToList();
            victim=nearby.Count==0?null:nearby[slot%nearby.Count];
        }
        if(!Enemy(victim,1.5f))return;
        var verb=Actor.verbTracker.AllVerbs.FirstOrDefault(v=>v.tool?.linkedBodyPartsGroup?.defName==groups[slot] && v.verbProps.meleeDamageDef!=null);
        if(verb==null)return;
        swings++;
        Actor.rotationTracker.FaceTarget(victim);
        Actor.Drawer.Notify_MeleeAttackOn(victim);
        if(Body==Anatomy.Wyrm)HoldPose(victim.Position,StrikeTicks);
        MonsterSigns.Swing(Actor,victim,groups[slot],Body==Anatomy.Heads?slot:-1);
        if(!Rand.Chance(Actor.GetStatValue(StatDefOf.MeleeHitChance)) ||
            victim.Awake() && !victim.stances.stunner.Stunned && Rand.Chance(victim.GetStatValue(StatDefOf.MeleeDodgeChance)))return;
        float amount=verb.verbProps.AdjustedMeleeDamageAmount(verb,Actor);
        var damage=new DamageInfo(verb.verbProps.meleeDamageDef,amount,verb.verbProps.AdjustedArmorPenetration(verb,Actor),-1,Actor);
        ExtendedCritical.BorrowedStrike(Actor,victim,damage);
    }
}
