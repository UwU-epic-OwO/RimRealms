using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    // Disposable paused game only. This microbenchmark advances the clock for
    // periodic effects but runs neither vanilla pawn ticks nor the storyteller.
    internal void ProbeGeometryPerformance(Action<bool,string> check,Action<string> log){
        const int count=20,seed=51937,batches=5,ticks=3000,previews=500;
        var map=Caster.Map;
        var center=Caster.Position;
        var clock=Find.TickManager;
        int initial=clock.TicksGame;
        var party=new OriginComp[count];
        var paths=(C[])Enum.GetValues(typeof(C));
        var cells=GenRadial.RadialCellsAround(center,30,false).Where(c=>c.InBounds(map) && !c.Fogged(map) &&
            c.Standable(map) && c.GetFirstPawn(map)==null && !c.ContainsStaticFire(map)).Take(count).ToArray();
        check(cells.Length==count,"Twenty idle colonist positions available");
        log($"Component microbenchmark seed={seed} initial={initial} count={count} batches={batches} ticks={ticks} previews={previews}");

        // Every batch includes full 24-, 30-, 60-, 120- and 250-tick cycles.
        // DebugSetTicksGame is a scalar write. Both cohorts pay the same loop cost.
        void TickBatch(){
            int start=clock.TicksGame;
            for(int t=1;t<=ticks;t++){
                clock.DebugSetTicksGame(start+t);
                for(int i=0;i<count;i++)party[i].CompTickInterval(1);
            }
        }
        static List<IntVec3> LegacyDisc(Map m,IntVec3 at)=>
            GenRadial.RadialCellsAround(at,7,true).Where(c=>c.InBounds(m) && !c.Fogged(m) &&
                (c==at || GenSight.LineOfSight(at,c,m,true))).ToList();
        int touched=0;
        void Legacy(){
            touched=0;
            for(int i=0;i<previews;i++)touched+=LegacyDisc(map,center).Count;
        }
        void Pooled(){
            touched=0;
            for(int i=0;i<previews;i++){
                using var preview=SpellGeometry.Preview();
                touched+=SpellGeometry.Disc(map,center,7,buffer:preview.Cells).Count;
            }
        }
        long Measure(string name,int operations,Action batch){
            var times=new double[batches];
            var bytes=new long[batches];
            batch(); // warm up once, including any first-use allocations
            for(int n=0;n<batches;n++){
                int collections=GC.CollectionCount(0);
                long before=GC.GetAllocatedBytesForCurrentThread();
                long start=Stopwatch.GetTimestamp();
                batch();
                long duration=Stopwatch.GetTimestamp()-start;
                bytes[n]=GC.GetAllocatedBytesForCurrentThread()-before;
                times[n]=duration*1e9/Stopwatch.Frequency/operations;
                log($"{name} batch={n+1} calls={operations} ns/call={times[n]:F1} bytes={bytes[n]} gen0={GC.CollectionCount(0)-collections}");
            }
            Array.Sort(times);
            Array.Sort(bytes);
            log($"{name} measured={operations*batches} median_ns/call={times[batches/2]:F1} median_bytes/call={bytes[batches/2]/(double)operations:F3}");
            return bytes[batches/2];
        }
        Rand.PushState(seed);
        try{
            for(int i=0;i<count;i++){
                var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                    tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,
                    mustBeCapableOfViolence:true,fixedBiologicalAge:25));
                GenSpawn.Spawn(p,cells[i],map);
                party[i]=p.GetComp<OriginComp>();
                p.health.Reset();
                p.drafter.Drafted=false;
            }
            bool Idle(OriginComp c)=>c.Caster.Spawned && !c.Caster.Downed && !c.Caster.Drafted &&
                !c.Caster.InMentalState && !c.CastingSpell && c.Caster.Awake();
            check(party.All(c=>Idle(c) && !c.HasClassLevels),"Same cohort starts unclassed and undrafted");
            Measure("idle-plain",ticks*count,TickBatch);
            check(party.All(c=>Idle(c) && !c.HasClassLevels),"Plain cohort stayed idle");
            for(int i=0;i<count;i++){
                var c=party[i];
                var path=paths[i%paths.Length];
                var scores=c.GeneratedScores();
                c.build=AdventurerDraft(path,20,path is C.Ranger or C.Rogue,scores?.Scores)
                    ??throw new InvalidOperationException("Missing build for "+path);
                if(scores!=null)c.ApplySpent(scores);
                c.Invalidate();
                c.ResetPreparation();
            }
            check(party.All(c=>Idle(c) && c.Active && c.build.Level==20) &&
                paths.All(path=>party.Any(c=>c.build.Rank(path)==20)),$"{count} level 20 colonists across all {paths.Length} classes");
            Measure("idle-classed",ticks*count,TickBatch);
            check(party.All(Idle) && clock.TicksGame-initial==2*(batches+1)*ticks,"Classed cohort stayed idle through every interval");
            var expected=LegacyDisc(map,center);
            using(var preview=SpellGeometry.Preview())
                check(expected.Count>0 && expected.SequenceEqual(SpellGeometry.Disc(map,center,7,buffer:preview.Cells)),
                    $"Geometry-only preview parity for {expected.Count} exposed cells, excluding drawing");
            long old=Measure("disc-linq",previews,Legacy);
            check(touched==previews*expected.Count,"Legacy preview count stable");
            long pooled=Measure("disc-pooled",previews,Pooled);
            check(touched==previews*expected.Count && pooled<old,"Pooled previews retained coverage and reduced allocations");
        }finally{
            clock.DebugSetTicksGame(initial);
            Rand.PopState();
            foreach(var c in party)if(c?.Caster is Pawn p && !p.Destroyed)p.Destroy();
        }
    }
}
