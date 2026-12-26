using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // Presentation state only. Charges, policy and reservations live on the pawn.
    Dictionary<TrayKind,Vector2> trayOffsets;
    internal Dictionary<TrayKind,Vector2> TrayScroll=>trayOffsets??=new();

    static bool TrayActor(OriginComp c)=>c!=null && c.CanCommandHero && (c.Active || c.HeritageName!=null);
    internal static OriginComp[] TraySelection()=>Find.Selector.SelectedPawns
        .Select(p=>p.GetComp<OriginComp>()).Where(TrayActor).ToArray();
    internal static void FillTraySelection(List<OriginComp> actors){
        actors.Clear();
        foreach(var p in Find.Selector.SelectedPawns){
            var c=p.GetComp<OriginComp>();
            if(TrayActor(c))actors.Add(c);
        }
    }
    bool MixedAutomation(){
        foreach(var p in Find.Selector.SelectedPawns){
            var c=p.GetComp<OriginComp>();
            if(c!=null && c.AutoPaused!=AutoPaused && TrayActor(c))return true;
        }
        return false;
    }

    sealed class TrayCommand : Command_Action
    {
        internal int key;
        public override bool GroupsWith(Gizmo other)=>other is TrayCommand t && key==t.key;
    }

    // Action readiness changes every tick. The set of tray buttons only changes on learning.
    (Progression build,int level,int techniques,string heritage,bool shifted,bool breath) trayKey;
    TrayKind[] trayKinds;
    internal IEnumerable<Gizmo> TrayGizmos()
    {
        if(!CanCommandHero || !Active && HeritageName==null)yield break;
        var current=(Build,Build.Level,extraTechniques?.Count??0,HeritageName,HasForm,ReplacesFire);
        if(trayKinds==null || trayKey!=current){
            trayKinds=Actions().Select(a=>a.Kind).Concat(HasBook?new[]{TrayKind.Spells}:Array.Empty<TrayKind>()).Distinct().OrderBy(k=>k).ToArray();
            trayKey=current;
        }
        if(trayKinds.Length==0)yield break;
        foreach(TrayKind kind in trayKinds)
        {
            int icon=kind==TrayKind.Martial?FeatureArt.Attack:kind==TrayKind.Spells?FeatureArt.Book:FeatureArt.Armor;
            yield return new TrayCommand {
                key=(int)kind,defaultLabel=DisplayText.Get(kind==TrayKind.Spells && NewPages>0?"Spells +":kind.ToString()),icon=FeatureArt.Atlas,iconTexCoords=FeatureArt.UV(icon),
                defaultDesc=DisplayText.Get("Open "+kind+". Left-click to use an action. Right-click to set automation."),
                alsoClickIfOtherInGroupClicked=false,action=()=>CombatTray.Toggle(this,kind)
            };
        }
        bool mixed=MixedAutomation();
        yield return new TrayCommand {
            key=-1,defaultLabel=DisplayText.Get(mixed?"Auto: mixed":AutoPaused?"Auto: paused":"Auto: on"),
            defaultDesc=DisplayText.Get("Pause or resume automatic actions for the selection. Manual orders and individual policies are preserved."),
            icon=FeatureArt.Atlas,iconTexCoords=FeatureArt.UV(FeatureArt.Recovery),
            alsoClickIfOtherInGroupClicked=false,action=()=>{
                var actors=TraySelection();
                if(actors.Length==0)return;
                bool pause=!actors[0].AutoPaused;
                if(actors.Any(c=>c.AutoPaused==pause))CombatTray.GroupControls(this,trayKinds[0]);
                else foreach(var actor in actors)actor.AutoPaused=pause;
            }
        };
    }

    internal void ShowTray(TrayKind kind,bool expanded=false)=>CombatTray.Open(this,kind,expanded);
}

internal sealed class CombatTray : Window
{
    OriginComp owner;
    TrayKind kind;
    bool expanded;
    static bool preferDetails;
    float compactHeight=268;
    const float CompactRow=62;
    string editing;
    internal string metamagic;
    int spellRank=-1;
    // Reuse storage, never the action snapshots. A click while paused can
    // change a spell, policy, resource or selected pawn without a new tick.
    readonly List<OriginComp> actors=new();
    readonly List<CombatAction> list=new(),sustained=new();
    readonly List<int> ranks=new(10);
    float[] offsets=Array.Empty<float>();
    internal void EditPolicy(string id)=>editing=editing==id?null:id;
    Pawn Actor=>(Pawn)owner.parent;
    SheetStyle Style=>owner.PawnStyle;
    static Color Gold=>SheetStyle.Accent(new Color(1f,.84f,.55f));
    static readonly Color  Light=new(.96f,.95f,.90f), Warning=new(1f,.69f,.54f);
    static readonly AutoMode[] Modes=(AutoMode[])Enum.GetValues(typeof(AutoMode));
    protected override float Margin=>0;
    int Pad=>expanded?32:10;

