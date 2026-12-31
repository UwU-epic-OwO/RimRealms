using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using RimWorld.QuestGen;
using Verse;
using Verse.AI.Group;
using Verse.Grammar;

namespace RimDND;

// Reachability, rewards, letters and timeout use the base game's quest nodes.
// Freeze the opposition in SitePartParams so travel and saving never reroll it.
public sealed class QuestNode_BestiarySite : QuestNode
{
    public bool dungeon;
    protected override bool TestRunInt(Slate slate){
        if(!SetupControls.BestiaryEncounters || !RimDndMod.Settings.monsterSites ||
            !Find.Storyteller.difficulty.allowViolentQuests)return false;
        var tile=slate.Get<PlanetTile>("siteTile",PlanetTile.Invalid);
        return tile.Valid && tile.LayerDef==PlanetLayerDefOf.Surface &&
            (BestiaryGuards.CanCamp || (dungeon?Bestiary.DungeonAvailable(tile.Tile.PrimaryBiome,slate.Get<float>("points")):
                Bestiary.Available(tile.Tile.PrimaryBiome,slate.Get<float>("points")))) &&
            !Find.WorldObjects.Sites.Any(site=>site.parts.Any(part=>part.def.workerClass==typeof(BestiaryGuards)));
    }
    protected override void RunInt(){}
}

