using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace RimDND;

public sealed class GuildDelve : SitePartWorker
{
    public override void PostMapGenerate(Map map){
        base.PostMapGenerate(map);
        var spot=GenRadial.RadialCellsAround(map.Center,60,true).FirstOrDefault(c=>c.InBounds(map) &&
            c.Standable(map) && !c.Roofed(map) && c.GetEdifice(map)==null &&
            map.reachability.CanReachMapEdge(c,TraverseParms.For(TraverseMode.PassDoors)));
        if(spot==default)spot=CellFinder.RandomClosewalkCellNear(map.Center,map,35);
        var stair=GenSpawn.Spawn(ThingDef.Named("RR_Stair"),spot,map);
        Find.LetterStack.ReceiveLetter(stair.LabelCap,"RR_StairFound".Translate(),LetterDefOf.NeutralEvent,stair);
    }
}

public sealed partial class GuildStair : MapPortal
{
    public override bool AutoDraftOnEnter=>true;
    static PawnKindDef Monster(BiomeDef biome){
        // An installed Bestiary owns opt-outs and provider selection. Without it
        // only use animals covered by a verified, external Core profile.
        if(Bestiary.Entries.Length>0)return Bestiary.PickDungeon(biome,400);
        return DefDatabase<PawnKindDef>.AllDefsListForReading.Where(k=>
            k.RaceProps?.Animal==true && k.combatPower>0 && k.combatPower<=400 &&
            Creatures.Mapping(k.race) is {packageId:not "rimdnd.attributes",concept:not "Mimic"})
            .RandomElementWithFallback();
    }
    protected override Map GeneratePocketMapInt(){
        var map=base.GeneratePocketMapInt();
        var g=GuildLedger.CurrentLedger;
        bool mission=g.stage==GuildStage.Travel && (g.missionGate==this || g.site==Map.Parent);
        if(mission && !g.Lich){
            var rooms=new[]{new IntVec3(0,0,17),new IntVec3(-17,0,0),new IntVec3(17,0,0),new IntVec3(17,0,17)};
            GuildEncounter.Populate(map,g,rooms.Select(offset=>map.Center+offset).ToList(),Faction.OfAncientsHostile);
            return map;
        }
        bool lich=mission && g.Lich;
        var center=map.Center;
        int level=lich?g.level:Math.Clamp(Find.AnyPlayerHomeMap is Map home?RaidLevels.For(home).party:3,3,12);
        var faction=Faction.OfAncientsHostile;
        foreach(int dx in new[]{-17,17,0}){
            var cell=center+new IntVec3(dx,0,dx==0?17:0);
            if(!lich && dx==17 && RimDndMod.Settings.monsterSites &&
                Monster(Map.Biome) is PawnKindDef kind && !Bestiary.IsMimic(kind)){
                var animal=PawnGenerator.GeneratePawn(kind);
                GenSpawn.Spawn(animal,cell,map);
                animal.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.ManhunterPermanent,forced:true,forceWake:true);
                continue;
            }
            var path=dx==0?PathClass.Wizard:dx<0?PathClass.Fighter:PathClass.Ranger;
            var guard=GuildCompany.Spawn(map,cell,faction,path,level,false,lich && dx==0?"Necromancer":null);
            if(guard==null)continue;
            LordMaker.MakeNewLord(faction,new LordJob_DefendPoint(cell,5f,12f),map,new[]{guard});
            if(lich && dx==0){
                guard.Name=new NameSingle("RR_LichName".Translate());
                g.leader=guard;
            }
        }
        int side=Rand.Bool?1:-1;
        var loot=new List<string>(GuildGoods.Tools){"RR_Holding","RR_EmberRune"};
        loot.Shuffle();
        // Keep the existing tool pool intact and reserve one chest for a rune.
        loot[2]=GuildGoods.Runes.RandomElement();
        for(int i=0;i<3;i++){
            var cell=center+new IntVec3(i==2?3:i==0?-19:19,0,i==2?19:3);
            if(i==1 && RimDndMod.Settings.monsterSites && Rand.Chance(.35f) &&
                Bestiary.Entries.FirstOrDefault(e=>e.concept=="Mimic")?.Resolve(RimDndMod.Settings) is PawnKindDef mimic &&
                BestiaryTrickComp.TryPlaceDisguise(mimic,cell,map))continue;
            ((GuildChest)GenSpawn.Spawn(ThingDef.Named("RR_GuildChest"),cell,map)).loot=loot[i];
        }
        if(lich){
            g.vessel=GenSpawn.Spawn(ThingDef.Named("RR_Phylactery"),center+new IntVec3(17*side,0,17),map);
            g.stage=GuildStage.Assault;
            g.rebirth=0;
            Find.LetterStack.ReceiveLetter(g.Title,(side>0?"RR_EastClue":"RR_WestClue").Translate(),LetterDefOf.ThreatSmall,exit);
        }
        return map;
    }
}

