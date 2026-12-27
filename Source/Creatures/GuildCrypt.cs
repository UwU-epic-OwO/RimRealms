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
        var g=GuildLedger.CurrentLedger;
        bool mission=g.stage==GuildStage.Travel && (g.missionGate==this || g.site==Map.Parent);
        Map map;
        var previous=CryptRooms.Requested;
        try{
            if(mission)CryptRooms.Requested=g.job switch{
                GuildJob.Sabotage=>CryptPlan.Foundry,
                GuildJob.Signal=>CryptPlan.Volcanic,
                GuildJob.Archive=>CryptPlan.Toxic,
                GuildJob.Rescue=>CryptPlan.Ice,
                _=>previous
            };
            map=base.GeneratePocketMapInt();
        }finally{CryptRooms.Requested=previous;}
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
                GuildUndead.Provision(animal);
                animal.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.ManhunterPermanent,forced:true,forceWake:true);
                continue;
            }
            var path=dx==0?PathClass.Wizard:dx<0?PathClass.Fighter:PathClass.Ranger;
            var guard=GuildCompany.Spawn(map,cell,faction,path,level,false,lich && dx==0?"Necromancer":null);
            if(guard==null)continue;
            if(lich && dx==0){
                guard.Name=new NameSingle("RR_LichName".Translate());
                GuildUndead.Prepare(guard);
                g.leader=guard;
            }
            LordMaker.MakeNewLord(faction,new LordJob_DefendPoint(cell,5f,12f),map,new[]{guard});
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
            ((GuildChest)GenSpawn.Spawn(ThingDef.Named(i==2?"RR_GuildCache":"RR_GuildChest"),cell,map)).loot=loot[i];
        }
        map.GetComponent<GuildAmbush>().Arm(center+new IntVec3(17*side,0,lich?19:-2),level);
        if(lich){
            g.vessel=GenSpawn.Spawn(ThingDef.Named("RR_Phylactery"),center+new IntVec3(17*side,0,17),map);
            CryptRooms.Fortify(map,g.vessel.Position,side);
            GuildUndead.Guard(map,g.vessel.Position,level);
            g.stage=GuildStage.Assault;
            g.rebirth=0;
            Find.LetterStack.ReceiveLetter(g.Title,(side>0?"RR_EastClue":"RR_WestClue").Translate(),LetterDefOf.ThreatSmall,exit);
        }
        return map;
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
            yield return new FloatMenuOption((def.defName=="RR_GuildCache"?"RR_GuildOpenCrate":"RR_OpenChest").Translate(),
                ()=>pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RR_GuildUse"),this)));
    }
    public override void Destroy(DestroyMode mode=DestroyMode.Vanish){
        // Opening, map retirement and map generation can also destroy the building.
        // Only lethal damage releases an unopened cache.
        var contents=Spawned && mode==DestroyMode.KillFinalize?loot:null;
        var map=Map;
        var cell=Position;
        loot=null;
        base.Destroy(mode);
        if(contents==null)return;
        var item=GuildGoods.Create(contents);
        if(!GenPlace.TryPlaceThing(item,cell,map,ThingPlaceMode.Near))GenSpawn.Spawn(item,cell,map);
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
