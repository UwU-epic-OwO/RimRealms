using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void FeatFixture(int level){
        build=new Progression{XP=355000};
        for(int n=1;n<=level;n++)
            if(!build.Take(PathClass.Fighter,n==1?"Athletics":"",n==1?"Dueling":"",n==3?"Champion":""))throw new Exception("Fighter "+n);
        if(!build.SetGrant("Origin","Tough"))throw new Exception("Origin");
        build.XP=build.Cost;
        Invalidate();
    }
}

public sealed partial class ClassWindow
{
    string beforePreview;
    internal void InspectBrowser(int frame,Action<bool,string> check){
        const string master="Great Weapon Master";
        switch(frame){
            case 16:
                beforePreview=Build.Pack();
                SetStep(Step.Feat);
                check(FB("Title")==(GenCommandLine.CommandLineArgPassed("rrchinese")?"选择专长":"Choose a feat"),"Language");
                check(browser.improvement.Available && browser.Results().All(e=>e.id!="Tough"),"Availability");
                browser.query=DisplayText.Get(master);
                check(browser.Results().Any(e=>e.id==master),"Localized search");
                browser.query="";
                browser.Preview(browser.Results().First());
                break;
            case 26:
                browser.role=Role.Combat;
                browser.score="STR";
                browser.Preview(browser.Results().Single(e=>e.id==master));
                check(browser.Results().Contains(browser.focus) && browser.Results().All(e=>e.scores.Contains("STR")),"Filters");
                break;
            case 36:
                browser.available=false;
                browser.role=0;browser.score="";
                browser.Preview(browser.Results().Single(e=>e.id=="Tough"));
                ConfirmFeat();
                check(browser!=null && feat=="","Cannot confirm unavailable feat");
                break;
            case 46:
                browser=null;
                check(feat=="" && Build.Pack()==beforePreview,"Back without mutation");
                SetStep(Step.Feat);
                browser.Preview(browser.Results().Single(e=>e.id==master));
                ConfirmFeat();
                check(browser==null && feat==master && Ready && Build.Pack()==beforePreview,"Staged only");
                break;
            case 54:
                check(ReviewChoices() && Build.FeatAt(4)==master && Build.Grant("Score "+master)=="STR","Confirm level and +1 STR");
                comp.FeatFixture(3);
                break;
            case 56:
                SetStep(Step.Feat);
                browser.Preview(browser.improvement);
                ConfirmFeat();
                check(feat==ClassCatalog.Improvement && Ready,"Ability improvement");
                revising=true;BeginDraft();
                OpenFeats(GrantRows().Single(r=>r.id=="Origin"));
                check(browser.origin && browser.entries.Length==ClassCatalog.Origins.Length,"Origin");
                break;
            case 66:
                browser.Preview(browser.Results().First(e=>e.id=="Alert"));
                ConfirmFeat();
                check(choiceDraft.Origin=="Alert" && Build.Pack()==beforePreview,"Retrain origin in draft");
                break;
            case 76:
                selectedKey="Feat 4";
                OpenFeats(GrantRows().Single(r=>r.id==selectedKey));
                browser.Preview(browser.Results().Single(e=>e.id==master));
                ConfirmFeat();
                check(choiceDraft.FeatAt(4)==master && Build.FeatAt(4)=="","Retraining draft");
                break;
            case 86:
                SetStep(Step.Feat);
                check(browser.boon && browser.improvement==null && browser.Results().All(e=>e.id!="Boon of Spell Recall"),"Boon eligibility");
                browser.Preview(browser.Results().Single(e=>e.id=="Boon of Fortitude"));
                break;
            case 96:
                ConfirmFeat();
                check(feat=="Boon of Fortitude" && Ready,"Stage boon");
                break;
        }
    }
}

public sealed class FeatBrowserChecks : GameComponent
{
    public FeatBrowserChecks(Game game){}
    int frame;
    ClassWindow editor;
    ClassWindow.TipSamples tips;
    void Report(string line)=>File.AppendAllText(Path.Combine(GenFilePaths.SaveDataFolderPath,"feat.txt"),line+"\n");
    void Check(bool ok,string label){if(!ok)throw new Exception(label);Report("OK "+label);}
    public override void GameComponentUpdate(){
        if(!GenCommandLine.CommandLineArgPassed("rrfeatpage") || Current.ProgramState!=ProgramState.Playing)return;
        Find.TickManager.Pause();
        try{
            frame++;
            if(frame is 6 or 75 or 85){
                editor?.Close();
                var c=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First().GetComp<OriginComp>();
                c.FeatFixture(frame==6?3:frame==75?4:18);
                if(frame==75){ClassWindow.EditChoices(c,null);editor=Find.WindowStack.WindowOfType<ClassWindow>();}
                else Find.WindowStack.Add(editor=new ClassWindow(c));
            }
            editor?.InspectBrowser(frame,Check);
            if(frame%10==2 && frame>=12 && frame<=92){
                string name=new[]{"Review","Grid","Filter","Locked","Staged","Origin","Ledger","Retrained","Boon"}[frame/10-1];
                ScreenCapture.CaptureScreenshot(Path.Combine(GenFilePaths.SaveDataFolderPath,name+".png"));
            }
            if(GenCommandLine.CommandLineArgPassed("rrtips")){
                if(frame==19){tips=new ClassWindow.TipSamples();editor.PreviewAthlete();}
                if(frame is 19 or 62 or 89)editor.AuditTips(tips,Report);
                if(frame==97)editor.InspectPath();
                if(frame==102)ScreenCapture.CaptureScreenshot(Path.Combine(GenFilePaths.SaveDataFolderPath,"Path.png"));
                if(frame==103)Find.WindowStack.Add(tips);
                if(frame==108)ScreenCapture.CaptureScreenshot(Path.Combine(GenFilePaths.SaveDataFolderPath,"Tips.png"));
            }
            if(frame==110){
                foreach(var m in Log.Messages.Where(m=>m.type==LogMessageType.Error))throw new Exception(m.text);
                Report("PASS");Application.Quit();
            }
        }catch(Exception e){Report("FAIL "+e);Application.Quit();}
    }
}
