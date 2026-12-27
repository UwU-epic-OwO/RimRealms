using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace RimDND;

public sealed partial class GuildLedger
{
    internal GuildErrand errand;
    internal void ExposeErrand()=>Scribe_Deep.Look(ref errand,"rrErrand");
    internal void ClearErrand()=>errand=null;
    internal string ErrandProgress=>errand?.Progress??"";
    internal bool ErrandLost(Map map)=>errand==null || errand.Lost(map);
    internal bool ErrandWon(Map map)=>errand.Advance(this,map);
    internal void StartErrand(Map map,Faction faction){
        errand=new GuildErrand{kind=job,enemy=faction};
        if(!errand.Place(this,map)){Close(false);return;}
        stage=GuildStage.Assault;
        Find.LetterStack.ReceiveLetter(Title,Brief(job,level)+"\n\n"+errand.Progress,
            LetterDefOf.ThreatSmall,new LookTargets(errand.posts.Cast<Thing>()));
    }
}

// Slot order is part of the save. Destruction leaves a hole so one objective
// cannot silently take over another's credit when a map is reloaded.
internal sealed partial class GuildErrand : IExposable
{
    internal GuildJob kind;
    internal Faction enemy;
    internal List<GuildErrandPost> posts=new();
    internal int done,answer,signal;
    internal List<int> survey=new(){0,0,0};
    internal Dictionary<int,int> crossing=new();
    internal Dictionary<int,int> cargo=new();
    int last=-1;
    bool ambushed;
    internal const int Observation=180,Transmission=600;
    internal const int SurveyRadius=2,DispatchRadius=4;
    internal const int WorkTicks=180;
    internal static string RouteHint(GuildJob key,bool alternate){
        string id=key switch{
            GuildJob.Survey=>"Survey",GuildJob.Roadblock=>"Road",GuildJob.Watch=>"Watch",
            GuildJob.Salvage=>"Scrap",GuildJob.Dispatch=>"Dispatch",GuildJob.Seal=>"Seal",
            _=>null
        };
        return id==null?"":("RR_FindMap"+GuildLedger.PlanFor(key,alternate)).Translate()+" · "+
            ("RR_ErrandRoute"+id+(alternate?"B":"A")).Translate();
    }
    internal static readonly string[] Cards={"SunTower","MoonWave","SunWave","MoonTower"};
    internal bool Has(int i)=>(done & (1<<i))!=0;
    int Count=>(done&1)+((done>>1)&1)+((done>>2)&1);

    public void ExposeData(){
        Scribe_Values.Look(ref kind,"kind");
        Scribe_References.Look(ref enemy,"faction");
        Scribe_Collections.Look(ref posts,"posts",LookMode.Reference);
        Scribe_Values.Look(ref done,"completed");
        Scribe_Values.Look(ref answer,"answer");
        Scribe_Values.Look(ref signal,"transmission");
        Scribe_Values.Look(ref last,"lastTick",-1);
        Scribe_Values.Look(ref ambushed,"ambush");
        Scribe_Collections.Look(ref survey,"observation",LookMode.Value);
        Scribe_Collections.Look(ref crossing,"passage",LookMode.Value,LookMode.Value);
        Scribe_Collections.Look(ref cargo,"cargo",LookMode.Value,LookMode.Value);
    }

