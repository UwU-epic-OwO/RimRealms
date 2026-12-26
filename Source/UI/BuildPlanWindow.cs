using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace RimDND;

// The left column holds independent snapshots for this colony. The right
// side is always this pawn's route. Only TakePlannedLevel spends live XP.
internal sealed partial class BuildPlanWindow : Window
{
    readonly OriginComp owner;
    readonly Pawn pawn;
    Dictionary<string,string> Presets=>BuildPresets.Colony.entries;
    SheetStyle Theme=>owner.PawnStyle;
    static Color Gold=>SheetStyle.Accent(new Color(1,.82f,.53f));
    static readonly Color Light=new(.95f,.95f,.9f),Green=new(.55f,.9f,.72f);
    const TextAnchor Middle=TextAnchor.MiddleCenter;
    BuildPlan plan;
    Progression Goal=>plan.route;
    Progression Live=>owner.Build;
    bool compatible,missing;
    string name="",notice="",search="";
    Vector2 leftScroll,rightScroll;
    int tab;
    string[] spellIds;
    readonly string[] tabs={"RR_PlanLevels","RR_PlanPoints","RR_PlanBook"};
    protected override float Margin=>0;
    public override Vector2 InitialSize=>new(Math.Min(1120,UI.screenWidth-24),Math.Min(736,UI.screenHeight-24));
    internal BuildPlanWindow(OriginComp c){
        owner=c;pawn=(Pawn)c.parent;
        absorbInputAroundWindow=forcePause=doCloseX=true;
        closeOnAccept=false;
        Refresh();
    }
    void Refresh(){
        var saved=owner.CurrentPlan;
        missing=saved==null && owner.HasPlan;
        plan=saved??new BuildPlan(Progression.Unpack(Live.Pack()));
        compatible=!missing && plan.Compatible(Live);
        spellIds=null;
        notice="";
    }
    void Store(bool replace=false){
        // Importing another preset requires consent to automatic advancement.
        // Edits within this route preserve the player's existing preference.
        bool follow=owner.FollowPlan && !replace;
        owner.SetPlan(plan);
        Refresh();
        owner.FollowPlan=follow && compatible && Goal.Level>Live.Level;
    }
    static void Label(Rect r,string value,Color color,bool big=false,TextAnchor anchor=TextAnchor.MiddleLeft){
        GUI.color=color;
        Text.Anchor=anchor;
        Text.Font=big?GameFont.Medium:GameFont.Small;
        string shortText=value.Truncate(r.width);
        Widgets.Label(r,shortText);
        if(shortText!=value)TooltipHandler.TipRegion(r,value);
        Text.Font=GameFont.Small;Text.Anchor=TextAnchor.UpperLeft;GUI.color=Color.white;
    }
    void Note(Rect r,string value){
        var wrap=Text.WordWrap;
        Text.WordWrap=true;
        GUI.color=Theme.Muted;
        Widgets.Label(r,value);
        GUI.color=Color.white;
        Text.WordWrap=wrap;
    }
    bool Action(Rect r,string text,bool enabled=true,bool active=false,string hint=null){
        ClassWindow.OverviewWash(r,(active || enabled && Mouse.IsOver(r))?Theme.Selected:Theme.Row);
        if(active)ClassWindow.OverviewRule(r.x,r.yMax-2,r.width);
        Label(r.ContractedBy(3),text,!enabled?Theme.Muted:active?Gold:Light,false,Middle);
        if(hint!=null)TooltipHandler.TipRegion(r,hint);
        return enabled && Widgets.ButtonInvisible(r);
    }
    public override void DoWindowContents(Rect r){
        if(!owner.CanAdvance){Close();return;}
        var anchor=Text.Anchor;var color=GUI.color;var font=Text.Font;bool wrap=Text.WordWrap;
        using var palette=Theme.Enter();
        try{
            Text.WordWrap=false;Text.Font=GameFont.Small;Text.Anchor=TextAnchor.UpperLeft;GUI.color=Color.white;
            Theme.Paint(r.size);
            float w=r.width-72,h=r.height-172,split=Math.Min(289,w*.32f);
            ClassWindow.OverviewWash(new Rect(0,0,r.width,r.height),new Color(.02f,.04f,.06f,.82f));
            float toggle=Math.Max(374,r.width-430);
            ClassWindow.OverviewWash(new Rect(0,6,toggle,94),new Color(.01f,.02f,.04f,.95f));
            Label(new Rect(66,22,toggle-77,36),"RR_PlanTitle".Translate(pawn.LabelShortCap),Gold,true);
            Label(new Rect(66,55,toggle-71,28),"RR_PlanState".Translate(Live.Level,Goal.Level),Light);
            if(Action(new Rect(toggle,32,202,38),owner.FollowPlan?"RR_PlanOn".Translate():"RR_PlanOff".Translate(),
                owner.FollowPlan || compatible && Goal.Level>Live.Level && Live.Level>0 && !owner.HasRecruitRebuild,owner.FollowPlan,"RR_PlanAutoHelp".Translate()))
                owner.FollowPlan=!owner.FollowPlan;
            ClassWindow.OverviewRule(36,90,w);
            Widgets.BeginGroup(new Rect(36,100,split-10,h-25));
            try{Library(split-10,h-25);}finally{Widgets.EndGroup();}
            Widgets.DrawBoxSolid(new Rect(36+split,102,1,h-30),new Color(.7f,.7f,.64f,.4f));
            float space=w-split-19;
            Widgets.BeginGroup(new Rect(55+split,100,space,h-25));
            try{
                for(int i=0;i<tabs.Length;i++)
                    if(Action(new Rect(i*space/3,0,space/3-4,38),tabs[i].Translate(),true,i==tab)){
                        tab=i;rightScroll=Vector2.zero;
                    }
                if(tab==0)Levels(space,h-25);
                if(tab==1)Scores(space,h-25);
                if(tab==2)Spells(space,h-25);
            }finally{Widgets.EndGroup();}
            Footer(r.width,r.height);
        }finally{Text.Anchor=anchor;Text.WordWrap=wrap;GUI.color=color;Text.Font=font;}
    }
    void Library(float w,float h){
        Label(new(7,0,w-10,35),"RR_PlanLibrary".Translate(),Gold,true);
        Note(new(7,40,w-12,64),"RR_PlanLibraryHelp".Translate());
        string[] names=Presets.Keys.OrderBy(v=>v,StringComparer.CurrentCultureIgnoreCase).ToArray();
        float height=Math.Max(56,h-192);
        if(names.Length==0)Label(new(7,110,w-12,35),"RR_PlanEmpty".Translate(),Theme.Muted);
        Widgets.BeginScrollView(new Rect(0,105,w,height),ref leftScroll,new Rect(0,0,w-20,names.Length*44));
        try{
            for(int i=0;i<names.Length;i++){
                string key=names[i];
                if(Action(new Rect(0,i*44,w-20,40),key,true,name==key)){
                    name=key;notice="";
                }
            }
        }finally{Widgets.EndScrollView();}
        name=Widgets.TextField(new Rect(0,h-80,w-3,31),name,32);
        string entered=name.Trim();
        string id=names.FirstOrDefault(k=>string.Equals(k,entered,StringComparison.OrdinalIgnoreCase))??entered;
        bool exists=Presets.ContainsKey(id);
        float unit=w/3;
        if(Action(new(0,h-42,unit-2,38),"RR_PlanSave".Translate(),id.Length>0 && !id.Any(c=>char.IsControl(c)||c=='<'||c=='>') && compatible && Goal.Level>0)){
            void Save(){Presets[id]=plan.Pack();name=id;notice="RR_PlanSaved".Translate(id);}
            if(exists)Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("RR_PlanReplace".Translate(id),Save));
            else Save();
        }
        if(Action(new(unit,h-42,unit-2,38),"RR_PlanLoad".Translate(),exists)){
            var incoming=BuildPlan.Read(Presets[id]);
            if(incoming==null || !incoming.Compatible(Live))notice="RR_PlanConflict".Translate();
            else{
                void Load(){plan=incoming;Store(replace:true);rightScroll=Vector2.zero;tab=0;notice="RR_PlanLoaded".Translate(id);}
                if(owner.HasPlan)Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("RR_PlanLoadPrompt".Translate(id),Load));
                else Load();
            }
        }
        if(Action(new(unit*2,h-42,unit-2,38),"RR_PlanDelete".Translate(),exists))
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("RR_PlanDeletePrompt".Translate(id),()=>{Presets.Remove(id);name="";notice="";}));
    }
    void Footer(float w,float h){
        ClassWindow.OverviewRule(36,h-90,w-72);
        if(Action(new(36,h-69,116,40),"RR_PlanBack".Translate())){
            Close();Find.WindowStack.Add(new ClassWindow(owner));
        }
        if(Action(new(156,h-69,112,40),"RR_PlanReset".Translate(),owner.HasPlan,false,"RR_PlanResetPrompt".Translate()))
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("RR_PlanResetPrompt".Translate(),()=>{owner.SetPlan(null);Refresh();tab=0;rightScroll=Vector2.zero;}));
        bool next=compatible && Goal.Level>Live.Level;
        string info=notice!=""?notice:!compatible?"RR_PlanConflict".Translate().ToString():
            owner.HasRecruitRebuild?"RR_PlanRecruit".Translate().ToString():next && !owner.PlanAvailable?"RR_PlanWait".Translate().ToString():
            next && !owner.Earned?"RR_PlanXP".Translate(Live.Cost-Live.XP).ToString():"RR_PlanHelp".Translate().ToString();
        var box=new Rect(286,h-79,w-516,73);
        Note(box,info);TooltipHandler.TipRegion(box,info);
        if(Action(new Rect(w-216,h-70,176,42),next?"RR_PlanAdvance".Translate(Live.Level+1):"RR_PlanAdvanceEmpty".Translate(),
            next && owner.PlanAvailable && owner.Earned,true,"RR_PlanAdvanceHelp".Translate())){
            if(owner.TakePlannedLevel())Refresh();
            else notice="RR_PlanConflict".Translate();
        }
    }
    void Levels(float w,float h){
        if(Action(new(2,49,w*.57f-4,36),"RR_PlanAdd".Translate(Math.Min(20,Goal.Level+1)),compatible && Goal.Level<20,true,
            "RR_PlanDraft".Translate())){
            var d=Progression.Unpack(Goal.Pack());
            d.XP=d.Cost;
            Find.WindowStack.Add(new ClassWindow(owner,d,b=>{
                var added=new BuildPlan(b){order=plan.order};
                added.spells.AddRange(plan.spells);
                plan=added;Store();rightScroll.y=Math.Max(0,Goal.Level*62-h+100);
            }));
        }
        if(Action(new(w*.57f,49,w*.43f-3,36),"RR_PlanTrim".Translate(),compatible && Goal.Level>Live.Level)){
            var d=Progression.Unpack(Live.Pack());
            while(d!=null && d.Level<Goal.Level-1)d=plan.Next(owner,d,true);
            if(d==null)notice="RR_PlanConflict".Translate();
            else{
                if(d.Level==0){owner.SetPlan(null);Refresh();return;}
                var spent=d.AssignedPoints.ToList();
                var reduced=new BuildPlan(d){order=string.Concat(plan.order.Where(c=>spent.Remove(c)))};
                reduced.spells.AddRange(plan.spells);
                plan=reduced;Store();
            }
        }
        if(Goal.Level==0){
            Note(new(18,118,w-36,h-126),"RR_PlanStart".Translate());
            return;
        }
        var ranks=new int[12];
        Widgets.BeginScrollView(new Rect(0,96,w,h-98),ref rightScroll,new Rect(0,0,w-20,Goal.Level*62));
        try{
            for(int i=1;i<=Goal.Level;i++){
                var c=Goal.ClassAt(i);
                int rank=++ranks[(int)c];
                float y=(i-1)*62;
                if(y+61<rightScroll.y || y>rightScroll.y+h)continue;
                bool earned=i<=Live.Level;
                Rect area=new(0,y,w-21,59);
                ClassWindow.OverviewWash(area,i==Live.Level+1?Theme.Selected:Theme.Row);
                Label(new(0,y,34,58),i.ToString(),earned?Green:Gold,false,Middle);
                ClassArt.Draw((int)c,37,y+5,46,earned?.72f:1);
                string title=DisplayText.Get(c.ToString())+"  "+rank;
                if(rank>=3)title+="    ·    "+DisplayText.Specialization(c,Goal.Subclass(c));
                Label(new(94,y+1,w-244,29),title,earned?Light:Gold);
                Label(new(w-143,y+1,116,28),(earned?"RR_PlanTaken":"RR_PlanFuture").Translate(),earned?Green:Theme.Muted,false,TextAnchor.MiddleRight);
                var list=new List<string>();
                if(i==1)list.Add(DisplayText.Get(Goal.Origin));
                if(c==PathClass.Fighter && rank==1)list.Add(DisplayText.Get(Goal.Style));
                if(i==1 || rank==3 && Goal.ClassAt(1)!=c)list.Add(DisplayText.Get(Goal.Training(c)));
                if(Goal.Pick(i)!="")list.Add(DisplayText.Get(Goal.Pick(i)));
                if(Goal.FeatAt(i)!="")list.Add(DisplayText.Get(Goal.FeatAt(i)));
                else if(Goal.IsImprovement(i))list.Add(DisplayText.Get(ClassCatalog.Improvement));
                foreach(var f in ClassCatalog.For(c,Goal.Subclass(c)).Where(f=>f.Rank==rank))list.Add(DisplayText.Get(f.Name));
                string line=string.Join("  ·  ",list.Where(v=>!string.IsNullOrEmpty(v)).Distinct());
                if(line=="")line="RR_PlanNoChoice".Translate();
                Label(new(94,y+28,w-124,27),line,Light);
            }
        }finally{Widgets.EndScrollView();}
    }
    void Scores(float w,float h){
        Note(new(4,51,w-10,60),"RR_PlanPointsHelp".Translate(Goal.Points));
        string assigned=string.Join("  →  ",plan.order.Select(c=>DisplayText.Get(Progression.Abilities[c-'0'])));
        Label(new(4,108,w-8,31),assigned==""?"RR_PlanNone".Translate().ToString():assigned,Gold);
        float height=h-193;
        float stride=Math.Clamp(height/6,36,48);
        Widgets.BeginScrollView(new Rect(0,139,w,height),ref rightScroll,new Rect(0,0,w-20,6*stride));
        try{
            for(int i=0;i<6;i++){
                int total=owner.ChoiceScore(Goal,i);
                float y=i*stride;
                Label(new(10,y,w*.5f-18,stride),DisplayText.Get(ScoreWindow.Names[i]),Light);
                Label(new(w*.50f,y,w*.29f,stride),owner.ChoiceScore(Live,i)+"   →   "+total,Gold);
                if(Action(new(w-122,y+1,95,stride-2),"+1",compatible && Goal.Points>0 && total<Goal.AllocationCap(i) && RimDndMod.Settings.mode!=WorldMode.Neutral) &&
                    plan.Allocate(owner,i))Store();
            }
        }finally{Widgets.EndScrollView();}
        if(Action(new(4,h-45,w-9,39),"RR_PlanUndoPoint".Translate(),compatible && plan.order.Length>Live.AssignedPoints.Length)){
            // Only future points are editable. Keep this pawn's existing allocations.
            var spent=Live.AssignedPoints.ToList();
            int last=-1;
            for(int i=0;i<plan.order.Length;i++)if(!spent.Remove(plan.order[i]))last=i;
            if(last>=0){
                Goal.UndoPlannedPoint(plan.order[last]-'0');
                plan.order=plan.order.Remove(last,1);
                Store();
            }
        }
    }
    string[] SpellOptions(){
        var available=new List<string>();
        for(int i=0;i<OriginComp.Pages.Length;i++){
            var p=OriginComp.Pages[i];
            foreach(var c in Goal.Classes){
                int need=SpellLists.Required(c,Goal.Subclass(c),i);
                if(need<=0 || need>Goal.Rank(c) || c==PathClass.Warlock && !Goal.ArcanumAllows(p.rank,p.id))continue;
                available.Add(p.id);break;
            }
        }
        return plan.spells.Concat(available.OrderBy(id=>OriginComp.Pages[SpellLists.Index(id)].rank)
            .ThenBy(id=>DisplayText.Get(OriginComp.Pages[SpellLists.Index(id)].name))).Distinct()
            .Where(id=>SpellLists.Index(id)>=0 && (search=="" || DisplayText.Get(OriginComp.Pages[SpellLists.Index(id)].name).Contains(search,StringComparison.OrdinalIgnoreCase))).ToArray();
    }
    void Spells(float w,float h){
        Note(new(4,49,w-12,66),"RR_PlanBookHelp".Translate());
        Label(new(4,117,69,32),DisplayText.Get("Find"),Theme.Muted);
        string query=Widgets.TextField(new Rect(76,116,w-284,31),search);
        if(query!=search){search=query;spellIds=null;rightScroll=Vector2.zero;}
        if(Action(new(w-199,114,192,35),"RR_PlanCopyBook".Translate(),compatible && owner.HasBook,false,"RR_PlanCopyHelp".Translate())){
            for(int j=0;j<OriginComp.Pages.Length;j++)
                if(owner.AvailablePage(j) && !owner.AlwaysReady(j) && owner.Prepared(OriginComp.Pages[j].id) && !plan.spells.Contains(OriginComp.Pages[j].id))
                    plan.spells.Add(OriginComp.Pages[j].id);
            Store();rightScroll=Vector2.zero;
        }
        var ids=spellIds??=SpellOptions();
        if(ids.Length==0){Note(new(5,173,w-10,66),"RR_PlanNoPages".Translate());return;}
        Widgets.BeginScrollView(new Rect(0,159,w,h-161),ref rightScroll,new Rect(0,0,w-20,ids.Length*51));
        try{
            for(int i=Math.Max(0,(int)rightScroll.y/51);i<ids.Length && i*51<rightScroll.y+h-151;i++){
                var p=OriginComp.Pages[SpellLists.Index(ids[i])];
                int index=plan.spells.IndexOf(p.id);
                bool chosen=index>=0;
                float y=i*51;
                var area=new Rect(0,y,w-20,48);
                ClassWindow.OverviewWash(area,chosen?Theme.Selected:Theme.Row);
                Label(new(0,y,42,48),chosen?(index+1).ToString():"",Gold,false,Middle);
                FeatureArt.Draw(p.icon,46,y+3,42);
                Label(new(98,y,w-273,48),DisplayText.Get(p.name),chosen?Gold:Light);
                Label(new(w-171,y,96,48),DisplayText.Get(p.rank==0?"Cantrip":"Rank "+p.rank),Theme.Muted);
                TooltipHandler.TipRegion(area,DisplayText.Get(p.name)+"\n"+DisplayText.Get(p.detail));
                Label(new(w-76,y,50,48),chosen?"−":"+",Light,true,Middle);
                if(compatible && Goal.Level>0 && Widgets.ButtonInvisible(area)){
                    if(chosen)plan.spells.RemoveAt(index);
                    else plan.spells.Add(p.id);
                    Store();break;
                }
            }
        }finally{Widgets.EndScrollView();}
    }
}
