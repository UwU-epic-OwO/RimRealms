using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

// Run after the final save on a disposable map. Uses a real hostile pawn and real melee verbs.
public sealed partial class OriginComp
{
    internal void ProbeSurgeFix(Action<bool,string> check){
        var state=(build,usedCharges,policies,pausedAutomation,surgeUntil,surgeReady,reactionUntil,deflectUntil);
        bool drafted=Caster.Drafted;var job=Caster.CurJob;
        try{
            build=new Progression{XP=50000};usedCharges=null;policies=null;pausedAutomation=false;
            surgeUntil=surgeReady=reactionUntil=deflectUntil=0;
            for(int n=1;n<=3;n++)
                check(Build.Take(PathClass.Fighter,n==1?"Athletics":"",n==1?"Defense":"",n==3?"Battle Master":"",n==3?"Parry":null),
                    "Surge fix Fighter "+n);
            Invalidate();Caster.drafter.Drafted=false;
            check(Blocked("surge")==null && Immediate("surge") && Surging && surgeUntil==PowerTick+360 && surgeReady==PowerTick+360 &&
                Balance("surge")==0,"Action Surge is an instant six-second self haste usable while undrafted");
            check(ExtraSwing("surge",Caster)==false && !Immediate("surge"),
                "Action Surge neither attacks nor spends a second use during cooldown");
            check(Math.Abs(PowerFactor("MoveSpeed")-2f)<.001f && Math.Abs(PowerFactor("WorkSpeedGlobal")-2f)<.001f &&
                Math.Abs(PowerFactor("MeleeCooldownFactor")-.5f)<.001f && Math.Abs(PowerFactor("AimingDelayFactor")-.5f)<.001f &&
                AgileDefense>=5,"Action Surge supplies the Haste movement, work, aiming, recovery and dodge profile");
            surgeUntil=PowerTick;CheckRest();
            check(!Surging && PowerFactor("MoveSpeed")==1f && PowerFactor("WorkSpeedGlobal")==1f,
                "Action Surge haste expires cleanly");
            check(Caster.CurJob==job,"Self haste leaves the current job intact");
        }finally{
            (build,usedCharges,policies,pausedAutomation,surgeUntil,surgeReady,reactionUntil,deflectUntil)=state;
            Caster.drafter.Drafted=drafted;
            Invalidate();
        }
    }

