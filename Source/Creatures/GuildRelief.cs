using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace RimDND;

public sealed partial class GuildLedger
{
    internal GuildRelief relief;
    void ExposeRelief()=>Scribe_Deep.Look(ref relief,"rrGuildRelief");
    void ClearRelief(){
        var end=relief;
        relief=null;
        end?.Release();
    }
    internal void StartRelief(Map map,Faction faction){
        ClearRelief();
        relief=new GuildRelief();
        stage=GuildStage.Assault;
        relief.Start(this,map,faction);
    }
    bool ReliefLost(Map map)=>relief==null || relief.Lost(map);
    bool ReliefWon(Map map)=>relief.Step(map);
    internal string ReliefProgress=>relief?.Progress??"";
}

// Only the active mission owns this record. Never search other portals for
// matching buildings or infer a successful interaction from a missing target.
internal sealed partial class GuildRelief : IExposable
{
    internal const int SafeRadius=3, YardRadius=5, Volley=900, ClearTime=300;
    internal GuildReliefPost post,left,right,crate;
    internal int disabled,sections=6,nextVolley,clearTicks;
    internal bool started,attacked;
    int checkedAt=-1;
    internal Pawn guide;
    internal List<Pawn> charges=new();
    internal int rescued,gate;
    Faction enemy;
    List<Building> walls;
    GuildLedger Ledger=>GuildLedger.CurrentLedger;
    GuildJob Job=>Ledger.job;
    int Side=>Ledger.Alternate?1:-1;

    internal static string RouteHint(GuildJob key,bool alternate){
        if(key==GuildJob.Fold)return (alternate?"RR_ReliefNear":"RR_ReliefFar").Translate();
        string side=(alternate?"RR_ReliefEast":"RR_ReliefWest").Translate();
        return (key switch{
            GuildJob.Crossing=>"RR_ReliefAmbush",
            GuildJob.Stores=>"RR_ReliefRogue",
            _=>"RR_ReliefRanger"
        }).Translate(side);
    }

    public void ExposeData(){
        Scribe_References.Look(ref enemy,"enemy");
        Scribe_References.Look(ref post,"post");
        Scribe_References.Look(ref left,"west");
        Scribe_References.Look(ref right,"east");
        Scribe_References.Look(ref crate,"third");
        Scribe_References.Look(ref guide,"handler");
        Scribe_Collections.Look(ref walls,"sealWalls",LookMode.Reference);
        Scribe_Collections.Look(ref charges,"charges",LookMode.Reference);
        Scribe_Values.Look(ref started,"started");
        Scribe_Values.Look(ref attacked,"ambush");
        Scribe_Values.Look(ref gate,"gate");
        Scribe_Values.Look(ref rescued,"rescued");
        Scribe_Values.Look(ref disabled,"disabled");
        Scribe_Values.Look(ref sections,"sections",6);
        Scribe_Values.Look(ref nextVolley,"nextVolley");
        Scribe_Values.Look(ref clearTicks,"clearTicks");
        Scribe_Values.Look(ref checkedAt,"checkedAt",-1);
    }

