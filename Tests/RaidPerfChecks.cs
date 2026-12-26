using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;
using C=RimDND.PathClass;

namespace RimDND;

// Disposable smoke profile only. Run both variants from the same original save.
// The two armies receive identical equipment and starting positions. Setup, orders
// issued by the test driver, and reporting are outside the tick measurements.
public sealed partial class OriginComp
{
    // Isolate mod-side costs on one frozen map. Invoke the real damage hook
    // without committing injuries. The live raid below still tests full ticks.
    static void FixedCosts(List<Pawn> home,List<Pawn> raid,Action<bool,string> check,Action<string> log){
        var all=home.Concat(raid).Select(p=>p.GetComp<OriginComp>()).ToArray();
        void Time(string label,int count,Action<int> run){
            var sw=new Stopwatch();
            for(int i=0;i<50;i++)run(i);
            for(int round=0;round<3;round++){
                long before=GC.GetAllocatedBytesForCurrentThread();
                sw.Restart();
                for(int i=0;i<count;i++)run(i);
                sw.Stop();
                long bytes=GC.GetAllocatedBytesForCurrentThread()-before;
                log($"Fixed {label} {count} calls {sw.Elapsed.TotalMilliseconds*1000/count:F3} us/call {bytes/(double)count:F1} B/call");
            }
        }
        var mage=raid[25].GetComp<OriginComp>();
        int safe=0;
        Time("blast",500,i=>{if(mage.SafeRaidBlast("fireball",home[i%15].Position))safe++;});
        Time("damage",1000,i=>{
            var hit=new DamageInfo(DamageDefOf.Bullet,12,.25f,-1,raid[i%100]);
            all[i%30].PostPreApplyDamage(ref hit,out _);
        });
        Time("tick",13000,i=>all[i%130].CompTickInterval(1));
        check(all.All(c=>c.Caster.Spawned && !c.Caster.Downed),"Fixed population retained all 130 pawns, safe checks "+safe);
    }

