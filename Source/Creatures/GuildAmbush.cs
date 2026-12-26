using System.Linq;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace RimDND;

// Like a disguised mimic, the unseen sentry stays dormant until spotted.
// Persist only the hiding place, not a second pawn with needs and combat AI.
public sealed class GuildAmbush : MapComponent
{
    IntVec3 spot;
    int level;

    public GuildAmbush(Map map):base(map){}
    internal bool Armed=>level>0;
    internal void Arm(IntVec3 cell,int rank){
        spot=cell;
        level=rank;
    }
    public override void ExposeData(){
        base.ExposeData();
        Scribe_Values.Look(ref level,"rrAmbushLevel");
        if(Armed)Scribe_Values.Look(ref spot,"rrAmbushSpot",IntVec3.Invalid);
    }
    public override void MapComponentTick(){
        if(!Armed || GenTicks.TicksGame%15!=0 || !spot.InBounds(map))return;
        var scout=map.mapPawns.FreeColonistsSpawned.FirstOrDefault(p=>!p.Downed && p.Awake() &&
            p.Position.InHorDistOf(spot,p.GetComp<OriginComp>()?.DetectChest==true?16f:4f) &&
            GenSight.LineOfSight(p.Position,spot,map));
        if(scout==null)return;
        var cell=GenRadial.RadialCellsAround(spot,2,true).FirstOrDefault(c=>
            c.InBounds(map) && c.Standable(map) && c.GetFirstPawn(map)==null &&
            c.GetEdifice(map)==null && GenSight.LineOfSight(scout.Position,c,map));
        if(cell==default)return;
        var faction=Faction.OfAncientsHostile;
        int rank=level;
        level=0;
        var rogue=GuildCompany.Spawn(map,cell,faction,PathClass.Rogue,rank,false);
        if(rogue==null)return;
        LordMaker.MakeNewLord(faction,new LordJob_DefendPoint(cell,5f,12f),map,new[]{rogue});
        CombatFeedback.Play(BattleCue.Fury,rogue.DrawPos,map);
        MoteMaker.ThrowText(rogue.DrawPos,map,"RR_GuildAmbush".Translate());
    }
}
