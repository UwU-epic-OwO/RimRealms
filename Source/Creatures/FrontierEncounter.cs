using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace RimDND;

internal sealed partial class FrontierRun
{
    internal Building_Door gate;
    internal List<Pawn> guards=new();
    internal List<FrontierPost> posts=new();
    internal int completed,alarmAt,limit;
    internal bool alerted,reinforced;
    internal IntVec3 At(Map map,int x,int z)=>map.Center+new IntVec3((seed&1)==0?x:-x,0,z);
    List<string> stations=new();
    internal bool Done(string id){
        int i=stations.IndexOf(id);
        return i>=0 && (completed&(1<<i))!=0;
    }
    internal bool Finished(FrontierPost post)=>posts.Contains(post) && (completed&(1<<posts.IndexOf(post)))!=0;

    void ExposeEncounter(){
        ExposeObjectives();
        Scribe_Collections.Look(ref stations,"stations",LookMode.Value);
        Scribe_References.Look(ref gate,"door");
        Scribe_Collections.Look(ref guards,"defenders",LookMode.Reference);
        Scribe_Collections.Look(ref posts,"posts",LookMode.Reference);
        Scribe_Values.Look(ref completed,"completed");
        Scribe_Values.Look(ref alarmAt,"alarmAt");
        Scribe_Values.Look(ref limit,"limit");
        Scribe_Values.Look(ref alerted,"alerted");
        Scribe_Values.Look(ref reinforced,"reinforced");
    }

    internal string Progress{
        get{
            string text=string.Join(" · ",posts.Where(p=>p?.Spawned==true && !Finished(p) && Available(p)).Select(p=>p.LabelCap.ToString()));
            if(Hold)text+="\n"+HoldStatus;
            if(alerted && !reinforced && !Done("Signal") && !Done("Parley"))text+="\n"+"RR_FrontierWarning".Translate(Math.Max(0,alarmAt-GuildLedger.Now).ToStringTicksToPeriod());
            if(limit>0)text+="\n"+"RR_FrontierClock".Translate(Math.Max(0,limit-GuildLedger.Now).ToStringTicksToPeriod());
            return text;
        }
    }
    FrontierPost Post(Map map,string id,int x,int z){
        var post=(FrontierPost)GenSpawn.Spawn(ThingDef.Named("RR_Frontier"+id),At(map,x,z),map);
        stations.Add(id);
        posts.Add(post);
        return post;
    }

    internal void Start(GuildLedger g,Map map){
        Rand.PushState(seed);
        try{
            g.stage=GuildStage.Assault;
            Post(map,"Cache",-14,14);
            if(Rescue(job)){
                gate=(Building_Door)ThingMaker.MakeThing(ThingDefOf.Door,ThingDefOf.WoodLog);
                gate.SetFactionDirect(Faction.OfAncientsHostile);
                GenSpawn.Spawn(gate,At(map,14,7),map);
                Post(map,"Parley",0,-12);
                Post(map,"Key",14,0);
                if(!peaceful)Post(map,"Signal",-14,0);
                GuildEncounter.SpawnCaptive(map,g,Faction.OfAncientsHostile,At(map,14,14));
                for(int i=0;i<count;i++){
                    bool rival=job==GuildJob.WarrensRace && i==2;
                    var defender=Guard(map,rival?14:i==0?0:-14,rival?3:i==0?14:i==1?2:10+i,
                        rival?PathClass.Rogue:i==0?PathClass.Fighter:PathClass.Ranger,i==1 && !Veteran(job));
                    if(rival)competitor=defender;
                }
                if(competitor!=null)limit=GuildLedger.Now+7200;
            }else if(Mine)StartMine(map);
            else StartHold(map);
            Find.LetterStack.ReceiveLetter(g.Title,g.Terms,LetterDefOf.NeutralEvent,new LookTargets(posts.Cast<Thing>()));
        }finally{Rand.PopState();}
    }

