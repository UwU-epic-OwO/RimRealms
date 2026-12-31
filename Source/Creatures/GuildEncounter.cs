using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI.Group;

namespace RimDND;

public sealed class GuildEncounter : SitePartWorker
{
    public override void PostMapGenerate(Map map){
        base.PostMapGenerate(map);
        var g=GuildLedger.CurrentLedger;
        if(g.stage!=GuildStage.Travel || map.Parent!=g.site)return;
        var cells=GenRadial.RadialCellsAround(map.Center,65,true).Where(c=>c.InBounds(map) &&
            c.Standable(map) && !c.Roofed(map) && c.GetFirstPawn(map)==null &&
            map.reachability.CanReachMapEdge(c,TraverseParms.For(TraverseMode.PassDoors))).Take(90).ToList();
        if(cells.Count<4 || !g.Available || GuildLedger.Now>=g.deadline){g.Close(false);return;}
        if(!g.Hunt)cells=BestiaryDungeon.Build(map,g.site.parts[0],true,cells);
        Populate(map,g,cells,g.site.Faction??Faction.OfAncientsHostile);
    }
    internal static void Populate(Map map,GuildLedger g,List<IntVec3> cells,Faction faction){
        if(g.Field(g.job)){g.StartField(map,faction);return;}
        if(GuildLedger.NewJob(g.job)){g.StartRepeat(map,faction);return;}
        if(g.job==GuildJob.Warg){Pack(map,g,cells);return;}
        if(g.job==GuildJob.Sabotage){Depots(map,g,cells,faction);return;}
        if(g.job==GuildJob.Signal){g.StartSignal(map,faction);return;}
        if(g.job==GuildJob.Archive){g.StartArchive(map,faction);return;}
        if(g.job==GuildJob.Rescue){
            foreach(int i in new[]{0,1}){
                var guard=GuildCompany.Spawn(map,cells[i],faction,i==0?PathClass.Fighter:PathClass.Ranger,g.level,false);
                if(guard==null){g.Close(false);return;}
                LordMaker.MakeNewLord(faction,new LordJob_DefendPoint(guard.Position,6f,13f),map,new[]{guard});
            }
            SpawnCaptive(map,g,faction,cells[3]);
            Find.LetterStack.ReceiveLetter(g.Title,"RR_RescueArrival".Translate(g.captive.LabelShortCap),LetterDefOf.ThreatSmall,g.captive);
            return;
        }
        var guards=new List<Pawn>();
        var roles=g.job switch{
            GuildJob.Ash=>new[]{PathClass.Wizard,PathClass.Paladin,PathClass.Rogue},
            GuildJob.Greymaw=>new[]{PathClass.Ranger,PathClass.Rogue,PathClass.Fighter},
            GuildJob.Bounty=>new[]{PathClass.Rogue,PathClass.Fighter},
            _=>new[]{PathClass.Fighter,PathClass.Cleric,PathClass.Ranger}
        };
        foreach(var role in roles){
            var guard=GuildCompany.Spawn(map,cells[guards.Count],faction,role,g.level,false);
            if(guard==null){g.Close(false);return;}
            guards.Add(guard);
        }
        g.leader=guards[0];
        LordMaker.MakeNewLord(faction,new LordJob_DefendPoint(g.leader.Position,8f,26f),map,guards);
        if(g.Hunt){
            g.stage=GuildStage.Assault;
            if(g.job==GuildJob.Greymaw)g.swiftUntil=GuildLedger.Now+5000;
            Find.LetterStack.ReceiveLetter(g.Title,"RR_Ambush".Translate(g.leader.LabelShortCap),LetterDefOf.ThreatSmall,g.leader);
            return;
        }
        SpawnCaptive(map,g,faction,cells.Skip(3).OrderByDescending(c=>c.DistanceToSquared(g.leader.Position)).First());
        Find.LetterStack.ReceiveLetter(g.Title,"RR_Assault".Translate(),LetterDefOf.ThreatSmall,
            new LookTargets(g.leader,g.captive));
    }
    internal static void SpawnCaptive(Map map,GuildLedger g,Faction faction,IntVec3 cell){
        g.captive=PrisonerWillingToJoinQuestUtility.GeneratePrisoner(map.Tile,faction);
        GenSpawn.Spawn(g.captive,cell,map);
        g.captive.mindState.WillJoinColonyIfRescued=true;
        g.stage=GuildStage.Assault;
    }

