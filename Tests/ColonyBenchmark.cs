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
                const int count=180;
                for(int i=0;i<8;i++){
                    int tick=tm.TicksGame,collections=GC.CollectionCount(0);
                    long start=GC.GetAllocatedBytesForCurrentThread();
                    var sw=Stopwatch.StartNew();
                    for(int j=0;j<count;j++)tm.DoSingleTick();
                    sw.Stop();
                    long bytes=GC.GetAllocatedBytesForCurrentThread()-start;
                    Report($"batch={i} ticks={tm.TicksGame-tick} ms={sw.Elapsed.TotalMilliseconds:F2} bytes={bytes} collections={GC.CollectionCount(0)-collections}");
                }
                if(GenCommandLine.CommandLineArgPassed("rrsave")){
                    File.WriteAllLines(FileAt("snapshot.txt"),Snapshot());
                    GameDataSaveLoader.SaveGame("ColonyRoundTrip");
                }
            }
            Report("Complete");
        }catch(Exception e){Report("Failure "+e);}
        UnityEngine.Application.Quit();
    }
}