    internal bool Place(GuildLedger g,Map map){
        int wing=g.Alternate?1:-1;
        IntVec3 At(int x,int z)=>map.Center+new IntVec3(x,0,z);
        bool Put(string id,int x,int z){
            var cell=At(x,z);
            if(!cell.Standable(map) || cell.GetEdifice(map)!=null)return false;
            var post=(GuildErrandPost)GenSpawn.Spawn(ThingDef.Named("RR_Errand"+id),cell,map);
            posts.Add(post);
            return true;
        }
        bool Defend(PathClass role,int x,int z)=>SpawnGuard(map,At(x,z),role,g.level,false);
        switch(kind){
            case GuildJob.Survey:
                return Put("Overlook",-17,0) && Put("Overlook",17,0) && Put("Overlook",0,17)
                    && Defend(PathClass.Ranger,17*wing,2);
            case GuildJob.Roadblock:
                // The outer aisles narrow to a single-cell doorway. A breach
                // must be crossed by the same scout who reaches its waypost.
                foreach(int side in new[]{-17,17}){
                    var door=At(side,8).GetEdifice(map);
                    if(door is not Building_Door)return false;
                    door.Destroy();
                    if(!Put("Rockfall",side,8))return false;
                }
                return Put("Waypost",-17,11) && Put("Waypost",17,11) &&
                    Defend(PathClass.Fighter,17*wing,2);
            case GuildJob.Watch:
                return Put("Watch",0,0) && Put("Watch",-17*wing,17) &&
                    Defend(PathClass.Ranger,2*wing,0);
            case GuildJob.Salvage:
                return Put("Scrap",-17,0) && Put("Scrap",17,0) &&
                    Defend(PathClass.Ranger,17*wing,2) && Defend(PathClass.Fighter,-17*wing,2);
            case GuildJob.Dispatch:
                return Put("Route",0,17) && Put("Beacon",0,-14) && Defend(PathClass.Rogue,0,14);
            case GuildJob.Seal:
                answer=Rand.Range(0,4);
                if(!Put("Plaque",-17,0) || !Put("Plaque",17,0) || !Put("Plaque",0,0))return false;
                var designs=Cards.ToList();
                designs.Shuffle();
                for(int i=0;i<4;i++)
                    if(!Put(designs[i],i*2-3,17))return false;
                return Defend(PathClass.Rogue,17*wing,2) && Defend(PathClass.Fighter,0,-2);
            default:return false;
        }
    }

    bool SpawnGuard(Map map,IntVec3 origin,PathClass role,int level,bool raid){
        var cell=GenRadial.RadialCellsAround(origin,4,true).FirstOrDefault(c=>c.InBounds(map) &&
            c.Standable(map) && c.GetFirstPawn(map)==null && c.GetEdifice(map)==null);
        if(cell==default)return false;
        var faction=enemy??Faction.OfAncientsHostile;
        var pawn=GuildCompany.Spawn(map,cell,faction,role,level,false);
        if(pawn==null)return false;
        LordJob lord=raid?new LordJob_AssaultColony(faction,canKidnap:false,canTimeoutOrFlee:false,canSteal:false):
            new LordJob_DefendPoint(cell,2f,9f);
        LordMaker.MakeNewLord(faction,lord,map,new[]{pawn});
        return true;
    }

    void Ambush(Map map,GuildLedger g){
        if(ambushed)return;
        ambushed=true;
        int x=g.Alternate?17:-17;
        SpawnGuard(map,map.Center+new IntVec3(x,0,0),PathClass.Fighter,g.level,true);
        SpawnGuard(map,map.Center+new IntVec3(-x,0,0),PathClass.Wizard,g.level,true);
        Messages.Message("RR_ErrandRaid".Translate(),new TargetInfo(map.Center,map),MessageTypeDefOf.ThreatSmall);
    }

    internal void Removed(GuildErrandPost post,bool lethal){
        int i=posts.IndexOf(post);
        if(i<0)return;
        posts[i]=null;
        if(!lethal || kind!=GuildJob.Roadblock || i>=2 || Has(i))return;
        done|=1<<i;
        if(posts[i+2]?.Spawned==true)Messages.Message("RR_ErrandBreach".Translate(),posts[i+2],MessageTypeDefOf.TaskCompletion);
    }

    internal bool Lost(Map map){
        bool Here(int i)=>posts[i]?.Map==map;
        int Remaining(){
            int n=0;
            for(int i=0;i<3;i++)if(Has(i) || Here(i))n++;
            return n;
        }
        bool Original(){
            for(int i=3;i<posts.Count;i++)if(Here(i) && posts[i].Card==answer)return true;
            return false;
        }
        bool Open(int i)=>Here(i+2) && (Has(i) || Here(i));
        return kind switch{
            GuildJob.Survey=>Remaining()<2,
            GuildJob.Watch=>done==0 && !Here(0) && !Here(1),
            GuildJob.Roadblock=>!Open(0) && !Open(1),
            GuildJob.Salvage=>!Has(0) && !Here(0) || !Has(1) && !Here(1),
            GuildJob.Dispatch=>!Has(0) && !Here(0) || !Here(1),
            GuildJob.Seal=>!Has(3) && (Remaining()<2 || !Original()),
            _=>true
        };
    }

