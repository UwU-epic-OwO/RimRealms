using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Verse;
using RimWorld;

namespace ColonyLab;

// Loaded by a separate test-only mod so the same instrumentation works without Core.
public sealed class ColonyBenchmark : GameComponent
{
    int frame;
    public ColonyBenchmark(Game game){}
    static string FileAt(string name)=>Path.Combine(GenFilePaths.SaveDataFolderPath,name);
    static void Report(string line)=>File.AppendAllText(FileAt("bench.txt"),line+"\n");
    static string[] Snapshot()=>Find.Maps.SelectMany(m=>m.mapPawns.AllPawnsSpawned)
        .Select(p=>string.Join("|",p.thingIDNumber,p.def.defName,p.Map.uniqueID,p.Faction?.loadID,
            p.Position,p.Downed,p.Dead,p.health.hediffSet.hediffs.Count,
            string.Join(",",p.apparel?.WornApparel.Select(a=>a.thingIDNumber).OrderBy(i=>i).ToArray()??Array.Empty<int>()),
            p.equipment?.Primary?.thingIDNumber,p.inventory?.innerContainer.Count))
        .OrderBy(s=>s,StringComparer.Ordinal).ToArray();
    // Sample the live engine separately from the shutdown log. Reflection
    // keeps the benchmark usable on builds without Waylith diagnostics.
    static void NativeSample(int tick){
        var type=Type.GetType("Waylith.Runtime.NativeAllocationRuntime, Waylith");
        var method=type?.GetMethod("GetDiagnosticsSnapshot",System.Reflection.BindingFlags.Static |
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        var snapshot=method?.Invoke(null,null);
        if(snapshot==null){Report("Native counters unavailable");return;}
        var buckets=(Array)snapshot.GetType().GetProperty("Buckets").GetValue(snapshot);
        foreach(var item in buckets)
            if(item.ToString().Contains("Persistent"))Report($"native tick={tick} {item}");
    }
    public override void GameComponentUpdate(){
        if(!GenCommandLine.CommandLineArgPassed("rrbench") || ++frame!=1)return;
        try{
            var tm=Find.TickManager;
            tm.Pause();
            var before=Snapshot();
            Report($"core={ModsConfig.IsActive("rimdnd.attributes")} mods={LoadedModManager.RunningModsListForReading.Count} maps={Find.Maps.Count} pawns={before.Length} colonists={Find.Maps.Sum(m=>m.mapPawns.FreeColonistsSpawnedCount)} tick={tm.TicksGame}");
            if(GenCommandLine.CommandLineArgPassed("rrverify")){
                var expected=File.ReadAllLines(FileAt("snapshot.txt"));
                Report($"reload expected={expected.Length} lostOrChanged={expected.Except(before).Count()} newOrChanged={before.Except(expected).Count()}");
                File.WriteAllLines(FileAt("after.txt"),before);
            }else{
                File.WriteAllLines(FileAt("entry.txt"),before);
                bool native=GenCommandLine.CommandLineArgPassed("rrnative");
                bool steady=GenCommandLine.CommandLineArgPassed("rrsteady");
                if(steady){
                    // Exclude initial JIT and map setup from comparisons. Verify
                    // that a paused event has not stopped the simulation.
                    int startTick=tm.TicksGame;
                    for(int i=0;i<14400;i++)tm.DoSingleTick();
                    if(tm.TicksGame-startTick!=14400)throw new InvalidOperationException("Benchmark stalled in warmup");
                    Report($"Steady-state start tick={tm.TicksGame} pawns={Snapshot().Length}");
                }
                int count=steady?3000:native?1800:180;
                if(native)NativeSample(tm.TicksGame);
                for(int i=0;i<8;i++){
                    int tick=tm.TicksGame,collections=GC.CollectionCount(0);
                    long start=GC.GetAllocatedBytesForCurrentThread();
                    var sw=Stopwatch.StartNew();
                    for(int j=0;j<count;j++)tm.DoSingleTick();
                    sw.Stop();
                    long bytes=GC.GetAllocatedBytesForCurrentThread()-start;
                    if(steady && tm.TicksGame-tick!=count)throw new InvalidOperationException("Benchmark lost ticks");
                    if(native)NativeSample(tm.TicksGame);
                    Report($"batch={i} ticks={tm.TicksGame-tick} ms={sw.Elapsed.TotalMilliseconds:F2} bytes={bytes} collections={GC.CollectionCount(0)-collections}");
                }
                if(GenCommandLine.CommandLineArgPassed("rrsave")){
                    File.WriteAllLines(FileAt("snapshot.txt"),Snapshot());
                    GameDataSaveLoader.SaveGame("ColonyRoundTrip");
                }
            }
            if(GenCommandLine.CommandLineArgPassed("rrcandidate")){
                Report(string.Join(" ",LoadedModManager.RunningModsListForReading.Select(m=>m.PackageId)));
                if(DefDatabase<HediffDef>.GetNamedSilentFail("RR_PsychicTrauma")==null ||
                    DefDatabase<ThingDef>.GetNamedSilentFail("RimRealms_Structure_tinyHut")?.thingClass.Name!="TinyHut")
                    throw new InvalidOperationException("Missing candidate definitions");
                foreach(var message in Log.Messages.Where(m=>m.type==LogMessageType.Error))
                    Report("Engine error "+message.text);
            }
            Report("Complete");
        }catch(Exception e){Report("Failure "+e);}
        UnityEngine.Application.Quit();
    }
}
