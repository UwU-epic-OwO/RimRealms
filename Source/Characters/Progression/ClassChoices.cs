using System;
using System.Linq;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class ClassWindow
{
    // Feathered highlights and tapered rules let the sheet artwork show through.
    [StaticConstructorOnStartup]
    static class Ink
    {
        internal static readonly Texture2D Wash=Make(false), Rule=Make(true);
        static Texture2D Make(bool rule)
        {
            const int w=256,h=48;
            var pixels=new Color[w*h];
            for(int y=0;y<h;y++)
            for(int x=0;x<w;x++)
            {
                float u=Math.Abs(2f*x/(w-1)-1), v=Math.Abs(2f*y/(h-1)-1);
                float a=rule ? (1-u*u)*Mathf.Clamp01(1.4f-v*24) :
                    (1-u*u)*(1-v*v)*Mathf.Clamp01(1.05f-v*v*v-.07f*Mathf.Sin(x*.4f+y));
                if(rule && u<.2f)
                {
                    float leaf=Mathf.Sin(u*16)*.39f;
                    a=Math.Max(a,Mathf.Clamp01((.13f-Math.Abs(leaf-v))*9)*(1-u*5));
                    a=Math.Max(a,Mathf.Clamp01((.68f-u*21-v)*8));
                }
                pixels[y*w+x]=new Color(1,1,1,a);
            }
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,false);
            texture.SetPixels(pixels);texture.Apply(false,true);
            return texture;
        }
    }
    static void Wash(Rect r,Color color,bool rule=false)
    {
        if(SheetStyle.Vanilla){
            if(rule)Widgets.DrawBoxSolid(new Rect(r.x,r.center.y,r.width,1),new Color(.55f,.58f,.6f,.55f));
            else if(color.maxColorComponent>.08f)Widgets.DrawBoxSolid(r,color);
            else Widgets.DrawBoxSolid(r,new Color(0,0,0,.11f));
            return;
        }
        if(rule)color=SheetStyle.Accent(color);
        GUI.color=color;GUI.DrawTexture(r,rule?Ink.Rule:Ink.Wash);GUI.color=Color.white;
    }
    static void Rule(float x,float y,float w)=>Wash(new Rect(x,y-9,w,18),new Color(.96f,.72f,.38f,.78f),true);
    static void Paragraph(Rect r,string text,Color color)
    {
        Text.Font=GameFont.Small;Text.Anchor=TextAnchor.MiddleLeft;Text.WordWrap=true;GUI.color=color;
        Widgets.Label(r,DisplayText.Get(text));
        GUI.color=Color.white;Text.WordWrap=false;
    }
    bool Pick(Rect r,string label,bool selected,string tip="",bool enabled=true)
    {
        if(selected || enabled && Mouse.IsOver(r)) Wash(r,Theme.Selected);
        if(selected) Rule(r.x,r.yMax-2,r.width);
        TextAt(r.x+3,r.y,r.width-6,r.height,label,!enabled ? Dim : selected||Mouse.IsOver(r) ? Gold : Light,Mid);
        if(tip!="") TooltipHandler.TipRegion(r,DisplayText.Get(tip));
        return enabled && Widgets.ButtonInvisible(r);
    }
    string featFilter="";
    string[] SearchFeats(string[] options,Rect r,ref string query,ref Vector2 scroll,bool spells=false){
        Text.Font=GameFont.Small;
        TextAt(r.x,r.y,56,r.height,"Find",Theme.Muted);
        var field=new Rect(r.x+46,r.y,r.width-87,r.height);
        string next=Widgets.TextField(field,query);
        if(Pick(new Rect(field.xMax+4,r.y,35,r.height),"×",false,"Clear search"))next="";
        if(next!=query){query=next;scroll=Vector2.zero;}
        string term=query.Trim();
        if(term.Length==0)return options;
        if(spells)return options.Where(s=>{
            var p=OriginComp.Pages[SpellLists.Index(s)];
            return p.name.Contains(term,StringComparison.OrdinalIgnoreCase) ||
                DisplayText.Get(p.name).Contains(term,StringComparison.OrdinalIgnoreCase) ||
                DisplayText.Get(p.detail).Contains(term,StringComparison.OrdinalIgnoreCase);
        }).ToArray();
        return options.Where(s=>s.Contains(term,StringComparison.OrdinalIgnoreCase) ||
            FeatDescription(s).Contains(term,StringComparison.OrdinalIgnoreCase)).ToArray();
    }
    static string FeatDescription(string name){
        string desc=Stats(ClassCatalog.Choice(name));
        if(ClassCatalog.PointsFor(name)==1 && !name.StartsWith("Boon of "))
            desc=desc.Replace("+1 to a related ability","+1   ·   "+string.Join(" / ",Progression.Related(name)));
        return desc;
    }
    bool FeatFits(string name){
        if(ClassCatalog.PointsFor(name)!=1)return true;
        var scores=comp.Read()?.Scores;
        return scores==null || Build.GrantOptions("Score "+name).Any(s=>{
            int a=Array.IndexOf(Progression.Abilities,s);
            return (recruit!=null?comp.ChoiceScore(Build,a):scores[a])<Build.AllocationCap(a);
        });
    }
    void Header(Rect rect)
    {
        float right=rect.width-403;
        Wash(new Rect(4,6,436,112),Dark);
        TextAt(52,30,325,34,pawn.LabelShortCap.ToString(),Gold,TextAnchor.MiddleLeft,true);
        TextAt(52,62,325,26,Planning?"RR_PlanDraft".Translate().ToString():Rebuilding?"Recruitment   ·   Uncommitted draft":comp.ClassLabel,Light);
        Wash(new Rect(right-78,6,469,112),Dark);
        FeatureArt.Draw(FeatureArt.Level,right-24,25,76);
        TextAt(right-24,44,76,38,Build.Level.ToString(),Light,Mid,true);
        TextAt(right+60,30,250,34,Planning?"RR_PlanPreview".Translate().ToString():"Character level",Gold,TextAnchor.MiddleLeft,true);
        TextAt(right+60,63,248,25,Planning?"RR_PlanAdd".Translate(Next).ToString():Rebuilding?$"Choose level {Next} of {original.Level}":AtCap?"Available ranks complete":entered==0?(AdventureRules.Now.badges?"RR_BadgeCost".Translate().ToString():"First level is free"):$"{Build.XP:N0} / {Build.Cost:N0} XP",Light);
        TooltipHandler.TipRegion(new Rect(right-24,25,320,76),DisplayText.Get(Planning?"RR_PlanHelp".Translate().ToString():Rebuilding?"Rebuild one level at a time. Closing the planner discards the entire draft and keeps your free rebuild.":comp.XpSummary+"\n"+comp.PowerSummary));
        bool plans=!Planning && !revising && !Rebuilding && choiceDraft==null;
        comp.ThemeButton(new Rect(rect.width/2-84,plans?20:40,168,34));
        if(plans && Pick(new Rect(rect.width/2-84,57,168,35),"RR_Plans".Translate(),comp.HasPlan,"RR_PlanHelp".Translate())){
            Close();
            Find.WindowStack.Add(new BuildPlanWindow(comp));
        }
        Rule(42,105,rect.width-84);
    }
    void Footer(Rect rect)
    {
        float y=rect.height-71,w=rect.width;
        Rule(43,y-7,w-86);
        if(Comparing)
        {
            TextAt(55,y,w-345,40,"Your pending choices are preserved.",Light);
            if(Pick(new Rect(w-258,y,206,40),"Back to build",true)) ReturnToBuild();
            return;
        }
        if(Pick(new Rect(70,y,92,40),AtCap?"Close":"Cancel",false)){if(inlineOwner!=null)inlineOwner.DiscardRoute();else Close();}
        if(Pick(new Rect(163,y,140,40),"Compare classes",false)) ViewPaths();
        if(QueuedThrough>entered && !Comparing){
            bool available=comp.PlanAvailable && comp.Earned;
            TextAt(310,y,w-604,40,"RR_QueuedThrough".Translate(QueuedThrough),Theme.Muted,Right);
            if(Pick(new Rect(w-285,y,208,40),"RR_PlanAdvance".Translate(Next),available,"RR_PlanAdvanceHelp".Translate(),available)){
                if(comp.TakePlannedLevel())Close();else PlanConflict();
            }
            return;
        }
        bool dev=!Planning && !Rebuilding && comp.CanGrantDevXP && !Eligible;
        if(dev && Pick(new Rect(304,y,113,40),"DEV +level XP",false)) comp.GrantDevXP(Build.Cost-Build.XP);
        float start=dev?422:302;
        string status=AtCap?"All available levels earned":step==Step.Future?"Preview only":step==Step.Class?"Choose a class to continue":
            Missing>0 ? (Missing==1?"RR_PlanChoiceLeft":"RR_PlanChoicesLeft").Translate(Missing).ToString() :
            !Eligible?"Earn XP from work and combat":Rebuilding?"Cancel discards the whole draft":"Only this level is permanent";
        if(Planning && Missing==0)status="RR_PlanDraft".Translate();
        if(inlineOwner!=null)status="RR_PlanTo".Translate(inlineOwner.destination);
        TextAt(start,y,w-start-293,40,status,Theme.Muted,Right);
        if(hasClass && !AtCap && step!=Step.Class && step!=Step.Future &&
            Pick(new Rect(w-285,y,208,40),Eligible?(SpellGrant?"Choose spells   ›":entered==0 || HasFeatStep && feat!=ClassCatalog.Improvement || Build.HasPending?"Continue   ›":TakeLabel):$"{Build.Cost-Build.XP} XP needed",Ready,"",Ready) && ReviewChoices()) Close();
    }
    void DrawBuild(float w,float h)
    {
        float split=Math.Min(360,w*.35f);
        Wash(new Rect(-90,-120,w+180,h+240),new Color(.01f,.023f,.03f,.66f));
        Fill(split,16,1,h-32,new Color(.94f,.73f,.4f,.42f));
        TextAt(split-12,h/2-12,25,24,"◆",Gold,Mid);
        if(QueuedThrough>entered && step!=Step.Future)DrawQueuedSteps(split-12,h);
        else DrawSteps(split-12,h);
        Widgets.BeginGroup(new Rect(split+17,0,w-split-22,h));
        try { DrawTimeline(w-split-22,h); } finally { Widgets.EndGroup(); }
    }
    string Summary=>AtCap?"Class history":$"{path}   ·   Level {Rank}";
    bool ArcanaGrant=>path==PathClass.Cleric && Rank==17 && Branch(path)=="Arcana";
    bool SpellGrant=>ArcanaGrant || path==PathClass.Wizard && Rank is 18 or 20 ||
        path==PathClass.Warlock && Rank is 11 or 13 or 15 or 17;
    void DrawSteps(float w,float h)
    {
        bool selecting=step==Step.Class || step==Step.Future;
        float y=4;
        if(!selecting && !AtCap)
        {
            FeatureArt.Draw(ClassIcon(path),9,y+5,45);
            TextAt(63,y,w-71,31,Summary,Gold,TextAnchor.MiddleLeft,true);
            TextAt(64,y+28,115,22,"Change class  ›",Theme.Muted);
            double next=Progression.Resistance((Build.Level==0?0:Build.VitalityBonus(conMod))+PreviewGain(Next,path));
            string comparison=SetupControls.BodyHealth?BodyPreview(Build.VitalityBonus(conMod),(Build.Level==0?0:Build.VitalityBonus(conMod))+PreviewGain(Next,path)):
                w<341?$"{BaseResistance:0.#%} → {next:0.#%}":$"Resist  {BaseResistance:0.#%} → {next:0.#%}";
            TextAt(176,y+28,w-182,22,comparison,Gold,Right);
            TooltipHandler.TipRegion(new Rect(0,y,w,54),DisplayText.Get(ResistancePreview(Next,path)));
            if(Widgets.ButtonInvisible(new Rect(0,y,w,54))) SetStep(Step.Class);
            y+=58;
        }
        if(y>4) Rule(5,y,w-10);
        string title=step switch{
            Step.Feat=>Rank==19?"Epic boon":"Feat or ability points",Step.Feature=>Decision.Title,Step.Subclass=>"Choose a subclass",Step.Class=>entered==0?"Choose your class":"Choose a class",
            Step.Future=>$"Plan level {editing}",Step.Style=>"Fighting style",Step.Training=>DisplayText.Get("Training")+"    ×"+Build.NextTrainingTier(path),
            _=>AtCap?"Class history":"Level rewards"};
        TextAt(12,y+7,w-18,34,title,Gold,TextAnchor.MiddleLeft,true);
        string subtitle=selecting ? (step==Step.Future?"Forecast only. No XP is spent.":entered==0?"Pick your first rank.":"Choose the class to advance.") :
            step==Step.Review ? (AtCap?"No more ranks available.":"Review your level rewards.") :
            step==Step.Subclass?"Select a path to preview its features.":step==Step.Feat?"Choose one. Filter by name, effect or score.":step==Step.Feature && Decision.Expertise?"Double one trained proficiency." :
            step==Step.Feature && Decision.Subclass=="Battle Master"?"First maneuver · learn two more in Martial.":"Choose one benefit.";
        if(step!=Step.Training)TextAt(13,y+41,w-18,25,subtitle,Theme.Muted);
        y+=step==Step.Training?41:73;
        if(step==Step.Training)
        {
            string scale="RR_TrainLevels".Translate();
            Text.Font=GameFont.Small;
            Text.WordWrap=true;
            float lines=Text.CalcHeight(scale,w-26);
            Paragraph(new Rect(13,y,w-26,lines),scale,Gold);
            TooltipHandler.TipRegion(new Rect(13,y,w-26,lines),DisplayText.Get(Scaling));
            y+=lines+6;
        }
        float foot=selecting ? (hasClass||step==Step.Future ? 49:0) : AtCap?0:NeedsSubclass&&Decision!=null&&Build.NeedsTraining(path)?136:103;
        float height=Math.Max(65,h-y-foot);
        string[] options=step==Step.Feat?Build.FeatOptions(path):step==Step.Feature?Decision.Options:step==Step.Subclass?ClassCatalog.PreviewOptions(path):step==Step.Style ? Build.AvailableStyles : step==Step.Training ? Build.AvailableTrainings(path) : Array.Empty<string>();
        if(step==Step.Feat){
            options=SearchFeats(options,new Rect(12,y,w-24,30),ref featFilter,ref listScroll);
            height-=38;y+=38;
            if(options.Length==0)TextAt(13,y+8,w-26,36,"No matching feats",Theme.Muted);
        }
        int count=selecting?RowNames.Length+(step==Step.Future?1:0) : step==Step.Review ? (AtCap?Build.Classes.Count():catalog[(int)path].cells[Rank].Count) : options.Length;
        var rows=new Rect[count];
        float Layout(bool draw)
        {
            float top=0;
            for(int j=0;j<count;j++)
            {
                ref Rect r=ref rows[j];
                if(!draw)r=new Rect(1,top,w-20,0);
                else if(r.yMax<listScroll.y || r.y>listScroll.y+height)continue;
                if(selecting) ClassItem(ref r,j);
                else if(step==Step.Review) Reward(ref r,j);
                else if(step==Step.Feat){
                    var opt=ClassCatalog.Choice(options[j]);
                    int icon=FeatureArt.FeatIcon(opt.Name);
                    bool fits=FeatFits(opt.Name);
                    if(Item(ref r,icon,opt.Name,FeatDescription(opt.Name)+(fits?"":"\nEligible scores are capped."),feat==opt.Name,fits)){PickFeat(opt.Name);break;}
                }
                else if(step==Step.Feature && Decision.Expertise){
                    string name=options[j];
                    if(TrainingItem(ref r,Build,name,true,pick==name)){PickFeature(name);break;}
                }
                else if(step==Step.Feature){
                    var opt=ClassCatalog.Choice(options[j]);
                    if(Item(ref r,PassiveIcon(opt,path),opt.Name,Stats(opt),pick==opt.Name,true)){PickFeature(opt.Name);break;}
                }
                else if(step==Step.Subclass){
                    string name=options[j];
                    var unlocks=ClassCatalog.For(path,name).Where(f=>f.Subclass==name).ToArray();
                    var bonus=ClassCatalog.PickAt(path,3,name);
                    // Lead with the ability the player will use rather than the shared school or spell-list entry.
                    var entry=unlocks.FirstOrDefault(f=>f.Rank==3 && !f.Reserved && !f.Name.EndsWith(" Savant",StringComparison.Ordinal) &&
                        !f.Name.EndsWith(" Spells",StringComparison.Ordinal) && f.Name is not ("Lunar Repertoire" or "Guiding Whispers"))
                        ??unlocks.FirstOrDefault(f=>!f.Reserved);
                    string desc=entry==null?"Open the class path for details.":DisplayText.Get(entry.Name)+"\n"+DisplayText.Get(Stats(entry).Split('\n').Last());
                    if(bonus!=null)desc=bonus.Title+"   ·   "+string.Join(" / ",bonus.Options);
                    if(path==PathClass.Wizard && name=="Evocation")desc="Your Fire Bolt and each ray of Scorching Ray deal 2 extra damage.";
                    if(!ClassCatalog.Allows(path,name,false))desc="RR_SubGate".Translate()+"\n"+desc;
                    if(Item(ref r,BranchIcon(path,name),DisplayText.Specialization(path,name),desc,specialty==name,true)){
                        Browse(comp,path,name,ChooseSubclass);break;
                    }
                }
                else
                {
                    var g=step==Step.Style?Gift.Style:Gift.Training;
                    string value=options[j];
                    bool chosen=Selection(Next,g)==value;
                    if(g==Gift.Training?TrainingItem(ref r,Build,value,false,chosen):
                        Item(ref r,-1,value,Stats(ClassCatalog.Choice(value)),chosen,true))
                    {
                        Choose(g,value);Inspect(Next,g);
                        break;
                    }
                }
                top+=r.height;
                if(selecting!=(step==Step.Class||step==Step.Future)) break;
            }
            return top;
        }
        float contentHeight=Layout(false);
        Widgets.BeginScrollView(new Rect(0,y,w,height),ref listScroll,new Rect(0,0,w-18,contentHeight));
        try { Layout(true); }
        finally { Widgets.EndScrollView(); }
        y=h-foot;
        if(foot==0) return;
        Rule(6,y,w-12);
        if(selecting)
        {
            if(Pick(new Rect(4,y+5,w-8,37),"‹  Return to choices",false)) SetStep(step==Step.Future?resume:LastDecision());
            return;
        }
        float line=y+6;
        void Edit(Step target,string name,string value)
        {
            var r=new Rect(4,line,w-8,40);
            if(Mouse.IsOver(r)||target==step) Wash(r,Theme.Row);
            TextAt(12,line,w*.41f,40,name,Theme.Muted);
            TextAt(w*.41f,line,w*.59f-12,40,(value==""?"Choose":value)+"  ›",value==""?Gold:Green,Right);
            if(Widgets.ButtonInvisible(r)) SetStep(target);
            line+=42;
        }
        if(NeedsSubclass) Edit(Step.Subclass,"Subclass",specialty);
        if(Decision!=null) Edit(Step.Feature,Decision.Title,pick);
        if(StyleNeeded) Edit(Step.Style,"Style",style);
        if(Build.NeedsTraining(path)) Edit(Step.Training,"Training",training);
        if(HasFeatStep) Edit(Step.Feat,Rank==19?"Boon":"Feat",feat);
        if(!HasFeatStep && Decision==null && !NeedsSubclass && !StyleNeeded && !Build.NeedsTraining(path))
            Paragraph(new Rect(12,line,w-22,76),ArcanaGrant?"Choose four Wizard spells on the next screen, one each from ranks 6 to 9.":"Continue to review any remaining choices or change your class above.",Theme.Muted);
        else if(line<y+60) TextAt(12,line,w-20,42,Planning?"RR_PlanDraft".Translate().ToString():"Retrain choices in Class features.",Theme.Muted);
    }
    Step LastDecision()=>NeedsSubclass&&specialty==""?Step.Subclass:Decision!=null&&pick==""?Step.Feature:StyleNeeded && style=="" ? Step.Style : Build.NeedsTraining(path)?Step.Training:HasFeatStep?Step.Feat:Decision!=null?Step.Feature:NeedsSubclass?Step.Subclass:StyleNeeded?Step.Style:Step.Review;
    internal static string Body(string title,string text)
    {
        text??="";
        return text.StartsWith(title+"\n",StringComparison.Ordinal)?text.Substring(title.Length+1):text;
    }
    // Measure and draw with identical widths, including the inset for effect lines.
    internal static float FeatureParagraphs(string body,float width,bool draw=false,float x=0,float y=0,bool dim=false)
    {
        var wrap=Text.WordWrap;
        var anchor=Text.Anchor;
        Text.Font=GameFont.Small;
        Text.WordWrap=true;
        Text.Anchor=TextAnchor.UpperLeft;
        float height=0;
        foreach(string line in body.Split('\n'))
        {
            if(string.IsNullOrWhiteSpace(line))continue;
            bool effect=height>0;
            float inset=effect?11:0;
            if(effect)height+=5;
            float h=Text.CalcHeight(DisplayText.Get(line),width-inset)+2;
            if(draw)
            {
                if(effect)Fill(x,y+height+3,2,h-6,dim?Dim:Gold);
                GUI.color=dim?Dim:effect?Gold:Light;
                Widgets.Label(new Rect(x+inset,y+height,width-inset,h),DisplayText.Get(line));
                GUI.color=Color.white;
            }
            height+=h;
        }
        Text.WordWrap=wrap;
        Text.Anchor=anchor;
        return height;
    }
    bool Item(ref Rect r,int icon,string name,string text,bool selected,bool enabled,Action preview=null)
    {
        bool draw=r.height>0;
        text=Body(name,text);
        float x=icon>=0?67:31,width=r.width-x-2;
        Text.WordWrap=true;
        Text.Font=icon>=0?GameFont.Medium:GameFont.Small;
        float heading=Text.CalcHeight(DisplayText.Get(name),width)+3;
        Text.Font=GameFont.Small;
        Text.WordWrap=false;
        if(!draw)
        {
            r.height=Math.Max(74,heading+FeatureParagraphs(text,width)+22)+(preview!=null?31:0);
            return false;
        }
        if(preview!=null){
            r.height-=31;
            if(Pick(new Rect(x,r.yMax,width-4,29),PreviewLabel+"   ›",true))preview();
        }
        bool hover=enabled && Mouse.IsOver(r);
        if(selected||hover) Wash(r,selected?Theme.Selected:Theme.Row);
        if(selected) Rule(10,r.yMax-6,r.width-22);
        if(icon>=0) FeatureArt.Draw(icon,8,r.y+8,48,enabled?1f:.55f);
        else TextAt(2,r.y+4,26,28,selected?"◆":"◇",selected?Gold:Theme.Muted,Mid);
        Text.WordWrap=true;
        Text.Font=icon>=0?GameFont.Medium:GameFont.Small;
        Text.Anchor=TextAnchor.UpperLeft;
        GUI.color=selected||hover?Gold:enabled?Light:Dim;
        Widgets.Label(new Rect(x,r.y+5,width,heading),DisplayText.Get(name));
        GUI.color=Color.white;
        Text.WordWrap=false;
        FeatureParagraphs(text,width,true,x,r.y+heading+7,!enabled);
        TooltipHandler.TipRegion(r,DisplayText.Get(name+"\n"+text));
        return enabled && Widgets.ButtonInvisible(r);
    }
    void ClassItem(ref Rect r,int j)
    {
        if(j==RowNames.Length){
            if(Item(ref r,-1,"Continue previous class","Clear this forecast change.",choices[editing]==null,true)) Plan(editing,null);
            return;
        }
        var c=(PathClass)j;
        bool future=step==Step.Future;
        bool available=j<playable.Length && (future||Build.CanTake(c));
        int n=1+order.Skip(1).Take((future?editing:Next)-1).Count(v=>v==c);
        string desc=!available?"Unavailable":n==1 ? ClassDescriptions[j]:
            string.Join("   ·   ",catalog[j].cells[n].Select(item=>item.title).Take(3));
        if(available)desc=ResistancePreview(future?editing:Next,c)+"\n"+desc;
        if(Item(ref r,ClassIcon(c),RowNames[j]+(available?$"  {n}":""),desc,
            future?choices[editing]==c:hasClass&&path==c,available,j<playable.Length?()=>Browse(comp,c,Branch(c)):null))
        {
            if(future) Plan(editing,c); else Select(c);
        }
    }
    static readonly string[] ClassDescriptions={
        "Fighting style, weapon mastery and self-healing.",
        "Scholarship, ranked arcane spells and Arcane Recovery.",
        "Rage for more melee damage and resistance to attacks.",
        "Inspire another colonist to work and fight more effectively.",
        "Channel healing for nearby allies and improve medical work.",
        "Become a beast and master outdoor work.",
        "Rapid strikes, mobility and projectile defense.",
        "Heal by touch and protect nearby allies.",
        "Tracking, wilderness survival and ranged combat.",
        "Speed, precision and evasive movement.",
        "Choose a bloodline at rank 3. Cast with Charisma.",
        "Invocations and patron gifts. Pact slots return in six hours.",
        "Tune gear and workshops. Cast with Intelligence."
    };
    void Reward(ref Rect r,int j)
    {
        if(AtCap)
        {
            var c=Build.Classes.ElementAt(j);
            Item(ref r,ClassIcon(c),c.ToString(),"Level "+Build.Rank(c)+"   "+Build.Subclass(c),false,false);
            return;
        }
        var data=catalog[(int)path].cells[Rank][j];
        if(Item(ref r,data.icon,data.title,data.description,inspection==Next&&selectedGift==j,!data.reserved))
            OpenFeature(Next,j);
    }
}