    CombatTray(OriginComp c,TrayKind k,bool fancy)
    {
        owner=c;kind=k;expanded=fancy;
        layer=WindowLayer.GameUI;
        forcePause=false;absorbInputAroundWindow=false;closeOnClickedOutside=false;
        closeOnAccept=false;closeOnCancel=false;preventCameraMotion=false;
        focusWhenOpened=false;doWindowBackground=false;drawShadow=false;
        soundAppear=null;soundClose=null;
    }

    internal static void Open(OriginComp c,TrayKind k,bool fancy)
    {
        var tray=Find.WindowStack.WindowOfType<CombatTray>();
        if(tray==null)Find.WindowStack.Add(new CombatTray(c,k,fancy));
        else
        {
            tray.owner=c;tray.kind=k;tray.expanded=fancy;tray.editing=tray.metamagic=null;tray.spellRank=-1;
            tray.SetInitialSizeAndPosition();
        }
    }

    internal static void Toggle(OriginComp c,TrayKind k)
    {
        var tray=Find.WindowStack.WindowOfType<CombatTray>();
        if(tray!=null && tray.kind==k){tray.Close();return;}
        if(tray!=null && (k==TrayKind.Spells && tray.owner.HasBook || tray.owner.Actions().Any(a=>a.Kind==k)))c=tray.owner;
        Open(c,k,tray?.expanded??preferDetails);
    }

    internal static void GroupControls(OriginComp c,TrayKind k)
    {
        if(Find.WindowStack.WindowOfType<CombatTray>()==null)Open(c,k,preferDetails);
    }

    protected override void SetInitialSizeAndPosition()
    {
        // A zero-sized GameUI window leaves native targeting completely unobstructed.
        if(Find.Targeter.IsTargeting || Find.WorldTargeter.IsTargeting){windowRect=new Rect(0,0,0,0);return;}
        float bottom=UI.screenHeight-Math.Max(132,GizmoGridDrawer.HeightDrawnRecently+8);
        float x=Math.Min(520,Math.Max(8,UI.screenWidth-466));
        float width=Math.Min(UI.screenWidth-x-8,expanded?645:502);
        float height=Math.Min(bottom-12,expanded?510:compactHeight);
        windowRect=new Rect(x,bottom-height,width,height);
    }

    public override void WindowUpdate()
    {
        base.WindowUpdate();
        if(!owner.CanCommandHero || !owner.Active && owner.HeritageName==null || Actor.Map!=Find.CurrentMap || !Find.Selector.IsSelected(Actor))
        {
            Close();return;
        }
        SetInitialSizeAndPosition();
    }

    static void Label(Rect rect,string text,Color color,TextAnchor align=TextAnchor.MiddleLeft,bool tiny=false)
    {
        Text.Anchor=align;Text.Font=tiny?GameFont.Tiny:GameFont.Small;
        GUI.color=color;
        Widgets.Label(rect,DisplayText.Get((text??"")).Truncate(rect.width));
        GUI.color=Color.white;Text.Anchor=TextAnchor.UpperLeft;Text.Font=GameFont.Small;
    }

    bool Button(Rect rect,string text,bool chosen=false)
    {
        if(chosen || Mouse.IsOver(rect))ClassWindow.OverviewWash(rect,Style.Selected);
        Label(rect,text,chosen || Mouse.IsOver(rect)?Gold:Light,TextAnchor.MiddleCenter);
        return Event.current.button==0 && Widgets.ButtonInvisible(rect);
    }