    Pawn Guard(Map map,int x,int z,PathClass path,bool guardian=false,bool assault=false){
        var cell=At(map,x,z);
        var faction=partner?.HostileTo(Faction.OfPlayer)==true?partner:Faction.OfAncientsHostile;
        if(guardian && beast!=null && SetupControls.BestiaryEncounters && RimDndMod.Settings.monsterSites &&
            DefDatabase<PawnKindDef>.GetNamedSilentFail(beast) is PawnKindDef kind){
            var animal=PawnGenerator.GeneratePawn(kind);
            GenSpawn.Spawn(animal,cell,map);
            GuildUndead.Provision(animal);
            animal.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.ManhunterPermanent,forced:true,forceWake:true);
            guards.Add(animal);
            return animal;
        }
        var ancestry=lineage!=null && SetupControls.NativeLineages?DefDatabase<XenotypeDef>.GetNamedSilentFail(lineage):null;
        var guard=GuildCompany.Spawn(map,cell,faction,path,level,false,lineage:ancestry,
            supplier:faction==partner?partner.def.techLevel:TechLevel.Medieval);
        if(guard==null)return null;
        guards.Add(guard);
        LordJob order=assault?new LordJob_AssaultColony(faction,canKidnap:false,canSteal:false):
            new LordJob_DefendPoint(cell,2f,6f);
        LordMaker.MakeNewLord(faction,order,map,new[]{guard});
        return guard;
    }

    internal bool Lost(Map map){
        var g=GuildLedger.CurrentLedger;
        if(limit>0 && GuildLedger.Now>=limit && (Mine || Fighting(competitor,map) && !g.rescued)){
            Messages.Message((Mine?"RR_FrontierBuried":"RR_FrontierTooLate").Translate(),MessageTypeDefOf.NegativeEvent);
            return true;
        }
        if(Rescue(job))return !g.rescued && g.captive?.MapHeld!=map;
        for(int i=0;i<stations.Count;i++)
            if(stations[i] is "Survey" or "Refuge" or "Village" or "Standard" &&
                (completed&(1<<i))==0 && posts[i]?.Map!=map)return true;
        return false;
    }

    internal bool Update(GuildLedger g,Map map){
        if(Mine)return MineWon(map);
        if(Hold)return HoldWon(g,map);
        if(limit>0 && !Fighting(competitor,map))limit=0;
        bool scout=job!=GuildJob.WarrensRace || guards.Count>1 && Fighting(guards[1],map);
        if(!scout)alerted=false;
        if(!peaceful && scout && !Done("Signal") && !Done("Parley") && !reinforced){
            if(!alerted && (gate==null || gate.Destroyed || gate.Open ||
                g.party.Any(p=>p?.Map==map && p.Position.InHorDistOf(At(map,0,0),4)))){
                alerted=true;
                alarmAt=GuildLedger.Now+600;
                Messages.Message("RR_FrontierAlarm".Translate(),new TargetInfo(At(map,-14,0),map),MessageTypeDefOf.ThreatSmall);
            }
            if(alerted && GuildLedger.Now>=alarmAt){
                reinforced=true;
                Guard(map,0,10,PathClass.Rogue,assault:true);
            }
        }
        return g.rescued;
    }

    internal bool Can(FrontierPost post,Pawn p){
        var g=GuildLedger.CurrentLedger;
        if(g.frontier!=this || g.stage!=GuildStage.Assault || GuildLedger.Now>=g.deadline || !post.Spawned ||
            p.Map!=post.Map || !p.IsColonistPlayerControlled || p.Downed || !g.party.Contains(p) ||
            !posts.Contains(post) || Finished(post) || !p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation))return false;
        return Available(post);
    }
    bool Available(FrontierPost post)=>post.def.defName switch{
            "RR_FrontierTruce"=>Partner && defended && !defeated,
            "RR_FrontierChallenge"=>defended && !defeated && Fighting(chief,post.Map),
            "RR_FrontierStandard"=>defended && (defeated || Done("Truce")),
            "RR_FrontierSignal"=>!reinforced && !Done("Parley"),
            "RR_FrontierParley" or "RR_FrontierKey"=>gate?.Spawned==true,
            _=>true};

    internal bool Finish(FrontierPost post,Pawn p){
        if(!Can(post,p) || !p.CanReachImmediate(post,Verse.AI.PathEndMode.Touch))return false;
        switch(post.def.defName){
            case "RR_FrontierSwitch":
                foreach(var trap in traps)if(trap?.Spawned==true)trap.Destroy();
                break;
            case "RR_FrontierChallenge":Attack(chief);break;
            case "RR_FrontierTruce":
                partner.TryAffectGoodwillWith(Faction.OfPlayer,15);
                foreach(var guard in guards.Where(q=>Fighting(q,p.Map))){
                    guard.GetLord()?.RemovePawn(guard);
                    guard.DeSpawn();
                    Find.WorldPawns.PassToWorld(guard);
                }
                break;
            case "RR_FrontierCache":
                var loot=ThingMaker.MakeThing(ThingDefOf.Silver);
                loot.stackCount=Veteran(job)?180:65;
                if(!GenPlace.TryPlaceThing(loot,post.Position,post.Map,ThingPlaceMode.Near)){loot.Destroy();return false;}
                break;
            case "RR_FrontierParley":case "RR_FrontierKey":
                gate.Destroy();
                gate=null;
                break;
        }
        completed|=1<<posts.IndexOf(post);
        Messages.Message("RR_FrontierDone".Translate(post.LabelCap),post,MessageTypeDefOf.PositiveEvent);
        return true;
    }
}
