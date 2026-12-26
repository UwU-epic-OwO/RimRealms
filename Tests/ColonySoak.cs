using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class GameProbe
{
    // The game can run simulation ticks before the first rendered update.
    public override void LoadedGame(){
        if(GenCommandLine.CommandLineArgPassed("rrsoak") || GenCommandLine.CommandLineArgPassed("rryears") ||
            GenCommandLine.CommandLineArgPassed("rrraidresume") || GenCommandLine.CommandLineArgPassed("rrgeosave") ||
            GenCommandLine.CommandLineArgPassed("rrmigrate") ||
            GenCommandLine.CommandLineArgPassed("rrsoulauto") || GenCommandLine.CommandLineArgPassed("rrrecruitauto"))Find.TickManager.Pause();
    }
    readonly Stopwatch soakTimer=new();
    int soakStart,soakTicks;
    long soakBytes;
    void Soak(bool reload,Action<bool,string> check,Action<string> log){
        var tm=Find.TickManager;
        if(frames==1)tm.Pause();
        if(soakTicks<0)return;
        if(frames<12)return;
        string root=GenFilePaths.SaveDataFolderPath;
        string marker=Path.Combine(root,"soak-records.txt");
        var map=Find.CurrentMap;
        const int period=30000;
        int duration=GenCommandLine.CommandLineArgPassed("rrextend")?300000:120000;
        string[] Snapshot()=>map.mapPawns.AllPawnsSpawned.Select(p=>p.ThingID+"|"+p.Position+"|"+
            p.GetComp<OriginComp>()?.SoakRecord()).OrderBy(s=>s,StringComparer.Ordinal).ToArray();
        if(frames==12){
            tm.Pause();
            soakStart=tm.TicksGame;
            if(reload){
                var expected=File.ReadAllLines(marker);
                check(soakStart.ToString()==expected[0],$"Checkpoint tick {expected[0]} restored as {soakStart}");
                var actual=Snapshot();
                foreach(var row in actual.Except(expected.Skip(1)).Take(4))log("Changed "+row);
                check(actual.SequenceEqual(expected.Skip(1)),"All spawned pawn IDs, positions, class ranks, scores, XP and fey bonds restored");
                if(!GenCommandLine.CommandLineArgPassed("rrextend")){
                    log("Soak reload complete");
                    soakTicks=-1;
                    UnityEngine.Application.Quit();
                    return;
                }
            }else{
                var team=map.mapPawns.FreeColonistsSpawned.Where(p=>p.Awake()).ToArray();
                var wizard=team[0];
                wizard.jobs.StopAll();
                wizard.stances.SetStance(new Stance_Mobile());
                wizard.GetComp<OriginComp>().SoakWizard(check);
                team[1].GetComp<OriginComp>().SoakCleric();
            }
        }else{
            // The quick-test map has no food supply or player to manage it.
            // Keep the cohort alive without skipping disease, work or sleep ticks.
            foreach(var colonist in map.mapPawns.FreeColonistsSpawned)
                if(colonist.needs?.food is { } food && food.CurLevelPercentage<.4f)food.CurLevelPercentage=.9f;
            int count=Math.Min(300,period-soakTicks%period);
            long before=GC.GetAllocatedBytesForCurrentThread();
            soakTimer.Start();
            for(int i=0;i<count;i++)tm.DoSingleTick();
            soakTimer.Stop();
            soakBytes+=GC.GetAllocatedBytesForCurrentThread()-before;
            soakTicks+=count;
            if(soakTicks%10000<300)log($"Soak progress {soakTicks} ticks, {soakTimer.ElapsedMilliseconds} ms this interval");
        }
        if(soakTicks%period!=0)return;
        if(tm.TicksGame!=soakStart+soakTicks)throw new InvalidOperationException("Unexpected tick advance");
        var fey=map.mapPawns.AllPawnsSpawned.OfType<SummonedPawn>().SingleOrDefault(p=>p.def.defName==SummonedPawn.Briar);
        if(fey==null)throw new InvalidOperationException($"No sustained fey at tick {tm.TicksGame} with {map.mapPawns.FreeColonistsSpawnedCount} colonists");
        if(fey.skills.GetSkill(SkillDefOf.Plants).Level!=12 || !fey.Sustained)throw new InvalidOperationException("Fey skill or bond lost");
        var snapshot=Snapshot();
        File.WriteAllLines(marker,new[]{tm.TicksGame.ToString()}.Concat(snapshot));
        string name=(reload?"Continued":"Soak")+soakTicks;
        GameDataSaveLoader.SaveGame(name);
        long size=new FileInfo(Path.Combine(root,"Saves",name+".rws")).Length;
        long retained=GC.GetTotalMemory(true);
        log($"Soak ticks={soakTicks} retained={retained} save={size} pawns={snapshot.Length} colonists={map.mapPawns.FreeColonistsSpawnedCount} bytesPerTick={soakBytes/period} ms={soakTimer.ElapsedMilliseconds}");
        soakBytes=0;
        soakTimer.Reset();
        if(soakTicks==duration){
            log("Soak complete");
            soakTicks=-1;
            UnityEngine.Application.Quit();
        }
    }
}

public sealed partial class OriginComp
{
    internal void SoakCleric(){BondClass(PathClass.Cleric,7);build.XP=1234;}
    internal void SoakWizard(Action<bool,string> check){
        BondClass(PathClass.Wizard,7);
        build.XP=2345;
        ToggleBond("fey");
        check(BeginSpell("fey",3,Caster) && ReleaseSpell() && fey.Sustained && HeldSlots(3)==1,"Sustained fey ready for soak");
        PaySlot(2);
    }
    internal string SoakRecord()=>build?.Level>0?
        string.Join("|",string.Join(",",Enum.GetValues(typeof(PathClass)).Cast<PathClass>().Select(p=>build.Rank(p))),
            build.XP,string.Join(",",Read().Scores),fey?.ThingID,HeldSlots(3),spells?.Used(2)??0):"-";
}
