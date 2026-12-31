using System;
using System.IO;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

[StaticConstructorOnStartup]
internal static class ProbeStartup
{
    static ProbeStartup()
    {
        if(GenCommandLine.CommandLineArgPassed("rrfinish") && GenCommandLine.CommandLineArgPassed("rimdndreload"))
            LongEventHandler.QueueLongEvent(()=>GameDataSaveLoader.LoadGame("FinishCheck"),"LoadingLongEvent",false,null);
        if(GenCommandLine.CommandLineArgPassed("rrmoduleload") && GenCommandLine.CommandLineArgPassed("rimdndreload"))
            LongEventHandler.QueueLongEvent(()=>GameDataSaveLoader.LoadGame(
                GenCommandLine.CommandLineArgPassed("rrart")?"SpellArtCheck":
                GenCommandLine.CommandLineArgPassed("rrfight")?"RideCheck":
                GenCommandLine.CommandLineArgPassed("rrjournal")?"JournalCheck":"HeritageCheck"),"LoadingLongEvent",false,null);
        if(GenCommandLine.CommandLineArgPassed("rrlanding"))
            LongEventHandler.QueueLongEvent(LandingChecks.Start,"GeneratingWorld",false,null);
        if (!GenCommandLine.CommandLineArgPassed("rimdndprobe")) return;
        File.AppendAllText(Path.Combine(GenFilePaths.SaveDataFolderPath,"probe.txt"),
            $"Defs loaded. {Registry.Stats.Count} stat parts, tab registered = {ThingDefOf.Human.inspectorTabsResolved.Any(t=>t is AttributeTab)}\n");
    }
}

