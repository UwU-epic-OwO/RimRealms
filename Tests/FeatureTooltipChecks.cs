using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using Verse;

namespace RimDND;

public static partial class ClassCatalog
{
    internal static IEnumerable<Feature> TooltipChoices=>choices.Values;
}

public sealed partial class ClassWindow
{
    internal sealed class TipSamples : Window
    {
        readonly List<ActiveTip> cards=new();
        public override Vector2 InitialSize=>new(UI.screenWidth-48,UI.screenHeight-90);
        internal void Add(string tip)=>cards.Add(new ActiveTip(new TipSignal(tip)));
        public override void DoWindowContents(Rect rect){
            for(int i=0;i<cards.Count;i++)
                cards[i].DrawTooltip(new Vector2(18+i%3*rect.width/3,20+i/3*rect.height/2));
        }
    }

    // Compare live card text with the underlying catalog, including signed
    // modifiers appended after the translated paragraph and any +1 choice.
    internal void AuditTips(TipSamples samples,Action<string> report){
        int count=0,rates=0,hits=0;
        void Check(ClassCatalog.Feature f,string tip){
            count++;
            void Fail(string problem)=>throw new Exception($"{f.Name} {problem}: {tip}");
            if(Regex.IsMatch(tip,@"\{\d+[^}]*\}|RRText_|RR_"))Fail("unresolved text");
            var actual=Regex.Matches(tip,@"\d+(?:\.\d+)?%").Select(m=>m.Value).OrderBy(x=>x);
            var expected=Regex.Matches(f.Description,@"\d+(?:\.\d+)?%").Select(m=>m.Value)
                .Concat(f.Changes.Values.Select(v=>Math.Abs(v)+"%")).OrderBy(x=>x);
            if(!actual.SequenceEqual(expected))Fail("percentages");
            foreach(var (key,value) in f.Changes){
                var stat=Registry.Affected.FirstOrDefault(s=>s.defName==key);
                if(stat==null || !tip.Contains(stat.LabelCap.ToString()+" "+value.ToString("+0;-0;0")+"%"))Fail(key);
                rates++;
            }
            if(f.MeleeFlat!=0){
                string flat="RR_ClassDamage".Translate()+" +"+f.MeleeFlat;
                if(!tip.Contains(flat) || tip.Contains(flat+"%"))Fail("flat melee damage");
                hits++;
            }
            var bounds=new ActiveTip(new TipSignal(tip)).TipRect;
            if(bounds.height>UI.screenHeight || bounds.width>UI.screenWidth)Fail("oversize");
        }
        if(!browser.origin && !browser.boon){
            foreach(PathClass c in Enum.GetValues(typeof(PathClass))){
                var row=new PathRow(c.ToString(),0);
                foreach(var f in ClassCatalog.PreviewOptions(c).SelectMany(sub=>ClassCatalog.For(c,sub)).Distinct()){
                    row.Add(f.Rank,0,f.Name,Stats(f),"Class feature",Color.white);
                    string tip=row.Tooltip(f.Rank,row.cells[f.Rank].Last());
                    Check(f,tip);
                    if(f.Name is "Master of Maneuvers" or "Martial Arts" or "Divination Savant")samples.Add(tip);
                }
            }
            report("Class features "+count);
            foreach(var f in ClassCatalog.TooltipChoices)Check(f,DisplayText.Get(f.Name+"\n"+Stats(f)));
            report("Choices "+ClassCatalog.TooltipChoices.Count());
        }
        var entries=browser.entries.Append(browser.improvement).Where(e=>e!=null).ToArray();
        if(entries.Select(e=>e.title).Distinct().Count()!=entries.Length)throw new Exception("Duplicate translated feat");
        foreach(var e in entries){
            string tip=e.Tooltip;
            Check(ClassCatalog.Choice(e.id),tip);
            if(!tip.Contains(e.body) || !tip.Contains(e.reason) || !tip.Contains(e.bonus))
                throw new Exception("Incomplete hover "+tip);
            if(e.id is "Athlete" or "Dungeon Delver" or "Crossbow Expert")samples.Add(tip);
        }
        report($"OK {entries.Length} browser cards, {count} tips, {rates} signed percentages, {hits} flat bonuses");
    }
    internal void PreviewAthlete()=>browser.Preview(browser.entries.Single(e=>e.id=="Athlete"));
    internal void InspectPath(){
        ViewPaths();
        int row=(int)PathClass.Fighter;
        var f=ClassCatalog.For(PathClass.Fighter,"Battle Master").Single(x=>x.Name=="Master of Maneuvers");
        paths[row].Add(f.Rank,0,f.Name,Stats(f),"Class feature",Gold);
        Highlight(row,f.Rank,paths[row].cells[f.Rank].Count-1);
    }
}
