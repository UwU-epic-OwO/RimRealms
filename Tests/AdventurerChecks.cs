using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI.Group;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    // -rimdndclass -rrcult on an undefended Anomaly map. Use a fresh copy per
    // incident. Hate chanters arrive in waves and may be off map at tick zero.
    internal static void CultRaidChecks(Action<string> report){
        var map=Find.CurrentMap;
        var clock=Find.TickManager;
        clock.Pause();
        if(!ModsConfig.AnomalyActive || Faction.OfHoraxCult==null)throw new Exception("Use a colony created with Anomaly");
        bool combat=GenCommandLine.CommandLineArgPassed("rrcultattack");
        var incident=DefDatabase<IncidentDef>.GetNamed(combat?"RaidEnemy":
            GenCommandLine.CommandLineArgPassed("rrchant")?"HateChanters":"PsychicRitualSiege");
        var request=StorytellerUtility.DefaultParmsNow(incident.category,map);
        request.points=GenCommandLine.CommandLineArgPassed("rrsmallcult")?250:1200;
        request.faction=Faction.OfHoraxCult;
        if(combat){
            request.raidArrivalMode=PawnsArrivalModeDefOf.EdgeWalkIn;
            request.raidStrategy=RaidStrategyDefOf.ImmediateAttack;
        }else if(GenCommandLine.CommandLineArgPassed("rrflesh"))
            request.psychicRitualDef=DefDatabase<PsychicRitualDef>.GetNamed("SummonFleshbeasts");
        var existing=map.mapPawns.AllPawnsSpawned.ToHashSet();
        var arrivals=new HashSet<Pawn>();
        report($"{incident.defName} points={request.points}");
        Rand.PushState((int)request.points+101);
        try{
            if(!incident.Worker.TryExecute(request))throw new Exception("Incident rejected");
            report($"Ritual={request.psychicRitualDef} group={request.pawnGroupKind}");
            int start=clock.TicksGame;
            for(int age=0;age<=1200;age++){
                if(age>0)clock.DoSingleTick();
                if(age%10!=0)continue;
                foreach(var p in map.mapPawns.SpawnedPawnsInFaction(Faction.OfHoraxCult))
                    if(!existing.Contains(p))arrivals.Add(p);
                if(age is 0 or 10 or 120 or 600 or 1200)
                    report($"{age} arrived={arrivals.Count} "+string.Join(", ",arrivals.GroupBy(
                        p=>p.GetLord()?.CurLordToil?.GetType().Name+"/"+p.mindState?.duty?.def).Select(g=>$"{g.Key} x{g.Count()}")));
                // A full hate chant can spend several 0.8 s batches in the
                // deferred spawner before the first duty is assigned.
                if(age==1200 && arrivals.Count==0)throw new Exception("No cultists arrived");
                foreach(var p in arrivals){
                    if(!p.Spawned || p.GetLord()==null || p.GetLord().CurLordToil is LordToil_ExitMap || p.CurJobDef==JobDefOf.Flee)
                        throw new Exception($"{p} left the raid or fled at {age}");
                    if(!combat && p.GetComp<OriginComp>()?.Active==true)
                        throw new Exception($"{p} received an adventurer class in a special incident");
                }
            }
            if(clock.TicksGame-start!=1200)throw new Exception("Simulation stalled");
        }finally{Rand.PopState();}
        foreach(var msg in Log.Messages.Where(m=>m.type==LogMessageType.Error))report("Engine error "+msg.text);
        report("Cultist raid PASS");
    }

    // Observe the native combat group separately from actual map arrivals.
    // TryExecute alone cannot tell a rejected incident from an upgraded pawn.
    static class RaidObservation
    {
        static IncidentParms incident;
        static float budget;
        static int generated,generatedClasses;
        static void Group(IncidentParms __1,PawnGroupMakerParms __result){
            if(__1==incident && __result?.groupKind==PawnGroupKindDefOf.Combat)budget=__result.points;
        }
        static void Result(IncidentParms __0,List<Pawn> __1){
            if(__0!=incident)return;
            generated=__1?.Count??-1;
            generatedClasses=__1?.Count(p=>p.GetComp<OriginComp>()?.Active==true)??0;
        }
        internal static bool Execute(IncidentParms request,int seed){
            Rand.PushState(seed);
            try{return IncidentDefOf.RaidEnemy.Worker.TryExecute(request);}
            finally{Rand.PopState();}
        }
        internal static void Run(Map map,Faction pirates,Action<bool,string> check,Action<string> log){
            var observer=new Harmony("rimrealms.test.raidseeds");
            var group=AccessTools.Method(typeof(IncidentParmsUtility),"GetDefaultPawnGroupMakerParms");
            var generate=AccessTools.Method(typeof(IncidentWorker_Raid),"TryGenerateRaidInfo");
            var rules=RimDndMod.Settings;
            int saved=rules.raidShare;
            bool scoped=rules.onlyRimRealmsRaids;
            rules.onlyRimRealmsRaids=false;
            int rejected=0,unexpected=0,ordinary=0,total=0,errors=0;
            bool control=GenCommandLine.CommandLineArgPassed("rrraidbaseline");
            try{
                observer.Patch(group,postfix:new HarmonyMethod(typeof(RaidObservation),nameof(Group)){priority=Priority.Last});
                observer.Patch(generate,postfix:new HarmonyMethod(typeof(RaidObservation),nameof(Result)){priority=Priority.Last});
                log($"Small raid sweep CE={ExtendedArmor.Enabled} control={control} faction={pirates.def.defName}");
                (bool passed,bool nativeEmpty,int count) Attempt(int seed,int points,int frequency){
                    rules.raidShare=frequency;
                    var old=map.mapPawns.AllPawnsSpawned.Select(p=>p.thingIDNumber).ToHashSet();
                    budget=-1;generated=-2;generatedClasses=0;
                    incident=new IncidentParms{
                        target=map,faction=pirates,points=points,forced=true,
                        raidStrategy=RaidStrategyDefOf.ImmediateAttack,raidArrivalMode=PawnsArrivalModeDefOf.EdgeWalkIn
                    };
                    bool success=Execute(incident,seed);
                    var arrivals=map.mapPawns.AllPawnsSpawned.Where(p=>!old.Contains(p.thingIDNumber)).ToList();
                    var added=arrivals.Where(p=>p.Faction==pirates).ToList();
                    var special=added.Where(p=>p.GetComp<OriginComp>()?.Active==true).ToList();
                    log($"Raid seed={seed} request={points} frequency={rules.raidShare} resolved={incident.points} " +
                        $"budget={budget} generated={generated} classified={generatedClasses} success={success} " +
                        $"arrivals={arrivals.Count} pirates={added.Count} specialists={special.Count} " +
                        $"faction={incident.faction?.def.defName} mode={incident.raidArrivalMode?.defName} " +
                        $"age={incident.raidAgeRestriction?.defName} " +
                        string.Join(",",special.Select(p=>p.thingIDNumber+"/"+p.GetComp<OriginComp>().ClassLabel)));
                    if(frequency==0 && (special.Count!=0 || generatedClasses>0))unexpected++;
                    bool full=incident.faction==pirates && incident.points==points && budget==points;
                    foreach(var p in arrivals)if(p.Spawned)p.Destroy();
                    return (full && success && generated>0 && added.Count==generated,
                        full && !success && generated==0 && arrivals.Count==0,added.Count);
                }
                for(int i=0;i<56;i++){
                    int seed=50500+i, points=i<48?175:i<52?350:1250;
                    var trial=Attempt(seed,points,control?0:100);
                    total+=trial.count;
                    if(trial.passed){ordinary++;continue;}
                    // Some native 175-point rolls produce an empty combat group.
                    // Accept only a real empty list, full budget and no arrivals,
                    // reproduced at the same seed with upgrades disabled. Keep
                    // one positive fixture per band, including the first raid.
                    if(i>0 && points==175 && trial.nativeEmpty && Attempt(seed,points,0).nativeEmpty){
                        rejected++;
                        log($"Matched empty native group at seed {seed} with upgrades off");
                    }else{
                        errors++;
                        log($"Unmatched generation or arrival at seed {seed}");
                    }
                }
                log($"Small raid totals ordinary={ordinary} matchedNativeRejections={rejected} errors={errors} classified={unexpected} pirates={total}");
                check(unexpected==0,"No generated specialist when disabled");
                check(errors==0 && ordinary+rejected==56,"Every group arrived intact or matched a native empty control");
            }finally{
                observer.Unpatch(group,HarmonyPatchType.Postfix,observer.Id);
                observer.Unpatch(generate,HarmonyPatchType.Postfix,observer.Id);
                rules.raidShare=saved;rules.onlyRimRealmsRaids=scoped;
                incident=null;
            }
        }
    }
    internal void AdventurerChecks(bool reload,Action<bool,string> check,Action<string> log){
        var map=Caster.Map;
        var pirates=Faction.OfPirates;
        if(!reload && GenCommandLine.CommandLineArgPassed("rrraidseeds")){
            RaidObservation.Run(map,pirates,check,log);
            return;
        }
        var snapshot=Path.Combine(GenFilePaths.SaveDataFolderPath,"adventurers.txt");
        if(!reload){
            check(Bestiary.Entries.Length==8 &&
                DefDatabase<IncidentDef>.GetNamedSilentFail("RimRealms_SkywyrmArrival")!=null &&
                DefDatabase<IncidentDef>.GetNamedSilentFail("RimRealms_MonsterPassage")!=null &&
                DefDatabase<IncidentDef>.GetNamedSilentFail("RimRealms_MonsterAmbush")!=null &&
                DefDatabase<QuestScriptDef>.GetNamedSilentFail("RR_TheGuardedHoard")!=null &&
                DefDatabase<QuestScriptDef>.GetNamedSilentFail("RR_TheLostVault")!=null &&
                DefDatabase<PawnKindDef>.GetNamedSilentFail("RimRealms_Hydra")!=null,
                "Core includes Bestiary definitions independently of encounter settings");
            bool OrdinaryRaid(float points,int seed){
                var old=map.mapPawns.AllPawnsSpawned.Select(p=>p.thingIDNumber).ToHashSet();
                var incident=new IncidentParms{
                    target=map,faction=pirates,points=points,forced=true,
                    raidStrategy=RaidStrategyDefOf.ImmediateAttack,raidArrivalMode=PawnsArrivalModeDefOf.EdgeWalkIn
                };
                bool success=RaidObservation.Execute(incident,seed);
                var added=map.mapPawns.SpawnedPawnsInFaction(pirates).Where(p=>!old.Contains(p.thingIDNumber)).ToList();
                log($"Requested {points} pirate raid, seed {seed}. Generated {success} for {incident.points} points, {added.Count} arrivals.");
                return success && added.Count>0 && added.All(p=>p.GetComp<OriginComp>()?.Active!=true);
            }
            var rules=RimDndMod.Settings;
            int saved=rules.raidShare;
            try{
                rules.raidShare=0;
                check(OrdinaryRaid(175,50500),"Off leaves first small pirate raid ordinary");
                rules.raidShare=0;
                check(OrdinaryRaid(1250,50552),"Off leaves a large pirate raid ordinary");
            }finally{rules.raidShare=saved;}
            check(new RaidLevels(Array.Empty<int>()).ceiling==1 &&
                new RaidLevels(new[]{20,10,6,2,0}).party==12,"Unclassed baseline and strongest three");
            // Some CE fixtures already have a veteran. Use the strongest adult
            // for the temporary build so another colonist cannot mask the ceiling.
            var veteran=map.mapPawns.FreeColonistsSpawned
                .Where(p=>p.DevelopmentalStage==DevelopmentalStage.Adult && !p.Downed && p is not SummonedPawn)
                .Select(p=>p.GetComp<OriginComp>()).Where(c=>c!=null)
                .OrderByDescending(c=>c.Active?c.Build.Level:0).First();
            var oldBuild=veteran.build;
            var previous=map.mapPawns.AllPawnsSpawned.Select(p=>p.thingIDNumber).ToArray();
            var parms=new IncidentParms{
                target=map,faction=pirates,points=8500f,forced=true,
                raidStrategy=RaidStrategyDefOf.ImmediateAttack,raidArrivalMode=PawnsArrivalModeDefOf.EdgeWalkIn
            };
            RaidLevels limits;
            try{
                veteran.build=AdventurerDraft(C.Fighter,16,true,null);
                limits=RaidLevels.For(map);
                log($"Raid fixture level={limits.ceiling} multiplier={EnemyTuning.LevelPercent} prior={oldBuild?.Level}");
                check(limits.ceiling==16,"Colony veteran sets the raid ceiling");
                check(IncidentDefOf.RaidEnemy.Worker.TryExecute(parms),"8500-point pirate raid walks in");
            }finally{veteran.build=oldBuild;}
            var arrivals=map.mapPawns.AllPawnsSpawned.Where(p=>!previous.Contains(p.thingIDNumber)).ToList();
            check(arrivals.Count>0 && arrivals.All(p=>p.Faction==pirates && p.RaceProps.Humanlike && p is not SummonedPawn),
                "Ordinary pirate raid brings no monsters or summons");
            int specialists=arrivals.Count(p=>p.GetComp<OriginComp>()?.HostileAdventurer==true);
            float Bill(){
                var bill=new RaidPremium();
                foreach(var p in arrivals){
                    var c=p.GetComp<OriginComp>();
                    if(c?.HostileAdventurer==true)bill.Add(p.kindDef.combatPower,c.Build.Level,c.Build.ClassAt(1),c.IssuedGearPoints);
                }
                return bill.Total(1);
            }
            float spent=Bill();
            check(spent>0 && spent<=parms.points-arrivals.Sum(p=>p.kindDef.combatPower)+.01f,"Bodies and training fit the real budget");
            var crew=arrivals.Select(p=>p.GetComp<OriginComp>()).Where(p=>p?.HostileAdventurer==true).ToList();
            log("Roster · "+string.Join(", ",crew.Select(c=>c.ClassLabel)));
            check(Find.LetterStack.LettersListForReading.OfType<ChoiceLetter>().Any(l=>
                l.Text.ToString().Contains($"Adventurers ({crew.Count})")),"Vanilla raid letter includes the party");
            check(RaidLevels.Cost(85,10,PathClass.Wizard)>RaidLevels.Cost(85,10,PathClass.Cleric) &&
                RaidLevels.Cost(85,10,PathClass.Cleric)>RaidLevels.Cost(85,10,PathClass.Fighter),"Caster premiums apply before selection");
            var novices=AdventurerParty.Plan(arrivals,5,new RaidLevels(new[]{0,0}),5000);
            check(novices.Count==5 && novices.All(n=>n.rank==1),"Wealth cannot overlevel an unclassed colony");
            var orders=new System.Collections.Generic.List<(C path,int rank)>{(C.Ranger,3),(C.Cleric,11),(C.Wizard,7),(C.Rogue,2)};
            var epic=AdventurerParty.Plan(arrivals,4,new RaidLevels(new[]{20,12,10,1}),5000,null,orders);
            check(epic.Select(n=>n.rank).SequenceEqual(orders.Select(o=>o.rank)) &&
                epic.Select(n=>n.pawn).Distinct().Count()==4 && epic.Select(n=>n.path).Distinct().Count()==4,
                "Spare budget preserves distinct sampled ranks and roles");
            check(AdventurerParty.Plan(arrivals,5,limits,9).Count==0,"Cannot overspend on a single elite");
            check(crew.All(c=>c.Build.Level>=1 && c.Build.Level<=limits.ceiling),
                "Every sampled rank fits the colony ceiling");
            check(crew.Select(c=>AdventurerParty.Role(c.Build.ClassAt(1))).Distinct().Count()>=3 &&
                crew.Any(c=>AdventurerParty.Role(c.Build.ClassAt(1))==1),"Large raid mixes roles and support");
            check(crew.Where(c=>AdventurerParty.Role(c.Build.ClassAt(1))==0)
                .All(c=>c.Caster.equipment?.Primary?.def.IsRangedWeapon!=true),"Frontline specialists suit their weapons");
            check(crew.Count(c=>AdventurerParty.Role(c.Build.ClassAt(1)) is 1 or 2)<=(crew.Count+2)/3,
                "Gun-heavy party keeps its full caster limit");
            log($"Pirates · {specialists} specialists among {arrivals.Count} arrivals");
            check(specialists>0 && specialists<arrivals.Count,"Raid naturally mixes specialists with regular pirates");
        }
        var active=map.mapPawns.SpawnedPawnsInFaction(pirates).Select(p=>p.GetComp<OriginComp>())
            .Where(c=>c?.HostileAdventurer==true).OrderBy(c=>c.Caster.thingIDNumber).ToArray();
        check(active.Length>0 && active.All(c=>c.Build.Level is >=1 and <=20 && !c.Build.HasPending &&
            c.Build.Classes.Count()==1 && c.Build.UnclaimedBoon==0),
            "Living specialists have complete, bounded class builds");
        var records=active.Select(c=>c.Caster.thingIDNumber+" "+c.Build.Pack()).ToArray();
        if(!reload){
            File.WriteAllLines(snapshot,records);
            return;
        }
        check(File.ReadAllLines(snapshot).SequenceEqual(records),"Same hostile pawns retain classes, choices and XP on reload");
        var recruit=active.First(c=>!c.Caster.Downed && !c.CastingSpell);
        int level=recruit.Build.Level;
        recruit.Build.XP=17;
        check(!recruit.CanRebuildAdventurer,"Hostiles cannot be rebuilt");
        recruit.Caster.SetFaction(Faction.OfPlayer);
        check(!recruit.HostileAdventurer && recruit.CanRebuildAdventurer,"Recruitment ends hostile control and unlocks rebuilding");
        check(!recruit.CommitRecruit(new Progression()),"Wrong-level draft leaves the rebuild available");
        var path=recruit.Build.Fighter>0?C.Barbarian:C.Fighter;
        var draft=new Progression{XP=Experience.Total(level)};
        for(int n=1;n<=level;n++){
            string training=draft.NeedsTraining(path)?"Athletics":"";
            string style=n==1 && path==C.Fighter?"Defense":"";
            string sub=n==3?(path==C.Fighter?"Champion":"Berserker"):"";
            check(draft.Take(path,training,style,sub),"Recruit draft rank "+n);
        }
        check(!recruit.CommitRecruit(draft) && draft.SetGrant("Origin","Alert") && !draft.HasPending,
            "Recruit needs an origin before committing");
        check(recruit.CommitRecruit(draft) && recruit.Build.Rank(path)==level && recruit.Build.XP==17 &&
            recruit.Build.Origin=="Alert","Recruit changes class without losing levels or earned XP");
        check(!recruit.CanRebuildAdventurer && !recruit.CommitRecruit(draft),"Recruit can only rebuild once");
    }
}
