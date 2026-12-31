using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;
using C=RimDND.PathClass;

namespace RimDND;

internal partial struct RaidPremium
{
    internal static int TestPercent=15;
    static partial void TrialRate(ref float rate)=>rate=TestPercent/100f;
}

// One disposable colony per battle. Let the incident choose the roster,
// equipment and Lord, then stage both sides on the same open range.
public sealed partial class OriginComp
{
    internal static float TrialSpend(IEnumerable<Pawn> side,bool duel=false){
        var premium=new RaidPremium();
        float total=0;
        foreach(var p in side){
            float power=duel?100:p.kindDef.combatPower*(p.genes?.Xenotype?.combatPowerFactor??1f);
            total+=power;
            var c=p.GetComp<OriginComp>();
            if(c.Active)premium.Add(power,c.Build.Level,c.Build.ClassAt(1),c.IssuedGearPoints);
        }
        return total+premium.Total(1);
    }
    static Dictionary<Pawn,float> originalKit;
    static HashSet<Thing> originalItems;
    static int fitCalls,alreadyClosed,spawnedOnFit;
    static void TrialFit()=>fitCalls++;
    static IEnumerable<Thing> TrialGear(Pawn p)=>p.apparel.WornApparel.Cast<Thing>()
        .Concat(p.equipment.AllEquipmentListForReading).Concat(p.inventory.innerContainer);
    static Thing TrialItem(string id){
        var def=ThingDef.Named(id);
        return ThingMaker.MakeThing(def,def.MadeFromStuff?GenStuff.DefaultStuffFor(def):null);
    }
    static float TrialValue(Thing t)=>t.MarketValue*t.stackCount;
    // Leave the reservation intact so the stock control buys the same team.
    static bool stockControl;
    static bool BeforeTrialKit(OriginComp __instance){
        var p=__instance.Caster;
        if(p.Faction!=Faction.OfPlayer && p.RaceProps.Humanlike && !originalKit.ContainsKey(p)){
            originalKit.Add(p,TrialGear(p).Sum(TrialValue));
            originalItems.UnionWith(TrialGear(p));
            if(!__instance.initialKit)alreadyClosed++;
            if(p.Spawned)spawnedOnFit++;
        }
        return !stockControl || p.Faction==Faction.OfPlayer;
    }
    // Probe the priority of the ordinary offensive pass without changing
    // its prepared spells, collateral checks, targeting or resource policy.
    sealed class TrialCounters {
        internal int prepared,started,released,interrupted,fireballs,parallel;
    }
    static TrialCounters counterA,counterD;
    static TrialCounters Counters(OriginComp c)=>c.Caster.Faction==Faction.OfPlayer?counterD:counterA;
    static void TrialCounterStart(OriginComp __instance,bool __result){
        if(__result)Counters(__instance).started++;
    }
    static void TrialCounterBefore(string __0,Pawn __1,out string __state)=>
        __state=__0=="magicalSilence"?__1?.GetComp<OriginComp>()?.spells?.cast:null;
    static void TrialCounterAfter(OriginComp __instance,Pawn __1,string __state){
        if(__state==null)return;
        var stats=Counters(__instance);
        stats.released++;
        if(__instance.CastingSpell){
            stats.parallel++;
            records[__instance].Add("magicalSilence");
        }
        if(__1.GetComp<OriginComp>().CastingSpell)return;
        stats.interrupted++;
        if(__state=="fireball")stats.fireballs++;
    }
    static bool BlockParallelCounter()=>false;
    static int offensiveUntil;
    static bool TrialOffense(OriginComp __instance,Pawn __0,ref bool __result){
        if(PowerTick>=offensiveUntil || !__instance.Delegated || __0==null ||
            !__instance.AutoOffensiveSpell(__0))return true;
        __result=true;
        return false;
    }
    internal void RaidTrial(Map map,Action<string> log){
        var dir=GenFilePaths.SaveDataFolderPath;
        string input=Path.Combine(dir,"trial.in");
        string[] args=File.ReadAllText(input).Trim().Split(',');
        int points=int.Parse(args[0]),level=int.Parse(args[1]),seed=int.Parse(args[2]);
        string mode=args[3],population=args[4],factionId=args[5];
        int ticks=int.Parse(args[6]);
        string formation=args.Length>7?args[7]:"line";
        if(args.Length>8)RaidPremium.TestPercent=int.Parse(args[8]);
        string policy=args.Length>9?args[9]:"fixed";
        int delay=args.Length>10?int.Parse(args[10]):0;
        string opening=args.Length>11?args[11]:"hold";
        bool duel=formation is "many" or "few";
        bool many=formation=="many";
        // Mirror both lines across the field. Separate adjacent fighters
        // without changing equipment, spacing along z or the hold order.
        int distance=opening is "near" or "nearIdle" or "nearLate"?7:9;
        IntVec3 DuelPost(int side,int i,int count)=>
            new(side*(distance+(opening=="stagger"?(i%2==0?3:-3):0)),0,2*i-count+1);
        C duelPath=mode=="wizards"?C.Wizard:mode=="melee"?C.Barbarian:C.Fighter;
        int lowCount=duelPath==C.Wizard?7:6;
        if(duel && duelPath==C.Wizard && args.Length>12 && args[12]!="0")lowCount=int.Parse(args[12]);
        int guardLevel=duel?(many?level:5):level;
        if(duel && many)level=5;
        if(delay>0)for(int tick=0;tick<delay;tick++)Find.TickManager.DoSingleTick();
        var faction=Find.FactionManager.AllFactionsListForReading.FirstOrDefault(f=>f.def.defName==factionId && !f.defeated);
        if(faction==null)throw new InvalidOperationException("Missing supplier "+factionId);
        if(!faction.HostileTo(Faction.OfPlayer))faction.TryAffectGoodwillWith(Faction.OfPlayer,-200,false,false);
        var rules=RimDndMod.Settings;
        rules.risingPyramid=mode=="rising";
        rules.raidShare=mode switch{"rising"=>100,"ordinary"=>0,"mixed"=>20,"full" or "casters" or "wizards" or "melee" or "rifles"=>100,
            _=>throw new ArgumentException(mode)};
        rules.raidWeights.Clear();
        if(mode is "casters" or "wizards" or "melee" or "rifles")foreach(var path in AdventurerParty.Paths)
            rules.raidWeights[path.ToString()]=(mode=="casters"?AdventurerParty.Role(path) is 1 or 2:path==duelPath)?1:0;
        rules.fixedRaidLevel=policy.StartsWith("auto")?0:level;
        rules.enemyLevelPercent=100;
        rules.classCostPercent=100;
        rules.adventurerGear=!duel;
        rules.limitGearTech=true;
        rules.enemySpellCap=9;
        rules.bannedSpells.Clear();
        if(policy.EndsWith("ban"))rules.bannedSpells.Add("fireball");
        rules.adventurerAncestries=false;
        rules.ancestryPercent=population=="fantasy"?100:0;
        Current.Game.GetComponent<SetupControls>().nativeLineages=population=="fantasy";
        if(population=="fantasy" && !SetupControls.NativeLineages)throw new InvalidOperationException("Missing ancestry content");
        var center=PrepareCombatField(map);
        bool benchmark=formation=="benchmark";
        var trialParty=benchmark?TrialParty(map,Caster):null;
        if(benchmark){
            foreach(var guard in trialParty)guard.GetComp<OriginComp>().SetTrialLevel(level);
            Find.TickManager.DebugSetTicksGame(GenTicks.TicksGame+seed);
        }else Caster.DeSpawn();
        var defenders=new List<Pawn>();
        Rand.PushState(duel?seed^731:731);
        try{
            bool squad=benchmark || formation is "open" or "cover" or "bows" or "marine" or "party";
            var roles=new[]{C.Fighter,C.Ranger,C.Cleric,C.Wizard};
            int count=duel?(many?2:lowCount):squad?8:4;
            for(int i=0;i<count;i++){
                var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                    tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,
                    mustBeCapableOfViolence:true,fixedBiologicalAge:25,
                    forcedXenotype:ModsConfig.BiotechActive?XenotypeDefOf.Baseliner:null));
                p.apparel.DestroyAll();
                p.equipment.DestroyAllEquipment();
                bool melee=duel?mode=="melee":formation=="party" && i%4==0;
                string armor=formation switch{"bows"=>"Apparel_PlateArmor","marine"=>"Apparel_PowerArmor",_=>"Apparel_FlakVest"};
                string weapon=melee?"MeleeWeapon_LongSword":formation switch{"bows"=>"Bow_Great","marine"=>"Gun_ChargeRifle",_=>"Gun_AssaultRifle"};
                var gun=(ThingWithComps)TrialItem(weapon);
                var suit=(Apparel)TrialItem(armor);
                if(formation=="marine"){
                    foreach(var item in new Thing[]{gun,suit})item.TryGetComp<CompQuality>()?.SetQuality(QualityCategory.Excellent,ArtGenerationContext.Colony);
                }
                p.apparel.Wear(suit);
                p.equipment.AddEquipment(gun);
                foreach(var skill in new[]{SkillDefOf.Shooting,SkillDefOf.Melee})p.skills.GetSkill(skill).Level=12;
                var position=formation switch{
                    _ when duel=>DuelPost(-1,i,count),
                    _ when squad=>new IntVec3(i%2==0?-7:-12,0,i*2-7),
                    "line"=>new IntVec3(-9,0,i*3-5),
                    "spread"=>new IntVec3(i%2==0?-12:-6,0,i*4-6),
                    _=>throw new ArgumentException(formation)
                };
                GenSpawn.Spawn(p,center+position,map);
                if(squad && formation!="open"){
                    var bag=TrialItem("Sandbags");
                    bag.SetFaction(Faction.OfPlayer);
                    GenSpawn.Spawn(bag,p.Position+IntVec3.East,map);
                }
                if(!melee)LoadTestMagazine(p.equipment.PrimaryEq.PrimaryVerb);
                p.drafter.Drafted=true;
                if(formation=="party" || duel){
                    var c=p.GetComp<OriginComp>();
                    var path=duel?duelPath:roles[i%4];
                    var block=c.GeneratedScores();
                    c.build=AdventurerDraft(path,guardLevel,!melee,block?.Scores);
                    if(block!=null)c.ApplySpent(block);
                    c.PrepareAdventurer(path);
                    c.Invalidate();
                    c.PersonalPaused=true;
                    c.SetDelegate(3);
                    // Force the raiders to start their warmups first in the
                    // short-range check, without touching the reaction itself.
                    if(opening=="nearLate")c.nextSpellCheck=PowerTick+36;
                    if(c.AutoPaused || !c.PersonalPaused)throw new InvalidOperationException("Personal Auto leaked into Delegate");
                    if(!c.Delegated)throw new InvalidOperationException("Inactive defender "+path);
                }
                defenders.Add(p);
            }
        }finally{Rand.PopState();}
        var h=new Harmony("rimrealms.trial");
        counterA=new();counterD=new();
        if(duel && mode=="wizards"){
            if(opening=="nearIdle")h.Patch(AccessTools.Method(typeof(OriginComp),nameof(TickCastingCounter)),
                prefix:new HarmonyMethod(typeof(OriginComp),nameof(BlockParallelCounter)));
            h.Patch(AccessTools.Method(typeof(OriginComp),nameof(CounterIncoming)),
                postfix:new HarmonyMethod(typeof(OriginComp),nameof(TrialCounterStart)));
            h.Patch(AccessTools.Method(typeof(OriginComp),nameof(CastUtility)),
                prefix:new HarmonyMethod(typeof(OriginComp),nameof(TrialCounterBefore)),
                postfix:new HarmonyMethod(typeof(OriginComp),nameof(TrialCounterAfter)));
        }
        originalKit=new();
        originalItems=new();
        stockControl=opening=="stock";
        fitCalls=alreadyClosed=spawnedOnFit=0;
        h.Patch(AccessTools.Method(typeof(AdventurerKit),nameof(AdventurerKit.Fit)),
            prefix:new HarmonyMethod(typeof(OriginComp),nameof(TrialFit)));
        records=new();
        h.Patch(AccessTools.Method(typeof(OriginComp),nameof(FitNewAdventurer)),prefix:new HarmonyMethod(typeof(OriginComp),nameof(BeforeTrialKit)));
        h.Patch(AccessTools.Method(typeof(OriginComp),"ReleaseSpell"),prefix:new HarmonyMethod(typeof(OriginComp),nameof(RecordStart)),
            postfix:new HarmonyMethod(typeof(OriginComp),nameof(RecordEnd)));
        try{
            var incident=new IncidentParms{target=map,faction=faction,points=points,forced=true,
                raidStrategy=RaidStrategyDefOf.ImmediateAttack,raidArrivalMode=PawnsArrivalModeDefOf.EdgeWalkIn};
            Rand.PushState(seed);
            bool success;
            try{
                if(!duel)success=IncidentDefOf.RaidEnemy.Worker.TryExecute(incident);
                else{
                    var force=new List<Pawn>();
                    int n=many?lowCount:2;
                    for(int i=0;i<n;i++){
                        var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Pirate,faction,
                            tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,
                            allowPregnant:false,mustBeCapableOfViolence:true,fixedBiologicalAge:25));
                        p.apparel.DestroyAll();
                        p.equipment.DestroyAllEquipment();
                        p.apparel.Wear((Apparel)TrialItem("Apparel_FlakVest"));
                        p.equipment.AddEquipment((ThingWithComps)TrialItem(mode=="melee"?"MeleeWeapon_LongSword":"Gun_AssaultRifle"));
                        foreach(var skill in new[]{SkillDefOf.Shooting,SkillDefOf.Melee})p.skills.GetSkill(skill).Level=12;
                        GenSpawn.Spawn(p,center+DuelPost(1,i,n),map);
                        if(!p.GetComp<OriginComp>().MakeAdventurer(duelPath,level))throw new InvalidOperationException("Missing duelist");
                        force.Add(p);
                    }
                    LordMaker.MakeNewLord(faction,new LordJob_AssaultColony(faction,false,false,false,false,false),map,force);
                    success=true;
                }
            }
            finally{Rand.PopState();}
            var attackers=map.mapPawns.SpawnedPawnsInFaction(faction).ToList();
            if(!success || attackers.Count==0)throw new InvalidOperationException("No raid generated for "+string.Join(",",args));
            if(benchmark){
                var profile=RaidLevels.For(map);
                if(profile.party!=level || profile.defenders!=4)throw new Exception("Unexpected party");
                foreach(var guard in trialParty)guard.DeSpawn();
            }
            var cells=CellRect.CenteredOn(center+IntVec3.East*9,13,15).OrderBy(c=>c.DistanceToSquared(center+IntVec3.East*9)).ToArray();
            if(attackers.Count>cells.Length)throw new InvalidOperationException("Trial field too small");
            var kits=new Dictionary<Pawn,List<Thing>>();
            int replaced=0;
            float before=0;
            for(int i=0;i<attackers.Count;i++){
                var p=attackers[i];
                if(!duel)p.Position=cells[i];
                p.Notify_Teleported();
                kits[p]=TrialGear(p).ToList();
                float currentValue=kits[p].Sum(TrialValue);
                if(originalKit.TryGetValue(p,out float value)){
                    before+=value;
                    if(kits[p].Any(t=>(t.def.IsWeapon || t is Apparel) && !originalItems.Contains(t)))replaced++;
                }else before+=currentValue;
                var comp=p.GetComp<OriginComp>();
                records.Add(comp,new());
                log($"Raider {p.kindDef.defName} {p.genes?.Xenotype?.defName} {comp.ClassLabel} {p.equipment.Primary?.def.defName}");
            }
            var team=records.Keys.Where(c=>c.Active).ToArray();
            foreach(var p in defenders)records.Add(p.GetComp<OriginComp>(),new());
            var posts=defenders.ToDictionary(p=>p,p=>p.Position);
            var moved=new HashSet<Pawn>();
            var starts=new Dictionary<OriginComp,string>();
            var counts=records.Keys.ToDictionary(c=>c,c=>0);
            int preA=team.Count(c=>c.armorUntil>PowerTick),preD=0;
            foreach(var pawn in defenders){
                var c=pawn.GetComp<OriginComp>();
                if(opening is "both" or "move")c.SetMovement(-1);
                if(opening is "both" or "armor"){
                    int left=c.SlotsLeft(1);
                    if(c.PlateProtection || !c.RaidReady("armor"))throw new InvalidOperationException("Defender cannot prepare armor");
                    c.StartSpellCooldown("armor",c.PayCast("armor",1));
                    c.ApplyMageArmor();
                    if(c.SlotsLeft(1)!=left-1)throw new InvalidOperationException("Armor not paid");
                }
                if(c.armorUntil>PowerTick)preD++;
            }
            if(!duel && !stockControl && (alreadyClosed!=0 || originalKit.Count!=team.Length || fitCalls>team.Length))
                throw new InvalidOperationException("Unexpected first fit");
            if(!duel && !stockControl && !ExtendedCombat.Enabled && factionId=="Pirate" && team.Length>0 && fitCalls==0)
                throw new InvalidOperationException("No specialist reached equipment selection");
            if(duel && mode=="wizards")
                foreach(var c in records.Keys)
                    if(c.AvailablePage(SpellLists.Index("magicalSilence")) && c.Prepared("magicalSilence"))Counters(c).prepared++;
            int Slots()=>team.Sum(c=>Enumerable.Range(1,9).Sum(c.SlotsLeft));
            int slots=Slots(),first=-1;
            log($"Fitting requested={originalKit.Count} spawned={spawnedOnFit} closed={alreadyClosed} executed={fitCalls} changed={replaced}");
            float gearPoints=team.Sum(c=>RaidLevels.GearCost(c.Build.Level));
            float issued=kits.Values.SelectMany(k=>k).Sum(TrialValue);
            bool Up(Pawn p)=>p.Spawned && !p.Dead && !p.Downed && !p.IsPrisoner;
            float spent=TrialSpend(attackers,duel),guardCost=duel?TrialSpend(defenders,true):0;
            if(!duel && points>=6000 && !rules.risingPyramid && rules.raidShare==100 && factionId=="Pirate" && team.Length==0)
                throw new InvalidOperationException("Paid roster lost every specialist");
            if(!duel && policy.StartsWith("auto") && team.Any(c=>c.Build.Level>(benchmark?level:RaidLevels.For(map).ceiling)))
                throw new InvalidOperationException("Above defender ceiling");
            if(!duel && spent>incident.points+.01f && team.Length>0)throw new InvalidOperationException("Above budget "+spent);
            if(duel && (team.Length!=attackers.Count || team.Any(c=>c.Build.Level!=level)))
                throw new InvalidOperationException("Unexpected attacker level");
            if(opening=="offense"){
                offensiveUntil=PowerTick+180;
                h.Patch(AccessTools.Method(typeof(OriginComp),nameof(TryAutoDefense)),
                    prefix:new HarmonyMethod(typeof(OriginComp),nameof(TrialOffense)));
            }
            int earlyA=-1,earlyD=-1;
            int start=GenTicks.TicksGame;
            var timer=System.Diagnostics.Stopwatch.StartNew();
            Rand.PushState(seed^731);
            try{
                for(int t=0;t<ticks && attackers.Any(Up) && defenders.Any(Up);t++){
                    if(!duel && formation!="party" && t%60==0)foreach(var p in defenders.Where(Up)){
                        if(p.stances.FullBodyBusy || p.equipment.Primary==null ||
                            p.CurJobDef==JobDefOf.AttackStatic && p.CurJob.targetA.Thing is Pawn current && Up(current))continue;
                        var target=attackers.Where(Up).OrderBy(a=>p.Position.DistanceToSquared(a.Position)).First();
                        var job=JobMaker.MakeJob(JobDefOf.AttackStatic,target);
                        job.verbToUse=p.equipment.PrimaryEq.PrimaryVerb;
                        p.jobs.TryTakeOrderedJob(job,requestQueueing:false);
                    }
                    SyncTestPositions(attackers);
                    SyncTestPositions(defenders);
                    Find.TickManager.DoSingleTick();
                    if(duel && mode=="wizards"){
                        foreach(var p in defenders)if(Up(p) && posts[p]!=p.Position)moved.Add(p);
                        foreach(var pair in records){
                            var c=pair.Key;
                            while(counts[c]<pair.Value.Count){
                                var id=pair.Value[counts[c]++];
                                if(!id.StartsWith("!") && !starts.ContainsKey(c))starts.Add(c,id+"@"+(t+1));
                            }
                        }
                    }
                    if(t==599){earlyA=attackers.Count(Up);earlyD=defenders.Count(Up);}
                    if(first<0 && (attackers.Any(p=>!Up(p)) || defenders.Any(p=>!Up(p))))first=t+1;
                }
            }finally{Rand.PopState();timer.Stop();}
            int elapsed=GenTicks.TicksGame-start;
            if(elapsed==0)throw new InvalidOperationException("No battle ticks");
            var guards=defenders.SelectMany(p=>records[p.GetComp<OriginComp>()]).Where(id=>!id.StartsWith("!")).ToList();
            log("Defender spells "+string.Join(" ",guards.GroupBy(x=>x).Select(g=>g.Key+"="+g.Count())));
            var spells=attackers.SelectMany(p=>records[p.GetComp<OriginComp>()]).Where(id=>!id.StartsWith("!")).ToList();
            if(duel && policy.EndsWith("ban") && (guards.Contains("fireball") || spells.Contains("fireball")))
                throw new InvalidOperationException("Banned Fireball released in wizard duel");
            log("Spells "+string.Join(" ",spells.GroupBy(x=>x).Select(g=>g.Key+"="+g.Count())));
            var equipment=kits.Values.SelectMany(k=>k).Distinct().Where(t=>!t.Destroyed).ToList();
            float loose=equipment.Where(t=>t.Spawned && t.Map==map).Sum(TrialValue);
            float Held(bool dead)=>attackers.Where(p=>dead?p.Dead && p.Corpse?.Map==map:p.Downed && !p.Dead && p.Map==map)
                .SelectMany(TrialGear).Distinct().Where(t=>equipment.Contains(t) && !t.Spawned).Sum(TrialValue);
            string outcome=attackers.Any(Up)?defenders.Any(Up)?"timeout":"raid":defenders.Any(Up)?"defense":"draw";
            var result=new Dictionary<string,object>{
                ["points"]=points,["resolved"]=incident.points,["level"]=level,["seed"]=seed,["mode"]=mode,
                ["formation"]=formation,["population"]=population,["faction"]=factionId,["tech"]=faction.def.techLevel,["ce"]=ExtendedCombat.Enabled,
                ["mo"]=ModsConfig.IsActive("dankpyon.medieval.overhaul"),["attackers"]=attackers.Count,["classed"]=team.Length,
                ["levels"]=team.Sum(c=>c.Build.Level),["defenders"]=defenders.Count,
                ["attackersStanding"]=attackers.Count(Up),["defendersStanding"]=defenders.Count(Up),
                ["attackersDead"]=attackers.Count(p=>p.Dead),["defendersDead"]=defenders.Count(p=>p.Dead),
                ["ticks"]=elapsed,["firstLoss"]=first,["msPerTick"]=timer.Elapsed.TotalMilliseconds/elapsed,
                ["casts"]=spells.Count,["netSlots"]=slots-Slots(),["initialKit"]=before,["issuedKit"]=issued,["looseGear"]=loose,
                ["gearPoints"]=gearPoints,["chargedGear"]=team.Sum(c=>c.IssuedGearPoints),["requested"]=originalKit.Count,["spawnedOnFit"]=spawnedOnFit,
                ["alreadyClosed"]=alreadyClosed,["fitCalls"]=fitCalls,["replaced"]=replaced,
                ["opening"]=opening,["preA"]=preA,["preD"]=preD,["movedD"]=moved.Count,
                ["firstA"]=string.Join(" ",team.Where(starts.ContainsKey).Select(c=>starts[c])),
                ["firstD"]=string.Join(" ",defenders.Select(p=>p.GetComp<OriginComp>()).Where(starts.ContainsKey).Select(c=>starts[c])),
                ["guardLevel"]=duel || formation=="party"?guardLevel:0,
                ["retreating"]=attackers.Count(p=>Up(p) && (p.GetLord()?.CurLordToil is LordToil_ExitMap || p.CurJobDef==JobDefOf.Flee)),
                ["policy"]=policy,["rate"]=RaidPremium.TestPercent,["delay"]=delay,["spent"]=spent,["guardCost"]=guardCost,
                ["earlyA"]=earlyA<0?attackers.Count(Up):earlyA,["earlyD"]=earlyD<0?defenders.Count(Up):earlyD,
                ["ranks"]=string.Join("-",team.Select(c=>c.Build.Level)),
                ["guardFireballs"]=guards.Count(id=>id=="fireball"),["fireballs"]=spells.Count(id=>id=="fireball"),
                ["outcome"]=outcome,["guardCasts"]=guards.Count,["downedGear"]=Held(false),["corpseGear"]=Held(true)
            };
            if(duel && mode=="wizards"){
                foreach(string side in new[]{"A","D"}){
                    var stats=side=="A"?counterA:counterD;
                    if(stats.released!=(side=="A"?spells:guards).Count(id=>id=="magicalSilence"))
                        throw new InvalidOperationException("Counter mismatch "+side);
                    result["prepared"+side]=stats.prepared;
                    result["started"+side]=stats.started;
                    result["released"+side]=stats.released;
                    result["parallel"+side]=stats.parallel;
                    result["interrupted"+side]=stats.interrupted;
                    result["stoppedFireball"+side]=stats.fireballs;
                }
            }
            File.WriteAllLines(Path.Combine(dir,"trial.csv"),new[]{string.Join(",",result.Keys),
                string.Join(",",result.Values.Select(v=>Convert.ToString(v,System.Globalization.CultureInfo.InvariantCulture)))});
            log($"Battle ticks={elapsed} defenders={defenders.Count(Up)} attackers={attackers.Count(Up)}");
        }finally{
            h.UnpatchAll(h.Id);
            records=null;
            originalKit=null;
            originalItems=null;
            stockControl=false;
        }
    }
}
