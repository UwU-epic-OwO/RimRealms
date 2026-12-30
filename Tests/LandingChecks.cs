using System;
using System.IO;
using System.Linq;
using System.Reflection;
using RimWorld;
using Verse;

namespace RimDND;

// Run -rrlanding with a clean save-data directory. Add -rrframeworks to verify the Workshop pair.
internal static class LandingChecks
{
    static readonly string dir=GenFilePaths.SaveDataFolderPath;
    static readonly int[] ids=new int[2];
    static readonly string[] expected=new string[2],final=new string[2];
    static int frame,stage;
    static bool done;
    static void Report(string msg)=>File.AppendAllText(Path.Combine(dir,"landing.txt"),msg+"\n");
    static void Check(bool ok,string msg){if(!ok)throw new InvalidOperationException(msg);Report("OK "+msg);}
    static void Shot(string name)=>UnityEngine.ScreenCapture.CaptureScreenshot(Path.Combine(dir,name+".png"));
    static void Fail(Exception e){done=true;Report("Failure "+e);UnityEngine.Application.Quit();}
    static void Field(Page page,string key,object value)=>page.GetType().GetField(key,BindingFlags.NonPublic|BindingFlags.Instance).SetValue(page,value);
    static void Next(Page page){
        var flags=BindingFlags.Instance|BindingFlags.NonPublic;
        if((bool)page.GetType().GetMethod("CanDoNext",flags).Invoke(page,null))
            page.GetType().GetMethod("DoNext",flags).Invoke(page,null);
    }
    internal static void Start(){
        try{
            Report("New Crashlanded scenario");
            if(GenCommandLine.CommandLineArgPassed("rrframeworks"))FrameworkChecks.Verify(Check,Report);
            Check(Find.UIRoot!=null && Find.WindowStack!=null,"Entry UI ready");
            Check(ScenarioDefOf.Crashlanded?.scenario!=null,"Crashlanded available");
            var source=new Page_SelectScenario();
            Page_SelectScenario.BeginScenarioConfiguration(ScenarioDefOf.Crashlanded.scenario,source);
            Check(source.next!=null,"Scenario pages built");
            Find.WindowStack.Add(source.next);
            var o=RimDndMod.Settings;
            o.heroicRolls=true;o.pointBuy=true;o.buyBudget=27;o.setupAccess=ScoreAccess.Unlimited;o.joinAccess=ScoreAccess.Once;
        }catch(Exception e){Fail(e);}
    }
    internal static void Step(){
        if(done || LongEventHandler.AnyEventNowOrWaiting)return;
        try{
            var stack=Find.WindowStack;
            var page=stack.Windows.OfType<Page>().LastOrDefault();
            frame++;
            if(frame==2)Report(stage+" "+page?.GetType().Name+" "+Current.ProgramState);
            if(frame>1800)throw new Exception("Stuck "+stage+" "+string.Join(",",stack.Windows.Select(w=>w.GetType().Name)));
            if(frame<12)return;
            if(stage==0 && page is Page_SelectStoryteller story){
                if(frame==12){
                    Check(stack.WindowOfType<RulesWindow>()!=null,"Storyteller opens Quick start");
                    Check(SetupControls.CurrentOptions!=null && RimDndMod.Settings!=RimDndMod.Defaults,"Setup edits a colony draft");
                    Check("RR_Quick".Translate().ToString()==(GenCommandLine.CommandLineArgPassed("rrchinese")?"快速开始":"Quick start"),"Setup language");
                    Shot("FirstRules");
                }
                if(frame==18)stack.WindowOfType<RulesWindow>().Close(false);
                if(frame==24)Shot("Story");
                if(frame<28)return;
                Check(!stack.IsOpen<RulesWindow>(),"Popup stays closed");
                if(GenCommandLine.CommandLineArgPassed("rrsetupOnly")){done=true;Report("Setup complete");UnityEngine.Application.Quit();return;}
                Field(story,"difficulty",DifficultyDefOf.Easy);
                Field(story,"difficultyValues",new Difficulty(DifficultyDefOf.Easy));
                Find.GameInitData.permadeathChosen=true;
                Next(page);stage++;frame=0;
            }else if(stage==1 && page is Page_CreateWorldParams world){
                Field(world,"seedString","Moonrise");
                Field(world,"planetCoverage",0.05f);
                Next(page);stage++;frame=0;
            }else if(stage==2 && page is Page_SelectStartingSite){
                Find.GameInitData.ChooseRandomStartingTile();
                Find.WorldInterface.SelectedTile=Find.GameInitData.startingTile;
                Next(page);stage++;frame=0;
            }else if(stage==3 && page is Page_SelectStartingSite && stack.WindowOfType<Dialog_MessageBox>() is { } siteWarning){
                // Skip sites that require extra confirmation in the disposable scenario.
                siteWarning.Close(false);stage=2;frame=0;
            }else if(stage==3 && page is Page_ConfigureStartingPawns roster){
                var candidate=CreationStrip.Candidate(roster);
                var pawns=Find.GameInitData.startingAndOptionalPawns;
                var editor=stack.WindowOfType<ScoreWindow>();
                if(frame==12){
                    Check(candidate!=null && pawns.Count>=3 && pawns.All(p=>!p.Spawned),"Vanilla pre-map candidates and RimRealms controls");
                    roster.SelectPawn(pawns[0]);
                }
                if(frame==18)stack.Add(new RulesWindow());
                if(frame==26)Shot("CreationRules");
                if(frame==32)stack.WindowOfType<RulesWindow>().Close();
                for(int i=0;i<2;i++){
                    int n=frame-i*28;
                    var p=pawns[i];var c=p.GetComp<OriginComp>();
                    if(n==38){
                        roster.SelectPawn(p);
                        Check(CreationStrip.Candidate(roster)==p,"Selected "+p.LabelShort);
                        c.OpenScores(true);
                    }
                    if(n==41){
                        Check(editor!=null,"Editor open");
                        if(i==0){
                            editor.Select(ScoreSource.Buy);
                            int[] target={15,14,13,12,10,8};
                            for(int a=0;a<6;a++)for(int v=8;v<target[a];v++)editor.Adjust(a,1);
                            Check(editor.Values.SequenceEqual(target),"27 point array");
                        }else{
                            editor.Select(ScoreSource.Roll);
                            int j=Enumerable.Range(1,5).First(k=>editor.Values[k]!=editor.Values[0]);
                            editor.Swap(0);editor.Swap(j);
                        }
                    }
                    if(n==48)Shot(i==0?"BuyScores":"RollScores");
                    if(n==54){
                        Check(editor.Apply() && c.Read().Base.SequenceEqual(editor.Values),"Applied "+p.LabelShort);
                        ids[i]=p.thingIDNumber;expected[i]=c.Read().Pack();final[i]=string.Join(",",c.Read().Scores);
                        Report("Before "+ids[i]+" "+p.LabelShort+" "+expected[i]+" final "+string.Join(",",c.Read().Scores));
                        editor.Close();
                    }
                }
                if(frame==84)roster.SelectPawn(pawns[0]);
                if(frame==87)Shot("StartingScores");
                if(frame==90){
                    Next(roster);stage++;frame=0;
                }
            }else if(stage==4 && Current.ProgramState==ProgramState.Playing && Find.CurrentMap!=null){
                stack.WindowOfType<Dialog_NodeTree>()?.Close();
                var pawns=Find.CurrentMap.mapPawns.FreeColonistsSpawned;
                if(!ids.All(id=>pawns.Any(p=>p.thingIDNumber==id))){
                    Find.TickManager.CurTimeSpeed=TimeSpeed.Fast;return;
                }
                Find.TickManager.Pause();
                for(int i=0;i<2;i++){
                    var p=pawns.Single(x=>x.thingIDNumber==ids[i]);var c=p.GetComp<OriginComp>();
                    Report("Landed "+ids[i]+" "+p.LabelShort+" "+c.Read().Pack()+" final "+string.Join(",",c.Read().Scores));
                    Check(c.Read().Pack()==expected[i] && string.Join(",",c.Read().Scores)==final[i] && c.ScoreAccessNow(false) && c.Offer(false)==null,"Scores and unused joining allowance for "+p.LabelShort);
                    if(i==0){Find.Selector.ClearSelection();Find.Selector.Select(p);InspectPaneUtility.OpenTab(typeof(AttributeTab));}
                }
                stage++;frame=0;
            }else if(stage==5){
                if(frame==12)Shot("JoinScores");
                if(frame==14){
                    var other=Find.CurrentMap.mapPawns.FreeColonistsSpawned.Single(x=>x.thingIDNumber==ids[1]);
                    Find.Selector.ClearSelection();Find.Selector.Select(other);InspectPaneUtility.OpenTab(typeof(AttributeTab));
                }
                if(frame==18)Shot("LandedRoll");
                if(frame==20){
                    for(int i=0;i<2;i++){
                        var p=Find.CurrentMap.mapPawns.FreeColonistsSpawned.Single(x=>x.thingIDNumber==ids[i]);
                        var c=p.GetComp<OriginComp>();
                        c.OpenScores();
                        var editor=stack.WindowOfType<ScoreWindow>();
                        editor.Select(ScoreSource.Roll);
                        Check(editor.Values.SequenceEqual(c.RequestRoll(false)) && editor.Apply() &&
                            c.Read().Base.SequenceEqual(editor.Values) && c.RequestRoll(false)==null && !c.MayEditScores(false),"One free roll consumed for "+p.LabelShort);
                        editor.Close();
                    }
                    if(GenCommandLine.CommandLineArgPassed("rrpsi"))
                        Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p.Awake() && !p.Downed && !p.WorkTagIsDisabled(WorkTags.Violent) && p.GetStatValue(StatDefOf.PsychicSensitivity)>0).GetComp<OriginComp>().CheckPsi(Check,Report);
                    done=true;Report("Landing complete");UnityEngine.Application.Quit();
                }
            }
        }catch(Exception e){Fail(e);}
    }
}
