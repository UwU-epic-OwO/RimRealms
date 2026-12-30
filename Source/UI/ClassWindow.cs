using System;
using System.Linq;

using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

// A forecast stays local until the player explicitly queues a destination.
public sealed partial class ClassWindow : Window
{
    readonly OriginComp comp;
    readonly Pawn pawn;
    readonly Progression original,recruit;
    Progression following;
    readonly Action<Progression> savePlan;
    bool Planning=>savePlan!=null;
    bool Rebuilding=>recruit!=null && !Planning;
    Progression Build=>recruit??comp.Build;
    bool AtCap=>Build.Level>=20;
    bool Eligible=>Planning?!AtCap:Rebuilding?Build.Level<original.Level && Build.XP>=Build.Cost:comp.Earned;
    string TakeLabel=>Planning?"RR_PlanAdd".Translate(Next).ToString():Rebuilding?(Next==original.Level?"Review rebuild   ›":"Next level   ›"):$"Take {path} {Rank}";
    internal static void Rebuild(OriginComp owner){
        if(!owner.CanRebuildAdventurer)return;
        Find.WindowStack.Add(new ClassWindow(owner,new Progression{XP=Experience.Total(owner.Build.Level)}));
    }
    public override void PostClose(){
        base.PostClose();
        // Wait until this planner leaves the stack. Cancel never queues another level.
        if(following!=null && comp.Build==original && comp.CanRebuildAdventurer)
            Find.WindowStack.Add(new ClassWindow(comp,following));
    }
    readonly int entered;
    // Preview only. Use the colony's health model when comparing vitality gains.
    readonly int conMod;
    readonly bool hasScores;
    internal double BaseResistance=>Progression.Resistance(Build.VitalityBonus(conMod));
    string ResistanceLabel=>hasScores?"Base resistance":"Level resistance";
    int PreviewGain(int level,PathClass c)
    {
        int gain=Progression.VitalityGain(c,level,conMod);
        for(int i=1;i<=Math.Min(level,Next);i++){
            string taken=i<=Build.Level?Build.FeatAt(i):hasClass && (i!=level||c==path)?feat:"";
            gain+=Progression.FeatVitality(taken,level);
            if(i<level)gain-=Progression.FeatVitality(taken,level-1);
        }
        return gain;
    }
    static string BodyPreview(int from,int to)=>"RR_BodyFactor".Translate((1+from/50f).ToString("0.##")).ToString()+" → ×"+(1+to/50f).ToString("0.##");
    string ResistancePreview(int level,PathClass next)
    {
        int points=0;
        for(int k=1;k<level;k++)points+=PreviewGain(k,order[k]);
        if(SetupControls.BodyHealth)return BodyPreview(level==1?conMod:points,points+PreviewGain(level,next));
        return $"{ResistanceLabel}   {Progression.Resistance(level==1?conMod:points):0.##%} → {Progression.Resistance(points+PreviewGain(level,next)):0.##%}";
    }
    readonly PathClass?[] choices=new PathClass?[21];
    readonly PathClass[] order=new PathClass[21];
    readonly int[] rank=new int[21];
    readonly string[] subclasses=Enumerable.Repeat("",playable.Length).ToArray();
    bool NeedsSubclass=>!AtCap && Rank==3;
    string specialty=>NeedsSubclass?subclasses[(int)path]:"";
    string Branch(PathClass c)=>Build.Subclass(c)!=""?Build.Subclass(c):
        queued?.route.Rank(c)>=3?queued.route.Subclass(c):subclasses[(int)c];
    PathClass path;

