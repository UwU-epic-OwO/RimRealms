using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;
using C=RimDND.PathClass;

namespace RimDND;

// Both ends are references, never copies. Despawning alone (caravan, transport,
// a carried patient) does not release either end or change an animal's training.
public sealed partial class OriginComp
{
    Pawn companion,handler;
    bool calledSpirit,assist=true;
    int nextOrder,ownOrder=-1;
    internal bool BeastMaster=>Active && PathIs(C.Ranger,3,"Beast Master");
    internal Pawn Companion {
        get {
            var p=companion;
            if(p==null || p.Discarded || p.GetComp<OriginComp>()?.handler!=Caster)return null;
            // RimWorld marks a dead pawn destroyed even while the corpse still owns it.
            if(p.Dead)return p.Corpse is {Destroyed:false}?p:null;
            return !p.Destroyed && p.Faction==Faction.OfPlayer?p:null;
        }
    }
    internal OriginComp CompanionOwner {
        get{
            if(handler is not {Dead:false,Destroyed:false,Discarded:false} || handler.Faction!=Faction.OfPlayer ||
               Caster.Dead || Caster.Faction!=Faction.OfPlayer)return null;
            var owner=handler.GetComp<OriginComp>();
            return owner?.companion==Caster && owner.BeastMaster?owner:null;
        }
    }
    void ExposeCompanion(){
        Scribe_References.Look(ref companion,"rrCompanion",true);
        Scribe_References.Look(ref handler,"rrHandler");
        Scribe_Values.Look(ref calledSpirit,"rrCalledSpirit");
        Scribe_Values.Look(ref assist,"rrAssist",true);
        Scribe_Values.Look(ref ownOrder,"rrCompanionOrder",-1);
        Scribe_Values.Look(ref nextOrder,"rrCompanionCheck");
    }

    internal bool CanBond(Pawn animal)=>BeastMaster && Ready && !Caster.Drafted && Companion==null &&
        animal is {Spawned:true,Dead:false,Downed:false} && animal.Map==Caster.Map && animal.Faction==Caster.Faction &&
        animal.RaceProps.Animal && animal is not SummonedPawn && Creatures.Of(animal).Is(CreatureType.Beast) && !animal.InMentalState && !animal.HostileTo(Caster) &&
        !animal.Position.Fogged(Caster.Map) && RimDndMod.Included(animal) &&
        animal.GetComp<OriginComp>() is {CompanionOwner:null,HasForm:false};

    internal bool BondAnimal(Pawn animal){
        if(!CanBond(animal))return false;
        Attach(animal);
        return true;
    }
    void Attach(Pawn animal){
        companion=animal;
        var link=animal.GetComp<OriginComp>();
        link.handler=Caster;
        link.Invalidate();
        nextOrder=0;
        ownOrder=-1;
        CombatFeedback.Play(BattleCue.Grace,animal.DrawPos,animal.Map,true);
    }
    void Unlink(){
        var link=companion?.GetComp<OriginComp>();
        if(link?.handler==Caster){
            link.handler=null;
            link.Invalidate();
        }
        companion=null;
        ownOrder=-1;
    }
    internal void LoseSpirit(SummonedPawn spirit){
        if(companion==spirit)Unlink();
    }
    internal bool ReleaseCompanion(Pawn expected){
        if(expected==null || Companion!=expected || !Ready || Caster.Drafted)return false;
        if(expected is SummonedPawn spirit){
            if(!spirit.Spawned || spirit.Map!=Caster.Map)return false;
            spirit.Dissolve();
        }else{
            StopCompanionOrder();
            Unlink();
        }
        return true;
    }
    void HandlerLost(){
        if(companion==null)return;
        if(companion is SummonedPawn spirit && spirit.Spawned)spirit.Dissolve();
        else Unlink();
    }

