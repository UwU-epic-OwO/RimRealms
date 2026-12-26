using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

// Key by race, not by concept. Discovering a provider's owlbear teaches the
// colony about that animal, not a different mod's attacks or vulnerabilities.
public sealed class FieldJournal : GameComponent
{
    readonly bool enabled=ModsConfig.IsActive("rimrealms.bestiary");
    HashSet<string> seen=new();
    internal static FieldJournal CurrentBook=>Current.Game.GetComponent<FieldJournal>();
    internal bool Known(ThingDef race)=>seen.Contains(race.defName);
    internal int Count=>seen.Count;
    public FieldJournal(Game game){}
    public override void ExposeData(){
        if(!enabled && seen.Count==0 && Scribe.mode==LoadSaveMode.Saving)return;
        Scribe_Collections.Look(ref seen,"rrFieldNotes",LookMode.Value);
        seen??=new();
    }

    internal static IEnumerable<ThingDef> Races(){
        foreach(var entry in Bestiary.Entries){
            yield return entry.native.race;
            if(entry.alternative!=null)yield return entry.alternative.race;
        }
        foreach(var id in new[]{SkywyrmComp.Race,SkywyrmComp.Frost,SkywyrmComp.Storm,SkywyrmComp.Venom})
            if(DefDatabase<ThingDef>.GetNamedSilentFail(id) is ThingDef race)yield return race;
    }
    HashSet<ThingDef> roster;
    internal bool Observe(Pawn creature){
        if(!enabled || creature==null || creature is SummonedPawn || Known(creature.def) ||
            !(roster??=new HashSet<ThingDef>(Races())).Contains(creature.def))return false;
        Thing subject=creature.Dead?(Thing)creature.Corpse:creature;
        if(subject?.Spawned!=true || subject.Position.Fogged(subject.Map))return false;
        if(!creature.Dead && (creature.IsPsychologicallyInvisible() ||
            creature.GetComp<OriginComp>()?.HiddenFromSearch==true))return false;
        if(!creature.Dead && creature.Faction==Faction.OfPlayer)return seen.Add(creature.def.defName);
        foreach(var p in subject.Map.mapPawns.FreeColonistsSpawned){
            if(p.Downed || !p.Awake() || !p.health.capacities.CapableOf(PawnCapacityDefOf.Sight) ||
                !p.Position.InHorDistOf(subject.Position,creature.Dead?2:24) ||
                !GenSight.LineOfSight(p.Position,subject.Position,subject.Map,true))continue;
            return seen.Add(creature.def.defName);
        }
        return false;
    }
    internal void Survey(){
        if(!enabled)return;
        foreach(var map in Find.Maps){
            if(map.mapPawns.FreeColonistsSpawnedCount==0)continue;
            foreach(var p in map.mapPawns.AllPawnsSpawned)Observe(p);
            foreach(var thing in map.listerThings.ThingsInGroup(ThingRequestGroup.Corpse))
                if(thing is Corpse corpse)Observe(corpse.InnerPawn);
        }
    }
    public override void GameComponentTick(){
        if(enabled && Find.TickManager.TicksGame%300==0)Survey();
    }
}