    int Next=>Build.Level+1;
    bool Fighter=>path==PathClass.Fighter;
    bool StyleNeeded=>Fighter && Build.Fighter==0;
    int Rank=>Build.Rank(path)+1;
    static Color Gold=>SheetStyle.Accent(new Color(1f,.82f,.51f));
    static readonly Color  Light=new(.94f,.94f,.89f),
        Dark=new(.025f,.042f,.055f,.91f), Green=new(.55f,.9f,.72f), Dim=new(.55f,.60f,.64f);
    const TextAnchor Mid=TextAnchor.MiddleCenter, Right=TextAnchor.MiddleRight;
    SheetStyle Theme=>comp.PawnStyle;
    public override Vector2 InitialSize=>new(Math.Min(1130,UI.screenWidth-24),Math.Min(768,UI.screenHeight-24));
    protected override float Margin=>0;
    static readonly PathClass[] playable=Enum.GetValues(typeof(PathClass)).Cast<PathClass>().ToArray();
    enum Step { Class, Feat, Feature, Subclass, Style, Training, Review, Future }
    Step step;
    readonly string[] featurePicks=Enumerable.Repeat("",playable.Length).ToArray();
    ClassCatalog.DecisionDef Decision=>Build.NextDecision(path,Branch(path),training);
    string pick=>Decision!=null?featurePicks[(int)path]:"";
    readonly string[] featPicks=Enumerable.Repeat("",playable.Length).ToArray();
    bool HasFeatStep=>!AtCap && (Progression.ASI(path,Rank)||Rank==19);
    string feat=>HasFeatStep?featPicks[(int)path]:"";
    internal void PickFeat(string value)
    {
        if(!HasFeatStep||!Build.FeatOptions(path).Contains(value))return;
        featPicks[(int)path]=value;
        RefreshRows();
        inspection=Next;
        selectedGift=Math.Max(0,catalog[(int)path].cells[Rank].FindIndex(t=>t.icon is >=200 and <=243 or >=40 and <=62 or FeatureArt.Feat or FeatureArt.Boon or FeatureArt.ASI));
    }
    internal void PickFeature(string value)
    {
        if(Decision==null||!Decision.Options.Contains(value))return;
        featurePicks[(int)path]=value;
        RefreshRows();
        inspection=Next;
        selectedGift=Math.Max(0,catalog[(int)path].cells[Rank].FindIndex(t=>Decision.Expertise ? t.icon==29 : t.title==value));
        if(Build.NeedsTraining(path)&&training=="")SetStep(Step.Training);
        else if(HasFeatStep)SetStep(Step.Feat);
    }
    bool hasClass;
    int editing;
    Vector2 listScroll, timeline;
    PathRow[] catalog;
    internal string[] RowNames=playable.Select(c=>c.ToString()).ToArray();
    internal float ClassOffset { get=>listScroll.y; set=>listScroll.y=value; }
    internal void ChangeClass()=>SetStep(Step.Class);
    internal bool PickingClass=>step==Step.Class;
    internal bool PickingTraining=>step==Step.Training;
    internal PathClass ForecastAt(int level)=>order[level];
    public ClassWindow(OriginComp owner):this(owner,null){}
    internal ClassWindow(OriginComp owner,Progression draft,Action<Progression> planning=null)
    {
        savePlan=planning;
        original=owner.Build;
        recruit=draft;
        comp=owner; pawn=(Pawn)owner.parent; entered=Build.Level;
        var data=owner.Read();
        hasScores=data!=null;
        var scores=recruit!=null && hasScores?Enumerable.Range(0,6).Select(i=>owner.ChoiceScore(Build,i)).ToArray():data?.Scores;
        conMod=OriginComp.VitalityModifier(data,scores);
        forcePause=true; doCloseX=true; closeOnAccept=false; absorbInputAroundWindow=true;
        if(!Rebuilding && !Planning)ReadRoute();
        var last=entered==0 ? PathClass.Fighter : Build.ClassAt(entered);
        if(queued!=null && queued.route.Level>entered)Select(queued.route.ClassAt(Next));
        else if(entered>0 && Build.CanTake(last)) Select(last);
        else
        {
            path=playable.FirstOrDefault(Build.CanTake);
            if(AtCap) path=last;
            step=AtCap ? Step.Review : Step.Class;
            Forecast();
        }
    }
    void SetStep(Step value){
        browser=null;
        if(value==Step.Feat && HasFeatStep){OpenFeats(null);value=Step.Review;}
        step=value;
        listScroll=Vector2.zero;
    }
    internal void Select(PathClass proposed)
    {
        if(!Build.CanTake(proposed)) return;
        path=proposed;
        hasClass=true;
        SetStep(NeedsSubclass && specialty=="" ? Step.Subclass : StyleNeeded && style=="" ? Step.Style :
            Decision!=null && pick=="" ? Step.Feature : LastDecision());
        Forecast();
    }
    void Forecast()
    {
        int[] counts=new int[playable.Length];
        for(int i=1;i<=20;i++)
        {
            order[i]=i<=Build.Level ? Build.ClassAt(i) : i==Next ? path : choices[i]??order[i-1];
            rank[i]=++counts[(int)order[i]];

        }
        inspection=0; selectedGift=0;
        RefreshRows();
        jump=Math.Max(1,Build.Level);
    }
    void RefreshRows()=>catalog=playable.Select(CreateRow).ToArray();
    internal void Plan(int level,PathClass? proposed)
    {
        if(level<=Next || level>20) return;
        choices[level]=proposed;
        Forecast();
        jump=level;
        SetStep(resume);
    }
    Step resume;
    int jump;
    // Each level owns a list of independent rewards. Choice keys are scoped to the class.
    internal enum Gift { Style, Surge, Champion, Bolt, Armor, Recovery, Evocation, Ray, Training }
    static readonly (int icon,string name,string text)[] cards={
        (FeatureArt.Style,"Fighting Style","Choose a permanent weapon or defense bonus. Archery also applies to firearms."),
        (FeatureArt.Surge,"Action Surge","For 6 seconds, move and work twice as fast. Halve melee recovery. Aim and ranged recovery take up to 50% less time depending on weapon type. Does not interrupt an action already in progress.\nOnce per short rest, twice at Fighter level 17. Allow 6 seconds between uses."),
        (FeatureArt.Champion,"Champion","10% chance to double physical attack damage, rising to 15% at Fighter 15."),
        (FeatureArt.Bolt,"Fire Bolt","You hurl a mote of flame. Its damage increases with your casting ability and character level.\nCantrip   ·   24 cells   ·   3-second cooldown"),
        (FeatureArt.Armor,"Mage Armor","Spend 1 slot to conjure steel plate protection for 6 colony hours. Stronger worn armor takes precedence."),
        (FeatureArt.Recovery,"Arcane Recovery","Restore one spent spell slot every 24 colony hours. Each slot also returns naturally one day after use."),
        (FeatureArt.Evocation,"Evocation","Your Fire Bolt and each ray of Scorching Ray deal 2 extra damage."),
        (FeatureArt.Ray,"Scorching Ray","You loose three rays of fire at a creature. Each slot rank above 2 adds one ray.\nRank 2   ·   24 cells   ·   3-second cooldown (6 at rank 4+)"),
        (FeatureArt.Training,"Training","Choose a new proficiency at starting rank 1 or rank 3 in each later class. "+Scaling)
    };
    internal void ChooseSubclass(string name)
    {
        if(!NeedsSubclass || !ClassCatalog.Options(path).Contains(name))return;
        if(subclasses[(int)path]!=name)featurePicks[(int)path]="";
        subclasses[(int)path]=name;
        RefreshRows();
        inspection=Next;selectedGift=0;
        if(Decision!=null && pick=="")SetStep(Step.Feature);
        else if(Build.NeedsTraining(path) && training=="")SetStep(Step.Training);
    }
    readonly string[] selections=Enumerable.Repeat("",playable.Length+1).ToArray();
    string style=>StyleNeeded ? selections[0] : "";
    string training=>Build.NeedsTraining(path) ? selections[1+(int)path] : "";
    int Missing=>(HasFeatStep&&feat==""?1:0)+(Decision!=null&&pick==""?1:0)+(NeedsSubclass && specialty==""?1:0)+(StyleNeeded && style=="" ? 1:0)+(Build.NeedsTraining(path) && training=="" ? 1:0);
    int inspection;