    internal void RaidPerfChecks(Action<bool,string> check,Action<string> log){
        var map=Caster.Map;
        bool ordinary=GenCommandLine.CommandLineArgPassed("rrordinary");
        const int level=11,seed=35148;
        var center=GenRadial.RadialCellsAround(Caster.Position,72,false).First(c=>
            c.DistanceToSquared(Caster.Position)>2500 && c.x>23 && c.x<map.Size.x-23 && c.z>20 && c.z<map.Size.z-20 &&
            CellRect.CenteredOn(c,15,7).All(t=>!t.Fogged(map) && t.Standable(map) &&
                t.GetFirstPawn(map)==null && t.GetEdifice(map)==null));
        var paths=new[]{C.Fighter,C.Wizard,C.Paladin,C.Ranger,C.Cleric,C.Monk,
            C.Warlock,C.Barbarian,C.Druid,C.Rogue,C.Bard,C.Sorcerer};
        var home=new List<Pawn>();
        var raid=new List<Pawn>();
        bool Standing(Pawn p)=>p.Spawned && !p.Dead && !p.Downed;
        var tm=Find.TickManager;
        Rand.PushState(seed);
        try{
            foreach(var cell in CellRect.CenteredOn(center,15,7))
                foreach(var plant in cell.GetThingList(map).OfType<Plant>().ToList())plant.Destroy();
            for(int i=0;i<130;i++){
                bool enemy=i>=30;
                int n=enemy?i-30:i;
                int column=n/15;
                var path=paths[n%paths.Length];
                bool melee=path is C.Fighter or C.Barbarian or C.Paladin or C.Monk;
                var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(enemy?PawnKindDefOf.Pirate:PawnKindDefOf.Colonist,
                    enemy?Faction.OfPirates:Faction.OfPlayer,tile:map.Tile,forceGenerateNewPawn:true,
                    canGeneratePawnRelations:false,allowPregnant:false,mustBeCapableOfViolence:true,fixedBiologicalAge:25));
                p.apparel.DestroyAll();
                p.equipment.DestroyAllEquipment();
                var vest=ThingDef.Named("Apparel_FlakVest");
                p.apparel.Wear((Apparel)ThingMaker.MakeThing(vest,vest.MadeFromStuff?GenStuff.DefaultStuffFor(vest):null));
                var weapon=ThingDef.Named(melee?"MeleeWeapon_LongSword":"Gun_AssaultRifle");
                p.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(weapon,melee?ThingDefOf.Steel:null));
                foreach(var skill in new[]{SkillDefOf.Shooting,SkillDefOf.Melee})p.skills.GetSkill(skill).Level=12;
                GenSpawn.Spawn(p,center+new IntVec3(enemy?8+column:-9-column,0,n%15-7),map);
                (enemy?raid:home).Add(p);
                if(!enemy)p.drafter.Drafted=true;
            }
            if(!ordinary){
                for(int i=0;i<home.Count;i++){
                    var p=home[i];
                    var c=p.GetComp<OriginComp>();
                    var scores=c.GeneratedScores();
                    c.build=AdventurerDraft(paths[i%paths.Length],level,p.equipment.Primary.def.IsRangedWeapon,scores?.Scores)
                        ??throw new InvalidOperationException("Missing defender build "+i);
                    if(scores!=null)c.ApplySpent(scores);
                    c.Invalidate();
                    foreach(var action in c.Actions().Where(a=>a.CanAuto).ToArray())c.SetMode(action.Id,AutoMode.Eager);
                }
                for(int i=0;i<raid.Count;i+=5)
                    if(!raid[i].GetComp<OriginComp>().MakeAdventurer(paths[i%paths.Length],level))
                        throw new InvalidOperationException("Missing raider build "+i);
            }
            check(home.Count(Standing)==30 && raid.Count(Standing)==100,"30 defenders and 100 pirates ready");
            check(home.Count(p=>p.GetComp<OriginComp>().Active)==(ordinary?0:30) &&
                raid.Count(p=>p.GetComp<OriginComp>().Active)==(ordinary?0:20),"Expected class distribution");
            if(GenCommandLine.CommandLineArgPassed("rrfixed")){
                FixedCosts(home,raid,check,log);
                return;
            }
            LordMaker.MakeNewLord(Faction.OfPirates,new LordJob_AssaultColony(Faction.OfPirates,false,false,false,false,false),map,raid);
            log($"Raid stress seed={seed} ordinary={ordinary} center={center} tick={tm.TicksGame}");
            var times=new List<double>();
            var allocations=new List<double>();
            int start=tm.TicksGame;
            var sw=new Stopwatch();
            for(int batch=0;batch<8;batch++){
                long allocated=0;
                int collections=GC.CollectionCount(0);
                sw.Reset();
                for(int phase=0;phase<3;phase++){
                    foreach(var p in home.Where(Standing)){
                        if(p.GetComp<OriginComp>().CastingSpell || p.stances.FullBodyBusy || p.CurJobDef==JobDefOf.AttackMelee ||
                            p.CurJobDef==JobDefOf.AttackStatic && p.CurJob.targetA.Thing is Pawn old && Standing(old))continue;
                        var target=raid.Where(Standing).OrderBy(q=>p.Position.DistanceToSquared(q.Position)).FirstOrDefault();
                        if(target==null)break;
                        bool ranged=p.equipment?.Primary?.def.IsRangedWeapon==true;
                        var job=JobMaker.MakeJob(ranged?JobDefOf.AttackStatic:JobDefOf.AttackMelee,target);
                        if(ranged)job.verbToUse=p.equipment.PrimaryEq.PrimaryVerb;
                        p.jobs.TryTakeOrderedJob(job,requestQueueing:false);
                    }
                    long before=GC.GetAllocatedBytesForCurrentThread();
                    sw.Start();
                    for(int tick=0;tick<60;tick++)tm.DoSingleTick();
                    sw.Stop();
                    allocated+=GC.GetAllocatedBytesForCurrentThread()-before;
                }
                double ms=sw.Elapsed.TotalMilliseconds/180;
                if(batch>0){times.Add(ms);allocations.Add(allocated/180d);}
                log($"Raid batch={batch} ms/tick={ms:F3} bytes/tick={allocated/180d:F0} gen0={GC.CollectionCount(0)-collections} standing={home.Count(Standing)}/{raid.Count(Standing)}");
            }
            check(tm.TicksGame-start==1440,"All 1440 simulation ticks completed");
            check(home.Concat(raid).Any(p=>!Standing(p) || p.health.hediffSet.hediffs.OfType<Hediff_Injury>().Any()),
                "Live fighting caused injuries or casualties");
            if(GenCommandLine.CommandLineArgPassed("rrverifycone"))
                check(ShotCone.Comparisons>0 && ShotCone.Reused<ShotCone.Native,
                    $"Matched {ShotCone.Comparisons} ordered friendly fire cones, allocated {ShotCone.Native} original vs {ShotCone.Reused} pooled bytes");
            times.Sort();
            allocations.Sort();
            log($"Raid measured 1260 ticks median={times[3]:F3} ms/tick mean={times.Average():F3} ms/tick medianBytes={allocations[3]:F0}");
        }finally{Rand.PopState();}
    }
}

internal static partial class ShotCone
{
    internal static long Comparisons,Native,Reused;
    static readonly bool verify=GenCommandLine.CommandLineArgPassed("rrverifycone");
    static partial void Compare(IEnumerable<ShootLine> rays,Func<ShootLine,IEnumerable<IntVec3>> points,Map map){
        if(!verify)return;
        // Measure the same rays twice. Allocate comparison storage outside both counters.
        var expected=new List<IntVec3>(256);
        long before=GC.GetAllocatedBytesForCurrentThread();
        foreach(var cell in rays.SelectMany(points).Distinct()){
            if(expected.Count==expected.Capacity){
                Native+=GC.GetAllocatedBytesForCurrentThread()-before;
                expected.Capacity*=2;
                before=GC.GetAllocatedBytesForCurrentThread();
            }
            expected.Add(cell);
        }
        Native+=GC.GetAllocatedBytesForCurrentThread()-before;
        int index=0;
        before=GC.GetAllocatedBytesForCurrentThread();
        foreach(var cell in Cells(rays,map))
            if(index>=expected.Count || cell!=expected[index++])throw new InvalidOperationException("Cone order changed");
        Reused+=GC.GetAllocatedBytesForCurrentThread()-before;
        if(index!=expected.Count)throw new InvalidOperationException("Cone truncated");
        Comparisons++;
    }
}