    internal void ProbeMartial(Action<bool,string> check)
    {
        if (!Ready || Caster.WorkTagIsDisabled(WorkTags.Violent) || Caster.pather.Moving || CastingSpell ||
            Caster.stances.curStance is Stance_Busy and not Stance_Cooldown)
        {
            var other=Caster.Map.mapPawns.FreeColonistsSpawned.FirstOrDefault(p=>p!=Caster &&
                !p.WorkTagIsDisabled(WorkTags.Violent) && !p.pather.Moving &&
                p.stances.curStance is not Stance_Busy && p.GetComp<OriginComp>()?.CanAdvance==true &&
                !p.Downed && p.Awake() && !p.InMentalState);
            if (other==null) { check(false,"Martial probe needs a stationary combatant"); return; }
            var comp=other.GetComp<OriginComp>();
            var previous=comp.build;
            try { comp.build=new Progression(); comp.build.Take(PathClass.Fighter,"Athletics","Defense"); comp.ProbeMartial(check); }
            finally { comp.build=previous; comp.Invalidate(); }
            return;
        }
        var state=(build,usedCharges,extraTechniques,policies,reserves,pausedAutomation);
        var clocks=(reactionUntil,parryUntil,preciseUntil,preciseReady,priestReady,guidedUntil,surgeUntil,surgeReady,preciseVolley);
        var oldStance=Caster.stances.curStance;
        bool drafted=Caster.Drafted;
        Pawn victim=null;
        try
        {
            build=new Progression{XP=50000};
            usedCharges=null;
            extraTechniques=new List<string>{"precision","lunge"};
            policies=null; reserves=null; pausedAutomation=false;
            reactionUntil=parryUntil=preciseUntil=preciseReady=priestReady=guidedUntil=surgeUntil=surgeReady=0;
            for(int n=1;n<=3;n++)
                check(Build.Take(PathClass.Fighter,n==1?"Athletics":"",n==1?"Defense":"",
                    n==3?"Battle Master":"",n==3?"Parry":null),"Martial probe Fighter "+n);
            for(int n=1;n<=3;n++)
                check(Build.Take(PathClass.Cleric,n==3?"Medicine":"","",n==3?"War":""),"Martial probe War Cleric "+n);
            Invalidate();
            Caster.drafter.Drafted=true;
            var cell=GenAdj.CellsAdjacent8Way(Caster).FirstOrDefault(c=>SafeCell(c) &&
                GenSight.LineOfSight(Caster.Position,c,Caster.Map,true));
            if (!cell.AdjacentTo8WayOrInside(Caster.Position)) { check(false,"No test melee square"); return; }
            victim=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,Caster.Map.Tile);
            GenSpawn.Spawn(victim,cell,Caster.Map);
            var hit=new DamageInfo(DamageDefOf.Blunt,13f,instigator:victim);
            check(!TryParry(ref hit) && DiceLeft==4,"Off does not parry");
            check(Immediate("parry") && DiceLeft==4,"Parry arms for free");
            parryUntil=PowerTick;
            check(!TryParry(ref hit) && DiceLeft==4,"Expired guard spends nothing");
            check(ParryMinimum(20)==1 && ParryMinimum(12)==2 && ParryMinimum(5)==3 && ParryMinimum(4)==4,"Parry thresholds");
            check(ParryPower>=24 && Immediate("parry"),"Initial guard covers a 23-power sword");
            var bullet=new DamageInfo(DamageDefOf.Bullet,16,instigator:victim);
            check(!TryParry(ref bullet) && Guarding && DiceLeft==4,"Ranged hits leave guard intact");
            hit.SetAmount(23);
            check(TryParry(ref hit) && hit.Amount==0 && DiceLeft==3 &&
                reactionUntil==PowerTick+360,"Parry consumes one d8 on impact");
            hit.SetAmount(5);
            check(!TryParry(ref hit) && DiceLeft==3,"Reaction lock prevents double spend");
            reactionUntil=0;
            SetMode("parry",AutoMode.Balanced);
            check(!TryParry(ref hit),"Balanced Parry ignores 5 damage");
            SetMode("parry",AutoMode.Eager);
            check(TryParry(ref hit) && hit.Amount==0 && DiceLeft==2,"Eager Parry blocks 5 damage");
            SetMode("parry",AutoMode.Off);
            reactionUntil=0;
            SetMode("parry",AutoMode.Balanced);
            hit.SetAmount(ParryPower+9);
            check(TryParry(ref hit) && hit.Amount==9 && DiceLeft==1,"Heavy melee excess passes through Parry");
            RestoreCharge("dice",1);
            reactionUntil=0;
            SetMode("parry",AutoMode.Off);
            check(Immediate("guidedStrike") && MartialOffset("MeleeHitChance")==4 &&
                MartialOffset("ShootingAccuracyPawn")==4 && Balance("guidedStrike")==ChannelMax-1,
                "Guided Strike ratings and shared Channel use");
            guidedUntil=0; RefreshGuide();
            check(MartialOffset("MeleeHitChance")==0,"Guidance expires");
            check(Immediate("precision") && ArmedPrecision && MartialOffset("MeleeHitChance")==8,
                "Precision arms without a spend");
            var verb=LegalSwing(victim);
            if(verb==null) { check(false,"No legal melee verb"); return; }
            var recovery=new Stance_Cooldown(120,victim,verb);
            Caster.stances.SetStance(recovery);
            var job=Caster.CurJob;
            int left=recovery.ticksLeft;
            bool strike=ExtraSwing("warpriest",victim);
            check(strike && Balance("warpriest")==PriestMax-1 && priestReady==PowerTick+360 &&
                !ExtraSwing("warpriest",victim),"War Priest commits once");
            check(Caster.stances.curStance==recovery && recovery.ticksLeft==left &&
                Caster.CurJob==job && !verb.Bursting,"Original job and recovery preserved");
            check(!ArmedPrecision && DiceLeft==1,"Precision commits once on melee release");
            bool draftedNow=Caster.Drafted;
            Caster.drafter.Drafted=false;
            int surgeUses=Balance("surge");
            check(Blocked("surge")==null && Immediate("surge") && Surging && Balance("surge")==surgeUses-1 &&
                surgeUntil==PowerTick+360 && surgeReady==PowerTick+360,
                "Action Surge is an instant self haste usable without drafting or a target");
            check(ExtraSwing("surge",victim)==false && Caster.stances.curStance==recovery && recovery.ticksLeft==left &&
                Caster.CurJob==job,"Self haste does not make an extra attack or interrupt recovery");
            check(Math.Abs(PowerFactor("MoveSpeed")-2f)<.001f && Math.Abs(PowerFactor("WorkSpeedGlobal")-2f)<.001f &&
                Math.Abs(PowerFactor("MeleeCooldownFactor")-.5f)<.001f && Math.Abs(PowerFactor("RangedCooldownFactor")-.5f)<.001f &&
                Math.Abs(PowerFactor("AimingDelayFactor")-.5f)<.001f && AgileDefense>=5,
                "Action Surge uses the Haste stat profile for six seconds");
            check(!Immediate("surge") && Balance("surge")==surgeUses-1,"Action Surge cooldown blocks a second use");
            surgeUntil=PowerTick;
            CheckRest();
            check(!Surging && PowerFactor("MoveSpeed")==1f && PowerFactor("WorkSpeedGlobal")==1f && AgileDefense<5,
                "Action Surge haste expires cleanly");
            Caster.drafter.Drafted=draftedNow;

            var previousBuild=build;
            var previousDeflect=(deflectUntil,deflectReady);
            try{
                build=new Progression{XP=10000};
                for(int n=1;n<=3;n++)check(Build.Take(PathClass.Monk,n==1?Build.AvailableTrainings(PathClass.Monk)[0]:"","",
                    n==3?ClassCatalog.Options(PathClass.Monk)[0]:""),"Monk "+n);
                reactionUntil=deflectReady=deflectUntil=0;
                DeflectAction().Use();
                var rifle=new DamageInfo(DamageDefOf.Bullet,18,instigator:victim);
                check(Deflect(ref rifle) && rifle.Amount==0 && reactionUntil==PowerTick+360,"Monk deflects a bolt-action rifle shot");
            }finally{
                build=previousBuild;
                (deflectUntil,deflectReady)=previousDeflect;
            }
            Build.XP=400000;
            for(int n=1;n<=14;n++)
                Build.Take(PathClass.Wizard,n==3?"Scholarship":"","",n==3?"Evocation":"");
            if(victim.Spawned)victim.DeSpawn();
            victim=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,Caster.Map.Tile);
            GenSpawn.Spawn(victim,cell,Caster.Map);
            SetMode("lunge",AutoMode.Balanced);
            Caster.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.AttackMelee,victim),requestQueueing:false);
            var defender=victim.GetComp<OriginComp>();
            defender.Contact(Caster);
            defender.PayDefeat(Caster.Map);
            check(Capped && pursueUntil>PowerTick,"Level 20 melee defeat schedules automatic lunge without XP");
            PersonalPaused=true;
            check(pursueUntil==0 && Mode("lunge")==AutoMode.Balanced,"Pause cancels pursuit and retains lunge preference");
        }
        finally
        {
            if(victim?.Spawned==true) victim.DeSpawn();
            guidedUntil=0; RefreshGuide();
            (build,usedCharges,extraTechniques,policies,reserves,pausedAutomation)=state;
            (reactionUntil,parryUntil,preciseUntil,preciseReady,priestReady,guidedUntil,surgeUntil,surgeReady,preciseVolley)=clocks;
            Caster.drafter.Drafted=drafted;
            Caster.stances.curStance=oldStance;
            Invalidate();
        }
    }
}