    internal PathClass Selected=>path;
    internal void Inspect(int level,Gift gift){ inspection=level;selectedGift=Math.Max(0,catalog[(int)order[level]].cells[rank[level]].FindIndex(v=>v.icon==cards[(int)gift].icon)); }
    internal void OpenFeature(int level,int index)
    {
        inspection=level;selectedGift=index;
        if(level!=Next || !hasClass || AtCap) return;
        int icon=catalog[(int)order[level]].cells[rank[level]][index].icon;
        if(HasFeatStep && icon is FeatureArt.ASI or >=200 and <=243 or >=40 and <=62 or FeatureArt.Feat or FeatureArt.Boon)SetStep(Step.Feat);
        if(Decision!=null && icon==29)SetStep(Step.Feature);
        if(index==0 && NeedsSubclass)SetStep(Step.Subclass);
        if(icon==FeatureArt.Style && StyleNeeded) SetStep(Step.Style);
        if(icon==FeatureArt.Training && Build.NeedsTraining(path)) SetStep(Step.Training);
    }
    internal void Choose(Gift gift,string value)
    {
        if(!hasClass) return;
        if(gift==Gift.Style && StyleNeeded && Build.AvailableStyles.Contains(value)){
            selections[0]=value;
            if(Build.NeedsTraining(path) && training=="") SetStep(Step.Training);
        }
        if(gift==Gift.Training && Build.NeedsTraining(path) && Build.AvailableTrainings(path).Contains(value))
        {
            selections[1+(int)path]=value;
            if(Decision?.Expertise==true && !Decision.Options.Contains(pick))
            {
                featurePicks[(int)path]="";
                SetStep(Step.Feature);
            }
        }
        RefreshRows();
    }
    internal bool Ready=>hasClass && step!=Step.Class && step!=Step.Future && !Comparing && !AtCap && Eligible && Missing==0;
    internal bool Confirm()=>!Planning && !Rebuilding && Ready && comp.Advance(path,training,style,specialty,pick,feat);
    string Selection(int i,Gift g)
    {
        if(i>entered && i<=QueuedThrough)return g==Gift.Style?queued.route.Style:g==Gift.Training?queued.route.Training(order[i]):"";
        if(i==Next) return g==Gift.Style ? style : g==Gift.Training ? training : "";
        if(i>Next) return "";
        if(g==Gift.Style) return Build.Style;
        if(g==Gift.Training) return Build.Training(order[i]);
        return "";
    }
    string Description(int i,Gift g)
    {
        string s=Selection(i,g);
        if(s=="")return g==Gift.Training && PickingTraining?"Choose a new proficiency.":cards[(int)g].text;
        if(g==Gift.Training)return s+"\n"+Describe(s,(i==Next?Build.NextTrainingTier(path):Build.TrainingTier(i))*(Build.IsExpert(s)?2:1))+(PickingTraining?"":"\n"+Scaling);
        return s+"\n"+Stats(ClassCatalog.Choice(s));
    }
    static void TextAt(float x,float y,float w,float h,string s,Color color,TextAnchor anchor=TextAnchor.MiddleLeft,bool big=false)
    {
        Text.Font=big ? GameFont.Medium : GameFont.Small;
        Text.Anchor=anchor; GUI.color=color;
        Widgets.Label(new Rect(x,y,w,h),DisplayText.Get(s).Truncate(w));
        GUI.color=Color.white;
    }
    static void Fill(float x,float y,float w,float h,Color color)=>Widgets.DrawBoxSolid(new Rect(x,y,w,h),color);
    public override void DoWindowContents(Rect rect)
    {
        if(!comp.CanAdvance || entered!=Build.Level || Rebuilding && (original!=comp.Build || !comp.CanRebuildAdventurer)){ Close();return; }
        if(waypoint!=null){waypoint.DoWindowContents(rect);return;}
        var font=Text.Font; var anchor=Text.Anchor; var color=GUI.color; bool wrap=Text.WordWrap;
        try
        {
            GUI.color=Color.white; Text.WordWrap=false;
            using var palette=Theme.Enter();
            Theme.Paint(rect.size);
            float w=rect.width-68;
            if(browser!=null){DrawFeatPage(rect);return;}
            Header(rect);
            if(choiceDraft!=null){DrawGrants(rect);return;}
            var box=new Rect(34,109,w,rect.height-189);
            Widgets.BeginGroup(box);
            try
            {
                if(Comparing) DrawPaths(w,box.height);
                else DrawBuild(w,box.height);
            }
            finally { Widgets.EndGroup(); }
            Footer(rect);
        }
        finally { Text.Font=font;Text.Anchor=anchor;GUI.color=color;Text.WordWrap=wrap; }
    }
    const string Scaling="×2 at character level 5, ×3 at 9, ×4 at 13, ×5 at 17.";
    string ExpertiseText(string name,int level)
    {
        int tier=level==Next?Build.NextTrainingTier(path):Build.TrainingTier(level);
        return "RR_TrainDouble".Translate(tier).ToString()+"\n"+Describe(name,2*tier);
    }
    internal string Describe(string name,int multiplier=1)
    {
        string text=Progression.Describe(name,multiplier);
        foreach(var stat in Registry.Affected)
            if(text.Contains(stat.defName)) text=text.Replace(stat.defName,stat.LabelCap.ToString()+
                (stat.Worker.IsDisabledFor(pawn) ? " (disabled)" : ""));
        return text;
    }
}