    public override void DoWindowContents(Rect rect)
    {
        if(Find.Targeter.IsTargeting || Find.WorldTargeter.IsTargeting || rect.height<80)return;
        var old=GUI.color;var font=Text.Font;var anchor=Text.Anchor;bool wrap=Text.WordWrap;
        try
        {
            if(Event.current.type==EventType.KeyDown && Event.current.keyCode==KeyCode.Escape)
            {
                Event.current.Use();
                if(metamagic!=null)metamagic=null;else if(editing!=null)editing=null;else Close();
                return;
            }
            GUI.color=Color.white;Text.WordWrap=false;Text.Font=GameFont.Small;
            using var palette=Style.Enter();
            if(SheetStyle.Vanilla)Widgets.DrawWindowBackground(rect);
            else Widgets.DrawBoxSolid(rect,new Color(.035f,.071f,.085f,.97f));
            if(expanded)
            {
                Style.Paint(rect.size);
                var shade=new Color(.012f,.032f,.048f,.80f);
                ClassWindow.OverviewWash(new Rect(-90,-20,rect.width+180,166),shade);
                Widgets.DrawBoxSolid(new Rect(Pad-6,Pad-4,rect.width-2*Pad+12,63),new Color(.01f,.03f,.04f,.46f));
            }
            Widgets.BeginGroup(rect.ContractedBy(Pad));
            try { Draw(rect.width-2*Pad,rect.height-2*Pad); }
            finally {Widgets.EndGroup();}
        }
        finally {GUI.color=old;Text.Font=font;Text.Anchor=anchor;Text.WordWrap=wrap;}
    }

