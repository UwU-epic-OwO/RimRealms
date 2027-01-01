using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEngine;
using Verse;
using RimWorld;

namespace RimDND;

public sealed partial class ClassWindow
{
    internal static ClassWindow GrantSample(OriginComp owner,PathClass path,string branch,int level,string key){
        var draft=OriginComp.GiftDraft(path,branch,level);
        return new ClassWindow(owner,OriginComp.GiftDraft(path,branch,level-1),_=>{}){choiceDraft=draft,selectedKey=key};
    }
}

public sealed partial class OriginComp
{
    internal void AuditSpells(string dir,ClassWindow.TipSamples samples){
        ProbeSpellInventory((ok,error)=>{if(!ok)throw new Exception(error);},msg=>File.WriteAllText(Path.Combine(dir,"inventory.txt"),msg));
        build=AdventurerDraft(PathClass.Warlock,12,false,Enumerable.Repeat(16,6).ToArray());
        Invalidate();
        string pact=DisplayText.Get(SpellSummary(DivineIndex("rebuke"),1));
        if(PreviewSpellRank("rebuke",1)!=5 || !pact.Contains("151"))throw new Exception("Pact "+pact);
        File.WriteAllText(Path.Combine(dir,"pact.txt"),pact);
        build=AdventurerDraft(PathClass.Wizard,20,false,Enumerable.Repeat(16,6).ToArray());
        Invalidate();
        var rows=new List<string>();
        var commands=SpellActions().ToLookup(a=>a.Id);
        bool zh=GenCommandLine.CommandLineArgPassed("rrchinese");
        if(DisplayText.School("Evocation")!=(zh?"塑能系":"Evocation"))throw new Exception("Wrong language");
        var ranks=new List<string>();
        string T(string s)=>DisplayText.Get(s??"")?.Replace("\n","|");
        for(int i=0;i<Pages.Length;i++){
            var p=Pages[i];
            string Facts(IEnumerable<(string label,string value)> fields)=>string.Join(";",fields.Select(x=>T(x.label)+"="+T(x.value)));
            var a=commands[p.id].FirstOrDefault()??DivineButton(i,TrayKind.Spells,false);
            if(Blast(p.id) || StrikeUpcast(p.id) || p.id is "daggers" or "rebuke"){
                for(int slot=p.rank;slot<=(p.id=="rebuke"?5:9);slot++)
                    ranks.Add(p.id+"\t"+slot+"\t"+T(RankLabel(p.id,slot)));
            }
            if(p.id is "fireball" or "poisonSpray" or "sicknessRay")
                samples.Add(DisplayText.Get(p.name+"\n"+a.Description+"\n\n"+a.Policy));
            rows.Add(string.Join("\t",p.id,p.rank,T(p.name),DisplayText.School(p.school),Facts(SpellFacts(i)),T(SpellProse(i)),Facts(SpellNotes(i)),T(a.Description),a.CanAuto?T(a.Policy):""));
        }
        File.WriteAllLines(Path.Combine(dir,"spells.tsv"),rows);
        File.WriteAllLines(Path.Combine(dir,"ranks.tsv"),ranks);
        if(!RankLabel("fireball",9).Contains("116") || !RankLabel("sicknessRay",5).Contains("35%") ||
            !RankLabel("daggers",3).Contains("48") || !RankLabel("magicMissile",9).Contains("11") ||
            !RankLabel("chainLightning",9).Contains("6") || !GiantDescription("Goliath","Storm").Contains("46"))
            throw new Exception("Incorrect slot, secondary target or lineage values");
        foreach(string id in new[]{"fireball","magicMissile","sicknessRay"})
            samples.Add(DisplayText.Get(Pages[DivineIndex(id)].name)+"\n"+string.Join("\n",ranks.Where(r=>r.StartsWith(id+"\t")).Select(r=>r.Split('\t')[2])));
        rows.Clear();
        foreach(var (family,options) in paths.Concat(alliedPaths))
            foreach(string path in options)rows.Add(string.Join("\t",family,path,T(family),AttributeTab.BranchName(family,path),T(HeritageText(family,path)),T(AttributeTab.Milestones(family,path))));
        foreach(var x in DefDatabase<XenotypeDef>.AllDefsListForReading)
            if(VanillaLineages.For(x.defName) is {} gift)
                rows.Add(string.Join("\t",x.defName,"",gift.Label,gift.Description,gift.Power,gift.Effect));
        File.WriteAllLines(Path.Combine(dir,"origin.tsv"),rows);
        if(rows.Concat(ranks).Any(r=>r.Contains("{0}") || r.Contains("RR_")))throw new Exception("Unresolved origin or rank key");
    }
    internal void AuditBranch(List<string> rows){
        build=AdventurerDraft(PathClass.Wizard,20,false,Enumerable.Repeat(16,6).ToArray());
        Invalidate();
        string family=HeritageName??throw new Exception("Missing heritage "+Caster.genes.Xenotype.defName);
        foreach(var option in OptionsForFamily(family)){
            chosenFamily=family;chosenPath=option;
            foreach(var action in GiantActions().Concat(FolkActions()).Concat(JoeActions()))
                rows.Add(family+"\t"+option+"\t"+(DisplayText.Get(action.Name)+" · "+DisplayText.Get(action.Description)+" | "+DisplayText.Get(action.Policy)).Replace("\n","|"));
            foreach(var p in Pages.Where(p=>LineageSpell(p.id))){
                string name=DisplayText.Get(p.name);
                if(family!="Aasimar" && !HeritageText(family,option).Contains(name))throw new Exception("Missing "+name);
                rows.Add(family+"\t"+option+"\t"+name+"\t"+DisplayText.Get(LineageStatus(p.id,p.rank)));
            }
        }
    }
}

