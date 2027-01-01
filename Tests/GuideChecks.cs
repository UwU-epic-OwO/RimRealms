using System;
using System.IO;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

// Run -rrguide alone on a disposable autostart colony. For Simplified Chinese,
// set the profile language and add -rrchinese to verify it.
public sealed class GuideChecks : GameComponent
{
    public GuideChecks(Game game) {}
    int frame;
    sealed class WorldRules : Window {
        readonly RulesPanel panel=new();
        public override Vector2 InitialSize=>new(830,560);
        public void Quick(){
            HarmonyLib.AccessTools.Field(typeof(RulesPanel),"tab").SetValue(panel,4);
            HarmonyLib.AccessTools.Field(typeof(RulesPanel),"scroll").SetValue(panel,new Vector2(0,200));
        }
        public WorldRules()=>HarmonyLib.AccessTools.Field(typeof(RulesPanel),"tab").SetValue(panel,1);
        public override void DoWindowContents(Rect rect)=>panel.Draw(rect,RimDndMod.Settings);
    }
    static void CheckTerms(bool zh,Action<string> report){
        void Expect(string actual,string expected){
            if(actual!=expected)throw new Exception("Expected "+expected+" got "+actual);
        }
        foreach(var (id,school,cn,title) in new[]{
            ("Abjuration","Abjuration","防护","Abjurer"),("Conjurer","Conjuration","咒法","Conjurer"),
            ("Divination","Divination","预言","Diviner"),("Enchanter","Enchantment","惑控","Enchanter"),
            ("Evocation","Evocation","塑能","Evoker"),("Illusion","Illusion","幻术","Illusionist"),
            ("Necromancer","Necromancy","死灵","Necromancer"),("Transmuter","Transmutation","变化","Transmuter")}){
            Expect(DisplayText.Specialization(PathClass.Wizard,id),zh?cn+(id=="Necromancer"?"法师":"师"):title);
            Expect(DisplayText.School(school),zh?cn+"系":school);
            Expect(DisplayText.Get(school+" Savant"),zh?cn+"学者":school+" Savant");
            var page=new ClassWindow.SubclassPreview.Page(PathClass.Wizard,id);
            if(!page.entries.Exists(e=>e.title==DisplayText.Get(school+" Savant") && e.body.Contains("25%")))
                throw new Exception("Missing Savant percentage "+id);
        }
        Expect(DisplayText.Get("Divination"),zh?"预言术":"Divination");
        Expect(DisplayText.Get("Light"),zh?"光亮术":"Light");
        Expect(DisplayText.Specialization(PathClass.Cleric,"Light"),zh?"光明领域":"Light Domain");
        Expect(DisplayText.Get("Necromancer"),zh?"死灵法师":"Necromancer");
        Expect(DisplayText.Get(Effects.All["MentalBreakThreshold"].Format(-.05)),zh?"-5 百分点":"-5 pp");
        Expect(DisplayText.Get(Effects.All["CarryingCapacity"].Format(1.25)),"+25%");
        Expect(DisplayText.Get(Effects.All["MeleeHitChance"].Format(4)),zh?"+4 点":"+4 rating");
        report("OK eight schools, Savant percentages, spell and class names, stat units");
    }
    public override void GameComponentUpdate()
    {
        if(!GenCommandLine.CommandLineArgPassed("rrguide") || Current.ProgramState!=ProgramState.Playing) return;
        Find.TickManager.Pause();
        string dir = GenFilePaths.SaveDataFolderPath;
        void Report(string line) => File.AppendAllText(Path.Combine(dir,"guide.txt"),line+"\n");
        void Shot(string name) => ScreenCapture.CaptureScreenshot(Path.Combine(dir,name+".png"));
        try
        {
            ++frame;
            var def = DefDatabase<MainButtonDef>.GetNamed("RR_Guide");
            bool zh = GenCommandLine.CommandLineArgPassed("rrchinese");
            var guide = (MainTabWindow_Guide)def.TabWindow;
            if(frame==10)
            {
                if(!def.minimized || def.label!=(zh?"RimRealms 游戏指南":"RimRealms guide"))
                    throw new Exception("Wrong button or language "+def.label);
                foreach(string id in MainTabWindow_Guide.Chapters)
                {
                    string body = ("RR_Guide_"+id+"Text").Translate();
                    if(body.Split('\n').Length!=6 || body.StartsWith("RR_")) throw new Exception(id);
                }
                Report(def.label);
                CheckTerms(zh,Report);
                var lang=LanguageDatabase.activeLanguage;
                var errors=lang.loadErrors.Concat(lang.defInjections.SelectMany(d=>d.loadErrors)).ToArray();
                if(errors.Length!=0)File.WriteAllLines(Path.Combine(dir,"guide-translations.txt"),errors);
                Find.MainTabsRoot.SetCurrentTab(def);
            }
            if(frame==16) Shot("Guide");
            if(frame==20 || frame==30 || frame==40 || frame==50)
            {
                string query = frame==20 ? (zh?"训练木人":"DUMMY") : frame==30?"zzzxxyy":frame==50?(zh?"公告板":"notice board"):"";
                guide.Filter(query);
                string title = guide.CurrentTitle;
                string expected = frame==20 ? (zh?"练习场":"Practice range") : frame==30?null:(zh?"落地第一天":"Your first day");
                if(frame==50) expected = DefDatabase<ThingDef>.GetNamedSilentFail("RR_NoticeBoard")==null
                    ? null : (zh?"冒险者公会":"Adventurers’ Guild");
                if(title!=expected) throw new Exception("Expected "+expected+" got "+title);
                Report("OK "+query+" → "+title);
            }
            if(frame==26) Shot("Practice");
            if(frame==36) Shot("Empty");
            if(frame==56) Shot("Guild");
            if(frame==60) guide.Filter(zh?"成长规划":"build plans");
            if(frame==66) Shot("Plan");
            if(frame==70) guide.Filter(zh?"维生术":"Spare the Dying");
            if(frame==76) Shot("Healing");
            if(frame==80) guide.Filter(zh?"知敌":"Know Your Enemy");
            if(frame==86) Shot("Raid");
            if(frame>=90){
                var chapters=new[]{"Contracts","Frontier","Repeats","FieldJobs","Dungeons","Finds","Caverns","Runes","Tools","Relations","Ancestry","Beasts","Defense","Colony","Industry","Tuning","Service","Auto","Classes","Retrain","Book","Scores","Aim","Delegate","Combat"};
                int index=(frame-90)/10;
                if(index>=chapters.Length){
                    if(frame==90+10*chapters.Length){
                        if(GenCommandLine.CommandLineArgPassed("rrbridge") &&
                            (!Translator.TryTranslate("RR_AncestriesMigration",out var notice) ||
                            !notice.ToString().Contains(zh?"旧版族裔扩展":"old Ancestries add-on")))
                            throw new Exception("Missing migration notice");
                        Report("Bestiary encounters="+SetupControls.BestiaryEncounters+" species="+Bestiary.Entries.Length);
                        if(Bestiary.Entries.Length!=8 || DefDatabase<MainButtonDef>.GetNamedSilentFail("RR_FieldJournal")==null ||
                            GenCommandLine.CommandLineArgPassed("rrlegacycore") && SetupControls.BestiaryEncounters)
                            throw new Exception("Unexpected Bestiary content or migration default");
                        if(GenCommandLine.CommandLineArgPassed("rrbeastbridge") &&
                            (!Translator.TryTranslate("RR_BestiaryMigration",out var message) ||
                            !message.ToString().Contains(zh?"旧版怪物图鉴":"old Bestiary")))
                            throw new Exception("Missing Bestiary migration notice");
                        Find.MainTabsRoot.EscapeCurrentTab();
                        Find.WindowStack.Add(new WorldRules());
                        Report("Native lineages="+SetupControls.NativeLineages+" families="+AncestryGeneration.Families.Length);
                        if(GenCommandLine.CommandLineArgPassed("rrlegacycore") && SetupControls.NativeLineages)
                            throw new Exception("Unexpected extra rolls in a legacy colony");
                        if(AncestryGeneration.Families.Length!=(ModsConfig.BiotechActive?11:0) ||
                           (DefDatabase<GeneDef>.GetNamedSilentFail("RR_Stocky")!=null)!=ModsConfig.BiotechActive)
                            throw new Exception("Unexpected ancestry content");
                        if(GenCommandLine.CommandLineArgPassed("rrsaveguide"))GameDataSaveLoader.SaveGame("GuideMigration");
                    }
                    if(frame==96+10*chapters.Length)Shot("WorldRules");
                    if(frame==99+10*chapters.Length)Find.WindowStack.WindowOfType<WorldRules>().Quick();
                    if(frame==104+10*chapters.Length)Shot("Pyramid");
                    if(frame==106+10*chapters.Length)RimDndMod.Settings.RaidSize=-100;
                    if(frame==110+10*chapters.Length)Shot("SmallerRaid");
                    if(frame==112+10*chapters.Length)RimDndMod.Settings.RaidSize=100;
                    if(frame==116+10*chapters.Length)Shot("LargerRaid");
                    int stage=frame-10*chapters.Length;
                    if(stage==118){
                        Find.WindowStack.WindowOfType<WorldRules>().Close();
                        var owner=Find.CurrentMap.mapPawns.FreeColonistsSpawned[0].GetComp<OriginComp>();
                        ClassWindow.Browse(owner,PathClass.Wizard,"Divination");
                    }
                    if(stage==125)Shot("WizardSchools");
                    if(stage==128){
                        Find.WindowStack.WindowOfType<ClassWindow.SubclassPreview>().Close();
                        var raid=new RaidSettings(RimDndMod.Settings);
                        HarmonyLib.AccessTools.Field(typeof(RaidSettings),"tab").SetValue(raid,1);
                        var schools=(string[])HarmonyLib.AccessTools.Field(typeof(RaidSettings),"schools").GetValue(raid);
                        HarmonyLib.AccessTools.Field(typeof(RaidSettings),"school").SetValue(raid,Array.IndexOf(schools,"Divination")+1);
                        Find.WindowStack.Add(raid);
                    }
                    if(stage==135)Shot("RaidSchools");
                    if(stage==138){Report("PASS"); Application.Quit();}
                    return;
                }
                string id=chapters[index];
                if(frame%10==0){
                    string name=("RR_Guide_"+id).Translate();
                    // The Chinese Classes title also appears in the first chapter.
                    guide.Filter(id=="Retrain"?(zh?"按用途或属性筛选":"Filter by role or ability"):
                        id=="Classes"?(zh?"恢复原来的勾选":"regain their checkmarks"):
                        id=="Auto"?(zh?"指定法术目标":"Choose a spell target"):
                        id=="Scores"?(zh?"悬停在属性上":"Hover over an ability during"):
                        id=="Book"?(zh?"法师免费抄录":"Wizard school copies"):
                        id=="Aim"?(zh?"打断瞄准":"interrupt aiming"):name);
                    bool installed=id switch{
                        "Ancestry"=>ModsConfig.BiotechActive,
                        "Beasts"=>true,
                        "Book" or "Auto" or "Classes" or "Retrain" or "Aim" or "Scores" or "Delegate" or "Combat"=>true,
                        _=>DefDatabase<ThingDef>.GetNamedSilentFail("RR_NoticeBoard")!=null
                    };
                    if(installed!=(guide.CurrentTitle==name))throw new Exception(id+" selected "+guide.CurrentTitle);
                    Report("OK "+id+" visible="+installed);
                }
                if(frame%10==6)Shot(id);
            }
        }
        catch(Exception e) { Report("FAIL "+e); Application.Quit(); }
    }
}
