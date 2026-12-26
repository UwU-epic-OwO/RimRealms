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
        var guards=new List<Pawn>();
        var faction=g.site.Faction??Faction.OfAncientsHostile;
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
            g.deadline=0;
            if(g.job==GuildJob.Greymaw)g.swiftUntil=GuildLedger.Now+5000;
            Find.LetterStack.ReceiveLetter(g.Title,"RR_Ambush".Translate(g.leader.LabelShortCap),LetterDefOf.ThreatSmall,g.leader);
            return;
        }
        g.captive=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,null,
            tile:map.Tile,forceGenerateNewPawn:true,allowPregnant:false,canGeneratePawnRelations:false));
        GenSpawn.Spawn(g.captive,cells.Skip(3).OrderByDescending(c=>c.DistanceToSquared(g.leader.Position)).First(),map);
        HealthUtility.TryAnesthetize(g.captive);
        g.stage=GuildStage.Assault;
        g.deadline=0;
        Find.LetterStack.ReceiveLetter(g.Title,"RR_Assault".Translate(),LetterDefOf.ThreatSmall,
            new LookTargets(g.leader,g.captive));
    }

    internal static void Strike(GuildLedger g,Map map){
        var boss=g.leader;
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
            MoteMaker.ThrowText(g.mark.ToVector3Shifted(),map,"RR_Incoming".Translate());
            return;
        }
        if(now<g.strike)return;
        var center=g.mark;
        g.mark=IntVec3.Invalid;
        g.next=now+720;
        if(!Visible(center))return;
        FleckMaker.ThrowDustPuff(center.ToVector3Shifted(),map,3);
        foreach(var p in map.mapPawns.AllPawnsSpawned.Where(p=>p.HostileTo(boss) &&
            p.Position.InHorDistOf(center,2) && Visible(p.Position)).ToList())
            p.TakeDamage(new DamageInfo(g.job==GuildJob.Ash?DamageDefOf.Burn:DamageDefOf.Blunt,12,.2f,-1,boss));
    }
}