    void Draw(float w,float h)
    {
        OriginComp.FillTraySelection(actors);
        list.Clear();
        sustained.Clear();
        foreach(var action in owner.Actions(kind)){
            if(action.Id is "endHaste" or "endFormFocus" or "cancelCast")sustained.Add(action);
            else if(action.Kind==kind)list.Add(action);
            else continue;
            owner.MarkFocusAction(action);
        }
        bool book=kind==TrayKind.Spells && owner.HasBook;
        if(book && Button(new(w-305,0,110,30),owner.BookLabel,owner.NewPages>0)){Close();owner.OpenBook();return;}
        var name=new Rect(0,0,w-(book?308:193),30);
        string title=kind+"   /   "+Actor.LabelShortCap+(actors.Count>1?"   ›":"");
        Label(name,title,Gold);
        if(actors.Count>1)
        {
            TooltipHandler.TipRegion(name,DisplayText.Get("Change the acting pawn. Counts and manual orders belong to this pawn only."));
            if(Event.current.button==0 && Widgets.ButtonInvisible(name))
            {
                int start=actors.IndexOf(owner);
                for(int i=1;i<=actors.Count;i++)
                {
                    var next=actors[(start+i)%actors.Count];
                    if(!(kind==TrayKind.Spells && next.HasBook) && !next.Actions().Any(a=>a.Kind==kind))continue;
                    owner=next;editing=metamagic=null;spellRank=-1;break;
                }
                return;
            }
        }
        if(Button(new(w-193,0,83,30),owner.AutoPaused?"Paused":"Auto on",owner.AutoPaused))owner.AutoPaused=!owner.AutoPaused;
        if(Button(new(w-109,0,78,30),expanded?"Compact":"Details")){preferDetails=expanded=!expanded;return;}
        if(Button(new(w-31,0,31,30),"×")){Close();return;}
        float y=31;
        if(actors.Count>1)
        {
            bool mixed=false;
            foreach(var c in actors)if(c.AutoPaused!=actors[0].AutoPaused){mixed=true;break;}
            Label(new(0,y,w-203,27),actors.Count+" pawns   ·   "+(mixed?"Mixed":actors[0].AutoPaused?"Paused":"Auto on"),Style.Muted);
            if(Button(new(w-202,y,98,27),"Pause all"))foreach(var c in actors)c.AutoPaused=true;
            if(Button(new(w-103,y,103,27),"Resume all"))foreach(var c in actors)c.AutoPaused=false;
            y+=29;
        }
        if(metamagic!=null){
            var spell=list.FirstOrDefault(a=>a.Id==metamagic);
            if(spell!=null && CanModify(spell)){DrawMeta(spell,w,h,y);return;}
            metamagic=null;
        }
        if(book && owner.SorceryCapacity>=2){
            Label(new(0,y,w,24),$"Sorcery   {owner.SorceryLeft}/{owner.SorceryCapacity}    ·    Right-click a spell for Metamagic",Gold);
            y+=24;
        }
        string slots=kind==TrayKind.Martial?null:owner.SlotSummary;
        if(!string.IsNullOrWhiteSpace(slots))
        {
            var line=new Rect(0,y,w,24);
            Label(line,slots,Style.Muted,TextAnchor.MiddleLeft,slots.Length>55);
            if(Mouse.IsOver(line))TooltipHandler.TipRegion(line,DisplayText.Get(slots+"\n"+owner.SlotForecast));
            y+=25;
        }
        if(sustained.Count>0)
        {
            float width=w/sustained.Count;
            for(int i=0;i<sustained.Count;i++)
            {
                var action=sustained[i];
                var control=new Rect(i*width,y,width,27);
                TooltipHandler.TipRegion(control,DisplayText.Get(action.Disabled??action.Description));
                if(Button(control,action.Name+"   ·   "+action.Count,true) && action.Disabled==null)
                {
                    action.Use?.Invoke();return;
                }
            }
            y+=28;
        }
        int trayRows=Math.Clamp((list.Count+1)/2,1,3);
        if(kind==TrayKind.Spells)
        {
            ranks.Clear();
            CombatAction source=null;
            foreach(var entry in list){
                int rank=SpellRank(entry);
                if(rank>=0 && !ranks.Contains(rank))ranks.Add(rank);
                if(source==null && entry.CycleSource!=null)source=entry;
            }
            ranks.Sort();
            if(!ranks.Contains(spellRank))spellRank=-1;
            if(spellRank>0)source=null;
            float filters=source==null?w:w-155;
            if(source!=null)
            {
                var control=new Rect(filters,y,155,27);
                if(source.CycleSource==null)Label(control,source.Source,Gold,TextAnchor.MiddleRight);
                else if(Button(control,"Bolt · "+source.Source+"  ›")){source.CycleSource();return;}
            }
            float cell=filters/(ranks.Count+1);
            for(int i=0;i<=ranks.Count;i++)
            {
                int rank=i==0?-1:ranks[i-1];
                string label=rank<0?"All":rank==0?"Free":"R"+rank;
                if(Button(new((i*cell),y,cell,27),label,spellRank==rank))
                {
                    spellRank=rank;owner.TrayScroll[kind]=Vector2.zero;editing=null;
                }
            }
            if(spellRank>=0)list.RemoveAll(a=>SpellRank(a)!=spellRank &&
                a.Id is not ("moveDaggers" or "traverseGate" or "dismissZone" or "endHold" or "endField" or "endBoon"
                    or "endStrikeMagic" or "endControlMagic" or "endWeaponSpell"));
            y+=28;
        }
        var settings=editing==null?null:list.Find(a=>a.Id==editing);
        if(settings==null)editing=null;
        if(expanded && h-y>250 && owner.RestSummary is { Length:>0 } rest)
        {
            Label(new(0,y,w,23),rest,Style.Muted);
            y+=24;
        }
        ClassWindow.OverviewRule(0,y+2,w);
        y+=8;
        float footer=settings==null?23:SettingsHeight(settings,w);
        // Keep rank buttons stationary when the filtered list gets shorter.
        if(!expanded)compactHeight=2*Pad+y+trayRows*CompactRow+footer+1;
        float end=h-footer;
        if(end-y<50)end=y+50;
        if(list.Count==0)Label(new(0,y,w,30),book?"Prepare spells in the Spellbook.":"No actions available.",Style.Muted);
        else Actions(new Rect(0,y,w,end-y),list);
        if(settings!=null)Settings(settings,w,end);
        else Label(new(0,h-22,w,22),"Left-click to use   ·   Right-click for options",Style.Muted,TextAnchor.MiddleCenter);
    }

    static int SpellRank(CombatAction action)=>action.Id switch
    {
        "bolt"=>0,"armor"=>1,"ray"=>2,"haste"=>3,
        string id when id.StartsWith("ray",StringComparison.Ordinal) && int.TryParse(id.AsSpan(3),out int rank)=>rank,
        _=>action.Rank
    };

