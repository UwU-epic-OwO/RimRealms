using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace RimDND;

internal sealed partial class FrontierRun
{
    internal List<Pawn> guards=new();
    internal List<FrontierPost> posts=new();
    List<Thing> traps=new();
    internal int completed;
    internal IntVec3 At(Map map,int x,int z)=>map.Center+new IntVec3((seed&1)==0?x:-x,0,z);
    internal bool Finished(FrontierPost post)=>posts.Contains(post) && (completed&(1<<posts.IndexOf(post)))!=0;
    void ExposeEncounter(){
        Scribe_Collections.Look(ref posts,"posts",LookMode.Reference);
        Scribe_Collections.Look(ref traps,"traps",LookMode.Reference);
        Scribe_Values.Look(ref completed,"completed");
    }
    internal string Progress=>peaceful?("RR_Quiet"+job+"Terms").Translate().ToString():GuildLedger.CurrentLedger.TargetProgress;
    void Post(Map map,string id,int x,int z)=>
        posts.Add((FrontierPost)GenSpawn.Spawn(ThingDef.Named("RR_Frontier"+id),At(map,x,z),map));

    internal void Start(GuildLedger g,Map map){
        Rand.PushState(seed);
        try{
            g.stage=GuildStage.Assault;
            Post(map,"Cache",-14,14);
            if(job==GuildJob.Warrens){
                if(!peaceful){
                    var gate=ThingMaker.MakeThing(ThingDefOf.Door,ThingDefOf.WoodLog);
                    gate.SetFactionDirect(Faction.OfAncientsHostile);
                    GenSpawn.Spawn(gate,At(map,14,7),map);
                }
                GuildEncounter.SpawnCaptive(map,g,Faction.OfAncientsHostile,At(map,14,14));
            }
            if(peaceful){
                if(Mine)Post(map,"Survey",14,14);
                Thing target=Mine?posts.Last():g.captive;
                Find.LetterStack.ReceiveLetter(g.Title,g.Terms,LetterDefOf.NeutralEvent,target);
                return;
            }
            if(Mine){
                Post(map,"Switch",0,-12);
                foreach(int x in new[]{-14,14})
                    foreach(int z in new[]{-4,4}){
                        var trap=ThingMaker.MakeThing(ThingDef.Named("TrapSpike"),ThingDefOf.WoodLog);
                        trap.SetFactionDirect(Faction.OfAncientsHostile);
                        traps.Add(GenSpawn.Spawn(trap,At(map,x,z),map));
                    }
            }
            for(int i=0;i<count;i++){
                var slot=Defender(i);
                var faction=HostilePartner??Faction.OfAncientsHostile;
                var cell=At(map,slot.x,slot.z);
                Pawn pawn;
                if(slot.animal && beast!=null){
                    pawn=PawnGenerator.GeneratePawn(PawnKindDef.Named(beast));
                    pawn.SetFactionDirect(faction);
                    GenSpawn.Spawn(pawn,cell,map);
                    GuildUndead.Provision(pawn);
                }else{
                    var family=slot.people==null?lineage:AncestryGeneration.Frontier(slot.people)?.defName;
                    var ancestry=family!=null && SetupControls.NativeLineages?DefDatabase<XenotypeDef>.GetNamedSilentFail(family):null;
                    pawn=GuildCompany.Spawn(map,cell,faction,slot.role,slot.rank,false,lineage:ancestry,
                        supplier:faction==partner?partner.def.techLevel:TechLevel.Medieval);
                }
                if(pawn==null){g.Close(false);return;}
                guards.Add(pawn);
                LordMaker.MakeNewLord(faction,new LordJob_DefendPoint(cell,3f,9f),map,new[]{pawn});
            }
            g.MarkTargets(guards,job==GuildJob.WarrensRace);
        }finally{Rand.PopState();}
    }

    internal bool Lost(Map map)=>Mine?posts.LastOrDefault()?.Map!=map && (completed&2)==0:
        !GuildLedger.CurrentLedger.rescued && GuildLedger.CurrentLedger.captive?.MapHeld!=map;
    internal bool Update(GuildLedger g,Map map)=>Mine?(completed&2)!=0:g.rescued;

    internal bool Can(FrontierPost post,Pawn p){
        var g=GuildLedger.CurrentLedger;
        return g.frontier==this && (g.stage==GuildStage.Assault || g.stage==GuildStage.Return && post.def.defName=="RR_FrontierCache") &&
            GuildLedger.Now<g.deadline && post.Spawned && p.Map==post.Map && p.IsColonistPlayerControlled &&
            !p.Downed && g.party.Contains(p) && posts.Contains(post) && !Finished(post) &&
            p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation);
    }
    internal bool Finish(FrontierPost post,Pawn p){
        if(!Can(post,p) || !p.CanReachImmediate(post,Verse.AI.PathEndMode.Touch))return false;
        switch(post.def.defName){
            case "RR_FrontierSwitch":
                foreach(var trap in traps)if(trap?.Spawned==true)trap.Destroy();
                break;
            case "RR_FrontierCache":
                var loot=ThingMaker.MakeThing(Mine?ThingDefOf.Gold:ThingDefOf.Silver);
                loot.stackCount=Mine?(Veteran(job)?18:7):(Veteran(job)?180:65);
                if(!GenPlace.TryPlaceThing(loot,post.Position,post.Map,ThingPlaceMode.Near)){loot.Destroy();return false;}
                break;
        }
        completed|=1<<posts.IndexOf(post);
        Messages.Message("RR_FrontierDone".Translate(post.LabelCap),post,MessageTypeDefOf.PositiveEvent);
        return true;
    }
}
