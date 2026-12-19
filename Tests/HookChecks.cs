using System;
using System.Linq;
using Verse;
using Verse.AI;
using RimWorld;
using HarmonyLib;
using C=RimDND.PathClass;

namespace RimDND;
public sealed partial class OriginComp
{
    internal void CheckHooks(Action<bool,string> check,Action<string> report){
        var map=Caster.Map;
        void Train(C path,string sub,int rank){
            build=new Progression{XP=355000};
            for(int i=1;i<=rank;i++)
                if(!build.Take(path,build.NeedsTraining(path)?build.AvailableTrainings(path)[0]:"",
                    path==C.Fighter && i==1?Progression.Styles[0]:"",i==3?sub:"",null,path==C.Fighter && i==4?"Polearm Master":path==C.Fighter && i==6?"Sentinel":""))throw new Exception("Train "+i);
        }
        Caster.equipment.DropAllEquipment(Caster.Position,false);
        var gear=Caster.apparel.WornApparel.First();
        var bubble=new VEF.Apparels.CompShieldBubble{parent=gear};
        gear.AllComps.Add(bubble);
        check(HasShield && HasMasterShield,"VEF energy shield suspends Mage Armor");
        gear.AllComps.Remove(bubble);
        var offhand=new VEF.Apparels.CompShield{parent=gear,equippedOffHand=true};
        gear.AllComps.Add(offhand);
        check(!HasShield && HasMasterShield,"VEF off-hand shield leaves Mage Armor active");
        offhand.equippedOffHand=false;
        check(!HasMasterShield,"Stowed shields give no bonus");
        gear.AllComps.Remove(offhand);

        var dir=GenAdj.CardinalDirections.First(d=>SafeCell(Caster.Position+d) && SafeCell(Caster.Position+d+d));
        var p=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
        GenSpawn.Spawn(p,Caster.Position+dir,map);
        var v=p.GetComp<OriginComp>();
        var brain=p.health.hediffSet.GetBrain();
        DamageWorker.DamageResult Fatal(){
            var hit=new DamageInfo(DamageDefOf.Cut,200,5,-1,Caster,brain);
            hit.SetAllowDamagePropagation(false);
            hit.SetIgnoreInstantKillProtection(true);
            return p.TakeDamage(hit);
        }
        Train(C.Paladin,"Oath of the Ancients",15);
        v.build=build;
        v.deathEnd=PowerTick+600;
        var result=Fatal();
        check(!p.Dead && v.deathEnd==0 && result.totalDamageDealt==0,"Death Ward prevents fatal brain injury without phantom damage");
        check(v.Charges("undying",1)==1,"Death Ward takes priority over Undying Sentinel");
        Fatal();
        check(!p.Dead && v.Charges("undying",1)==0,"Undying Sentinel stops the next fatal wound");
        Train(C.Barbarian,"Zealot",14);
        v.build=build;
        v.heroUntil=new(){{C.Barbarian,PowerTick+600}};
        v.divineGuard=true;
        Fatal();
        check(!p.Dead && v.zealReady==PowerTick+SlotDay,"Rage of the Gods averts lethal damage once");
        v.heroUntil=null;
        v.build=null;
        Train(C.Fighter,"Champion",3);
        Caster.drafter.Drafted=true;
        var next=p.Position+dir;
        p.pather.StartPath(next,PathEndMode.OnCell);
        p.pather.nextCell=next;
        AutoPaused=true;
        check(!CrossReach(p,next,false) && reactionUntil<=PowerTick,"Paused reactions preserve cooldown");
        AutoPaused=false;
        Caster.stances.SetStance(new Stance_Cooldown(60,p,null));
        check(!CrossReach(p,next,false) && reactionUntil<=PowerTick,"Busy defender preserves existing stance");
        Caster.jobs.StopAll();
        Caster.stances.stunner.StopStun();
        Caster.stances.SetStance(new Stance_Mobile());
        report($"Free {Caster.stances.curStance} {Caster.CurJobDef} {Caster.stances.FullBodyBusy} {CanAutomate}");
        check(!Caster.stances.FullBodyBusy && CanAutomate,"Free defender ready");
        v.withdrawUntil=PowerTick+100;
        check(!CrossReach(p,next,false) && reactionUntil<=PowerTick,"Withdraw avoids an opportunity attack");
        v.withdrawUntil=0;
        AccessTools.Method(typeof(Pawn_PathFollower),"TryEnterNextPathCell").Invoke(p.pather,null);
        report($"Step {p.Position} expected {next} reaction {reactionUntil} tick {PowerTick}");
        check(reactionUntil==PowerTick+360,"Departing enemy provokes native melee attack");
        if(!p.Dead){Fatal();check(p.Dead,"No protection after Death Ward expires");}

        Train(C.Fighter,"Champion",6);
        var sword=(ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("MeleeWeapon_LongSword"),ThingDefOf.Steel);
        Caster.equipment.AddEquipment(sword);
        check(FeatOn("Polearm Master") && FeatOn("Sentinel"),"Reach feats ready");
        bool halted=false;
        for(int i=0;i<10 && !halted;i++){
            var raider=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
            GenSpawn.Spawn(raider,next,map);
            raider.apparel.DropAll(raider.Position);
            Caster.jobs.StopAll();
            Caster.stances.SetStance(new Stance_Mobile());
            reactionUntil=0;
            var entry=Caster.Position+dir;
            raider.pather.StartPath(entry,PathEndMode.OnCell);
            raider.pather.nextCell=entry;
            AccessTools.Method(typeof(Pawn_PathFollower),"TryEnterNextPathCell").Invoke(raider.pather,null);
            check(reactionUntil==PowerTick+360,"Polearm Master reacts on entry");
            var foe=raider.GetComp<OriginComp>();
            halted=foe.Controlled(Condition.Halted) && raider.pather.debugDisabled && foe.ControlPenalty==0;
            if(halted){
                foe.haltEnd=PowerTick;
                foe.TickConditions();
                check(!raider.pather.debugDisabled,"Sentinel releases path after expiry");
            }
            if(raider.Spawned)raider.DeSpawn();
        }
        check(halted,"Sentinel halts on damage without a Dexterity penalty");
        Train(C.Warlock,"Celestial",14);
        var ally=map.mapPawns.FreeColonistsSpawned.First(x=>x!=Caster && InSight(Caster,x,12) && !x.Downed);
        var a=ally.GetComp<OriginComp>();
        var wound=HediffMaker.MakeHediff(HediffDefOf.Cut,ally,ally.RaceProps.body.corePart);
        wound.Severity=8;
        ally.health.AddHediff(wound);
        AccessTools.Method(typeof(Pawn_HealthTracker),"MakeDowned").Invoke(ally.health,new object[]{new DamageInfo(DamageDefOf.Cut,8),wound});
        check(a.rescuePending && ally.Downed,"Downing queues rescue outside health callback");
        a.ResolveRescue();
        check(!a.rescuePending && Charges("searing",1)==0 && WorstWound(ally)==null && !ally.Downed,"One Celestial charge revives wounded ally");
    }
}
