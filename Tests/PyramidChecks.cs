using System;
using System.IO;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal static Pawn[] TrialParty(Map map,Pawn leader){
        var party=new Pawn[4];
        party[0]=leader;
        Rand.PushState(731);
        try{
            for(int i=1;i<party.Length;i++){
                var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                    tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,fixedBiologicalAge:25));
                GenSpawn.Spawn(p,CellFinder.RandomClosewalkCellNear(leader.Position,map,5),map);
                party[i]=p;
            }
        }finally{Rand.PopState();}
        return party;
    }
    internal void SetTrialLevel(int level){
        build=AdventurerDraft(PathClass.Fighter,level,true,null);
        Invalidate();
    }
}

public sealed partial class FrontierChecks
{
    // Pause the map. Vary game time as well as Rand because incident orders
    // are seeded by tick and faction. Keep both constant across each pair.
    void Pyramid(){
        int points=GenCommandLine.CommandLineArgPassed("rrsmall")?1500:
            GenCommandLine.CommandLineArgPassed("rrlarge")?6000:3000;
        var rules=RimDndMod.Settings;
        AdventureRules.Preset(rules,1);
        rules.onlyRimRealmsRaids=false;
        rules.adventurerGear=true;
        rules.adventurerAncestries=false;
        rules.ancestryPercent=0;
        rules.bannedSpells.Clear();
        var map=Find.CurrentMap;
        var guard=map.mapPawns.FreeColonistsSpawned.First(p=>p.DevelopmentalStage==DevelopmentalStage.Adult);
        var guards=OriginComp.TrialParty(map,guard);
        var faction=Faction.OfPirates;
        int start=GenTicks.TicksGame;
        string file=Path.Combine(Dir,"pyramid.csv");
        File.WriteAllText(file,"points,seed,level,mode,resolved,count,classed,spent,ranks\n");
        int seed=GenCommandLine.CommandLineArgPassed("rrseed82")?82:
            GenCommandLine.CommandLineArgPassed("rrseed93")?93:79;
        Find.TickManager.DebugSetTicksGame(start+seed);
        for(int level=GenCommandLine.CommandLineArgPassed("rrpeak")?20:1;level<=20;level++){
            foreach(var other in guards.Skip(1).Where(p=>!p.Spawned))GenSpawn.Spawn(other,guard.Position,map);
            foreach(var p in guards)p.GetComp<OriginComp>().SetTrialLevel(level);
            var profile=RaidLevels.For(map);
            if(profile.defenders!=4 || profile.party!=level || profile.ceiling!=level)throw new Exception("Unexpected defenders "+profile.party);
            foreach(string mode in new[]{"rising","scoped","solo"}){
                if(mode!="rising" && level!=1 && level%5!=0)continue;
                rules.onlyRimRealmsRaids=mode=="scoped";
                if(mode=="solo")foreach(var other in guards.Skip(1))other.DeSpawn();
                if(RaidLevels.For(map).defenders!=(mode=="solo"?1:4))throw new Exception("Wrong width");
                var prior=level==20?Find.WorldPawns.AllPawnsAlive.ToHashSet():null;
                var raid=new IncidentParms{target=map,faction=faction,points=points,forced=true,
                    raidStrategy=RaidStrategyDefOf.ImmediateAttack,raidArrivalMode=PawnsArrivalModeDefOf.EdgeWalkIn};
                Rand.PushState(seed);
                try{
                    if(!IncidentDefOf.RaidEnemy.Worker.TryExecute(raid))throw new Exception("No incident "+seed);
                }finally{Rand.PopState();}
                var pawns=map.mapPawns.SpawnedPawnsInFaction(faction).ToArray();
                var team=pawns.Select(p=>p.GetComp<OriginComp>()).Where(c=>c.Active).ToArray();
                if(level==20){
                    var reasons=pawns.Where(p=>!p.GetComp<OriginComp>().Active).GroupBy(p=>
                        prior.Contains(p)?"returning":p.kindDef.factionLeader?"leader":
                        p.DevelopmentalStage!=DevelopmentalStage.Adult?"young":
                        p.WorkTagIsDisabled(WorkTags.Violent)?"nonviolent":
                        !p.questTags.NullOrEmpty()?"quest":p.kindDef.defName);
                    LogLine(mode+" plain "+string.Join(" ",reasons.Select(g=>g.Key+"="+g.Count())));
                }
                float spent=OriginComp.TrialSpend(pawns);
                string ranks=string.Join("-",team.Select(c=>c.Build.Level));
                File.AppendAllText(file,FormattableString.Invariant($"{points},{seed},{level},{mode},{raid.points},{pawns.Length},{team.Length},{spent:F1},{ranks}\n"));
                if(mode=="scoped" && team.Length!=0)throw new Exception("Protected pirate upgraded");
                if(pawns.Length==0 || team.Any(c=>c.Build.Level>level) || team.Length>0 && spent>raid.points+.01f)
                    throw new Exception("Invalid roster "+seed+" "+level+" "+spent);
                foreach(var p in pawns)p.Destroy();
            }
        }
        LogLine("Completed "+seed);
    }

