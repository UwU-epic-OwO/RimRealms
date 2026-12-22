using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace RimDND;

internal sealed partial class ChoiceMenu
{
    internal bool ProbeRows()=>items.Length>0 && heights.Length==items.Length &&
        heights.All(h=>h>=39) && items.All(o=>!string.IsNullOrWhiteSpace(o.Label)) &&
        windowRect.xMin>=0 && windowRect.yMin>=0 && windowRect.xMax<=UI.screenWidth && windowRect.yMax<=UI.screenHeight;
}

public sealed partial class OriginComp
{
    // Run on an idle, spawned test colonist. Exercise the real action builders, including
    // off-list spells kept in a Wizard's book. Never execute a cast or a hostile order here.
    internal void ProbeMenuCoverage(Action<bool,string> check){
        var state=(build,spells,unprepared,toLearn,usedCharges,heroUntil,heroReady);
        var seen=new HashSet<string>();
        var buttons=new HashSet<string>();
        var ranks=new HashSet<string>();
        var rituals=new HashSet<string>();
        int classes=0;
        try{
            foreach(var path in Enum.GetValues<PathClass>())
            foreach(var branch in ClassCatalog.Options(path)){
                build=new Progression{XP=355000};
                spells=new SpellState();
                unprepared=toLearn=null;
                usedCharges=null;
                heroUntil=heroReady=null;
                for(int n=1;n<=20;n++){
                    string training=build.NeedsTraining(path)?build.AvailableTrainings(path).First():"";
                    string style=path==PathClass.Fighter && n==1?build.AvailableStyles.First():"";
                    if(!build.Take(path,training,style,n==3?branch:""))
                        throw new InvalidOperationException("Menu setup "+path+" "+branch+" "+n);
                }
                build.SetGrant("Origin","Alert");
                // A legacy Warlock exposes all eligible Arcana to this enumeration.
                if(path!=PathClass.Warlock)build.FillSpellChoices();
                ResetPreparation();
                Invalidate();
                var actions=Actions().Concat(SpellActions()).ToArray();
                foreach(var a in actions){
                    if(string.IsNullOrEmpty(a.Name) || string.IsNullOrEmpty(a.Id) || a.Use==null && a.Disabled==null)
                        check(false,$"{path} / {branch} incomplete action {a.Name} ({a.Id})");
                    buttons.Add(a.Id);
                    if(a.ChooseRank!=null && ranks.Add(a.Id)){
                        a.ChooseRank();
                        var popup=Find.WindowStack.WindowOfType<ChoiceMenu>();
                        try{
                            if(popup==null || !popup.ProbeRows())check(false,"Missing or clipped rank menu: "+a.Id);
                        }finally{popup?.Close(false);}
                    }
                    if(a.RitualCast!=null)rituals.Add(a.Id);
                }
                for(int i=0;i<Pages.Length;i++){
                    if(!AvailablePage(i))continue;
                    string id=Pages[i].id;
                    if(actions.Any(a=>a.Id==id || id=="ray" && a.Id.StartsWith("ray",StringComparison.Ordinal)))seen.Add(id);
                    else check(false,$"{path} / {branch} has no command for {id}");
                }
                classes++;
            }
            var missing=Pages.Select(p=>p.id).Except(seen).ToArray();
            check(missing.Length==0,$"Menu coverage · {classes} subclasses, {buttons.Count} command IDs, {seen.Count}/{Pages.Length} spell pages, {ranks.Count} rank menus, {rituals.Count} ritual alternatives."+(missing.Length==0?"":" Missing: "+string.Join(", ",missing)));
        }finally{
            (build,spells,unprepared,toLearn,usedCharges,heroUntil,heroReady)=state;
            ResetPreparation();Invalidate();
        }
    }
}