    internal int CompanionCost {
        get{
            if(!calledSpirit && Companion==null)return 0;
            for(int i=1;i<=9;i++)if(SlotsLeft(i)>0)return i;
            return -1;
        }
    }
    internal string BondProblem {
        get{
            if(!BeastMaster || !Ready || CastingSpell)return "Ranger unavailable";
            if(Caster.Drafted)return "Undraft to change the bond";
            return null;
        }
    }
    internal string CallProblem {
        get{
            if(BondProblem!=null)return BondProblem;
            if(Companion!=null)return "Release your companion first";
            if(CompanionCost<0)return "Requires a spell slot";
            if(!GenAdj.CellsAdjacent8Way(Caster).Any(SafeCell))return "Clear an adjacent cell";
            return null;
        }
    }
    internal bool CallCompanion(){
        if(CallProblem!=null)return false;
        int rank=CompanionCost;
        var cell=GenAdj.CellsAdjacent8Way(Caster).First(SafeCell);
        var wolf=SummonedPawn.BindSpirit(Caster,"beast",cell,true);
        Attach(wolf);
        calledSpirit=true;
        PaySlot(rank);
        return true;
    }
    internal string ReviveProblem {
        get{
            if(BondProblem!=null)return BondProblem;
            var p=Companion;
            if(p is not {Dead:true} || p.Corpse is not {Spawned:true} body || body.Map!=Caster.Map ||
                body.InnerPawn!=p || body.Position.Fogged(Caster.Map))return "Bring the body to this map";
            if(body is UnnaturalCorpse || p.Faction!=Caster.Faction || !p.RaceProps.IsFlesh ||
                !RimDndMod.Included(p))return "This animal cannot be revived";
            if(!Caster.Position.AdjacentTo8WayOrInside(body.Position) || !GenSight.LineOfSight(Caster.Position,body.Position,Caster.Map,true))return "Stand beside the body";
            if(body.GetRotStage()!=RotStage.Fresh || body.GetComp<ReposeComp>()?.Bound==true)return "Requires a fresh, unbound body";
            if(!ReturnPlan(p,false,out _))return "Vital anatomy cannot be restored safely";
            return CompanionCost<1?"Requires a spell slot":null;
        }
    }
    internal bool ReviveCompanion(){
        if(ReviveProblem!=null)return false;
        var animal=Companion;
        int rank=CompanionCost;
        if(!ResurrectionUtility.TryResurrect(animal,new ResurrectionParams{restoreMissingParts=false,gettingScarsChance=0f}))return false;
        PaySlot(rank);
        ApparelCare.ClearTaint(animal);
        if(animal.Spawned)SpellBursts.RestoreAt(animal,"reviveCompanion");
        return true;
    }

    internal double CompanionFactor(string stat){
        if(handler==null || CompanionOwner is not OriginComp owner)return 1;
        int rank=owner.RangerLevel;
        return stat switch{
            "MeleeDamageFactor"=>1+.03*rank,
            "MoveSpeed" when rank>=7=>1.25,
            "MeleeCooldownFactor" when rank>=11=>.5,
            _=>1
        };
    }
    bool GuardedCompanion=>CompanionOwner is OriginComp owner && owner.Ready && owner.Caster.Map==Caster.Map &&
        owner.Caster.Position.InHorDistOf(Caster.Position,12);
    void ShareCompanionSpell(string id){
        if(!shareCure || !BeastMaster || RangerLevel<15 || Companion is not {Spawned:true,Dead:false} p ||
            p.Map!=Caster.Map || !InSight(Caster,p,12))return;
        var link=p.GetComp<OriginComp>();
        if(id=="deathWard")link.deathEnd=Math.Max(link.deathEnd,PowerTick+15000);
        else if(id is "word" or "cure" or "heal" && CanMend(id,p))Mend(id,p);
        else return;
        if(id=="deathWard")SpellBursts.PrayerAt(p).Play(id,audible:false);
        else SpellBursts.RestoreAt(p,id,Caster,false);
    }