public sealed class MainTabWindow_FieldJournal : MainTabWindow
{
    public override Vector2 RequestedTabSize=>new(Math.Min(UI.screenWidth-24,920),Math.Min(UI.screenHeight-84,560));
    Vector2 list,detail;
    ThingDef selected;
    int seenCount=-1;
    FieldJournal owner;
    List<ThingDef> rows;
    readonly Dictionary<ThingDef,string> labels=new();
    static Color Gold=>SheetStyle.Accent(new Color(1,.83f,.54f));
    static string T(string key)=>("RR_Journal_"+key).Translate();
    public override void PreOpen(){
        base.PreOpen();
        FieldJournal.CurrentBook.Survey();
        seenCount=-1;
        selected=null;
        list=detail=default;
    }
    internal static List<ThingDef> Catalog(FieldJournal book){
        var rows=new List<ThingDef>();
        foreach(var e in Bestiary.Entries){
            var current=e.Resolve(RimDndMod.Settings);
            if(current!=null)rows.Add(current.race);
            if(e.native!=current && book.Known(e.native.race))rows.Add(e.native.race);
            if(e.alternative!=null && e.alternative!=current && book.Known(e.alternative.race))rows.Add(e.alternative.race);
        }
        foreach(var r in FieldJournal.Races())
            if(r.defName is SkywyrmComp.Race or SkywyrmComp.Frost or SkywyrmComp.Storm or SkywyrmComp.Venom &&
                (RimDndMod.Settings.wildDragons || book.Known(r)))rows.Add(r);
        return rows.Distinct().OrderByDescending(book.Known).ToList();
    }
    static string Guide(ThingDef race,bool known){
        var e=Bestiary.Entries.FirstOrDefault(x=>x.native.race==race || x.alternative?.race==race);
        string hint=e==null?T(race.defName):e.native.race==race?T(e.defName):T("Other");
        if(!known)return hint+"\n\n"+T("Look");
        var mapping=Creatures.Mapping(race);
        string text=hint+"\n\n"+race.description;
        if(mapping!=null){
            if(mapping.resistance!=0)text+="\n\n"+T("Resist")+"   "+DisplayText.Get(mapping.resistance.ToString());
            if(mapping.immunity!=0)text+="\n\n"+T("Immune")+"   "+DisplayText.Get(mapping.immunity.ToString());
        }
        return text;
    }
    public override void DoWindowContents(Rect rect){
        var book=FieldJournal.CurrentBook;
        if(owner!=book || seenCount!=book.Count){
            owner=book;
            seenCount=book.Count;
            rows=Catalog(book);
            labels.Clear();
            foreach(var group in rows.GroupBy(r=>Creatures.Mapping(r)?.concept??r.defName)){
                bool shared=group.Count()>1;
                foreach(var race in group){
                    var pack=race.modContentPack;
                    string provider=pack.PackageIdPlayerFacing.ToLowerInvariant() switch{
                        "rimrealms.bestiary"=>"RimRealms",
                        "mooloh.dndmenagerie"=>"Menagerie",
                        _=>pack.Name
                    };
                    labels[race]=race.LabelCap+(shared?" · "+provider:"");
                }
            }
        }
        var style=SheetStyle.For(RimDndMod.Settings.theme);
        var oldColor=GUI.color;var oldAnchor=Text.Anchor;var oldFont=Text.Font;bool oldWrap=Text.WordWrap;
        try{
            using var palette=style.Enter();
            style.Paint(rect.size,false);
            ClassWindow.OverviewWash(new Rect(35,15,rect.width-70,43),new Color(.01f,.025f,.035f,.87f));
            Text.Font=GameFont.Medium;Text.Anchor=TextAnchor.MiddleLeft;GUI.color=Gold;
            Widgets.Label(new Rect(102,15,rect.width-146,42),T("Title")+"    "+rows.Count(book.Known)+" / "+rows.Count);
            ClassWindow.OverviewRule(23,61,rect.width-46);
            Text.Font=GameFont.Small;GUI.color=Color.white;
            if(rows.Count==0){Widgets.Label(new Rect(28,80,rect.width-56,65),T("Empty"));return;}
            if(!rows.Contains(selected))selected=rows[0];
            float width=Math.Min(265,rect.width*.34f),h=rect.height-103;
            var viewport=new Rect(22,77,width,h);
            Widgets.BeginScrollView(viewport,ref list,new Rect(0,0,width-18,rows.Count*43));
            try{
                for(int n=0;n<rows.Count;n++){
                    var r=rows[n];var box=new Rect(0,n*43,width-19,40);
                    bool found=book.Known(r);
                    if(Mouse.IsOver(box)||r==selected)ClassWindow.OverviewWash(box,r==selected?style.Selected:style.Row);
                    if(found)Widgets.DefIcon(new Rect(5,box.y+3,35,35),r);
                    else Widgets.Label(new Rect(17,box.y,24,40),"?");
                    GUI.color=r==selected?Gold:found?Color.white:style.Muted;
                    Widgets.Label(new Rect(46,box.y,box.width-50,40),labels[r].Truncate(box.width-52));
                    GUI.color=Color.white;
                    TooltipHandler.TipRegion(box,r.LabelCap+"   ·   "+r.modContentPack.Name);
                    if(Widgets.ButtonInvisible(box)){selected=r;detail=default;}
                }
            }finally{Widgets.EndScrollView();}
            var pane=new Rect(width+38,77,rect.width-width-62,h);
            ClassWindow.OverviewWash(pane,new Color(.01f,.025f,.035f,.82f));
            bool known=book.Known(selected);
            if(known){
                Widgets.DefIcon(new Rect(pane.x+12,85,84,84),selected);
                Widgets.InfoCardButton(pane.xMax-42,95,selected);
            }
            float left=pane.x+(known?105:22),span=pane.xMax-left-46;
            Text.Font=GameFont.Medium;GUI.color=Gold;
            Widgets.Label(new Rect(left,87,span,41),selected.LabelCap.ToString().Truncate(span));
            GUI.color=style.Muted;Text.Font=GameFont.Small;
            Widgets.Label(new Rect(left,129,span,31),((known?T("Found"):T("Missing"))+"   ·   "+selected.modContentPack.Name).Truncate(span));
            GUI.color=Color.white;
            ClassWindow.OverviewRule(pane.x+20,178,pane.width-40);
            var body=new Rect(pane.x+21,194,pane.width-38,pane.height-134);
            Text.Anchor=TextAnchor.UpperLeft;Text.WordWrap=true;
            string entry=Guide(selected,known);
            var content=new Rect(0,0,body.width-19,Text.CalcHeight(entry,body.width-19)+8);
            Widgets.BeginScrollView(body,ref detail,content);
            try{Widgets.Label(content,entry);}finally{Widgets.EndScrollView();}
        }finally{Text.Anchor=oldAnchor;Text.Font=oldFont;Text.WordWrap=oldWrap;GUI.color=oldColor;}
    }
}