public sealed class SpellCardChecks : GameComponent
{
    public SpellCardChecks(Game game){}
    int frame;
    ClassWindow.TipSamples tips;
    Window book;
    OriginComp owner;
    readonly List<Pawn> branches=new();
    sealed class BranchPreview : Window {
        readonly AttributeTab sheet=new();
        readonly Pawn pawn;
        internal BranchPreview(Pawn p){pawn=p;}
        public override Vector2 InitialSize=>new(Math.Min(790,UI.screenWidth-50),Math.Min(550,UI.screenHeight-70));
        public override void DoWindowContents(Rect rect){
            using var palette=pawn.GetComp<OriginComp>().PawnStyle.Enter();
            sheet.DrawEmbedded(pawn,rect,3);
        }
    }
    sealed class Preview : Window {
        readonly Spellbook page;
        public Preview(OriginComp c){page=new Spellbook(c);page.ShowSchool("Evocation","fireball");}
        public override Vector2 InitialSize=>new(Math.Min(1000,UI.screenWidth-50),Math.Min(670,UI.screenHeight-70));
        public override void DoWindowContents(Rect rect){
            try{page.Draw(rect);}finally{Text.WordWrap=true;}
        }
    }
    public override void GameComponentUpdate(){
        if(!GenCommandLine.CommandLineArgPassed("rrspellcards") || Current.ProgramState!=ProgramState.Playing)return;
        Find.TickManager.Pause();
        string dir=GenFilePaths.SaveDataFolderPath;
        try{
            if(++frame==6){
                var map=Find.CurrentMap;
                var first=map.mapPawns.FreeColonistsSpawned.First();
                owner=first.GetComp<OriginComp>();
                tips=new ClassWindow.TipSamples();
                owner.AuditSpells(dir,tips);
                var powers=new List<string>();
                Current.Game.GetComponent<SetupControls>().nativeLineages=true;
                foreach(string family in new[]{"Elf","Tiefling","Gnome","Goliath","Dragonborn","Aasimar","Dwarf","Orc","Halfling","Goblin","Kobold"}){
                    var x=DefDatabase<XenotypeDef>.GetNamed("RR_"+family);
                    var pawn=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                        forceGenerateNewPawn:true,fixedBiologicalAge:27,forcedXenotype:x));
                    GenSpawn.Spawn(pawn,CellFinder.RandomClosewalkCellNear(first.Position,map,10),map);
                    pawn.GetComp<OriginComp>().AuditBranch(powers);
                    if(family is "Tiefling" or "Goliath" or "Dragonborn")branches.Add(pawn);
                }
                File.WriteAllLines(Path.Combine(dir,"powers.tsv"),powers);
                book=new Preview(owner);
                Find.WindowStack.Add(book);
            }
            if(frame==20)ScreenCapture.CaptureScreenshot(Path.Combine(dir,"Book.png"));
            if(frame==26){book.Close();Find.WindowStack.Add(tips);}
            if(frame==40)ScreenCapture.CaptureScreenshot(Path.Combine(dir,"Tips.png"));
            if(frame==45)tips.Close();
            if(frame>=46 && frame<76){
                int i=(frame-46)/10;
                if(frame%10==6){book=new BranchPreview(branches[i]);Find.WindowStack.Add(book);}
                if(frame%10==2)ScreenCapture.CaptureScreenshot(Path.Combine(dir,"Branch"+i+".png"));
                if(frame%10==4)book.Close();
            }
            if(frame==76 || frame==88 || frame==100){
                book=frame==76?ClassWindow.GrantSample(owner,PathClass.Druid,"Land",3,Progression.LandKey):
                    frame==88?ClassWindow.GrantSample(owner,PathClass.Bard,"Lore",6,"Magical Discoveries I"):
                    new ClassWindow.SubclassPreview(owner,PathClass.Cleric,"Life",null);
                Find.WindowStack.Add(book);
            }
            if(frame is 84 or 96 or 108)ScreenCapture.CaptureScreenshot(Path.Combine(dir,frame==84?"Land.png":frame==96?"Lore.png":"Life.png"));
            if(frame is 86 or 98 or 110)book.Close();
            if(frame==112){
                foreach(string file in new[]{"spells","ranks","powers","origin"}){
                    foreach(string row in File.ReadLines(Path.Combine(dir,file+".tsv"))){
                        string value=string.Join(" ",row.Split('\t').Skip(2));
                        if(value.Contains("{0}") || value.Contains("RR_") || GenCommandLine.CommandLineArgPassed("rrchinese") &&
                            System.Text.RegularExpressions.Regex.IsMatch(value,"[A-Za-z]{4,}"))throw new Exception("Untranslated "+row);
                    }
                }
                File.WriteAllText(Path.Combine(dir,"cards.txt"),"PASS");
                Application.Quit();
            }
        }catch(Exception ex){File.WriteAllText(Path.Combine(dir,"cards.txt"),"FAIL "+ex);Application.Quit();}
    }
}