// Carve a loop with side chambers so the party can reach the reliquary without
// crossing the throne room. Leave natural rock outside the carved cells.
public sealed class CryptRooms : GenStep
{
    public override int SeedPart=>718428;
    public override void Generate(Map map,GenStepParams parms){
        var floor=new HashSet<IntVec3>();
        IntVec3 At(int x,int z)=>map.Center+new IntVec3(x,0,z);
        void Room(int x,int z,int width,int height){
            foreach(var c in CellRect.CenteredOn(At(x,z),width,height))floor.Add(c);
        }
        Room(0,-17,11,9);
        Room(0,-8,3,17);
        Room(0,0,39,3);
        Room(0,17,37,3);
        foreach(int x in new[]{-17,0,17}){
            Room(x,0,11,11);
            Room(x,9,3,17);
            Room(x,17,11,11);
        }
        foreach(var c in floor){
            foreach(var t in c.GetThingList(map).ToArray())t.Destroy();
            map.terrainGrid.SetTerrain(c,TerrainDefOf.TileSandstone);
            map.roofGrid.SetRoof(c,RoofDefOf.RoofRockThick);
        }
        foreach(var c in floor)
            foreach(var d in GenAdj.CardinalDirections){
                var n=c+d;
                if(!floor.Contains(n) && n.GetEdifice(map)==null)
                    GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Wall,ThingDefOf.BlocksGranite),n,map);
            }
        void Door(int x,int z,bool horizontal){
            for(int i=-1;i<=1;i++){
                var part=ThingMaker.MakeThing(i==0?ThingDefOf.Door:ThingDefOf.Wall,ThingDefOf.WoodLog);
                GenSpawn.Spawn(part,At(x+(horizontal?i:0),z+(horizontal?0:i)),map);
            }
        }
        Door(0,-11,true);
        foreach(int x in new[]{-17,0,17}){
            Door(x,9,true);
            GenSpawn.Spawn(ThingDefOf.TorchLamp,At(x+4,4),map);
            GenSpawn.Spawn(ThingDefOf.TorchLamp,At(x-4,20),map);
        }
        foreach(int x in new[]{-9,9}){
            Door(x,0,false);
            Door(x,17,false);
        }
        MapGenerator.PlayerStartSpot=At(0,-17);
        GenSpawn.Spawn(ThingDef.Named("RR_StairExit"),MapGenerator.PlayerStartSpot,map);
        GenSpawn.Spawn(ThingDefOf.TorchLamp,At(3,-17),map);
    }
}

public sealed class GuildChest : Building
{
    internal string loot;
    public override void ExposeData(){
        base.ExposeData();
        Scribe_Values.Look(ref loot,"guildContents");
    }
    public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn pawn){
        foreach(var entry in base.GetFloatMenuOptions(pawn))yield return entry;
        if(loot!=null && pawn.IsColonistPlayerControlled && pawn.CanReserveAndReach(this,PathEndMode.Touch,Danger.Deadly))
            yield return new FloatMenuOption("RR_OpenChest".Translate(),
                ()=>pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RR_GuildUse"),this)));
    }
    internal bool Open(Pawn pawn){
        if(loot==null || !Spawned || pawn.Map!=Map || pawn.Downed || !pawn.IsColonistPlayerControlled ||
            !pawn.Position.AdjacentTo8WayOrInside(Position))return false;
        var item=GuildGoods.Create(loot);
        if(!GenPlace.TryPlaceThing(item,Position,Map,ThingPlaceMode.Near))return false;
        loot=null;
        Destroy();
        Messages.Message("RR_Found".Translate(item.LabelCap),item,MessageTypeDefOf.PositiveEvent);
        return true;
    }
}