    static void Pack(Map map,GuildLedger g,List<IntVec3> cells){
        // Native animals retain their normal stats. Only the named leader can howl.
        var kind=PawnKindDef.Named("Warg");
        foreach(var cell in cells.Take(3)){
            var warg=PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind,tile:map.Tile,forceGenerateNewPawn:true,
                allowPregnant:false,canGeneratePawnRelations:false,developmentalStages:DevelopmentalStage.Adult));
            GenSpawn.Spawn(warg,cell,map);
            GuildUndead.Provision(warg);
            if(!warg.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.ManhunterPermanent,
                forced:true,forceWake:true,transitionSilently:true)){g.Close(false);return;}
            g.leader??=warg;
        }
        g.leader.Name=new NameSingle("RR_WargName".Translate());
        g.stage=GuildStage.Assault;
        Find.LetterStack.ReceiveLetter(g.Title,"RR_WargArrival".Translate(g.leader.LabelShortCap),LetterDefOf.ThreatSmall,g.leader);
    }

    static void Depots(Map map,GuildLedger g,List<IntVec3> cells,Faction faction){
        // The foundry reserves the two side-room centers for the depots. Guard
        // each wing separately so the player can attack in either order.
        var def=ThingDef.Named("RR_GuildStore");
        for(int i=1;i<=2;i++){
            var cell=cells[i];
            var post=GenAdj.CardinalDirections.Select(d=>cell+d).FirstOrDefault(c=>c.InBounds(map) &&
                c.Standable(map) && c.GetEdifice(map)==null && c.GetFirstPawn(map)==null);
            if(post==default || !cell.Standable(map) || cell.GetEdifice(map)!=null){g.Close(false);return;}
            var guard=GuildCompany.Spawn(map,post,faction,i==1?PathClass.Fighter:PathClass.Ranger,g.level,false);
            if(guard==null){g.Close(false);return;}
            LordMaker.MakeNewLord(faction,new LordJob_DefendPoint(cell,5f,12f),map,new[]{guard});
            var store=ThingMaker.MakeThing(def);
            store.SetFaction(faction);
            GenSpawn.Spawn(store,cell,map);
            if(i==1)g.storeA=store;
            else g.storeB=store;
        }
        g.stage=GuildStage.Assault;
        Find.LetterStack.ReceiveLetter(g.Title,"RR_SabotageArrival".Translate(),LetterDefOf.ThreatSmall,
            new LookTargets(g.storeA,g.storeB));
    }

    internal static void Strike(GuildLedger g,Map map){
        var boss=g.leader;
        bool howl=g.job==GuildJob.Warg;
        int now=GuildLedger.Now;
        if(!boss.Spawned || boss.Map!=map || !boss.HostileTo(Faction.OfPlayer) ||
            boss.stances.stunner.Stunned || !boss.Awake()){
            g.mark=IntVec3.Invalid;
            g.next=now+360;
            return;
        }
        bool Visible(IntVec3 c)=>boss.Position.InHorDistOf(c,16) && GenSight.LineOfSight(boss.Position,c,map,true);
        if(!g.mark.IsValid){
            if(now<g.next || now%30!=0)return;
            var target=g.party.FirstOrDefault(p=>p?.Map==map && !p.Downed && Visible(p.Position));
            if(target==null)return;
            g.mark=target.Position;
            g.strike=now+180;
            MoteMaker.ThrowText(g.mark.ToVector3Shifted(),map,(howl?"RR_HowlIncoming":"RR_Incoming").Translate());
            if(howl)CombatFeedback.Play(BattleCue.Roar,g.mark.ToVector3Shifted(),map);
            return;
        }
        if(now<g.strike)return;
        var center=g.mark;
        g.mark=IntVec3.Invalid;
        g.next=now+720;
        if(!Visible(center))return;
        FleckMaker.ThrowDustPuff(center.ToVector3Shifted(),map,3);
        foreach(var p in map.mapPawns.AllPawnsSpawned.Where(p=>p.HostileTo(boss) &&
            p.Position.InHorDistOf(center,2) && Visible(p.Position)).ToList()){
            var hit=p.TakeDamage(new DamageInfo(g.job==GuildJob.Ash?DamageDefOf.Burn:DamageDefOf.Blunt,12,.2f,-1,boss));
            if(howl && hit.totalDamageDealt>0 && p.Spawned && !p.Dead)p.stances?.stagger.StaggerFor(120,.5f);
        }
    }
}

public sealed class GuildStore : Building
{
    public override void Destroy(DestroyMode mode=DestroyMode.Vanish){
        // Despawning a map or losing a reference on load must never count as a kill.
        var g=Spawned && mode==DestroyMode.KillFinalize?GuildLedger.CurrentLedger:null;
        base.Destroy(mode);
        if(g?.Demolition!=true || g.stage!=GuildStage.Assault)return;
        if(g.storeA==this){g.storeA=null;g.storesBroken|=1;}
        else if(g.storeB==this){g.storeB=null;g.storesBroken|=2;}
        else return;
        Messages.Message(g.job==GuildJob.Sabotage?g.StoreProgress:g.TargetProgress,MessageTypeDefOf.PositiveEvent);
    }
}