    internal void Start(GuildLedger ledger,Map map,Faction faction){
        enemy=faction;
        var center=map.Center;
        GuildReliefPost Place(string id,int x,int z)=>(GuildReliefPost)GenSpawn.Spawn(
            ThingDef.Named(id),center+new IntVec3(x,0,z),map);
        switch(Job){
            case GuildJob.Siege:
                post=Place("RR_ReliefWagon",0,0);
                left=Place("RR_ReliefEngine",-17,0);
                right=Place("RR_ReliefEngine",17,0);
                Guard(map,Side*15,0,PathClass.Ranger);
                Guard(map,-Side*15,0,PathClass.Fighter);
                break;
            case GuildJob.Stores:
                // Enclose a real 5x5 storeroom, even on a large gallery roll.
                walls=new();
                var room=center+IntVec3.North*17;
                foreach(var cell in CellRect.CenteredOn(room,7,7).EdgeCells){
                    if(cell==room+IntVec3.South*3)continue;
                    cell.GetEdifice(map)?.Destroy();
                    walls.Add((Building)GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Wall,ThingDefOf.BlocksGranite),cell,map));
                }
                foreach(var c in CellRect.CenteredOn(room,5,5))map.terrainGrid.SetTerrain(c,TerrainDefOf.WoodPlankFloor);
                post=Place("RR_ReliefSeal",0,14);
                left=Place("RR_ReliefStores",-2,18);
                right=Place("RR_ReliefStores",2,18);
                crate=Place("RR_ReliefStores",0,19);
                Guard(map,Side*17,0,PathClass.Rogue);
                break;
            case GuildJob.Fold:
                post=Place("RR_ReliefPen",2,-17);
                left=Place("RR_ReliefGate",-1,15);
                right=Place("RR_ReliefGate",1,15);
                foreach(var c in CellRect.CenteredOn(center+IntVec3.North*17,5,5).EdgeCells)
                    if(c!=left.Position && c!=right.Position)
                        GenSpawn.Spawn(ThingMaker.MakeThing(ThingDef.Named("Fence"),ThingDefOf.WoodLog),c,map);
                for(int i=0;i<4;i++)Charge(map,"Sheep",i%2==0?-1:1,17+i/2);
                break;
            case GuildJob.RescuePorters:
                post=Place("RR_ReliefExit",2,-17);
                Charge(map,"Villager",-17,0);
                Charge(map,"Villager",17,0);
                Guard(map,Side*11,0,PathClass.Ranger);
                Guard(map,-Side*11,0,PathClass.Fighter);
                break;
            case GuildJob.Crossing:
                post=Place("RR_ReliefExit",2,-17);
                Charge(map,"Donkey",0,17);
                Guard(map,0,3,PathClass.Ranger);
                break;
        }
        Find.LetterStack.ReceiveLetter(ledger.Title,GuildLedger.Brief(ledger.job,ledger.level)+"\n\n"+Progress,
            LetterDefOf.NeutralEvent,post);
    }
    void Guard(Map map,int x,int z,PathClass role,bool raid=false){
        var c=map.Center+new IntVec3(x,0,z);
        var guard=GuildCompany.Spawn(map,c,enemy,role,Ledger.level,false);
        if(guard==null)return;
        LordJob order=raid?new LordJob_AssaultColony(enemy,canKidnap:false,canTimeoutOrFlee:false,canSteal:false):
            new LordJob_DefendPoint(c,3f,10f);
        LordMaker.MakeNewLord(enemy,order,map,new[]{guard});
    }

    internal bool Lost(Map map){
        bool Missing(GuildReliefPost t)=>t?.Map!=map;
        return Job switch{
            GuildJob.Stores=>Stores<2,
            GuildJob.Siege=>Missing(post) || sections<=0 ||
                ((disabled&1)==0 && Missing(left)) || ((disabled&2)==0 && Missing(right)),
            GuildJob.Fold=>Missing(post) || (gate==0 && Missing(left) && Missing(right)) ||
                rescued+charges.Count(p=>AliveHere(p,map))<3,
            _=>Missing(post) || charges.Any(p=>!AliveHere(p,map))
        };
    }
    internal bool Step(Map map){
        if(checkedAt==GuildLedger.Now)return false;
        checkedAt=GuildLedger.Now;
        switch(Job){
            case GuildJob.Siege:
                if(disabled==3)return true;
                if(!started && Ledger.party.Any(p=>Standing(p,map) && p.Position.InHorDistOf(post.Position,YardRadius))){
                    started=true;
                    nextVolley=checkedAt+Volley;
                    Messages.Message(Progress,post,MessageTypeDefOf.ThreatSmall);
                }
                if(started && checkedAt>=nextVolley){
                    nextVolley=checkedAt+Volley;
                    sections=Math.Max(0,sections-(disabled==0?2:1));
                    FleckMaker.ThrowDustPuff(post.DrawPos,map,3f);
                    MoteMaker.ThrowText(post.DrawPos,map,Progress);
                    if(sections==0){post.DeSpawn();Ledger.Close(false);}
                }
                return false;
            case GuildJob.Stores:
                if(!started && (post?.Map!=map || walls.Any(w=>w?.Map!=map) ||
                    Ledger.party.Any(p=>p?.Map==map && Interior(map).Contains(p.Position))))Breach(map);
                if(!started)return false;
                clearTicks=Interior(map).Any(c=>FireUtility.NumFiresAt(c,map)>0)?0:clearTicks+1;
                return clearTicks>=ClearTime;
            default:return MoveCharges(map);
        }
    }

    static CellRect Interior(Map map)=>CellRect.CenteredOn(map.Center+IntVec3.North*17,5,5);
    int Stores=>(left?.Spawned==true?1:0)+(right?.Spawned==true?1:0)+(crate?.Spawned==true?1:0);
    void Breach(Map map){
        if(started)return;
        started=true;
        if(post?.Spawned==true)post.Destroy();
        post=null;
        walls=null;
        foreach(int x in new[]{-1,1}){
            var cell=map.Center+new IntVec3(x,0,17);
            if(FireUtility.NumFiresAt(cell,map)==0){
                var fire=(Fire)ThingMaker.MakeThing(ThingDefOf.Fire);
                fire.fireSize=.55f;
                GenSpawn.Spawn(fire,cell,map);
            }
        }
        Messages.Message("RR_ReliefBurning".Translate(),new TargetInfo(map.Center+IntVec3.North*17,map),MessageTypeDefOf.ThreatSmall);
    }
    internal bool CanFight(Pawn p,Fire f)=>Job==GuildJob.Stores && started && f?.Spawned==true &&
        Interior(f.Map).Contains(f.Position) && Eligible(p,f) && !p.WorkTagIsDisabled(WorkTags.Firefighting);

    internal void Destroyed(GuildReliefPost t){
        if(Job==GuildJob.Siege && (t==left || t==right))Disarm(t);
    }
    void Disarm(GuildReliefPost t){
        disabled|=t==left?1:2;
        if(t==left)left=null;else right=null;
        Messages.Message(Progress,t,MessageTypeDefOf.PositiveEvent);
    }
    internal string Progress=>Job switch{
        GuildJob.Siege=>"RR_ReliefSiege".Translate((disabled&1)+(disabled>>1),sections,
            started?"RR_ReliefNext".Translate(Math.Max(0,nextVolley-GuildLedger.Now+59)/60):"RR_ReliefIdle".Translate()),
        GuildJob.Stores=>started?"RR_ReliefDry".Translate(Stores,clearTicks/60):"RR_ReliefOpen".Translate(),
        GuildJob.Fold=>"RR_ReliefFlock".Translate(rescued,gate==0?"RR_ReliefGateOrder".Translate():
            Calling?"RR_ReliefCalled".Translate():"RR_ReliefCall".Translate()),
        GuildJob.RescuePorters=>"RR_ReliefCarried".Translate(rescued),
        _=>Following?"RR_ReliefFollowing".Translate(guide.LabelShortCap):"RR_ReliefLead".Translate()
    };
}