    void Actions(Rect view,List<CombatAction> list)
    {
        int columns=expanded?1:2;
        float width=view.width-18,cell=width/columns;
        float row=expanded?104:CompactRow;
        owner.TrayScroll.TryGetValue(kind,out var scroll);
        float total=row*((list.Count+columns-1)/columns);
        if(expanded){
            if(offsets.Length<=list.Count)offsets=new float[list.Count+8];
            Text.WordWrap=true;
            Text.Font=GameFont.Small;
            for(int i=0;i<list.Count;i++)
                offsets[i+1]=offsets[i]+Math.Max(row,Text.CalcHeight(DisplayText.Get(list[i].Disabled??list[i].Description??""),cell-71)+56);
            Text.WordWrap=false;
            total=offsets[list.Count];
        }
        if(total>view.height && Mouse.IsOver(view) && Event.current.type==EventType.ScrollWheel)
        {
            scroll.y+=Math.Sign(Event.current.delta.y)*row;
            Event.current.Use();
        }
        scroll.y=Mathf.Clamp(scroll.y,0,Math.Max(0,total-view.height));
        Widgets.BeginScrollView(view,ref scroll,new Rect(0,0,width,total));
        try
        {
            for(int i=0;i<list.Count;i++)
            {
                float y=expanded?offsets[i]:i/columns*row;
                float height=expanded?offsets[i+1]-y:row;
                if(y+height<scroll.y || y>scroll.y+view.height)continue;
                var r=new Rect(i%columns*cell,y,cell-3,height-2);
                var action=list[i];
                bool hover=Mouse.IsOver(r);
                if(hover || editing==action.Id)ClassWindow.OverviewWash(r,Style.Selected);
                bool ready=action.Disabled==null;
                float icon=expanded?60:42;
                FeatureArt.Draw(action.Icon,r.x+3,r.y+6,icon,ready?1:.58f);
                float x=r.x+icon+8,w=r.xMax-x;
                Label(new(x,y,w,expanded?24:20),action.Name,ready?Light:Style.Muted);
                bool meta=CanModify(action);
                string policy=action.Id is "xmShot" or "xwStone"?"Choose an effect":action.Toggle?"Toggle":action.ChooseRank!=null?"Right-click · Rank":action.RitualCast!=null?"Right-click · Ritual":action.CanAuto?"Auto "+owner.Mode(action.Id):"Manual";
                bool summon=OriginComp.CanSustain(action.Id) && action.Count!="Active · Locate";
                if(!meta && action.CanAuto && (action.ChooseRank!=null || action.RitualCast!=null))policy="Right-click for options";
                if(summon)policy=owner.Sustain(action.Id)?"Long-term · Hold slot":"Right-click · Duration";
                if(action.CanReserve && owner.Reserve(action.Id))policy+=" · Reserve";
                if(meta){
                    Meta once=owner.Requested(action.Id,true),always=owner.Requested(action.Id,false);
                    if((once|always)!=0)policy=once!=0 && always!=0?"Next + Always":(once!=0?"Next · ":"Always · ")+(once|always);
                }
                Label(new(x,y+(expanded?23:19),expanded?w*.58f:w,expanded?23:20),action.Count,Gold);
                if(expanded)
                {
                    Label(new(x+w*.58f,y+23,w*.42f,23),policy,Style.Muted,TextAnchor.MiddleRight);
                    Text.WordWrap=true;GUI.color=ready?Style.Muted:Warning;Text.Anchor=TextAnchor.UpperLeft;
                    Widgets.Label(new Rect(x,y+47,w,height-51),DisplayText.Get(action.Disabled??action.Description));
                    GUI.color=Color.white;Text.WordWrap=false;
                }
                else Label(new(x,y+38,w,21),action.Disabled??policy,ready?Style.Muted:Warning);
                if(hover){
                    string tip=action.Name+"   ·   "+action.Count+"\n"+action.Description+
                        (ready?"":"\n\n"+action.Disabled)+"\n\n"+DisplayText.Get("Automation   ·")+" "+policy+
                        (action.CanAuto?"\nRight-click to configure.":"");
                    if(meta){
                        tip+="\nRight-click for Metamagic, casting and automation.";
                        if(owner.Requested(action.Id,true)!=0)tip+="\nNext manual cast   ·   "+owner.Requested(action.Id,true);
                        if(owner.Requested(action.Id,false)!=0)tip+="\nAlways   ·   "+owner.Requested(action.Id,false);
                    }
                    if(summon)tip+="\n"+owner.BondHint(action.Id);
                    if(action.Description?.Contains("h per use")==true)tip+="\n"+OriginComp.RecoveryText;
                    if(action.Toggle)tip=action.Name+"   ·   "+action.Count+"\n"+action.Description+"\nClick to toggle."+(action.Kind==TrayKind.Reactions || action.Id=="xwSplit"?" Pauses with Auto.":" Independent of Auto pause.");
                    if(owner.AutoHint(action) is string reason)tip+="\n"+reason;
                    TooltipHandler.TipRegion(r,DisplayText.Get(tip));
                }
                if(hover && Event.current.type==EventType.MouseDown && Event.current.button==1)
                {
                    Event.current.Use();
                    if(meta){metamagic=action.Id;metaScroll=Vector2.zero;editing=null;}
                    else OpenOptions(action);
                    break;
                }
                if(Event.current.button==0 && Widgets.ButtonInvisible(r) && ready){action.Use?.Invoke();break;}
            }
        }
        finally {Widgets.EndScrollView();owner.TrayScroll[kind]=scroll;}
    }

