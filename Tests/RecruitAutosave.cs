using System;
using System.IO;
using HarmonyLib;
using Verse;

namespace RimDND;

public sealed partial class GameProbe
{
    static string recruitAutoSlot;
    int recruitDueTick;
    bool recruitFinished;
    static void ObserveRecruitSave(string __0){
        if(__0.StartsWith("Autosave-",StringComparison.OrdinalIgnoreCase))recruitAutoSlot=__0;
    }
    void RecruitAutosave(bool reload,Action<bool,string> check,Action<string> log){
        if(recruitFinished || frames<12)return;
        var tm=Find.TickManager;
        bool rebuilt=GenCommandLine.CommandLineArgPassed("rrrebuilt");
        string root=GenFilePaths.SaveDataFolderPath;
        string witness=Path.Combine(root,"recruitAutoTick.txt");
        if(frames==12){
            tm.Pause();
            if(reload)check(tm.TicksGame.ToString()==File.ReadAllText(witness),
                "Recruit autosave tick restored at "+tm.TicksGame);
            OriginComp.CheckRecruitSave(reload,rebuilt,check,scheduled:true);
            if(!rebuilt){
                // Move only the autosaver's elapsed counter. The real tick manager
                // reaches the deadline, queues the save and rotates the slot.
                var scheduler=Find.Autosaver;
                int interval=(int)AccessTools.Property(scheduler.GetType(),"AutosaveIntervalTicks").GetValue(scheduler);
                const int remaining=24;
                if(interval<=remaining || Prefs.AutosavesCount<2)throw new Exception("Enable rotating autosaves");
                new Harmony("rimrealms.tests.recruitauto").Patch(
                    AccessTools.Method(typeof(GameDataSaveLoader),"SaveGame",new[]{typeof(string)}),
                    postfix:new HarmonyMethod(typeof(GameProbe),nameof(ObserveRecruitSave)));
                AccessTools.Field(scheduler.GetType(),"ticksSinceSave").SetValue(scheduler,interval-remaining);
                recruitDueTick=tm.TicksGame+remaining;
                for(int i=0;i<remaining;i++)tm.DoSingleTick();
                check(LongEventHandler.AnyEventNowOrWaiting,"Autosave queued by normal simulation ticks");
                return;
            }
        }
        if(LongEventHandler.AnyEventNowOrWaiting)return;
        if(!rebuilt){
            check(recruitAutoSlot!=null && tm.TicksGame==recruitDueTick,"Recruit checkpoint written in "+recruitAutoSlot);
            var source=Path.Combine(root,"Saves",recruitAutoSlot+".rws");
            File.Copy(source,Path.Combine(root,"Saves",reload?"RecruitAutoB.rws":"RecruitAutoA.rws"),true);
            File.WriteAllText(witness,recruitDueTick.ToString());
        }
        recruitFinished=true;
        log("Recruit autosave complete");
        UnityEngine.Application.Quit();
    }
}