public sealed class BestiaryGuards : SitePartWorker
{
    // In a Biotech world all pirate bands can be Yttakin or Wasters. Do not
    // fabricate a faction or recruit an unrelated hostile faction as pirates.
    internal static Faction Outlaws {
        get{
            static bool Active(Faction f)=>f!=null && !f.defeated && f.HostileTo(Faction.OfPlayer);
            var ordinary=Faction.OfPirates;
            if(Active(ordinary))return ordinary;
            return Find.FactionManager.AllFactionsListForReading.FirstOrDefault(f=>
                f.def.defName is "PirateYttakin" or "PirateWaster" && Active(f));
        }
    }
    internal static bool CanCamp=>RimDndMod.Settings.outlawCamps && Outlaws!=null;
    static MonsterRank Grade(SitePart part){
        var p=part.parms;
        if(p.animalKind==null || MonsterProfile.For(p.animalKind.race)==null || Bestiary.IsMimic(p.animalKind))
            return MonsterRank.Ordinary;
        return p.threatPoints>=2400?MonsterRank.Boss:p.threatPoints>=1100?MonsterRank.Elite:MonsterRank.Ordinary;
    }
    internal static string Opposition(SitePart part){
        var p=part.parms;
        if(part.expectedEnemyCount==0)return "RR_Module_Tracks".Translate();
        if(p.animalKind!=null)return $"{part.expectedEnemyCount} × {p.animalKind.label}"+
            (Grade(part)==MonsterRank.Ordinary?"":" · "+MonsterProfile.Name(Grade(part))+" ×1");
        return part.expectedEnemyCount==1?"RR_Module_Pirate".Translate(p.randomValue):
            "RR_Module_Pirates".Translate(part.expectedEnemyCount,p.randomValue);
    }
    public override string GetPostProcessedThreatLabel(Site site,SitePart part)=>Opposition(part);
    public override void Notify_GeneratedByQuestGen(SitePart part,Slate slate,List<Rule> rules,Dictionary<string,string> constants){
        base.Notify_GeneratedByQuestGen(part,slate,rules,constants);
        var p=part.parms;
        float points=Math.Max(100,p.threatPoints);
        var tile=slate.Get<PlanetTile>("siteTile");
        bool vault=part.def.defName=="RR_VaultGuard";
        var kind=vault?Bestiary.PickDungeon(tile.Tile.PrimaryBiome,points):Bestiary.Pick(tile.Tile.PrimaryBiome,points);
        if(kind!=null && (!CanCamp || !Rand.Chance(.3f))){
            p.animalKind=kind;
            part.expectedEnemyCount=Math.Clamp((int)(points/Math.Max(1,kind.combatPower)),1,Bestiary.IsMimic(kind)?3:6);
        }else if(CanCamp){
            var home=slate.Get<Map>("map");
            int rank=home==null?1:RaidLevels.For(home).party;
            float power=PawnKindDefOf.Pirate.combatPower;
            while(rank>1 && power+RaidLevels.Cost(power,rank,PathClass.Wizard)>points)rank--;
            p.randomValue=rank;
            part.expectedEnemyCount=Math.Clamp((int)(points/(power+RaidLevels.Cost(power,rank,PathClass.Wizard))),1,5);
        }else part.expectedEnemyCount=0; // Never override a disabled roster if the generated tile changed.
        QuestGen.AddQuestDescriptionRules(new List<Rule>{new Rule_String("rrWatch",Opposition(part))});
        string title=(p.animalKind==null?"RR_Module_Cache":"RR_Module_Hoard").Translate();
        if(vault){
            title=(p.animalKind==null?"RR_Module_Keep":"RR_Module_Vault").Translate();
            string hint=(p.animalKind==null?"RR_Module_KeepHint":"RR_Module_VaultHint").Translate();
            QuestGen.AddQuestDescriptionRules(new List<Rule>{new Rule_String("rrApproach",hint)});
        }
        QuestGen.AddQuestNameRules(new List<Rule>{new Rule_String("rrDen",title)});
    }
    public override void PostMapGenerate(Map map){
        base.PostMapGenerate(map);
        if(map.Parent is not Site site)return;
        var part=site.parts.First(p=>p.def==def);
        var kind=part.parms.animalKind;
        var faction=kind==null?Outlaws:null;
        // Resolve cells after terrain and reachability initialization. The cache
        // itself may be in a locked or roofed room at the map center.
        var cells=GenRadial.RadialCellsAround(map.Center,42,false)
            .Where(c=>c.InBounds(map) && c.Standable(map) && c.GetFirstPawn(map)==null &&
                !c.Roofed(map) && map.reachability.CanReachMapEdge(c,TraverseParms.For(TraverseMode.PassDoors)))
            .Take(100).ToList();
        cells.Shuffle();
        if(def.defName=="RR_VaultGuard"){
            var stash=site.parts.First(s=>s.def.defName=="RR_VaultStash");
            cells=BestiaryDungeon.Build(map,stash,kind==null,cells);
        }
        if(kind==null && faction==null)return;
        var guards=new List<Pawn>();
        bool leader=true;
        foreach(var cell in cells.Take(part.expectedEnemyCount)){
            if(kind!=null && Bestiary.IsMimic(kind) && BestiaryTrickComp.TryPlaceDisguise(kind,cell,map))continue;
            var guard=PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind??PawnKindDefOf.Pirate,faction,
                tile:map.Tile,forceGenerateNewPawn:true,allowPregnant:false,mustBeCapableOfViolence:true,
                canGeneratePawnRelations:false,developmentalStages:DevelopmentalStage.Adult));
            if(kind!=null){
                if(leader && guard.GetComp<MonsterCombat>() is {} monster)monster.rank=Grade(part);
                leader=false;
                GenSpawn.Spawn(guard,cell,map);
                guard.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.ManhunterPermanent,
                    forced:true,forceWake:true,transitionSilently:true);
            }else{guard.Position=cell;guards.Add(guard);}
        }
        if(guards.Count==0)return;
        int rank=Math.Clamp(part.parms.randomValue,1,20);
        var levels=new RaidLevels(new[]{rank});
        float bodies=guards.Sum(p=>p.kindDef.combatPower*(p.genes?.Xenotype?.combatPowerFactor??1f));
        float available=Math.Max(0,Math.Max(100,part.parms.threatPoints)-bodies);
        foreach(var member in AdventurerParty.Plan(guards,guards.Count,levels,available))
            member.pawn.GetComp<OriginComp>()?.MakeAdventurer(member.path,member.rank,
                OriginComp.RaidSubclass(member.path,Rand.Range(0,OriginComp.RaidBranchCount(member.path))),keepBody:member.keepBody);
        foreach(var p in guards)GenSpawn.Spawn(p,p.Position,map);
        LordMaker.MakeNewLord(faction,new LordJob_DefendPoint(guards[0].Position,8f,26f),map,guards);
    }
}