// Build.ps1 -Smoke only. Run in an isolated profile with a disposable colony.
public sealed partial class GameProbe : GameComponent
{
    int frames;
    System.Collections.Generic.IEnumerator<bool> mageTrial;
    OriginComp expedition;
    bool journey;
    IntVec3 journeyStart;
    AttributeTab sheet;
    void Capture()
    {
        int frame = ++frames;
        if (frame == 15)
        {
            Find.TickManager.Pause();
            RimDndMod.Settings.theme=SheetTheme.Moonrise;
            var p = Find.CurrentMap.mapPawns.FreeColonists.OrderByDescending(x =>
                x.skills.skills.Count(s=>!s.TotallyDisabled)).First();
            Find.Selector.Select(p);
            sheet = (AttributeTab)InspectPaneUtility.OpenTab(typeof(AttributeTab));
        }
        if (frame == 36 || frame == 56 || frame == 76)
        {
            if(frame==56) RimDndMod.Settings.theme=SheetTheme.Ember;
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            typeof(AttributeTab).GetField("page",flags).SetValue(sheet,frame==36 ? 1 : frame==56 ? 2 : 0);
            if (frame==76) typeof(AttributeTab).GetField("index",flags).SetValue(sheet,1);
        }
        if(frame==95)
        {
            RimDndMod.Settings.theme=SheetTheme.Classic;
        }
        if(frame==115)
        {
            RimDndMod.Settings.theme=SheetTheme.Moonrise;
            var animal=Find.CurrentMap.mapPawns.AllPawnsSpawned.FirstOrDefault(p=>p.RaceProps.Animal);
            if(animal!=null)
            {
                Find.Selector.ClearSelection();
                Find.Selector.Select(animal);
                sheet=(AttributeTab)InspectPaneUtility.OpenTab(typeof(AttributeTab));
                typeof(AttributeTab).GetField("page",System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Instance).SetValue(sheet,1);
            }
        }
        if(frame==130 && Find.Selector.SingleSelectedThing is Pawn animalPawn && animalPawn.RaceProps.Animal)
            typeof(AttributeTab).GetField("page",System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance).SetValue(sheet,1);
        if(frame==139 && Find.Selector.SingleSelectedThing is Pawn selected && selected.RaceProps.Animal){
            RimDndMod.Settings.normalizeAnimals=true;
            typeof(AttributeTab).GetField("page",System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance).SetValue(sheet,0);
        }
        string name = frame switch { 30=>"Strength",50=>"Origins",70=>"AllEffects",90=>"Dexterity",
            110=>"Classic",148=>"AnimalCurve",135 when Find.Selector.SingleSelectedThing is Pawn p && p.RaceProps.Animal=>"Animal",_=>null };
        if(name!=null) UnityEngine.ScreenCapture.CaptureScreenshot(Path.Combine(GenFilePaths.SaveDataFolderPath,name+".png"));
        if(frame==155){
            ((MainTabWindow_Inspect)MainButtonDefOf.Inspect.TabWindow).CloseOpenTab();
            Find.Selector.ClearSelection();
            var pawns=Find.CurrentMap.mapPawns.FreeColonistsSpawned.ToArray();
            var center=GenRadial.RadialCellsAround(pawns[0].Position,45,false)
                .First(cell=>new[]{-4,0,4}.All(dx=>{
                    var pos=cell+new IntVec3(dx,0,0);
                    return pos.InBounds(Find.CurrentMap) && pos.Standable(Find.CurrentMap) && !pos.Fogged(Find.CurrentMap) &&
                        !pos.GetThingList(Find.CurrentMap).Any() && pos.DistanceTo(pawns[0].Position)>13;
                }));
            pawns[0].GetComp<OriginComp>().ShowStatusSamples();
            for(int i=0;i<Math.Min(3,pawns.Length);i++){
                pawns[i].Position=center+new IntVec3(i*4-4,0,0);
                pawns[i].Notify_Teleported();
                pawns[i].Rotation=Rot4.South;
            }
            Find.CameraDriver.SetRootPosAndSize(center.ToVector3Shifted(),9f);
            Find.TickManager.CurTimeSpeed=TimeSpeed.Normal;
        }
        if(frame==205)UnityEngine.ScreenCapture.CaptureScreenshot(Path.Combine(GenFilePaths.SaveDataFolderPath,"Magic.png"));
        if(frame==213)UnityEngine.Application.Quit();
    }
    public GameProbe(Game game) {}
    ClassWindow planner;
    SpendPoints allocation;
    Action restorePreview;
    Pawn subject;
    Pawn spellTarget;
    float initialHealth;
    int startTick;
    bool fired,impactShot,gunFired,woven;
    int endDemo;
    void ClassTest()
    {
        string dir=GenFilePaths.SaveDataFolderPath;
        void Report(string s)=>File.AppendAllText(Path.Combine(dir,"classes.txt"),s+"\n");
        void Check(bool ok,string name){if(!ok) throw new Exception(name);Report("OK "+name);}
        void Shot(string name)=>UnityEngine.ScreenCapture.CaptureScreenshot(Path.Combine(dir,name+".png"));
        bool reload=GenCommandLine.CommandLineArgPassed("rimdndreload");
        if(GenCommandLine.CommandLineArgPassed("rrcult")){
            if(++frames==15){
                try{OriginComp.CultRaidChecks(Report);}
                catch(Exception e){Report("CULTIST RAID FAIL "+e);}
                UnityEngine.Application.Quit();
            }
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrspellorder")){
            Find.TickManager.Pause();
            try{
                if(++frames==14)OriginComp.ProbeSpellOrder(reload,Check,Report);
                if(!reload && GenCommandLine.CommandLineArgPassed("rrspelllines")){
                    if(frames>=14)OriginComp.ProbeSpellLines(frames,Shot);
                    if(frames==91){Report("Spell lines PASS");UnityEngine.Application.Quit();}
                    return;
                }
                if(frames==23)Shot("SpellOrder");
                if(!reload && frames==26)OriginComp.ProbeSecondOrder(Check);
                if(!reload && frames==32)Shot("TargetEnemy");
                if(!reload && frames==35)OriginComp.ProbeFreeOrder(Check);
                if(frames==39){Report("Spell order PASS");UnityEngine.Application.Quit();}
            }catch(Exception e){Report("SPELL ORDER FAIL "+e);UnityEngine.Application.Quit();}
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrformwork")){
            Find.TickManager.Pause();
            if(++frames==15){
                try{OriginComp.ProbeFormWork(reload,Check);Report("Form work PASS");}
                catch(Exception e){Report("FORM WORK FAIL "+e);}
            }
            if(frames==24)UnityEngine.Application.Quit();
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrcontracts")){
            try{ContractFrame(++frames,reload,Check,Report,Shot);}
            catch(Exception e){Report("CONTRACT FAIL "+e);UnityEngine.Application.Quit();}
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrguild")){
            if(++frames==10){
                Find.TickManager.Pause();
                try{GuildChecks(Check,Report);}catch(Exception e){Report("GUILD FAIL "+e);}
            }
            bool boardTest=GenCommandLine.CommandLineArgPassed("board") || GenCommandLine.CommandLineArgPassed("rrchinese");
            if(boardTest){
                var g=GuildLedger.CurrentLedger;
                var lang=LanguageDatabase.activeLanguage.folderName;
                var board=Find.WindowStack.WindowOfType<GuildBoard>();
                if(frames==24)Shot("Guild"+g.stage+lang);
                if(frames==27 && board!=null){g.portalMode=true;board.Switch(1);}
                if(frames==31)Shot("GuildMaps"+lang);
                if(frames==34 && board!=null){g.portalMode=false;board.Switch(2);}
                if(frames==38)Shot("GuildRelations"+lang);
                if(frames==41 && board!=null)board.Switch(3);
                if(frames==46)Shot("GuildItems"+lang);
                if(frames==47 && board!=null)board.Tools();
                if(frames==49)Shot("GuildTools"+lang);
                if(frames==50 && board!=null)board.Runes();
                if(frames==52)Shot("GuildRunes"+lang);
                if(frames==53 && board!=null){board.Switch(0);board.style=GuildStyle.Simple;}
                if(frames==54)Shot("GuildSimple"+lang);
                if(frames==57 && board!=null)board.style=GuildStyle.Vanilla;
                if(frames==62)Shot("GuildVanilla"+lang);
                if(frames==65 && board!=null && g.stage==GuildStage.Offered && g.Accept())board.ShowQuest(g.quest);
                if(frames==75 && g.quest!=null)Shot("GuildNative"+lang);
            }
            if(frames==(boardTest?80:32))UnityEngine.Application.Quit();
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrsubclasses")){
            try{SubclassFrame(Check,Report,Shot);}
            catch(Exception e){Report("SUBCLASS PREVIEW FAIL "+e);UnityEngine.Application.Quit();}
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrtrainingpreview")){
            try{TrainingPreviewFrame(Check,Report,Shot);}
            catch(Exception e){Report("TRAINING PREVIEW FAIL "+e);UnityEngine.Application.Quit();}
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrreview")){
            try{ReviewFrame(dir,Check,Report,Shot);}
            catch(Exception e){reviewTimes?.Dispose();Report("REVIEW FAIL "+e);UnityEngine.Application.Quit();}
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrmigrate")){
            Find.TickManager.Pause();
            if(++frames==12){
                try{
                    OriginComp.CheckLegacyMigration(reload,Check);
                    if(!reload)GameDataSaveLoader.SaveGame("Migration050");
                    Report("Migration "+(reload?"reload":"save")+" complete");
                }catch(Exception e){Report("MIGRATION FAIL "+e);}
            }
            if(frames==30)UnityEngine.Application.Quit();
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrstatus") || GenCommandLine.CommandLineArgPassed("rrduel")){
            try{StatusFrame(Check,Report,Shot);}catch(Exception e){Report("STATUS FAIL "+e);UnityEngine.Application.Quit();}
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrsheets")){
            Find.TickManager.Pause();
            try{
                ++frames;
                var pawn=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p.drafter!=null && !p.Downed);
                var c=pawn.GetComp<OriginComp>();
                if(frames>=10)foreach(var w in Find.WindowStack.Windows.Where(w=>w.layer==WindowLayer.Dialog && w.GetType().Name.Contains("Faction")).ToArray())w.Close(false);
                if(GenCommandLine.CommandLineArgPassed("rrplans")){PlanFrame(c,Check,Report,Shot);return;}
                if(frames==15)c.ProbeSupportSheet(Check,Report);
                if(frames==25)Shot("Vanilla");
                if(frames==30)InspectPaneUtility.OpenTab(typeof(ITab_Pawn_Health));
                if(frames==40)Shot("Health");
                if(GenCommandLine.CommandLineArgPassed("rrhealthlayout") && frames>40){
                    HealthLayoutFrame(pawn,Check,Report,Shot);
                    return;
                }
                if(frames==45){c.themeOverride=(int)SheetTheme.Glacier;CharacterSheet.Open(pawn,SheetPage.Scores);}
                if(frames==55)Shot("Glacier");
                if(frames==60)CharacterSheet.Open(pawn,SheetPage.Effects);
                if(frames==70)Shot("Effects");
                if(frames==77){Report("Sheet checks complete");UnityEngine.Application.Quit();}
            }catch(Exception e){Report("SHEETS FAIL "+e);UnityEngine.Application.Quit();}
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrsupport") || GenCommandLine.CommandLineArgPassed("rrcooldowns") ||
            GenCommandLine.CommandLineArgPassed("rrpsychic") || GenCommandLine.CommandLineArgPassed("rrhut")){
            Find.TickManager.Pause();
            if(GenCommandLine.CommandLineArgPassed("rrhut") && reload){
                if(frames==1){
                    var bed=Find.CurrentMap.listerThings.AllThings.OfType<TinyHut>().Single();
                    Find.CameraDriver.SetRootPosAndSize(bed.DrawPos,6f);
                }
                if(frames==12)Shot("Shelter");
            }
            if(++frames==18){
                var worker=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p.drafter!=null && !p.Downed && p.Awake() && !p.InMentalState && !p.WorkTagIsDisabled(WorkTags.Violent)).GetComp<OriginComp>();
                void Run(Action<Action<bool,string>> test){
                    try{test(Check);Report(test.Method.Name+" complete");}
                    catch(Exception e){Report(test.Method.Name+" FAIL "+e);}
                }
                if(GenCommandLine.CommandLineArgPassed("rrautovoice"))Run(worker.ProbeRifleVoice);
                else if(GenCommandLine.CommandLineArgPassed("rrpriority"))Run(worker.ProbePriority);
                else if(GenCommandLine.CommandLineArgPassed("rrhut"))Run(worker.ProbeTinyHut);
                else if(GenCommandLine.CommandLineArgPassed("rrpsychic")){
                    Run(worker.ProbePsychic);
                    if(GenCommandLine.CommandLineArgPassed("rrcandidate")){
                        Run(worker.ProbeStructures);
                        Run(worker.ProbeTrainingDummy);
                    }
                }
                else if(GenCommandLine.CommandLineArgPassed("rrsupport")){
                    Run(worker.ProbeBuildPlans);
                    Run(worker.ProbeTrainingDummy);
                    Run(worker.ProbeServantSleep);
                }else{
                    Run(worker.ProbeAutoSpells);
                    Run(worker.ProbePact);
                    Run(worker.ProbeWeave);
                }
                foreach(var message in Log.Messages.Where(m=>m.type==LogMessageType.Error))
                    Report("Engine error "+message.text);
                UnityEngine.Application.Quit();
            }
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrworkxp")){
            Find.TickManager.Pause();
            if(++frames==15){
                try{
                    var worker=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First().GetComp<OriginComp>();
                    worker.ProbeCombat(Check);
                    Report("Work and combat XP complete");
                }catch(Exception e){Report("XP FAIL "+e);}
                UnityEngine.Application.Quit();
            }
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrfocuspair")){
            Find.TickManager.Pause();
            if(++frames==15){
                try{
                    OriginComp.CheckFocusTransfer(reload,Check);
                    Report("Focus pair "+(reload?"reload":"save")+" complete");
                }catch(Exception e){Report("FOCUS FAIL "+e);}
            }
            if(frames==34)UnityEngine.Application.Quit();
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrmeteors")){
            Find.TickManager.Pause();
            if(++frames==15){
                try{
                    Find.CurrentMap.GetComponent<MeteorFlights>().ProbeFlight(reload,Check);
                    if(!reload)GameDataSaveLoader.SaveGame("InFlight");
                    Report("Meteor "+(reload?"reload":"save")+" complete");
                }catch(Exception e){Report("METEOR FAIL "+e);}
            }
            if(frames==33)UnityEngine.Application.Quit();
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrmartialav")){
            try{MartialFrames(Check,Report,Shot);}catch(Exception e){Report("MOTION FAIL "+e);UnityEngine.Application.Quit();}
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrgeoperf")){
            if(++frames==1)Find.TickManager.Pause();
            if(frames==12){
                try{
                    Find.CurrentMap.mapPawns.FreeColonistsSpawned.First().GetComp<OriginComp>().ProbeGeometryPerformance(Check,Report);
                    Report("Geometry performance complete");
                }catch(Exception ex){Report("Performance FAIL "+ex);}
            }
            if(frames==30)UnityEngine.Application.Quit();
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrgeosave")){
            if(++frames==1)Find.TickManager.Pause();
            if(frames==12){
                try{
                    var caster=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>reload?
                        p.GetComp<OriginComp>()?.CastingSpell==true:p.Awake() && !p.WorkTagIsDisabled(WorkTags.Violent));
                    caster.GetComp<OriginComp>().GeometryPersistence(reload,Check);
                    if(!reload)GameDataSaveLoader.SaveGame("GeoCheck");
                    Report("Area persistence complete");
                }catch(Exception ex){Report("Persistence FAIL "+ex);}
            }
            if(frames==30)UnityEngine.Application.Quit();
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrpilot") || GenCommandLine.CommandLineArgPassed("rrgeometry") || GenCommandLine.CommandLineArgPassed("rrfields")){
            try{PilotFrame(Check,Report,Shot);}catch(Exception e){Report("PILOT FAIL "+e);UnityEngine.Application.Quit();}
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrbodyold") || GenCommandLine.CommandLineArgPassed("rrbody") || GenCommandLine.CommandLineArgPassed("rrbodyreload")){
            frames++;
            if(frames==12){
                Find.TickManager.Pause();
                try{
                    bool bodyReload=GenCommandLine.CommandLineArgPassed("rrbodyreload");
                    var people=Find.CurrentMap.mapPawns.FreeColonistsSpawned;
                    if(GenCommandLine.CommandLineArgPassed("rrbodyold")){
                        var hero=people.First(p=>p.GetComp<OriginComp>().Wizard==16);
                        hero.GetComp<OriginComp>().ProbeOldBody(Check);
                    }else{
                        var pawn=people.OrderBy(p=>p.thingIDNumber).First();
                        pawn.GetComp<OriginComp>().ProbeBody(Check,bodyReload);
                        if(!bodyReload)GameDataSaveLoader.SaveGame("BodyCheck");
                    }
                    Report("Body complete");
                }catch(Exception e){Report("BODY FAIL "+e);}
            }
            if(frames==30)UnityEngine.Application.Quit();
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrfixes")){
            frames++;
            if(frames==12){
                Find.TickManager.Pause();
                try{
                    var c = Find.CurrentMap.mapPawns.FreeColonistsSpawned.First().GetComp<OriginComp>();
                    c.ProbeDuplicateAuto(Check);
                    c.ProbeTargetingRules(Check);
                    c.ProbeGroundTargetingAndIgnition(Check);
                    c.ProbeSurgeFix(Check);
                    c.ProbePassages(Check);
                    Report("Polish fixes complete");
                }catch(Exception e){Report("POLISH FAIL "+e);}
            }
            if(frames==30)UnityEngine.Application.Quit();
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrbalance")){
            frames++;
            if(frames==12){
                Find.TickManager.Pause();
                try{
                    var balance=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First().GetComp<OriginComp>();
                    balance.ProbeBalance(Check);
                    Report("Balance complete");
                }catch(Exception e){Report("BALANCE FAIL "+e);}
            }
            if(GenCommandLine.CommandLineArgPassed("rrvit")){
                if(frames>=10)foreach(var window in Find.WindowStack.Windows.Where(w=>w.layer==WindowLayer.Dialog && w.GetType().Name.Contains("Faction")).ToArray())window.Close(false);
                if(frames==15)Find.CurrentMap.mapPawns.FreeColonistsSpawned.First().GetComp<OriginComp>().ProbeVitalitySheet();
                if(frames==25)Shot("Vitality");
                if(frames==29){
                    var viewer=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First();
                    CharacterSheet.Open(viewer,SheetPage.Book);
                    CharacterSheet.ShowConjuration(viewer);
                }
                if(frames==38)Shot("Book");
                if(frames==45)UnityEngine.Application.Quit();
            }else if(frames==30)UnityEngine.Application.Quit();
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrumd")){
            frames++;
            if(frames==12){
                Find.TickManager.Pause();
                try{
                    var c=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First().GetComp<OriginComp>();
                    c.ProbeWeaponOwnership(Check);
                    c.ProbeRogueFinish(Check);
                    Report("UMD weapons complete");
                }catch(Exception e){Report("UMD FAIL "+e);}
            }
            if(frames==30)UnityEngine.Application.Quit();
            return;
        }
        try
        {
            frames++;
            if(GenCommandLine.CommandLineArgPassed("rrfinishmount")){
                Find.TickManager.Pause();
                if(frames==12)Find.CurrentMap.mapPawns.FreeColonistsSpawned.First().GetComp<OriginComp>().FinishMount(Check);
                if(frames==30){Report("Finish complete");UnityEngine.Application.Quit();}
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrfinish")){
                Find.TickManager.Pause();
                if(frames==12){
                    var group=Find.CurrentMap.mapPawns.FreeColonistsSpawned.OrderBy(p=>p.thingIDNumber).ToArray();
                    bool last=GenCommandLine.CommandLineArgPassed("rrlast");
                    group[0].GetComp<OriginComp>().FinishProbe(group[1].GetComp<OriginComp>(),group[2].GetComp<OriginComp>(),reload,last,Check);
                    if(!last)GameDataSaveLoader.SaveGame("FinishCheck");
                }
                if(frames==35){Report("Finish complete");UnityEngine.Application.Quit();}
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrspellinterface")){
                Find.TickManager.Pause();
                if(frames==18)Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p.drafter!=null && !p.Downed)
                    .GetComp<OriginComp>().ProbeSpellInterface(Check);
                if(frames==25){Report("Spell interface checks complete");UnityEngine.Application.Quit();}
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrart")){SpellArtChecks(Check,Report,Shot);return;}
            if(GenCommandLine.CommandLineArgPassed("rrsoulauto")){SoulAutosave(reload,Check,Report);return;}
            if(GenCommandLine.CommandLineArgPassed("rrrecruitauto")){RecruitAutosave(reload,Check,Report);return;}
            if(GenCommandLine.CommandLineArgPassed("rrrecruitpersist")){
                RecruitPersistence(reload,Check,Report);
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrcefollow")){
                if(frames==1)Find.TickManager.Pause();
                if(frames==12)Find.CurrentMap.mapPawns.FreeColonistsSpawned.First().GetComp<OriginComp>().CEFollowChecks(Check,Report);
                if(frames==28){Report("CE follow-up complete");UnityEngine.Application.Quit();}
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrcefight")){
                if(frames==1)Find.TickManager.Pause();
                if(frames==12)Find.CurrentMap.mapPawns.FreeColonistsSpawned.First().GetComp<OriginComp>().CEFirefight(Check,Report);
                if(frames==28){Report("CE firefight complete");UnityEngine.Application.Quit();}
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rryears")){Years(reload,Check,Report);return;}
            if(GenCommandLine.CommandLineArgPassed("rrsoak")){
                Soak(reload,Check,Report);
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrtravelpersist")){
                TravelPersistence(reload,Check,Report);
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrsoulpersist") || GenCommandLine.CommandLineArgPassed("rrraidperf")){
                if(frames==1)Find.TickManager.Pause();
                if(frames==12){
                    var c=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p.Awake() && !p.WorkTagIsDisabled(WorkTags.Violent)).GetComp<OriginComp>();
                    if(GenCommandLine.CommandLineArgPassed("rrraidperf"))c.RaidPerfChecks(Check,Report);
                    else{
                        c.SoulPersistence(reload,Check,Report);
                        if(!reload)GameDataSaveLoader.SaveGame("SoulCheck");
                    }
                }
                if(frames==28){
                    Report(GenCommandLine.CommandLineArgPassed("rrraidperf")?"Raid performance complete":"Soul persistence complete");
                    UnityEngine.Application.Quit();
                }
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrclock")){
                if(frames==12){
                    Find.TickManager.Pause();
                    var map=Find.CurrentMap;
                    var p=map.mapPawns.FreeColonistsSpawned.First();
                    var other=map.mapPawns.FreeColonistsSpawned.First(x=>x!=p);
                    var clock=map.GetComponent<StillTime>();
                    var marker=Path.Combine(dir,"clock.txt");
                    if(!reload){
                        Check(!ClockHooks.Installed,"No ticking filter installed before first use");
                        clock.Start(p);
                        Check(ClockHooks.Installed && clock.Frozen(other) && !clock.Frozen(p),"Time Stop installs the filter");
                        var shot=(Projectile)GenSpawn.Spawn(ThingDef.Named("Bullet_ChargeRifle"),p.Position,map);
                        var aim=GenRadial.RadialCellsAround(p.Position,12,false).First(c=>c.InBounds(map) && !c.InHorDistOf(p.Position,9));
                        shot.Launch(p,p.DrawPos,aim,aim,ProjectileHitFlags.None,false,null,null);
                        var pausedAt=shot.ExactPosition;
                        for(int n=0;n<12;n++)shot.DoTick();
                        Check(shot.Spawned && shot.ExactPosition==pausedAt,"Time Stop holds live charge rounds");
                        clock.Interrupt(p);
                        shot.DoTick();
                        Check(shot.Spawned && shot.ExactPosition!=pausedAt,"Interrupt releases the same round");
                        if(shot.Spawned)shot.Destroy();
                        clock.Seal(other,GenTicks.TicksGame+600);
                        File.WriteAllText(marker,other.ThingID);
                    }else{
                        other=map.mapPawns.AllPawnsSpawned.Single(x=>x.ThingID==File.ReadAllText(marker));
                        Check(ClockHooks.Installed,"Reload restores ticking filter");
                    }
                    var age=other.ageTracker.AgeBiologicalTicks;
                    for(int n=0;n<16;n++)other.DoTick();
                    Check(age==other.ageTracker.AgeBiologicalTicks,"Sealed pawn does not age on actual ticks");
                    if(reload){
                        clock.Free(other);
                        for(int n=0;n<16;n++)other.DoTick();
                        Check(age<other.ageTracker.AgeBiologicalTicks,"Released pawn resumes ticking");
                    }else GameDataSaveLoader.SaveGame("ClockCheck");
                }
                if(frames==24){Report("Clock complete");UnityEngine.Application.Quit();}
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rradventure")){
                AdventureProbe(frames,Check,Report);
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrappearance") || GenCommandLine.CommandLineArgPassed("rrce") || GenCommandLine.CommandLineArgPassed("rrformpowers")){
                if(frames==14){
                    Find.TickManager.Pause();
                    if(GenCommandLine.CommandLineArgPassed("rrcefixture"))GameDataSaveLoader.SaveGame("CEReady");
                    var test=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p.Awake() && p.def==ThingDefOf.Human && !p.WorkTagIsDisabled(WorkTags.Violent)).GetComp<OriginComp>();
                    if(GenCommandLine.CommandLineArgPassed("rrappearance")){
                        test.AppearanceChecks(Check,Report);
                        test.ProbeMeleeAppearance(Check);
                        test.ProbeFormCandidates(Check);
                    }
                    if(GenCommandLine.CommandLineArgPassed("rrformpowers"))test.ProbeFormPowers(Check);
                    if(GenCommandLine.CommandLineArgPassed("rrce")){
                        test.CombatExtendedChecks(Check,Report);
                        test.CriticalChecks(Check,Report);
                        test.ExtendedArmorChecks(Check,Report);
                    }
                }
                if(frames==36){Report("Compatibility complete");UnityEngine.Application.Quit();}
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrpersist")){OriginComp.PersistenceChecks(frames,Check,Report);return;}
            if(frames==1 && GenCommandLine.CommandLineArgPassed("rrframeworks"))FrameworkChecks.Verify(Check,Report);
            if(GenCommandLine.CommandLineArgPassed("rrflight")){
                if(frames>=10)
                    foreach(var window in Find.WindowStack.Windows.Where(w=>w.layer==WindowLayer.Dialog && w.GetType().Name.Contains("Faction")).ToArray())window.Close(false);
                if(frames==14){
                    Find.TickManager.Pause();
                    var dragon=Find.CurrentMap.mapPawns.AllPawnsSpawned.Single(p=>p.def.defName==SkywyrmComp.Frost && p.ageTracker.Adult);
                    var ice=dragon.GetComp<SkywyrmComp>();
                    var rider=DragonRiding.Rider(dragon);
                    Check(rider!=null && DragonRiding.Mount(rider)==ice,"Frost knight paired");
                    if(!reload){
                        Check(rider.GetGizmos().OfType<Command_Action>().Count(g=>g.defaultLabel=="Soar")==1,"Rider has one soar command");
                        var goal=GenRadial.RadialCellsAround(dragon.Position,15,false).Reverse().First(c=>
                            DragonBody.Landing(dragon,c) && !c.IsForbidden(rider) && !c.IsForbidden(dragon));
                        Check(ice.Fly(goal,rider),"Soar from saddle");
                        for(int i=0;i<19;i++)Find.TickManager.DoSingleTick();
                        Check(rider.jobs.curDriver is MountedFlight && dragon.Position==rider.Position,"Save during flight");
                    }else{
                        Check(rider.jobs.curDriver is MountedFlight,"Restored soaring job");
                        var goal=rider.CurJob.targetA.Cell;
                        for(int i=0;i<42;i++)Find.TickManager.DoSingleTick();
                        Report($"Landing {goal} now {rider.Position}, {dragon.Position}");
                        Check(DragonRiding.Mount(rider)==ice && dragon.Position==goal && rider.Position==goal &&
                            ice.FlightBlock?.StartsWith("Ready")==true,"Mounted landing after reload");
                    }
                    Find.Selector.ClearSelection();
                    Find.Selector.Select(rider);
                    Find.CameraDriver.SetRootPosAndSize(dragon.DrawPos,7f);
                }
                if(frames==25)Shot(reload?"Landed":"Flying");
                if(frames==30 && !reload)GameDataSaveLoader.SaveGame("SkyRide");
                if(frames==42){Report("Flight probe complete");UnityEngine.Application.Quit();}
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrbeasts")){
                bool travel=GenCommandLine.CommandLineArgPassed("rrtrail");
                if(frames==14){
                    Find.TickManager.Pause();
                    expedition=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p.Awake()).GetComp<OriginComp>();
                    if(GenCommandLine.CommandLineArgPassed("rrjournal"))expedition.JournalChecks(reload,Check,Report);
                    else if(travel)expedition.BestiaryCaravanChecks(Check,Report);
                    else if(GenCommandLine.CommandLineArgPassed("rrlair"))expedition.BestiarySiteChecks(Check,Report);
                    else{
                        expedition.RegrowthChecks(Check,Report);
                        expedition.TrickChecks(Check,Report);
                        expedition.BestiaryPowerChecks(Check,Report);
                        expedition.BestiaryChecks(Check,Report);
                    }
                }
                if(frames==27 && GenCommandLine.CommandLineArgPassed("rrjournal")){
                    Shot("FieldJournal");
                    if(!reload)GameDataSaveLoader.SaveGame("JournalCheck");
                }
                if(frames==36){
                    if(travel)expedition.FinishBestiaryCaravanChecks(Check,Report);
                    foreach(var msg in Log.Messages.Where(m=>m.type==LogMessageType.Error).Take(8))Report("Error "+msg.text.Substring(0,Math.Min(300,msg.text.Length)));
                    Report("Bestiary complete");
                    UnityEngine.Application.Quit();
                }
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrraidmagic") || GenCommandLine.CommandLineArgPassed("rrmagefight")){
                if(frames==14){
                    Find.TickManager.Pause();
                    var test=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p.Awake()).GetComp<OriginComp>();
                    if(GenCommandLine.CommandLineArgPassed("rrmagefight"))mageTrial=test.MageFight(Check,Report);
                    else if(reload && GenCommandLine.CommandLineArgPassed("rrraidresume"))test.CheckRaidResume(Check);
                    else test.RaidMagicChecks(Check,Report);
                }
                if(frames>=14 && (mageTrial==null || !mageTrial.MoveNext())){
                    mageTrial?.Dispose();mageTrial=null;
                    Report("Mage tactics complete");
                    UnityEngine.Application.Quit();
                }
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrpartyfight")){
                if(frames==14){
                    Find.TickManager.Pause();
                    Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p.Awake()).GetComp<OriginComp>().PartyFight(Check,Report);
                    Report("Sparring complete");
                    UnityEngine.Application.Quit();
                }
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrraids")){
                if(frames==14){
                    Find.TickManager.Pause();
                    var handler=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p.DevelopmentalStage==DevelopmentalStage.Adult && p.Awake() && !p.WorkTagIsDisabled(WorkTags.Violent));
                    var test=handler.GetComp<OriginComp>();
                    if(!reload){
                        test.AdventurerBuildChecks(Check,Report);
                        test.AdventurerSpellChecks(Check,Report);
                        test.AdventurerTacticsChecks(Check,Report);
                        test.TypeFinishChecks(Check,Report);
                        test.CreatureFinishChecks(Check,Report);
                        test.HostileActionChecks(Check,Report);
                    }
                    test.AdventurerChecks(reload,Check,Report);
                }
                if(frames==32 && !reload)GameDataSaveLoader.SaveGame("RaidCheck");
                if(frames==42){Report("Raids complete");UnityEngine.Application.Quit();}
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrmounts")){
                if(frames>=10)
                    foreach(var window in Find.WindowStack.Windows.Where(w=>w.layer==WindowLayer.Dialog && w.GetType().Name.Contains("Faction")).ToArray())window.Close(false);
                if(frames==14){
                    Find.TickManager.Pause();
                    var handler=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p.Awake() && !p.WorkTagIsDisabled(WorkTags.Violent));
                    var test=handler.GetComp<OriginComp>();
                    test.SteedChecks(Check,Report);
                    test.FaithfulChecks(Check,Report);
                    test.CaravanRideChecks(Check,Report);
                    Report("Mounts complete");
                    UnityEngine.Application.Quit();
                }
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rranimalplay")){
                if(frames==12){
                    Find.TickManager.Pause();
                    subject=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p.Awake() && !p.Downed);
                    if(!reload){
                        subject=subject.GetComp<OriginComp>().AnimalPlay(Check,Report);
                        GameDataSaveLoader.SaveGame("AnimalPractice");
                    }
                    if(reload && !ExtendedCombat.Enabled)subject=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p.GetComp<OriginComp>()?.Build?.Rank(PathClass.Druid)==11);
                    if(ExtendedCombat.Enabled)subject=Find.CurrentMap.mapPawns.FreeColonistsSpawned.FirstOrDefault(p=>
                        p.equipment?.Primary?.def.IsRangedWeapon==true && CombatReadout.Ranged(p,p.equipment.Primary).dps>0)??subject;
                    else subject.GetComp<OriginComp>().CheckAnimalPractice(Check);
                    if(LanguageDatabase.activeLanguage.folderName.StartsWith("ChineseSimplified"))
                        foreach(var def in DefDatabase<ThingDef>.AllDefsListForReading.Where(d=>d.race?.Animal==true &&
                            d.modContentPack==ThingDef.Named(SkywyrmComp.Race).modContentPack && d.tools!=null))
                            Check(!def.tools.Any(tool=>tool.label?.Any(ch=>ch>='a' && ch<='z')==true),
                                def.defName+" tools "+string.Join(", ",def.tools.Select(tool=>tool.label)));
                    Check(GuildLedger.CurrentLedger.portalMode,"Portal default");
                    Report("Melee AP "+CombatReadout.Melee(subject).penetration+" ranged "+CombatReadout.Ranged(subject,subject.equipment?.Primary).penetration);
                    CameraJumper.TryJumpAndSelect(subject);
                }
                if(frames==19)InspectPaneUtility.OpenTab(typeof(AttributeTab));
                if(frames==30)Shot("AnimalPanel");
                if(frames==38 && !ExtendedCombat.Enabled){
                    subject=Find.CurrentMap.mapPawns.AllPawnsSpawned.First(p=>SkywyrmComp.IsNative(p));
                    CameraJumper.TryJumpAndSelect(subject);
                    InspectPaneUtility.OpenTab(typeof(AttributeTab));
                    Report(CombatReadout.Melee(subject).details);
                }
                if(frames==49)Shot("DragonPanel");
                if(frames==55){Report("Animal practice complete");UnityEngine.Application.Quit();}
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrdragonorders")){
                if(frames==12){
                    Find.TickManager.Pause();
                    var tester=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p.Awake() && !p.Downed);
                    tester.GetComp<OriginComp>().CheckDragonOrders(Check,Report);
                    Report("Order checks complete");
                    UnityEngine.Application.Quit();
                }
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrfight")){
                if(frames>=10)
                    foreach(var window in Find.WindowStack.Windows.Where(w=>w.layer==WindowLayer.Dialog && w.GetType().Name.Contains("Faction")).ToArray())window.Close(false);
                if(frames==12){
                    Find.TickManager.Pause();
                    subject=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p.Awake() && !p.WorkTagIsDisabled(WorkTags.Violent));
                    var test=subject.GetComp<OriginComp>();
                    if(reload){
                        test.RideReload(Check,Report);
                        Report("Ride reload complete");
                        endDemo=frames;
                        fired=true;
                        return;
                    }
                    test.WingFight(Check,Report);
                    test.BehemothFight(Check,Report);
                    startTick=GenTicks.TicksGame;
                }
                if(frames>=12 && !fired){
                    Find.TickManager.Pause();
                    for(int i=0;i<8;i++)Find.TickManager.DoSingleTick();
                    if(GenTicks.TicksGame-startTick>=340){
                        fired=true;
                        Find.TickManager.Pause();
                        var test=subject.GetComp<OriginComp>();
                        test.VerifyBehemothFight(Check,Report);
                        test.RideFight(Check,Report);
                        Report("Dragon combat complete");
                        endDemo=frames;
                    }
                }
                if(fired && reload){
                    if(frames==endDemo+12)Shot("SaddleReload");
                    if(frames==endDemo+18)UnityEngine.Application.Quit();
                }
                if(fired && !reload){
                    if(frames==endDemo+8)Shot("Saddle");
                    if(frames==endDemo+12)GameDataSaveLoader.SaveGame("RideCheck");
                    if(frames==endDemo+20)UnityEngine.Application.Quit();
                }
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrisekai")){
                if(frames==12){
                    Find.TickManager.Pause();
                    IsekaiChecks.Run(reload,Check,Report);
                    if(!reload)GameDataSaveLoader.SaveGame("IsekaiCheck");
                }
                if(frames==36){Report("Isekai complete");UnityEngine.Application.Quit();}
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrproviders")){
                if(frames==12){
                    Find.TickManager.Pause();
                    FrameworkChecks.Providers(reload,Check,Report);
                    if(!reload)GameDataSaveLoader.SaveGame("ProviderCheck");
                }
                if(frames==36){Report("Providers complete");UnityEngine.Application.Quit();}
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrmonsters")){
                if(frames==12){
                    Find.TickManager.Pause();
                    var handler=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p.Awake());
                    handler.GetComp<OriginComp>().MonsterChecks(reload,Check,Report);
                }
                if(frames==36 && !reload)GameDataSaveLoader.SaveGame("MonsterCheck");
                if(frames==45){Report("Monsters complete");UnityEngine.Application.Quit();}
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrjoe")){
                if(frames==12){
                    Find.TickManager.Pause();
                    var priest=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p.Awake() && !p.WorkTagIsDisabled(WorkTags.Violent));
                    priest.GetComp<OriginComp>().JoeChecks(reload,Check,Report);
                }
                if(frames==36 && !reload)GameDataSaveLoader.SaveGame("JoeCheck");
                if(frames==45){Report("Joe complete");UnityEngine.Application.Quit();}
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrheritage")){
                if(frames==12){Find.TickManager.Pause();HeritageChecks(reload,Check,Report);}
                if(frames>=12 && frames<30)
                    foreach(var window in Find.WindowStack.Windows.Where(w=>w.layer==WindowLayer.Dialog && w.GetType().Name.Contains("Faction")).ToArray())window.Close(false);
                if(!reload){
                    if(frames==32)Shot("Lineages");
                    if(frames==36 && gallery!=null)gallery.facing=Rot4.East;
                    if(frames==42)Shot("LineagesEast");
                    if(frames==46){HeritageChecks(true,Check,Report);GameDataSaveLoader.SaveGame("HeritageCheck");}
                }
                if(frames==61 && !reload)Shot("LineageChoices");
                if(frames==67){Report("Heritage complete");UnityEngine.Application.Quit();}
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrskyarmor")){
                if(frames==12){
                    Find.TickManager.Pause();
                    Rand.PushState(5041);
                    try{SkyArmorChecks(Check,Report);}finally{Rand.PopState();}
                    Report("Sky armor complete");
                    UnityEngine.Application.Quit();
                }
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrsky")){
                if(frames==12){Find.TickManager.Pause();SkyChecks(reload,Check,Report);}
                if(frames>=12)Find.CameraDriver.SetRootPosAndSize(subject.DrawPos-UnityEngine.Vector3.right*2,7f);
                if(frames==30)Shot(reload?"SkyReload":"SkyFamily");
                if(frames==36 && !reload)GameDataSaveLoader.SaveGame("WildSky");
                if(frames==44){Report("Sky complete");UnityEngine.Application.Quit();}
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrmixed")){
                if(frames==12){
                    Find.TickManager.Pause();
                    var colonists=Find.CurrentMap.mapPawns.FreeColonistsSpawned;
                    subject=reload?colonists.First(p=>p.GetComp<OriginComp>().BeastMaster):
                        colonists.First(p=>p.Awake() && !p.WorkTagIsDisabled(WorkTags.Violent));
                    var lion=subject.GetComp<OriginComp>().MixedColony(Check,Report,reload);
                    CameraJumper.TryJumpAndSelect(lion);
                    InspectPaneUtility.OpenTab(typeof(AttributeTab));
                }
                // The old smoke save predates DLC factions. Dismiss add-faction dialogs
                // only in this isolated capture, without adding factions to the map.
                if(frames>=12 && frames<30)
                    foreach(var window in Find.WindowStack.Windows.Where(w=>w.layer==WindowLayer.Dialog && w.GetType().Name.Contains("Faction")).ToArray())
                        window.Close(false);
                if(frames==32)Shot(reload?"ColonyReload":"Colony");
                if(frames==36)Find.Selector.ClearSelection();
                if(frames==41)Shot(reload?"MixedMapReload":"MixedMap");
                if(frames==43 && !reload)GameDataSaveLoader.SaveGame("CreatureCheck");
                if(frames==55){Report("Mixed colony complete");UnityEngine.Application.Quit();}
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrrepair")){LiveRepair(Check,Report);return;}
            if(GenCommandLine.CommandLineArgPassed("rrfabricatebill")){
                IndustryTrial(Check);return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrtrial")){
                BeastTrial(Check,Report);return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrbeast")){
                var party=Find.CurrentMap.mapPawns.FreeColonistsSpawned;
                if(frames==12){
                    Find.TickManager.Pause();
                    subject=reload?party.First(p=>p.GetComp<OriginComp>().BeastMaster):party.First(p=>p.Awake() && !p.WorkTagIsDisabled(WorkTags.Violent));
                    var owner=subject.GetComp<OriginComp>();
                    if(reload)owner.CheckReturn(Check,Report);
                    else owner.CheckPrimal(Check,Report);
                    CharacterSheet.Open(subject,SheetPage.Companion);
                }
                if(frames==22)Shot(reload?"Returned":"Beasts");
                if(frames==27 && !reload)subject.GetComp<OriginComp>().CheckBond(Check,Report);
                if(frames==36 && !reload)Shot("Primal");
                if(frames==40){
                    if(!reload)GameDataSaveLoader.SaveGame("PrimalCheck");
                    Report("Primal complete");UnityEngine.Application.Quit();
                }
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrbubble")){
                if(frames==12){
                    Find.TickManager.Pause();
                    var party=Find.CurrentMap.mapPawns.FreeColonistsSpawned;
                    subject=reload?party.First(p=>p.GetComp<OriginComp>().PowerSummary.Contains("Temporary HP")):party.First();
                    subject.GetComp<OriginComp>().ProbeBubble(reload,Check);
                    Find.Selector.ClearSelection();
                    Find.Selector.Select(subject);
                    Find.CameraDriver.SetRootPosAndSize(subject.DrawPos,8f);
                    if(!reload)GameDataSaveLoader.SaveGame("BubbleCheck");
                }
                if(frames==30)Shot(reload?"TempReload":"TempHP");
                if(frames==36){Report("Bubble complete");UnityEngine.Application.Quit();}
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrplate")){
                if(frames==12){
                    Find.TickManager.Pause();
                    Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p.Awake() && !p.WorkTagIsDisabled(WorkTags.Violent))
                        .GetComp<OriginComp>().CheckPlate(Check,Report);
                    Report("Plate complete");
                    UnityEngine.Application.Quit();
                }
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrmind")){
                if(frames==12){
                    Find.TickManager.Pause();
                    Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p.Awake() && p.IsFreeNonSlaveColonist)
                        .GetComp<OriginComp>().ProbeMindChanges(Check);
                    Report("Mind complete");
                    UnityEngine.Application.Quit();
                }
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrcantrips")){
                if(frames==12){
                    Find.TickManager.Pause();
                    Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p.Awake()).GetComp<OriginComp>().ProbeTricks(Check);
                }
                if(frames==20)Shot("Cantrips");
                if(frames==22){
                    var c=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p.Awake()).GetComp<OriginComp>();
                    HarmonyLib.AccessTools.Method(typeof(Spellbook),"ReplacePage").Invoke(new Spellbook(c),new object[]{SpellLists.Index("light")});
                    Check(Find.WindowStack.WindowOfType<ChoiceMenu>()!=null,"Replacement menu opens");
                }
                if(frames==25)Shot("Swap");
                if(frames==28){Report("Cantrips complete");UnityEngine.Application.Quit();}
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrlights")){
                if(frames==12){
                    Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p.Awake()).GetComp<OriginComp>().CheckLights(Check,Report);
                    Find.TickManager.CurTimeSpeed=TimeSpeed.Normal;
                }
                if(frames==40 || frames==65 || frames==80 || frames==110)Shot("Lights"+frames);
                if(frames==160){
                    var c=Find.CurrentMap.mapPawns.FreeColonistsSpawned.Select(p=>p.GetComp<OriginComp>()).First(c=>c.lightStack!=null);
                    Report("Remaining steel "+c.lightStack.stackCount);
                    Check(c.lightStack.stackCount==40 && c.dropSpot.GetThingList(Find.CurrentMap).Any(t=>t.def==ThingDefOf.Steel && t.stackCount==10),"Delivered 5 kg");
                    Report("Lights complete");UnityEngine.Application.Quit();
                }
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrhooks")){
                if(frames==12){
                    Find.TickManager.Pause();
                    Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p.Awake() && !p.WorkTagIsDisabled(WorkTags.Violent))
                        .GetComp<OriginComp>().CheckHooks(Check,Report);
                    Report("Hooks complete");
                    UnityEngine.Application.Quit();
                }
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrcontrol")){ConditionTest(reload,Check,Report);return;}
            if(GenCommandLine.CommandLineArgPassed("rrscores")){
                ProbeScores(reload,Check,Shot,Report);return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrchoices")){
                if(frames==12){
                    Find.TickManager.Pause();
                    subject=Find.CurrentMap.mapPawns.FreeColonists.First(p=>reload?p.GetComp<OriginComp>().Active:p.Awake() && !p.Downed);
                    var owner=subject.GetComp<OriginComp>();
                    if(reload){
                        Check(owner.Build.Origin=="Skilled" && owner.Build.HasStyle("Protection") && owner.Build.HasStyle("Dueling") &&
                            owner.Build.KnownSkills.Count()==4 && owner.Build.FeatIncrease(2)==1 && owner.Build.TrainedSave(2)==true,"Reloaded origin, proficiencies, styles and restricted point");
                        ClassWindow.EditChoices(owner,null);
                    }else{
                        planner=new ClassWindow(owner);
                        Find.WindowStack.Add(planner);
                        planner.Select(PathClass.Fighter);
                        planner.Choose(ClassWindow.Gift.Style,"Dueling");
                        planner.Choose(ClassWindow.Gift.Training,"Athletics");
                        Check(Enumerable.Range(200,44).All(i=>DivineArt.Emblem(i)!=null),"Feat and boon emblems 200 through 243 load");
                        Check(planner.Ready && !planner.ReviewChoices() && owner.Build.Level==0,"Free origin is part of the draft");
                    }
                }
                if(frames==20)Shot(reload?"Retraining":"OriginFeat");
                if(frames==25 && !reload){
                    var d=planner.PendingBuild;
                    Check(d.SetGrant("Origin","Skilled") && d.SetGrant("Skilled 1","Medicine") &&
                        !d.SetGrant("Skilled 2","Medicine") && !d.SetGrant("Skilled 2","Athletics"),"Skilled rejects duplicates");
                }
                if(frames==30 && !reload)Shot("SkilledDraft");
                if(frames==36 && !reload){
                    var owner=subject.GetComp<OriginComp>();
                    var d=planner.PendingBuild;
                    Check(d.SetGrant("Skilled 2","Performance") && d.SetGrant("Skilled 3","Arcana") &&
                        owner.ApplyChoices(d,owner.Build.Pack(),false),"Commit Skilled on level 1");
                    planner.Close();
                    owner.Build.XP=355000;
                    Check(owner.Advance(PathClass.Fighter,"","") && owner.Advance(PathClass.Fighter,"","","Champion"),"Champion prerequisites");
                    planner=new ClassWindow(owner);
                    Find.WindowStack.Add(planner);
                    planner.PickFeat("Crusher");
                    Check(!planner.ReviewChoices() && !planner.PendingBuild.SetGrant("Score Crusher","WIS"),"Restricted point requires CON");
                }
                if(frames==43 && !reload)Shot("RestrictedFeat");
                if(frames==49 && !reload){
                    var owner=subject.GetComp<OriginComp>();
                    var d=planner.PendingBuild;
                    int con=owner.Read().Scores[2];
                    Check(d.SetGrant("Score Crusher","CON") && owner.ApplyChoices(d,owner.Build.Pack(),false) &&
                        owner.Read().Scores[2]==con+1 && owner.Build.Points==0,"Restricted ability applied exactly once");
                    planner.Close();
                    Check(owner.Advance(PathClass.Fighter,"","") && owner.Advance(PathClass.Fighter,"","","","","Fighting Initiate"),"Fighting Initiate setup");
                    var draft=Progression.Unpack(owner.Build.Pack());
                    Check(!draft.SetGrant("Initiate","Dueling") && draft.SetGrant("Initiate","Protection") &&
                        owner.ApplyChoices(draft,owner.Build.Pack(),true),"Retrain unique fighting style");
                    subject.drafter.Drafted=true;
                    Check(!owner.ApplyChoices(draft,owner.Build.Pack(),true),"Drafted retraining rejected");
                    subject.drafter.Drafted=false;
                    GameDataSaveLoader.SaveGame("ChoiceCheck");
                }
                if(frames==52){Report("Choice checks complete");UnityEngine.Application.Quit();}
                return;
            }
            bool review=GenCommandLine.CommandLineArgPassed("rrreview");
            if(review || GenCommandLine.CommandLineArgPassed("rrbarbarian")){
                if(frames==12){
                    Find.TickManager.Pause();
                    subject=Find.CurrentMap.mapPawns.FreeColonists.First(p=>reload?p.GetComp<OriginComp>().Active:p.Awake() && !p.Downed);
                    if(review)subject.GetComp<OriginComp>().ReviewSave(reload,Check);
                    else subject.GetComp<OriginComp>().BarbarianSave(reload,Check);
                    Report(review?"Review complete":"Barbarian complete");
                    UnityEngine.Application.Quit();
                }
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrbodies")){
                if(frames==12){
                    Find.TickManager.Pause();
                    var map=Find.CurrentMap;
                    var p=map.mapPawns.FreeColonists.First(x=>x.Awake());
                    var center=GenRadial.RadialCellsAround(p.Position,65,true).First(c=>Enumerable.Range(-6,13).All(x=>
                        Enumerable.Range(-2,5).All(z=>{
                            var t=c+new IntVec3(x,0,z);
                            return t.InBounds(map) && t.Standable(map) && !t.Fogged(map) && t.GetFirstPawn(map)==null && t.GetEdifice(map)==null;
                        })));
                    int n=-5;
                    foreach(string id in new[]{"fey","fiend","celestial","construct","earth","dragon"}){
                        var where=center+new IntVec3(n,0,0);
                        var spirit=id=="fey"?SummonedPawn.CallFey(p,where):id=="earth"?SummonedPawn.CallEarth(p,where):SummonedPawn.BindSpirit(p,id,where);
                        spirit.Rotation=Rot4.South;
                        n+=2;
                        if(id=="celestial")subject=spirit;
                    }
                    Find.Selector.ClearSelection();
                }
                if(frames>=12)Find.CameraDriver.SetRootPosAndSize(subject.DrawPos+UnityEngine.Vector3.right,7f);
                if(frames==32)Shot("SpiritBodies");
                if(frames==36){
                    foreach(var s in Find.CurrentMap.mapPawns.AllPawnsSpawned.OfType<SummonedPawn>()){
                        var part=s.RaceProps.body.AllParts.First(t=>t.def.defName is "RR_BriarCrown" or "RR_EmberTail" or "RR_SeraphWing" or "MechanicalArm" or "RR_TerraFist" or "RR_DrakeWing");
                        s.health.AddHediff(HediffDefOf.MissingBodyPart,part);
                        s.CheckPlumage();
                    }
                }
                if(frames==50)Shot("SpiritLoss");
                if(frames==56){Report("Portraits complete");UnityEngine.Application.Quit();}
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrgifts")){
                if(frames==12){
                    Find.TickManager.Pause();
                    var test=Find.CurrentMap.mapPawns.FreeColonists.First(p=>p.Awake() && !p.Downed && !p.WorkTagIsDisabled(WorkTags.Violent)).GetComp<OriginComp>();
                    test.FundTestMagic();
                    test.ProbeResistance(Check);
                    test.ProbeWildBodies(Check);test.ProbeElementBody(Check);test.ProbeConstructBody(Check);test.ProbeSpirits(Check);
                    Report("Gifts complete");
                    UnityEngine.Application.Quit();
                }
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rimdndplayground")){
                if(frames==12)Playground(reload,Check,Report);
                if(frames>12 && subject!=null && GenCommandLine.CommandLineArgPassed("rrspirits"))
                    Find.CameraDriver.SetRootPosAndSize(subject.DrawPos,8f);
                if(frames==23)Shot(GenCommandLine.CommandLineArgPassed("rrspirits")?"Court":"Playground");
                if(frames==26){Report("Playground complete");UnityEngine.Application.Quit();}
                return;
            }
            if(!reload && GenCommandLine.CommandLineArgPassed("rimdndbonds")){
                if(frames==12){
                    Find.TickManager.Pause();
                    subject=Find.CurrentMap.mapPawns.FreeColonists.First(x=>x.Awake() && !x.Downed);
                    var magic=subject.GetComp<OriginComp>();
                    magic.SaveBonds(Check);
                    magic.OpenBook();
                    CharacterSheet.ShowFey(subject);
                }
                if(frames==18)Shot("LongTerm");
                if(frames==20){Report("Complete");UnityEngine.Application.Quit();}
                return;
            }
            if(!reload && GenCommandLine.CommandLineArgPassed("rimdndforms")){
                if(frames<12)return;
                if(frames==12){
                    Find.TickManager.Pause();
                    subject=Find.CurrentMap.mapPawns.FreeColonists.First(x=>!x.WorkTagIsDisabled(WorkTags.Violent) && x.Awake() && !x.Downed);
                    Find.Selector.Select(subject);
                    subject.drafter.Drafted=true;
                    Find.CameraDriver.SetRootPosAndSize(subject.DrawPos,11f);
                    var druid=subject.GetComp<OriginComp>();
                    druid.ShapeDemo();
                    if(subject.equipment.Primary==null)
                        subject.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("Gun_AssaultRifle")));
                    druid.ChooseForm("wild",_=>{});
                }
                var actor=subject.GetComp<OriginComp>();
                if(frames==17)Shot("WildShape");
                if(frames==18){
                    Find.WindowStack.WindowOfType<FormChoice>().Close();
                    Check(actor.TryHero(PathClass.Druid,wild:"Bear_Grizzly"),"Clean wild shape");
                    Check(actor.PrimeFormSave(),"Stowed weapon and sustained mist");
                }
                if(frames==23){Shot("Bear");GameDataSaveLoader.SaveGame("ShapeCheck");}
                if(frames==24)CharacterSheet.Open(subject,SheetPage.Scores);
                if(frames==28)Shot("BearSheet");
                if(frames==29){
                    ((MainTabWindow_Inspect)MainButtonDefOf.Inspect.TabWindow).CloseOpenTab();
                    actor.EndConcentration();actor.EndForm();
                    Check(actor.AssumeInnateForm("Human",2500),"Human guise");
                }
                if(frames==33)Shot("HumanForm");
                if(frames==34){actor.EndForm();actor.PrimeMist();}
                if(frames==38)Shot("MistForm");
                if(frames==39){actor.EndConcentration();actor.ProbeAnimalCaster(Check);Report("Complete");UnityEngine.Application.Quit();}
                return;
            }
            if(frames==12)
            {
                Find.TickManager.Pause();
                subject=Find.CurrentMap.mapPawns.FreeColonists.First(x=>reload ? x.GetComp<OriginComp>().Active :
                    !x.WorkTagIsDisabled(WorkTags.Violent) && x.Awake() && !x.Downed);
                Find.Selector.Select(subject);
                var comp=subject.GetComp<OriginComp>();
                if(reload)
                {
                    Report(comp.Build.Pack()+" "+comp.PowerSummary);
                    if(comp.Sustain("fey")){
                        comp.ReloadBonds(Check);
                        Report("Complete");UnityEngine.Application.Quit();return;
                    }
                    if(comp.HasForm){
                        comp.CheckBodyArt(Check);
                        Check(comp.FormRace==DefDatabase<ThingDef>.GetNamed("Bear_Grizzly") && comp.Read().Scores[0]==19,"Bear restored on reload");
                        comp.CheckSavedForm(Check);
                        comp.DismissForm();
                        Check(!comp.HasForm && comp.Read().Kind=="Natural","Reloaded bear returns to original");
                        Report("Complete");UnityEngine.Application.Quit();return;
                    }
                    if(comp.Build.Rank(PathClass.Sorcerer)==20){
                        Check(comp.Requested("hold",true)==Meta.Heightened && comp.Requested("hold",false)==Meta.Twinned,"Saved manual and always Metamagic");
                        Check(comp.Mode("trance")==AutoMode.Balanced,"Saved Trance sensitivity");
                        Report("Complete");UnityEngine.Application.Quit();return;
                    }
                    if(comp.Wizard==13){
                        comp.ProbeTravelReload(Check);
                        return;
                    }
                    if(comp.Wizard>=7 && comp.Approaching){
                        Check(!subject.Drafted,"Undrafted caster saved");
                        journey=true;
                        journeyStart=subject.Position;
                        var helper=Find.CurrentMap.mapPawns.AllPawnsSpawned.OfType<SummonedPawn>().Single();
                        Check(comp.OwnsServant(helper),"Reloaded lasting ritual");
                        Check(SaveHistory.Current.Rows.Any(r=>r.retry && r.effect=="Hold Person"),"Loaded saving throw history");
                        Check(comp.SharesSight && comp.WebActive,"Familiar and Web restored");
                        Find.TickManager.CurTimeSpeed=TimeSpeed.Fast;
                        return;
                    }
                    if(comp.Wizard==7 && comp.Build.Level==7){
                        var unit=Find.CurrentMap.mapPawns.AllPawnsSpawned.OfType<SummonedPawn>().Single();
                        Check(!unit.Map.mapPawns.FreeColonists.Contains(unit),"No duplicate census entry");
                        Check(unit.IsPlayerControlled && unit.equipment.Primary!=null && unit.apparel.WornApparel.Any(),"Saved summon with gear");
                        Check(Find.CurrentMap.listerThings.ThingsInGroup(ThingRequestGroup.Corpse).OfType<Corpse>().Any(b=>b.GetComp<ReposeComp>()?.Servant==unit),"Saved body link");
                        Find.Selector.ClearSelection();
                        Find.Selector.Select(unit);
                        Find.CameraDriver.SetRootPosAndSize(unit.DrawPos,11f);
                        Find.TickManager.CurTimeSpeed=TimeSpeed.Fast;
                        return;
                    }
                    if(comp.Build.Rank(PathClass.Cleric)==17){
                        comp.ProbeReloadReturn(Check);
                        Report("Complete");UnityEngine.Application.Quit();return;
                    }
                    if(comp.Fighter==4){
                        Check(comp.Build.Subclass(PathClass.Fighter)=="Battle Master" && comp.Build.Subclass(PathClass.Wizard)=="Evocation","saved two subclasses");
                        Check(comp.Build.Pick(6)=="Parry" && comp.Build.Spent(0)==2 && comp.Build.Points==0,"saved maneuver and ASI");
                        var b=comp.Read();
                        Check(b.Scores[0]==b.Base[0]+Math.Min(3,b.Child[0]+b.Adult[0])+2,"reloaded ability allocation");
                        Report("Complete");UnityEngine.Application.Quit();return;
                    }
                    comp.CheckLoadedSlot(Check);
                    Check(comp.themeOverride==1 && !comp.Prepared("shield") && comp.Prepared("ray") && comp.ChangePage(2),"Saved theme, learned and prepared spells");
                    Check(comp.Fighter==2 && comp.Wizard==3 && comp.Slots==5 && comp.Surging,"saved levels and powers");
                    Check(comp.PersonalPaused && comp.Mode("shield")==AutoMode.Balanced && !comp.Reserve("shield"),"saved Auto pause, policy and reserve");
                    comp.PersonalPaused=false;
                    subject.drafter.Drafted=true;
                    Check(comp.Build.FighterTraining=="Athletics" && comp.Build.WizardTraining=="Scholarship","saved training");
                    var shot=new DamageInfo(DamageDefOf.Bullet,80);
                    comp.PostPreApplyDamage(ref shot,out bool blocked);
                    Check(!blocked && Math.Abs(shot.Amount-8)<0.01f,"damage overflow");
                    spellTarget=Find.CurrentMap.mapPawns.FreeColonists.Where(x=>x!=subject && !x.Dead)
                        .OrderBy(x=>x.Position.DistanceTo(subject.Position)).First(x=>comp.TryCast(true,x));
                    initialHealth=spellTarget.health.summaryHealth.SummaryHealthPercent;
                    Check(comp.Slots==4 && !comp.TryCast(false,spellTarget),"rank two cast reservation blocks concurrent cast");
                    var recovery=comp.SpellActions().First(a=>a.Id=="recovery");
                    recovery.Use();
                    recovery.Use();
                    Check(comp.Slots==5,"Arcane Recovery cannot be used twice");
                    comp.MarkCombat();
                    Find.CameraDriver.SetRootPosAndSize((subject.DrawPos+spellTarget.DrawPos)*.5f,11f);
                    Find.TickManager.CurTimeSpeed=TimeSpeed.Normal;
                    startTick=GenTicks.TicksGame;
                }
                else
                {
                    Report("Commands: "+string.Join(", ",subject.GetGizmos().OfType<Command>().Select(g=>g.defaultLabel)));
                    planner=new ClassWindow(comp);
                    Find.WindowStack.Add(planner);
                }
            }
            if(journey){
                var c=subject.GetComp<OriginComp>();
                if(c.Released || frames>1500){
                    Report($"Journey {journeyStart} to {subject.Position}, job {subject.CurJobDef}, cast {c.CastingSpell}, web {c.WebActive}");
                    Check(c.Released && journeyStart!=subject.Position,"Walk and release after reload");
                    Check(Find.CurrentMap.mapPawns.AllPawnsSpawned.OfType<SummonedPawn>().Any(c.OwnsServant),"Servant remains active after ticks");
                    Report("Complete");UnityEngine.Application.Quit();
                }
                return;
            }
            if(reload && subject?.GetComp<OriginComp>()?.Wizard==13){
                if(frames==19)Shot("TeleportOdds");
                if(frames==22){Report("Complete");UnityEngine.Application.Quit();}
                return;
            }
            if(reload && subject?.GetComp<OriginComp>()?.Wizard==7){
                if(frames==90)Shot("Servant");
                if(frames==120){
                    var worker=Find.CurrentMap.mapPawns.AllPawnsSpawned.OfType<SummonedPawn>().Single();
                    Report("Active job "+worker.CurJobDef);
                    worker.drafter.Drafted=true;
                    var dest=GenRadial.RadialCellsAround(worker.Position,6,false).Reverse().First(c=>c.Standable(worker.Map) && !c.Fogged(worker.Map) && GenSight.LineOfSight(worker.Position,c,worker.Map,true));
                    Check(worker.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.Goto,dest)),"Drafted movement");
                }
                if(frames==220){
                    var unit=Find.CurrentMap.mapPawns.AllPawnsSpawned.OfType<SummonedPawn>().Single();
                    Check(unit.Spawned && !unit.Destroyed,"Survives game ticks · "+unit.CurJobDef);
                    Report("Complete");UnityEngine.Application.Quit();
                }
                return;
            }
            if(!reload)
            {
                if(frames==17) Shot("ChooseClass");
                if(frames==20){
                    Check(planner.PickingClass,"first class required");
                    planner.Select(PathClass.Fighter);
                    Check(planner.ForecastAt(20)==PathClass.Fighter,"single class forecast");
                    planner.Plan(3,PathClass.Wizard);
                    Check(planner.ForecastAt(4)==PathClass.Wizard,"planned multiclass");
                    planner.Plan(3,null);
                    planner.Select(PathClass.Fighter);
                    Check(!planner.Confirm(),"missing choices blocked");
                }
                if(frames==23) Shot("Style");
                if(frames==26){
                    planner.Choose(ClassWindow.Gift.Style,"Dueling");
                    Check(planner.PickingTraining,"style leads to training");
                    Check(!planner.Confirm(),"partial selection blocked");
                    planner.Choose(ClassWindow.Gift.Training,"Athletics");
                    planner.OpenFeature(1,0);
                    Check(!planner.PickingTraining && planner.Ready,"reopen style without losing draft");
                    planner.OpenFeature(1,1);
                    Check(planner.PickingTraining && planner.Ready,"reopen training from feature");
                }
                if(frames==35) Shot("Fighter");
                if(frames==42){
                    planner.Select(PathClass.Wizard);
                    Check(!planner.Ready,"separate class choices");
                    planner.Choose(ClassWindow.Gift.Training,"Arcana");
                    planner.Inspect(1,ClassWindow.Gift.Armor);
                }
                if(frames==54) Shot("Wizard");
                if(frames==55){
                    planner.Select(PathClass.Rogue);
                    planner.Choose(ClassWindow.Gift.Training,"Scouting");
                    planner.PickFeature("Medicine");
                    Check(!planner.Ready,"expertise requires known proficiency");
                    planner.PickFeature("Scouting");
                    Check(planner.Ready,"expertise accepts pending training");
                }
                if(frames==60) Shot("Expertise");
                if(frames==62)
                {
                    planner.Close();
                    var c=subject.GetComp<OriginComp>();
                    Check(c.Build.Level==0,"preview cancellation");
                    string scores=c.Read().Pack();
                    float before=subject.GetStatValue(StatDefOf.CarryingCapacity);
                    planner.Select(PathClass.Fighter);
                    Check(planner.Confirm() && c.Build.Style=="Dueling" && c.Build.FighterTraining=="Athletics","draft retained and confirmed");
                    Check(c.Read().Pack()==scores && subject.GetStatValue(StatDefOf.CarryingCapacity)>before,"unchanged origin and applied training");
                    for(int i=0;i<120;i++)c.AwardWork(GenTicks.TicksGame);
                    Check(c.Build.XP==200 && c.Today==200,"first level work cap");
                    c.Award(GenTicks.TicksGame,3500,true);
                    Check(c.Build.XP==3700 && c.Today==200,"combat bypasses work cap");
                    c.AwardWork(GenTicks.TicksGame+60000);
                    Check(c.Today==0 && c.Build.XP==3702,"work day reset");
                    c.AwardWork(GenTicks.TicksGame);
                    c.Build.XP=7500;
                    var single=new ClassWindow(c);
                    Check(!single.PickingClass && single.Ready && single.ForecastAt(20)==PathClass.Fighter,"continue single class without picker");
                    Check(c.Advance(PathClass.Wizard,"","") && c.Advance(PathClass.Fighter,"","") &&
                        c.Advance(PathClass.Wizard,"",""),"interleaved levels");
                    planner=new ClassWindow(c);
                    Check(planner.Selected==PathClass.Wizard,"default last class");
                    planner.Select(PathClass.Fighter);
                    Check(!planner.Ready,"requires subclass");
                    Find.WindowStack.Add(planner);
                }
                if(frames==69) Shot("Subclass");
                if(frames==70)planner.ChooseSubclass("Battle Master");
                if(frames==75){
                    Shot("Maneuver");
                    Check(!planner.Ready,"maneuver required");
                    planner.PickFeature("Parry");
                    Check(planner.Ready,"maneuver confirmed");
                }
                if(frames==76){
                    planner.Select(PathClass.Wizard);
                    planner.ChooseSubclass("Evocation");
                    Check(!planner.Ready,"secondary subclass also needs training");
                    planner.Choose(ClassWindow.Gift.Training,"Scholarship");
                    planner.Inspect(5,ClassWindow.Gift.Ray);
                }
                if(frames==80) Shot("Multiclass");
                if(frames==84){
                    planner.ViewPaths();
                    Check(!planner.Confirm(),"path preview blocks confirmation");
                    planner.Highlight(1,5,0);
                }
                if(frames==88) Shot("ClassPaths");
                if(frames==90) planner.Highlight(1,17,0);
                if(frames==94) Shot("LatePaths");
                if(frames==96){
                    planner.ScrollPaths(2000);
                    planner.Highlight(Progression.ClassCount-1,20,0);
                }
                if(frames==105){
                    Check(planner.PathOffset>0,"Scrolled to the last class");
                    Shot("ManyClasses");
                }
                if(frames==107){
                    planner.ReturnToBuild();
                    planner.ChangeClass();
                    planner.ClassOffset=9999;
                }
                if(frames==112){
                    Check(planner.ClassOffset>670,"class picker reaches final row");
                    Shot("CompactStress");
                }
                if(frames==115)
                {
                    planner.Close();
                    var c=subject.GetComp<OriginComp>();
                    Check(!planner.Confirm(),"class picker cannot accidentally commit");
                    planner.Select(PathClass.Wizard);
                    Check(planner.Confirm(),"secondary training");
                    Check(new ClassWindow(c).Selected==PathClass.Wizard,"continue to rank 4");
                    Check(c.NewPages==OriginComp.Pages.Count(page=>page.rank>1 && c.AvailablePage(Array.IndexOf(OriginComp.Pages,page))) && !c.Prepared("ray") && !c.Prepared("ray3"),"Ray awaits learning");
                    subject.drafter.Drafted=true;
                    Check(!c.ChangePage(3) && !c.ChangePage(2) && c.Prepared("shield") && c.NewPages==OriginComp.Pages.Count(page=>page.rank>1 && c.AvailablePage(Array.IndexOf(OriginComp.Pages,page))),"Drafted spellbook is read only");
                    subject.drafter.Drafted=false;
                    c.ProbeLoadout("ray","shield","armor");
                    Check(c.Learned(3) && c.Prepared("ray3"),"Learn all ray ranks");
                    Check(c.ChangePage(3) && !c.Actions().Any(a=>a.Id=="ray") && c.ChangePage(3),"Unprepare and restore Ray");
                    Check(c.Preparation.Used<=c.Preparation.Total,"Caster respects preparation cap");
                    c.themeOverride=1;
                    c.ProbeSpells(Check);
                    c.ProbeTray(Check);
                    Check(c.ProbeArmor() && !c.TryArmor() && c.Slots==5,"armor cost");
                    c.SetMode("shield",AutoMode.Balanced);c.SetReserve("shield",false);c.PersonalPaused=true;
                    float labor=subject.GetStatValue(StatDefOf.WorkSpeedGlobal);
                    Check(c.TrySurge() && !c.TrySurge() && subject.GetStatValue(StatDefOf.WorkSpeedGlobal)>labor,"surge cooldown and work");
                    Report(c.Build.Pack()+" "+c.PowerSummary);
                    Report("Commands: "+string.Join(", ",subject.GetGizmos().OfType<Command>().Select(g=>g.defaultLabel)));
                    Check(c.ChangePage(2),"Store Shield before saving");
                    GameDataSaveLoader.SaveGame("ClassCheck");
                    c.ChangePage(2);
                    CheckHeroes(subject,Check);
                    c.ProbeAllPaths(Check);
                    c.ProbeMenuCoverage(Check);
                    c.ProbeExpansion(Check);
                    c.ProbeExpansionCombat(Check);
                }
                if(frames==116)subject.GetComp<OriginComp>().ShowTray(TrayKind.Spells);
                if(frames==126) Shot("Powers");
                if(frames==129)Find.WindowStack.WindowOfType<CombatTray>()?.Close();
                if(frames==132){
                    var c=subject.GetComp<OriginComp>();
                    restorePreview=c.PreviewSorcerer();
                    planner=new ClassWindow(c);
                    Find.WindowStack.Add(planner);
                    Check(!planner.Ready,"Boon is a separate decision");
                    planner.PickFeat("Boon of Fortitude");
                }
                if(frames==142)Shot("EpicBoon");
                if(frames==146){
                    Check(planner.Confirm(),"Epic boon accepted");
                    planner.Close();
                    var c=subject.GetComp<OriginComp>();
                    Check(c.Build.HasFeat("Boon of Fortitude") && c.Build.Points==4,"Boon and half feats reserve their own increases");
                    Check(c.Advance(PathClass.Sorcerer,"",""),"Sorcerer capstone");
                    c.ShowTray(TrayKind.Martial,true);
                }
                if(frames==158)Shot("SorcererPowers");
                if(frames==159){
                    var c=subject.GetComp<OriginComp>();
                    c.SetMeta("hold",Meta.Twinned,2);
                    c.SetMeta("hold",Meta.Heightened,1);
                    c.ShowTray(TrayKind.Spells,true);
                    Find.WindowStack.WindowOfType<CombatTray>().metamagic="hold";
                }
                if(frames==167)Shot("Metamagic");
                if(frames==168){
                    var c=subject.GetComp<OriginComp>();
                    c.SetMode("trance",AutoMode.Balanced);
                    GameDataSaveLoader.SaveGame("MetamagicCheck");
                    c.SetMode("trance",AutoMode.Off);
                }
                if(frames==170){
                    Find.WindowStack.WindowOfType<CombatTray>()?.Close();
                    CharacterSheet.Open(subject,SheetPage.Features);
                }
                if(frames==183)Shot("SorcererFeatures");
                if(frames==195){
                    ((MainTabWindow_Inspect)MainButtonDefOf.Inspect.TabWindow).CloseOpenTab();
                    restorePreview();
                    restorePreview=null;
                    Check(subject.GetComp<OriginComp>().Build.Level==5,"Preview restores build");
                }
            }
            if(!reload && frames==224)
            {
                var c=subject.GetComp<OriginComp>();
                c.Build.XP=17000;
                Check(c.Advance(PathClass.Fighter,"","","Battle Master",ClassCatalog.PickAt(PathClass.Fighter,3,"Battle Master").Options[1]),"second subclass");
                planner=new ClassWindow(c);
                planner.Select(PathClass.Fighter);
                Find.WindowStack.Add(planner);
                Check(!planner.Ready,"feat choice required");
                planner.PickFeat("Alert");
                Check(planner.Ready,"feat selection complete");
            }
            if(!reload && frames==227)Shot("FeatChoice");
            if(!reload && frames==229){
                var c=subject.GetComp<OriginComp>();
                planner.PickFeat(ClassCatalog.Improvement);
                Check(planner.Confirm() && c.Build.Points==2,"real ASI");
                planner.Close();
                CharacterSheet.Open(subject,SheetPage.Scores);
                allocation=CharacterSheet.Draft(subject);
                allocation.Adjust(0,1);allocation.Adjust(0,1);
            }
            if(!reload && frames==234)Shot("SpendPoints");
            if(!reload && frames==236){
                var c=subject.GetComp<OriginComp>();
                int before=c.Read().Scores[0];
                Check(allocation.Apply() && c.Read().Scores[0]==before+2 && c.Build.Points==0,"live ability increase");
                c.OpenOverview();
            }
            if(!reload && frames==239)CharacterSheet.Open(subject,SheetPage.Origins);
            if(!reload && frames==241)Shot("HeroOrigins");
            if(!reload && frames==242){Messages.Clear();CharacterSheet.Open(subject,SheetPage.Features);}
            if(!reload && frames==244)Shot("ClassOverview");
            if(!reload && frames==245)subject.GetComp<OriginComp>().OpenProficiencies();
            if(!reload && frames==248)Shot("Proficiencies");
            if(!reload && frames==250){
                ((MainTabWindow_Inspect)MainButtonDefOf.Inspect.TabWindow).CloseOpenTab();
                var c=subject.GetComp<OriginComp>();
                GameDataSaveLoader.SaveGame("AdvancedCheck");
                c.Build.XP=355000;
                for(int i=5;i<=17;i++) Check(c.Advance(PathClass.Fighter,"",""),"Fighter "+i);
                Check(c.Capped && !c.Advance(PathClass.Fighter,"",""),"level 20 cap");
                planner=new ClassWindow(c);Find.WindowStack.Add(planner);
            }
            if(!reload && frames==256) Shot("Level20");
            if(!reload && frames==257){
                planner.Close();subject.drafter.Drafted=true;
                var c=subject.GetComp<OriginComp>();
                c.ProbeMaterial(Check);c.FundTestMagic();c.ProbeDivine(Check);c.ProbeCasting(Check);
                c.OpenBook();
            }
            if(!reload && frames==258)CharacterSheet.ShowReturns(subject);
            if(!reload && frames==259)Shot("ClericReturns");
            if(!reload && frames>=260){
                var c=subject.GetComp<OriginComp>();
                if(frames==260)foreach(BattleCue cue in Enum.GetValues(typeof(BattleCue))){
                    var sound=DefDatabase<SoundDef>.GetNamedSilentFail(CombatFeedback.Style(cue).sound);
                    Check(sound!=null && !sound.sustain && !sound.isUndefined && sound.subSounds.Count>0,"Core sound "+cue);
                }
                if(frames==260){((MainTabWindow_Inspect)MainButtonDefOf.Inspect.TabWindow).CloseOpenTab();
                    c.ProbeRestoration(Check);c.ProbeLimbs(Check);c.ProbeReturns(Check);c.ProbeAutoSpells(Check);c.ProbePrayers(Check);subject.drafter.Drafted=false;c.ProbeNecro(Check);c.ProbeServant(Check);c.ProbeFamiliar(Check);c.ProbeFey(Check);c.ProbeGround(Check);c.ProbeSouls(Check);c.ProbeAnimals(Check);c.ProbeMindChanges(Check);c.ProbeCraft(Check);c.ProbeCalls(Check);c.ProbeCelestial(Check);c.ProbeConstructBody(Check);c.ProbeElementBody(Check);c.ProbeWildBodies(Check);c.ProbeUtility(Check);c.ProbeWays(Check);c.ProbeWishes(Check);c.ProbeDivinations(Check);c.ProbeStructures(Check);c.ProbeZones(Check);c.ProbeStrikeSpells(Check);c.ProbeBoonSpells(Check);c.ProbeControlSpells(Check);c.ProbeIllusions(Check);c.ProbeTransmute(Check);c.ProbeWards(Check);c.ProbeSaves(Check);c.ProbeApproach(Check);
                    c.ProbeResistance(Check);c.ProbePact(Check);c.ProbeTalents(Check);c.ProbeAutomation(Check);c.ProbePassives(Check);c.ProbeMeta(Check);c.ProbeWords(Check);c.ProbeBonds(Check);c.ProbeDeveloper(Check);c.ProbeBarbarian(Check);c.ProbeInstincts(Check);c.ProbePaths(Check);c.ProbeFeatTriggers(Check);c.ProbeStyles(Check);(Find.CurrentMap.mapPawns.FreeColonistsSpawned.FirstOrDefault(x=>x.Awake() && !x.Downed &&
                        !x.WorkTagIsDisabled(WorkTags.Caring) && x.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation))?.GetComp<OriginComp>()??c).ProbeRecoveryFeats(Check);c.ProbeMartialReview(Check);c.ProbeDivineReview(Check);c.ProbeArcaneReview(Check);c.ProbeSpirits(Check);c.ProbeFormCombat(Check);c.ProbeTransformationSpells(Check);c.ProbeForms(Check);c.ProbeMartialMagic(Check);c.ProbeTravel(Check);Messages.Clear();c.PreviewCircle();}
                if(frames==260 || frames==261)c.PreviewSeal();
                if(frames==261)Shot("CirclePlacement");
                if(frames==262)Shot("TeleportationCircle");
                if(frames==263)c.PreviewLoad();
                if(frames==265)Shot("LoadCircle");
                if(frames==266){c.CheckLoading(Check);c.ClearPreview();Find.Selector.Select(subject);c.OpenBook();CharacterSheet.ShowCircle(subject);}
                if(frames==268)Shot("CircleBook");
                if(frames==269)CharacterSheet.ShowGate(subject);
                if(frames==270)Shot("ArcaneGate");
                if(frames==271){((MainTabWindow_Inspect)MainButtonDefOf.Inspect.TabWindow).CloseOpenTab();
                    subject.drafter.Drafted=true;c.TrayBuild(Check);c.ProbeTrainedSave(Check);new Spellbook(c).ProbeFilters(Check);c.ShowTray(TrayKind.Martial);}
                if(frames==273)Shot("MartialTray");
                if(frames==274){Messages.Clear();c.ShowTray(TrayKind.Spells,true);}
                if(frames==278)Shot("SpellTray");
                if(frames==281){c.ShowTray(TrayKind.Reactions,true);Find.WindowStack.WindowOfType<CombatTray>().EditPolicy("shield");}
                if(frames==282){var picker=new WishCatalogue(c,true);picker.SelectItem(ThingDef.Named("MeleeWeapon_LongSword"));Find.WindowStack.Add(picker);}
                if(frames==284)Shot("ArtifactWish");
                if(frames==285){Find.WindowStack.WindowOfType<WishCatalogue>()?.Close();Find.WindowStack.Add(new ProphecyWindow(c,"divination",subject.Map,()=>{}));}
                if(frames==287)Shot("Prophecy");
                if(frames==288)Find.WindowStack.WindowOfType<ProphecyWindow>()?.Close();
                if(frames==289)Shot("ReactionTray");
                if(frames==291)c.ShowTray(TrayKind.Spells);
                if(frames==295)Shot("QuickSpells");
                if(frames==296){Messages.Clear();Find.WindowStack.WindowOfType<CombatTray>()?.Close();CharacterSheet.Open(subject,SheetPage.Saves);}
                if(frames==299)Shot("SavingThrows");
                if(frames==301){Messages.Clear();Find.WindowStack.WindowOfType<CombatTray>()?.Close();c.OpenBook();}
                if(frames==303)Shot("LiveSpellbook");
                if(frames==304){Messages.Clear();CharacterSheet.ShowReturns(subject);}
                if(frames==305)Shot("Necromancy");

                if(frames==306)CharacterSheet.ShowConjuration(subject);
                if(frames==308)Shot("Conjuration");
                if(frames==309)CharacterSheet.ShowHold(subject);
                if(frames==310)Shot("HoldPerson");
                if(frames==311){
                    CharacterSheet.Open(subject,SheetPage.Scores);
                }
                if(frames==312)Shot("CharacterHub");
                if(frames==313){
                    ((MainTabWindow_Inspect)MainButtonDefOf.Inspect.TabWindow).CloseOpenTab();
                    c.WardDemo();
                    Find.CameraDriver.SetRootPosAndSize(subject.DrawPos,11f);
                }
                if(frames==319)Shot("Aura");
                if(frames==321){c.ClearDemo();c.ProbeMartial(Check);c.ProbeCombat(Check);c.ProbeWeave(Check);c.StartRanged(Check);
                    startTick=GenTicks.TicksGame;
                    Find.TickManager.CurTimeSpeed=TimeSpeed.Normal;}
                if(endDemo>0 && frames==endDemo){Shot("Wards");}
                if(endDemo>0 && frames==endDemo+4)frames=3000;
                if(frames>321 && endDemo==0){
                    gunFired|=c.RifleBurst;
                    woven|=c.Woven;
                    if(frames%60==0 && !c.Released)Report(c.WeaveStatus);
                    if((gunFired && c.Released && woven) || GenTicks.TicksGame-startTick>550 || frames>1600){
                        Check(gunFired,"Live rifle burst");
                        Check(woven && c.Released,"Fire Bolt interleaves with live rifle recovery");
                        Find.Selector.ClearSelection();
                        c.ShowStatusSamples();
                        Find.CameraDriver.SetRootPosAndSize(subject.DrawPos+new UnityEngine.Vector3(1,0,-3),11f);
                        endDemo=frames+65;
                    }
                }
            }
            if(reload && frames>12 && spellTarget!=null){
                int elapsed=GenTicks.TicksGame-startTick;
                if(!fired && elapsed>=66){fired=true;Shot("SpellRelease");}
                if(!impactShot && elapsed>82 && (spellTarget.Dead || spellTarget.health.summaryHealth.SummaryHealthPercent<initialHealth)){
                    impactShot=true;Shot("SpellImpact");
                }
                if(elapsed>140)Find.TickManager.CurTimeSpeed=TimeSpeed.Superfast;
            }
            if(reload && frames>12 && GenTicks.TicksGame-startTick>=750)
            {
                Check(!subject.GetComp<OriginComp>().Surging,"surge expires");
                Check(subject.GetComp<OriginComp>().Build.XP>=5,"game tick awards combat XP");
                Report("Friendly target health "+initialHealth+" to "+spellTarget.health.summaryHealth.SummaryHealthPercent);
                Report("Dead="+spellTarget.Dead+" conditions="+string.Join(",",spellTarget.health.hediffSet.hediffs.Select(x=>x.def.defName)));
                Check(spellTarget.Dead || spellTarget.health.summaryHealth.SummaryHealthPercent<initialHealth,"friendly fire reduced health");
                frames=3000;
            }
            if(frames>=(reload ? 2500 : 2000))
            {
                foreach(var msg in Log.Messages.Where(m=>m.type==LogMessageType.Error).Take(10)) Report("Error "+msg.text.Substring(0,Math.Min(500,msg.text.Length)));
                Report("Complete");UnityEngine.Application.Quit();
            }
        }
        catch(Exception e){ Report("Failure "+e); UnityEngine.Application.Quit(); }
    }
    AppearanceGallery appearanceGallery;
    public override void GameComponentUpdate()
    {
        // Dedicated GameComponents own these runs, even if -rimdndclass is also present.
        if(GenCommandLine.CommandLineArgPassed("rrindustry") || GenCommandLine.CommandLineArgPassed("rrguide"))return;
        if(GenCommandLine.CommandLineArgPassed("rrgallery")){
            try{
                appearanceGallery??=new AppearanceGallery();
                if(appearanceGallery.Update(++frames,s=>File.AppendAllText(Path.Combine(GenFilePaths.SaveDataFolderPath,"gallery.txt"),s+"\n")))
                    UnityEngine.Application.Quit();
            }catch(Exception ex){Log.Error(ex.ToString());UnityEngine.Application.Quit();}
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrdelegate")){ CheckDelegation();return; }
        if(GenCommandLine.CommandLineArgPassed("rrlanding")){ LandingChecks.Step();return; }
        if (GenCommandLine.CommandLineArgPassed("rimdndclass")) { ClassTest(); return; }
        if (GenCommandLine.CommandLineArgPassed("rimdndscreens")) { Capture(); return; }
        if (!GenCommandLine.CommandLineArgPassed("rimdndprobe") || ++frames > 160 || frames%40!=0) return;
        string file = Path.Combine(GenFilePaths.SaveDataFolderPath,"probe.txt");
        try
        {
            Pawn p = Find.CurrentMap.mapPawns.FreeColonists.First();
            if (frames==40)
            {
                Block b=p.GetComp<OriginComp>().Read();
                File.AppendAllText(file, $"Pawn {b.Pack()}  stats {Registry.Stats.Count}\n");
                foreach (var entry in Registry.Stats)
                {
                    if(entry.Value.Worker.IsDisabledFor(p)) continue;
                    float n=p.GetStatValue(entry.Value);
                    if (!float.IsFinite(n)) throw new Exception(entry.Key);
                    entry.Value.Worker.GetExplanationUnfinalized(StatRequest.For(p),ToStringNumberSense.Absolute);
                }
                Find.Selector.Select(p);
                if (InspectPaneUtility.OpenTab(typeof(AttributeTab)) is not AttributeTab) throw new Exception("Tab unavailable");
                File.AppendAllText(file,"Opened sheet\n");
            }
            if(frames==80)
            {
                var active = p.GetComp<OriginComp>().Read();
                RimDndMod.Settings.mode = WorldMode.Neutral;
                if (p.GetComp<OriginComp>().Read() != Block.Neutral) throw new Exception("Neutral mode");
                RimDndMod.Settings.mode = WorldMode.ClassesOnly;
                if (p.GetComp<OriginComp>().Read() != null) throw new Exception("Compatibility mode");
                RimDndMod.Settings.mode = WorldMode.Living;
                if (active != p.GetComp<OriginComp>().Read()) throw new Exception("Origin changed");
                File.AppendAllText(file,"Modes passed\n");
                GameDataSaveLoader.SaveGame("RimDND-Check");
            }
            if(frames==160)
            {
                foreach(var log in Log.Messages)
                    if(log.type.ToString()!="Message") File.AppendAllText(file,log.type+" "+log.text+"\n");
                File.AppendAllText(file,"Complete\n");
                UnityEngine.Application.Quit();
            }
        }
        catch (Exception e) { File.AppendAllText(file,e.ToString()+"\n"); }
    }
}