    static bool Standing(Pawn pawn,Map map)=>pawn?.Map==map && pawn.IsFreeColonist &&
        !pawn.Downed && pawn.Awake() && pawn.GetPosture()==PawnPosture.Standing;
    bool Watched(GuildLedger g,int i,int radius){
        var post=posts[i];
        if(post?.Spawned!=true)return false;
        foreach(var p in g.party)
            if(Standing(p,post.Map) && p.Position.InHorDistOf(post.Position,radius) &&
                (kind!=GuildJob.Survey || GenSight.LineOfSight(p.Position,post.Position,post.Map,true)))return true;
        return false;
    }

    internal bool Advance(GuildLedger g,Map map){
        if(last==GuildLedger.Now && kind is GuildJob.Survey or GuildJob.Dispatch)return false;
        last=GuildLedger.Now;
        switch(kind){
            case GuildJob.Survey:
                for(int i=0;i<3;i++){
                    if(Has(i))continue;
                    survey[i]=Watched(g,i,SurveyRadius)?survey[i]+1:0;
                    if(survey[i]>=Observation){
                        done|=1<<i;
                        Messages.Message(Progress,posts[i],MessageTypeDefOf.PositiveEvent);
                        if(Count>=2)return true;
                    }
                }
                break;
            case GuildJob.Roadblock:
                foreach(var p in g.party){
                    if(!Standing(p,map))continue;
                    for(int i=0;i<2;i++){
                        if(!Has(i) || posts[i+2]?.Map!=map)continue;
                        var marker=posts[i+2].Position;
                        if(p.Position==marker+IntVec3.South*3 &&
                            (!crossing.TryGetValue(p.thingIDNumber,out var previous) || previous!=i)){
                            crossing[p.thingIDNumber]=i;
                            Messages.Message("RR_ErrandCrossed".Translate(),posts[i+2],MessageTypeDefOf.TaskCompletion);
                        }
                        if(crossing.TryGetValue(p.thingIDNumber,out var lane) && i==lane &&
                            p.Position.InHorDistOf(marker,1.5f))return true;
                    }
                }
                break;
            case GuildJob.Watch:return done!=0;
            case GuildJob.Salvage:return done==3;
            case GuildJob.Dispatch:return Has(0) && Watched(g,1,DispatchRadius) && ++signal>=Transmission;
            case GuildJob.Seal:return Has(3);
        }
        return false;
    }

    internal string Progress=>kind switch{
        GuildJob.Survey=>"RR_ErrandSeen".Translate(Count),
        GuildJob.Roadblock=>"RR_ErrandLanes".Translate(Lane(0),Lane(1)),
        GuildJob.Watch=>"RR_ErrandCargo".Translate(),
        GuildJob.Salvage=>"RR_ErrandMarked".Translate(Count),
        GuildJob.Dispatch=>Has(0)?"RR_ErrandSignal".Translate(signal/60):"RR_ErrandCopy".Translate(),
        GuildJob.Seal=>"RR_ErrandClues".Translate(Count,Clue(0),Clue(1),Clue(2)),
        _=>""
    };
    string Lane(int i)=>(posts[i+2]?.Spawned!=true || !Has(i) && posts[i]?.Spawned!=true?"RR_ErrandRuined":
        !Has(i)?"RR_ErrandBlocked":crossing.ContainsValue(i)?"RR_ErrandFar":"RR_ErrandGap").Translate();
    // Valid seal codes 000, 011, 101 and 110 have even parity. Any two
    // independent features identify exactly one card.
    internal static int Code(int card)=>card*2+((card^(card>>1))&1);
    string Clue(int i)=>!Has(i)?"?":(i switch{
        0=>answer<2?"RR_ErrandRound":"RR_ErrandSquare",
        1=>(answer&1)==0?"RR_ErrandSun":"RR_ErrandMoon",
        _=>(Code(answer)&1)==0?"RR_ErrandTower":"RR_ErrandWave"
    }).Translate().ToString();
}