    void RaidScope(){
        var rules=RimDndMod.Settings;
        rules.onlyRimRealmsRaids=true;
        AdventureRules.Preset(rules,1);
        Check(rules.onlyRimRealmsRaids && rules.Copy().onlyRimRealmsRaids,"Presets and copies retain scope");
        var map=Find.CurrentMap;
        foreach(var guard in OriginComp.TrialParty(map,map.mapPawns.FreeColonistsSpawned.First()))
            guard.GetComp<OriginComp>().SetTrialLevel(20);
        rules.ancestryPercent=100;
        rules.ancestryFactions=rules.adventurerAncestries=true;
        rules.classCostPercent=0;
        Current.Game.GetComponent<SetupControls>().nativeLineages=ModsConfig.BiotechActive;
        void Run(Faction faction,bool protectedGroup){
            var incident=new IncidentParms{target=map,faction=faction,points=2400,forced=true,
                raidStrategy=RaidStrategyDefOf.ImmediateAttack,raidArrivalMode=PawnsArrivalModeDefOf.EdgeWalkIn};
            Rand.PushState(82);
            try{Check(IncidentDefOf.RaidEnemy.Worker.TryExecute(incident),"Raid "+faction.def.defName);}
            finally{Rand.PopState();}
            var pawns=map.mapPawns.SpawnedPawnsInFaction(faction).ToArray();
            int classes=pawns.Count(p=>p.GetComp<OriginComp>().Active);
            int native=pawns.Count(p=>Ancestry.Native(p.genes?.Xenotype));
            LogLine($"Size {pawns.Length} classed {classes} native {native}");
            Check(pawns.Length>0 && (protectedGroup?classes==0 && native==0:classes>0),"Scope "+faction.def.defName);
            Check(!AdventurerRaid.SkipAncestry(faction),"No leak after incident");
            foreach(var p in pawns)p.Destroy();
        }
        Run(Faction.OfPirates,true);
        var def=DefDatabase<FactionDef>.GetNamedSilentFail("RR_IronTusk");
        if(def!=null){
            var tusk=FactionGenerator.NewGeneratedFaction(new FactionGeneratorParms(def));
            Find.FactionManager.Add(tusk);
            Run(tusk,false);
        }
        rules.onlyRimRealmsRaids=false;
        Run(Faction.OfPirates,false);
    }

    void PyramidCurve(){
        var rules=RimDndMod.Settings;
        AdventureRules.Preset(rules,1);
        rules.bannedSpells.Clear();
        rules.adventurerGear=true;
        var file=Path.Combine(Dir,"curve.csv");
        File.WriteAllText(file,"points,level,draws,seats,losses25\n");
        foreach(int n in new[]{0,1,2,3,4,5}){
            var levels=new RaidLevels(Enumerable.Repeat(20,n));
            var distribution=new RaidDistribution(levels,rules,0);
            Check(distribution.Delivered(60)==new[]{3,30,40,50,60,60}[n],"Party size "+n);
            rules.onlyRimRealmsRaids=true;
            Check(new RaidDistribution(levels,rules,0).Delivered(60)==distribution.Delivered(60),"Scope preserves width "+n);
            rules.onlyRimRealmsRaids=false;
        }
        Check(new RaidLevels(new[]{20,6,4,1,1}).party==10,"Top three only");
        foreach(int points in new[]{1500,3000,6000}){
            var costs=Enumerable.Repeat(100f,points/100).ToArray();
            var orders=new System.Collections.Generic.List<(PathClass,int)>();
            const int samples=4096;
            var prior=new int[samples];
            for(int level=GenCommandLine.CommandLineArgPassed("rrpeak")?20:1;level<=20;level++){
                var profile=new RaidLevels(Enumerable.Repeat(level,4));
                int sum=0,losses=0;
                for(int seed=0;seed<samples;seed++){
                    Rand.PushState(seed);
                    try{
                        var dist=new RaidDistribution(profile,rules,Rand.Value);
                        orders.Clear();
                        int count=dist.Reserved(costs.Length);
                        for(int i=0;i<count;i++)
                            orders.Add((AdventurerParty.Paths[Rand.Range(0,AdventurerParty.Paths.Length)],profile.Draw()));
                        int size=dist.Fit(costs,0,orders,points);
                        if(size*4<=prior[seed]*3)losses++;
                        prior[seed]=size;
                        sum+=size;
                    }finally{Rand.PopState();}
                }
                File.AppendAllText(file,$"{points},{level},{samples},{sum},{losses}\n");
            }
        }
    }
}