    // An upcast or ritual must never displace automation or its reserve control.
    List<FloatMenuOption> Options(CombatAction a){
        var options=new List<FloatMenuOption>();
        void Add(string label,Action use){
            if(use!=null)options.Add(new FloatMenuOption(DisplayText.Get(label),use));
        }
        Add("Cast at rank",a.ChooseRank);
        Add("Cast ritual",a.RitualCast);
        if(OriginComp.CanSustain(a.Id) && a.Count!="Active · Locate")
            Add(owner.Sustain(a.Id)?"Long-term · Hold slot":"Timed · 24 hours",()=>owner.BondMenu(a.Id));
        if(a.CanAuto)Add("Auto "+owner.Mode(a.Id),()=>{metamagic=null;EditPolicy(a.Id);});
        return options;
    }
    void OpenOptions(CombatAction a){
        var options=Options(a);
        if(options.Count==1)options[0].action();
        else if(options.Count>1)Find.WindowStack.Add(ChoiceMenu.Create(options,a.Name));
    }

    bool CanModify(CombatAction action)=>(action.Kind==TrayKind.Spells || action.Id is "magicalSilence" or "rebuke") && SpellRank(action)>=0 &&
        action.Count!="Active · Locate" && owner.OptionsFor(action.Id)!=Meta.None;

