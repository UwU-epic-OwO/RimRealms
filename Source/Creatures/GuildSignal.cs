using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace RimDND;

public sealed partial class GuildLedger
{
    internal const int SignalRadius=4,SignalSeconds=20;
    internal GuildBeacon signal;
    internal int signalTicks;
    int signalChecked=-1;
    Faction signalEnemy;

    void ExposeSignal(){
        Scribe_References.Look(ref signal,"signalBeacon");
        Scribe_References.Look(ref signalEnemy,"signalEnemy");
        Scribe_Values.Look(ref signalTicks,"signalTicks");
        Scribe_Values.Look(ref signalChecked,"signalChecked",-1);
    }

    void ClearSignal(){
        signal=null;
        signalEnemy=null;
        signalTicks=0;
        signalChecked=-1;
    }

    internal void StartSignal(Map map,Faction faction){
        ClearSignal();
        if(!map.Center.Standable(map) || map.Center.GetEdifice(map)!=null){Close(false);return;}
        signal=(GuildBeacon)GenSpawn.Spawn(ThingDef.Named("RR_GuildBeacon"),map.Center,map);
        signalEnemy=faction;
        signalChecked=Now;
        stage=GuildStage.Assault;
        Find.LetterStack.ReceiveLetter(Title,"RR_SignalArrival".Translate(SignalRadius,SignalSeconds),
            LetterDefOf.NeutralEvent,signal);
    }

    bool SignalLost(Map map)=>signal==null || signal.Map!=map;

    bool AtBeacon(){
        foreach(var p in party)
            if(p?.Spawned==true && p.Map==signal.Map && p.IsFreeColonist && !p.Downed &&
                p.Position.InHorDistOf(signal.Position,SignalRadius) && p.Awake() &&
                p.GetPosture()==PawnPosture.Standing)return true;
        return false;
    }

    internal TaggedString SignalProgress=>
        (signal?.Spawned==true && AtBeacon()?"RR_SignalHolding":"RR_SignalWaiting").Translate(signalTicks/60,SignalSeconds);

    // Refresh also runs from board interactions. A game tick can contribute
    // only once, no matter how many colonists or inspection windows are present.
    bool SignalWon(Map map){
        if(signalChecked==Now)return false;
        signalChecked=Now;
        if(!AtBeacon())return false;
        signalTicks++;
        if(signalTicks==1 || signalTicks==SignalSeconds*30)SignalWave(map,signalTicks==1);
        if(signalTicks<SignalSeconds*60)return false;
        CombatFeedback.Play(BattleCue.Raise,signal.DrawPos,map);
        MoteMaker.ThrowText(signal.DrawPos,map,"RR_SignalSent".Translate());
        return true;
    }

    void SignalWave(Map map,bool first){
        var faction=signalEnemy??Faction.OfAncientsHostile;
        var attackers=new List<Pawn>();
        void Send(PathClass role,int x,int z){
            var origin=map.Center+new IntVec3(x,0,z);
            var cell=GenRadial.RadialCellsAround(origin,5,true).FirstOrDefault(c=>c.InBounds(map) &&
                c.Standable(map) && c.GetFirstPawn(map)==null && c.GetEdifice(map)==null);
            if(cell==default)return;
            var pawn=GuildCompany.Spawn(map,cell,faction,role,level,false);
            if(pawn!=null)attackers.Add(pawn);
        }
        if(first){Send(PathClass.Fighter,-17,0);Send(PathClass.Ranger,17,0);}
        else{Send(PathClass.Rogue,0,17);Send(PathClass.Wizard,1,17);}
        // Progress depends only on the hold. Blocked lanes, dead attackers and
        // delayed reinforcements cannot require the player to hunt a missing pawn.
        if(attackers.Count==0)return;
        LordMaker.MakeNewLord(faction,new LordJob_AssaultColony(faction,canKidnap:false,canTimeoutOrFlee:false,
            canSteal:false),map,attackers);
        CombatFeedback.Play(BattleCue.Frost,signal.DrawPos,map);
        Messages.Message((first?"RR_SignalFlanks":"RR_SignalNorth").Translate(),signal,MessageTypeDefOf.ThreatSmall);
    }

    public override void GameComponentUpdate(){
        if(signal?.Spawned==true && stage==GuildStage.Assault && signal.Map==Find.CurrentMap &&
            !signal.Position.Fogged(signal.Map))GenDraw.DrawRadiusRing(signal.Position,SignalRadius,Color.cyan);
    }
}

public sealed class GuildBeacon : Building
{
    public override string GetInspectString(){
        var g=GuildLedger.CurrentLedger;
        return g.signal==this?(base.GetInspectString()+"\n"+g.SignalProgress).Trim():base.GetInspectString();
    }
    public override void DrawGUIOverlay(){
        base.DrawGUIOverlay();
        var g=GuildLedger.CurrentLedger;
        if(g.signal==this && Spawned && !Position.Fogged(Map))GenMapUI.DrawThingLabel(this,g.SignalProgress);
    }
}