    internal bool Assist=>assist;
    internal void ChangeAssist(){
        assist=!assist;
        if(!assist)StopCompanionOrder();
    }
    void StopCompanionOrder(){
        var p=Companion;
        if(ownOrder>=0 && p?.Spawned==true && p.CurJob?.loadID==ownOrder && !p.Drafted && !p.InMentalState)
            p.jobs.EndCurrentJob(JobCondition.InterruptForced);
        ownOrder=-1;
    }
    bool AvailableBeast=>Ready && Companion is {Spawned:true,Dead:false,Downed:false} p &&
        p.Map==Caster.Map && p.Awake() && !p.InMentalState && !p.Drafted && p.jobs!=null &&
        p.stances?.stunner.Stunned!=true && p.health.capacities.CapableOf(PawnCapacityDefOf.Moving);
    bool CanSend(Pawn foe)=>AvailableBeast && foe is {Spawned:true,Dead:false,Downed:false} &&
        foe.Map==Caster.Map && foe.HostileTo(Caster) && foe.HostileTo(Companion) && !foe.IsPsychologicallyInvisible() &&
        !foe.Position.Fogged(foe.Map) && Companion.kindDef.canMeleeAttack &&
        Companion.CanReach(foe,PathEndMode.Touch,Danger.Deadly);
    internal bool DirectCompanion(Pawn foe=null,bool automatic=false){
        if(!AvailableBeast)return false;
        var p=Companion;
        Job job;
        if(foe!=null){
            if(!CanSend(foe))return false;
            job=JobMaker.MakeJob(JobDefOf.AttackMelee,foe);
            job.killIncappedTarget=false;
            job.maxNumMeleeAttacks=automatic?2:6;
        }else{
            var cell=GenAdj.CellsAdjacent8Way(Caster).Where(c=>SafeCell(c) && !c.IsForbidden(p) &&
                p.CanReach(c,PathEndMode.OnCell,Danger.Some)).OrderBy(c=>c.DistanceToSquared(p.Position)).FirstOrDefault(IntVec3.Invalid);
            if(!cell.IsValid)return false;
            job=JobMaker.MakeJob(JobDefOf.Goto,cell);
        }
        job.expiryInterval=600;
        job.locomotionUrgency=LocomotionUrgency.Sprint;
        if(!p.jobs.TryTakeOrderedJob(job,requestQueueing:false))return false;
        ownOrder=automatic?job.loadID:-1;
        nextOrder=PowerTick+(automatic?60:360);
        return true;
    }

    void TickCompanion(){
        if(companion==null || PowerTick<nextOrder || !Caster.Spawned)return;
        nextOrder=PowerTick+60;
        var p=Companion;
        if(p==null){Unlink();return;}
        if(!assist || !Caster.Drafted || AutoPaused || !BeastMaster){
            if(ownOrder>=0)StopCompanionOrder();
            return;
        }
        if(!AvailableBeast || p.GetLord()!=null || p.CurJob?.playerForced==true || p.jobs.jobQueue.Count>0 ||
            p.carryTracker?.CarriedThing!=null || p.stances.FullBodyBusy || p.CurJobDef==JobDefOf.AttackMelee)return;
        var enemy=EngagedTarget();
        if(enemy!=null && p.Position.InHorDistOf(Caster.Position,30) && InSight(Caster,enemy,12) && DirectCompanion(enemy,true))return;
        if(!p.Position.InHorDistOf(Caster.Position,4) && p.Position.InHorDistOf(Caster.Position,30))
            DirectCompanion(null,true);
    }
    IEnumerable<CombatAction> CompanionActions(){
        if(!BeastMaster)yield break;
        yield return new CombatAction{Id="primalBond",Name="Companion",Icon=65,Kind=TrayKind.Martial,CanAuto=false,
            Description="Manage your primal bond.",Count=Companion?.LabelShort??"Choose",Use=()=>CharacterSheet.Open(Caster,SheetPage.Companion)};
        if(Companion==null || Companion.Dead)yield break;
        string blocked=AvailableBeast?null:"Companion unavailable or drafted separately";
        yield return new CombatAction{Id="beastAttack",Name="Attack",Icon=FeatureArt.Attack,Kind=TrayKind.Martial,CanAuto=false,
            Description="Send your companion to attack a reachable hostile pawn.",Disabled=blocked,
            Use=()=>Find.Targeter.BeginTargeting(new TargetingParameters{canTargetPawns=true,canTargetBuildings=false,
                validator=t=>CanSend(t.Thing as Pawn)},t=>{if(t.Thing is Pawn foe)DirectCompanion(foe);})};
        yield return new CombatAction{Id="beastReturn",Name="Heel",Icon=FeatureArt.Haste,Kind=TrayKind.Martial,CanAuto=false,
            Description="Call your companion to your side. Hold off automatic orders for 6 seconds.",Disabled=blocked,Use=()=>DirectCompanion()};
        yield return new CombatAction{Id="beastAssist",Name="Assist",Icon=65,Kind=TrayKind.Martial,CanAuto=false,Toggle=true,
            Description="When drafted, call your companion close and send it against nearby hostile targets. Respects Pause automation.",
            Count=assist?AutoPaused?"Paused":"On":"Off",Use=ChangeAssist};
    }
}