    static readonly Meta[] modifiers={Meta.Quickened,Meta.Heightened,Meta.Twinned};
    void DrawMeta(CombatAction a,float w,float h,float y)
    {
        if(!expanded)compactHeight=390;
        string id=a.Id;
        ClassWindow.OverviewRule(0,y,w);
        FeatureArt.Draw(a.Icon,1,y+8,46);
        Label(new(54,y+4,w-156,26),a.Name+"   /   Metamagic",Gold);
        Label(new(54,y+29,w-55,24),$"{owner.SorceryLeft}/{owner.SorceryCapacity} sorcery points   ·   {owner.MetaPrice} per effect   ·   Pick {owner.MetaLimit}",Style.Muted);
        if(Button(new(w-89,y+3,89,27),a.Kind==TrayKind.Reactions?"‹  "+DisplayText.Get("Reactions"):"‹  Spells")){metamagic=null;return;}
        y+=60;
        Meta options=owner.OptionsFor(id);
        float bottom=h-76;
        var view=new Rect(0,y,w,Math.Max(40,bottom-y));
        float width=w-18;
        float row=82;
        float height=modifiers.Count(m=>(options&m)!=0)*row;
        Widgets.BeginScrollView(view,ref metaScroll,new Rect(0,0,width,height));
        try{
            float top=0;
            foreach(var m in modifiers){
                if((options&m)==0)continue;
                int mode=(owner.Requested(id,true)&m)!=0?1:(owner.Requested(id,false)&m)!=0?2:0;
                FeatureArt.Draw(m==Meta.Quickened?FeatureArt.Haste:m==Meta.Heightened?56:FeatureArt.Ray,0,top+3,30);
                Label(new(37,top,width-268,30),m.ToString(),mode==0?Light:Gold);
                for(int i=0;i<=2;i++)
                    if(Button(new(width-228+i*76,top,75,30),i==0?"Off":i==1?"Next cast":"Always",i==mode))owner.SetMeta(id,m,i);
                string detail=m==Meta.Quickened?(owner.SorceryCapacity>=10?"Cast three times as fast.":"Cast twice as fast."):
                    m==Meta.Heightened?$"Raise the save DC by {owner.HeightBonus}, including retries.":"Also target the nearest eligible foe to your target.";
                Text.WordWrap=true;GUI.color=Style.Muted;
                Widgets.Label(new Rect(37,top+31,width-37,45),DisplayText.Get(detail));
                Text.WordWrap=false;GUI.color=Color.white;
                top+=row;
                ClassWindow.OverviewRule(0,top-6,width);
            }
        }finally{Widgets.EndScrollView();}
        if(a.Disabled!=null)TooltipHandler.TipRegion(new Rect(0,bottom,w,23),DisplayText.Get(a.Disabled));
        Label(new(0,bottom,w,23),a.Disabled??"Next cast is manual. Unaffordable effects are skipped.",a.Disabled==null?Style.Muted:Warning);
        var choices=Options(a);
        if(choices.Count>0){
            float room=w-158,cell=room/choices.Count;
            if(choices.Any(c=>Text.CalcSize(c.Label).x>cell-9)){
                if(Button(new(0,bottom+27,room,32),"More options…"))OpenOptions(a);
            }else for(int i=0;i<choices.Count;i++){
                if(Button(new(i*cell,bottom+27,cell-3,32),choices[i].Label)){
                    choices[i].action();
                    return;
                }
            }
        }
        if(Button(new(w-153,bottom+27,153,32),"Cast spell   ›",a.Disabled==null) && a.Disabled==null){
            metamagic=null;a.Use();
        }
    }
    Vector2 metaScroll;
    string Policy(CombatAction a)=>DisplayText.Get(a.Policy??(owner.Mode(a.Id)==AutoMode.Off?"Manual only.":"Automatic orders use the selected sensitivity."));
    float SettingsHeight(CombatAction a,float w){
        Text.WordWrap=true;
        float policy=Math.Max(42,Text.CalcHeight(Policy(a),w));
        Text.WordWrap=false;
        return 68+policy+(owner.AutoHint(a)==null?0:25);
    }
    void Settings(CombatAction a,float w,float y)
    {
        ClassWindow.OverviewRule(0,y+1,w);
        Label(new(0,y+4,w-183,27),a.Name+"   /   Auto",Gold);
        if(a.CanReserve)
        {
            var reserve=new Rect(w-180,y+4,145,27);
            bool keep=owner.Reserve(a.Id);
            TooltipHandler.TipRegion(reserve,DisplayText.Get("Keep the last use for manual orders."));
            if(Button(reserve,keep?"Reserve last: on":"Reserve last: off",keep))owner.SetReserve(a.Id,!keep);
        }
        if(Button(new(w-33,y+4,33,27),"×"))editing=null;
        float step=w/Modes.Length;
        for(int i=0;i<Modes.Length;i++)
            if(Button(new(i*step,y+33,step,28),Modes[i].ToString(),owner.Mode(a.Id)==Modes[i]))owner.SetMode(a.Id,Modes[i]);
        string policy=Policy(a);
        Text.Font=GameFont.Small;Text.WordWrap=true;GUI.color=Style.Muted;
        var hint=new Rect(0,y+64,w,Math.Max(42,Text.CalcHeight(policy,w)));
        Widgets.Label(hint,policy);
        Text.WordWrap=false;GUI.color=Color.white;
        if(owner.AutoHint(a) is string reason){
            var area=new Rect(0,hint.yMax,w,24);
            Label(area,reason,Gold);
            TooltipHandler.TipRegion(area,DisplayText.Get(reason));
        }
        TooltipHandler.TipRegion(hint,policy);
    }
}

// The learning helper is drawn above dialogs, even with Window.preventDrawTutor.
// Leave its concepts and settings intact and skip only the conflicting draw.
[StaticConstructorOnStartup]
internal static class LearningHelperLayout
{
    static LearningHelperLayout()=>new Harmony("rimrealms.learninglayout").Patch(
        AccessTools.Method(typeof(LearningReadout),nameof(LearningReadout.LearningReadoutOnGUI)),
        prefix:new HarmonyMethod(typeof(LearningHelperLayout),nameof(AllowDraw)));

    static bool AllowDraw()
    {
        var stack=Find.WindowStack;
        var planner=stack.WindowOfType<ClassWindow>();
        var tray=stack.WindowOfType<CombatTray>();
        if(planner==null && tray==null)return true;
        var bounds=new Rect(UI.screenWidth-208,8,200,UI.screenHeight*.5f);
        return (planner==null || !bounds.Overlaps(planner.windowRect)) &&
               (tray==null || !bounds.Overlaps(tray.windowRect));
    }
}
