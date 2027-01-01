using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using static RimDND.ClassWindow;

namespace RimDND;

public sealed partial class AttributeTab : ITab
{
    internal static readonly string[] Names = {"Strength","Dexterity","Constitution","Intelligence","Wisdom","Charisma"};
    static readonly string[] Pages = {"Abilities","Origins","All effects","Creature"};
    static readonly string[] Signature = {"MeleeHitChance","ShootingAccuracyPawn","IncomingDamageFactor",
        "GlobalLearningFactor","MentalBreakThreshold","SocialImpact"};
    static Color Gold=>SheetStyle.Accent(new Color(0.99f,0.82f,0.51f));
    static readonly Color  Light = new(0.94f,0.93f,0.88f),
        Good = new(0.51f,0.88f,0.65f), Bad = new(1f,0.58f,0.50f);
    static readonly HashSet<string> LowerBetter = new() {
        "IncomingDamageFactor","StaggerDurationFactor","PawnTrapSpringChance",
        "FilthRate","RestFallRateFactor","MentalBreakThreshold","FoodPoisonChance"
    };
    const TextAnchor Center=TextAnchor.MiddleCenter, Right=TextAnchor.MiddleRight;
    const GameFont Large=GameFont.Medium;
    SheetStyle Style;
    int lastSection=-1;
    Color Panel => Style.Row;
    Color Selected => Style.Selected;
    Color Muted => Style.Muted;
    int index, pawnId, page;
    internal int SelectedAbility=>index;
    Vector2 scroll;
    public AttributeTab()
    {
        labelKey="RimDND_Attributes";
        size=new Vector2(876,574);
    }
    public override bool IsVisible => SelThing is Pawn p && (RimDndMod.Enabled(p) || p is SummonedPawn) && p.GetComp<OriginComp>() != null;
    protected override void UpdateSize()
    {
        bool hero=SelThing is Pawn p && p.IsFreeColonist && p.GetComp<OriginComp>()?.Active==true;
        size=new Vector2(Math.Min(hero?1010:876,UI.screenWidth-28),Math.Min(hero?700:574,Math.Max(326,PaneTopY-48)));
    }
    static void Label(float x,float y,float w,float h,string text,Color color,
        TextAnchor anchor=TextAnchor.MiddleLeft,GameFont font=GameFont.Small,bool raw=false)
    {
        Text.Anchor=anchor;
        Text.Font=font;
        GUI.color=color;
        Widgets.Label(new Rect(x,y,w,h),(raw?text:DisplayText.Get(text)).Truncate(w));
        GUI.color=Color.white;
    }
    static string Signed(int n) => n.ToString("+0;-0;0");
    void Header(Pawn p, float w)
    {
        var comp=p.GetComp<OriginComp>();
        Style=comp.PawnStyle;
        Style.Paint(size);
        OverviewWash(new Rect(-100,-8,w+200,133),new Color(.012f,.022f,.028f,.71f));
        float zoom=p.RaceProps.Humanlike ? 1.48f :
            Math.Clamp(1.25f/MathF.Sqrt(Math.Max(0.1f,p.BodySize)),0.85f,2.45f);
        // Some custom render trees cannot draw into a vanilla portrait.
        Texture portrait=Creatures.Mapping(p.def)?.useRaceIcon==true && p.def.uiIcon!=null && p.def.uiIcon!=BaseContent.BadTex
            ? p.def.uiIcon : PortraitsCache.Get(p,new Vector2(96,96),Rot4.South,cameraZoom:zoom);
        GUI.DrawTexture(new Rect(26,16,80,80),portrait);
        string role=p.story?.Adulthood?.TitleCapFor(p.gender) ?? p.story?.Childhood?.TitleCapFor(p.gender) ?? p.def.LabelCap.ToString();
        int age=p.ageTracker.AgeBiologicalYears;
        string years=age==0 ? DisplayText.Get("Under a year") : age==1 ? DisplayText.Get("1 year") : "RR_PawnYears".Translate(age).ToString();
        float start=w*.42f;
        Label(111,11,start-120,32,p.LabelShortCap.ToString(),Gold,TextAnchor.MiddleLeft,Large,raw:true);
        Label(112,44,start-120,25,role+"   ·   "+years,Muted);
        var vitality=new Rect(112,69,start-120,26);
        Label(vitality.x,vitality.y,vitality.width,vitality.height,comp.VitalityLabel,Gold);
        TooltipHandler.TipRegion(vitality,()=>comp.VitalityTip,p.thingIDNumber);
        float span=w-start-31;
        var action=new Rect(start,18,span-136,34);
        if(comp.CanAdvance){
            OverviewWash(action,Mouse.IsOver(action)?Selected:Panel);
            Label(start,18,action.width,34,AdventureRules.Now.badges?"RR_BadgeCost".Translate().ToString():"Choose first class   ·   Free",Gold,Center);
            if(Widgets.ButtonInvisible(action))comp.OpenPlanner();
        }
        else if(comp.Visitor)VisitorHeader(action,comp);
        else if(comp.Active){
            Label(start,18,action.width,34,comp.ClassLabel,Gold,Center);
            TooltipHandler.TipRegion(action,DisplayText.Get(string.Join("\n",comp.Build.Classes.Select(c=>$"{c} {comp.Build.Rank(c)}   {DisplayText.Specialization(c,comp.Build.Subclass(c))}"))));
        }
        comp.ThemeButton(new Rect(w-161,18,130,34));
        if(p is SummonedPawn)page=3;
        float width=span/(p is SummonedPawn?1:4);
        for(int i=0;i<(p is SummonedPawn?1:4);i++){
            int section=p is SummonedPawn?3:i==0?0:i==3?1:i==2?3:2;
            Rect r=new(start+i*width,57,width,36);
            if(page==section || Mouse.IsOver(r))OverviewWash(r,page==section?Selected:Panel);
            Label(r.x,r.y,r.width,r.height,section==3 && comp.Families.Any()?"Ancestry":Pages[section],page==section?Gold:section==1?Muted:Light,Center);
            if(Widgets.ButtonInvisible(r))page=section;
        }
        OverviewRule(26,101,w-52);
    }
    protected override void FillTab()
    {
        if(SelThing is Pawn pawn)DrawPawn(pawn,size);
    }
    internal void DrawPawn(Pawn pawn,Vector2 size)
    {
        if(pawn.GetComp<OriginComp>() is not OriginComp comp)return;
        if(comp.Active && pawn.IsFreeColonist){
            CharacterSheet.DrawTab(pawn,size);
            return;
        }
        if(pawnId!=pawn.thingIDNumber && pawnId!=0 || page==VisitorSection && !comp.Visitor)page=0;
        if(page!=VisitorSection)visitorId=0;
        var font=Text.Font;
        var anchor=Text.Anchor;
        var color=GUI.color;
        bool wrap=Text.WordWrap;
        try {
            Text.WordWrap=false;
            GUI.color=Color.white;
            using var palette=pawn.GetComp<OriginComp>().PawnStyle.Enter();
            Header(pawn,size.x);
            DrawEmbedded(pawn,new Rect(26,109,size.x-52,size.y-143),page);
        }
        finally { GUI.color=color; Text.Font=font; Text.Anchor=anchor; Text.WordWrap=wrap; }
    }

    internal void DrawEmbedded(Pawn pawn,Rect area,int section,SpendPoints draft=null)
    {
        var comp=pawn.GetComp<OriginComp>();
        var b=section==1?comp?.ReadOriginal():comp?.Read();
        if(section!=3 && section!=VisitorSection && b==null)return;
        Style=comp.PawnStyle;
        if(pawnId!=pawn.thingIDNumber){index=0;pawnId=pawn.thingIDNumber;lastSection=-1;}
        if(section!=lastSection){scroll=Vector2.zero;lastSection=section;}
        var font=Text.Font;
        var anchor=Text.Anchor;
        var color=GUI.color;
        bool wrap=Text.WordWrap;
        try {
            Text.WordWrap=false;
            GUI.color=Color.white;
            if(section==VisitorSection){VisitorPanel(area,comp,pawn);return;}
            if(section==3){AncestryPanel(area,comp,pawn);return;}
            if(comp.HasForm && section!=1){
                Label(area.x,area.yMax-28,area.width,27,comp.FormTitle+(comp.FormBlocksCasting?"   ·   Cannot cast":"")+"   ·   Origins shows your true body.",Gold,Center);
                area.height-=30;
            }
            if(b.Kind=="Species" && section!=1){
                var note=new Rect(area.x,area.yMax-28,area.width,27);
                Label(note.x,note.y,note.width,27,MonsterProfile.For(pawn.def)!=null?"RR_MonsterBase".Translate().ToString():RimDndMod.Settings.normalizeAnimals?
                    "Human curve   ·   Species bonuses are factored out. A typical animal keeps its original stats.":
                    "Species baseline   ·   Only differences from a typical "+pawn.def.label+" change its stats. See Origins for scores.",Muted,Center);
                area.height-=30;
            }
            OverviewWash(new Rect(area.x,area.y,area.width,32),Panel);
            if(section==1)OriginsPanel(area,pawn,b);
            else if(section==2)EffectsPanel(area,pawn,b,true);
            else {
                int[] preview=draft?.Preview(b);
                float offset=draft==null?260:336;
                var list=area;
                if(comp.MayEditScores(false)){
                    bool can=comp.ScoreAccessNow(false);
                    var edit=new Rect(area.x,area.yMax-34,offset-14,34);
                    OverviewWash(edit,can && Mouse.IsOver(edit)?Selected:Panel);
                    Label(edit.x,edit.y,edit.width,edit.height,can?"Edit base scores   ›":"Edit scores   ·   In combat",can?Gold:Muted,Center);
                    TooltipHandler.TipRegion(edit,DisplayText.Get(can?"Rearrange, reroll or buy the six base scores. Your backstory and earned increases stay intact.":
                        "Undraft and leave combat for 60 seconds to change scores."));
                    if(can && Widgets.ButtonInvisible(edit))comp.OpenScores();
                    list.height-=36;
                }
                Abilities(list,b,draft,preview);
                EffectsPanel(new Rect(area.x+offset,area.y,area.width-offset,area.height),pawn,b,false,preview);
            }
        }
        finally { GUI.color=color; Text.Font=font; Text.Anchor=anchor; Text.WordWrap=wrap; }
    }
    void CreaturePanel(Rect area,OriginComp comp)
    {
        var rows=comp.CreatureDetails().ToArray();
        float width=area.width-18,split=Math.Min(194,width*.34f);
        OverviewWash(new Rect(area.x,area.y,area.width,32),Panel);
        Label(area.x+12,area.y,split-12,30,"Creature",Gold);
        var creature=comp.Creature;
        Label(area.x+split,area.y,area.width-split-12,30,creature.Concept.CapitalizeFirst()+"   ·   "+creature.TypeLabel,Gold);
        var view=new Rect(area.x,area.y+35,area.width,area.height-35);
        Widgets.BeginScrollView(view,ref scroll,new Rect(0,0,width,rows.Length*32));
        try{
            for(int i=0;i<rows.Length;i++){
                var row=new Rect(0,i*32,width,32);
                var (key,value)=rows[i];
                if(Mouse.IsOver(row))OverviewWash(row,Selected);
                Label(12,row.y,split-16,32,key,Muted);
                Label(split,row.y,width-split-6,32,value,Light);
                TooltipHandler.TipRegion(row,DisplayText.Get(key+" · "+value));
                if(i+1<rows.Length && rows[i+1].key is "Anatomy" or "Wound healing" or "Combat power")
                    OverviewRule(6,row.yMax,width-12);
            }
        }finally{Widgets.EndScrollView();}
    }
    void Abilities(Rect r,Block b,SpendPoints draft,int[] preview)
    {
        Label(r.x+10,r.y,110,26,"Ability",Muted);
        Label(r.x+140,r.y,55,26,"Score",Muted,Center);
        Label(r.x+192,r.y,50,26,"Mod",Muted,Center);
        if(draft!=null)Label(r.x+248,r.y,72,26,"Adjust",Gold,Center);
        float stride=(r.height-32)/6;
        for(int i=0;i<6;i++)
        {
            var row=new Rect(r.x,r.y+32+i*stride,244,stride-4);
            bool selected=index==i;
            if(selected || Mouse.IsOver(row))OverviewWash(row,selected?Selected:Panel);
            if(selected)OverviewRule(row.x,row.yMax,row.width);
            float icon=Math.Min(30,row.height-6);
            if(!SheetStyle.Vanilla)AbilityMarks.Draw(i,r.x+23-icon/2,row.center.y-icon/2,icon,selected ? Gold : new Color(.83f,.7f,.49f));
            Label(r.x+(SheetStyle.Vanilla?10:46),row.y,SheetStyle.Vanilla?130:94,row.height,Names[i],selected ? Gold : Light);
            int score=preview?[i]??b.Scores[i];
            bool changed=score!=b.Scores[i];
            Label(r.x+137,row.y,62,row.height,changed?$"{b.Scores[i]} → {score}":score.ToString(),
                changed?Good:Light,Center,changed?GameFont.Small:Large);
            Label(r.x+194,row.y,44,row.height,Signed(Effects.Mod(score)),Gold,Center);
            TooltipHandler.TipRegion(row,DisplayText.Get(Names[i]+" ("+(Ability)i+")\nModifier = floor((score − 10) / 2).")+"\n\n"+ScoreWindow.AbilityHelp(i));
            if(Widgets.ButtonInvisible(row) || draft?.Controls(new Rect(row.x+248,row.y,72,row.height),i,b.Scores[i])==true){
                index=i;scroll=Vector2.zero;
            }
        }
    }

    void EffectsPanel(Rect r,Pawn pawn,Block b,bool all,int[] preview=null)
    {
        if((pawn.RaceProps.Humanlike || pawn.RaceProps.Animal) && pawn.Spawned){
            var melee=CombatReadout.Melee(pawn,false);
            var gun=pawn.equipment?.Primary;
            var ranged=gun?.def.IsRangedWeapon==true?CombatReadout.Ranged(pawn,gun):default;
            var bar=new Rect(r.x,r.y,r.width,55);
            OverviewWash(bar,Panel);
            Label(bar.x+10,bar.y,bar.width*.43f,28,"RR_DpsBar".Translate(melee.dps.ToString("0.00")),Gold,raw:true);
            string extra=ranged.dps>0?"RR_DpsGun".Translate(ranged.dps.ToString("0.00")):
                "RR_DpsSwing".Translate(melee.accuracy.ToString("0.#%"),melee.interval.ToString("0.00"));
            Label(bar.x+bar.width*.43f,bar.y,bar.width*.57f-10,28,extra,Light,Right,raw:true);
            var font=ExtendedCombat.Enabled?GameFont.Tiny:GameFont.Small;
            Label(bar.x+10,bar.y+26,bar.width/2-10,25,"RR_MeleePenValue".Translate(melee.penetration??"—"),Light,font:font,raw:true);
            if(ranged.penetration!=null)Label(bar.center.x,bar.y+26,bar.width/2-10,25,"RR_RangedPenValue".Translate(ranged.penetration),Light,Right,font,raw:true);
            TooltipHandler.TipRegion(bar,()=>CombatReadout.Melee(pawn).details+(ranged.dps>0?"\n\n"+ranged.details:""),pawn.thingIDNumber+591);
            r.yMin+=59;
        }
        var a=(Ability)index;
        int score=b.Scores[index], baseline=MonsterProfile.For(pawn.def)?.Scores[index]??b.Baseline[index];
        string summary=b.Kind switch {
            "Natural"=>"Base "+b.Base[index]+"   /   Background "+Signed(Math.Min(3,b.Child[index]+b.Adult[index]))+
                (pawn.GetComp<OriginComp>().Active ? (pawn.GetComp<OriginComp>().Build.ChampionAbility(index)?"   /   ASI + class ":"   /   ASI ")+
                    Signed(score-b.Base[index]-Math.Min(3,b.Child[index]+b.Adult[index])) : ""),
            "Species"=>"RR_SpeciesScore".Translate(baseline,Signed(score-baseline)).ToString(),
            _=>b.Kind
        };
        Label(r.x+5,r.y,180,31,all?"All effects":Names[index],Gold,TextAnchor.MiddleLeft,Large);
        Label(r.x+182,r.y,r.width-192,31,all?"Combined changes from all six abilities":summary,Muted,Right);
        float width=r.width-18;
        float source=width-302, change=width-194, current=width-94;
        Label(r.x+8,r.y+32,source-10,26,"Stat",Muted);
        Label(r.x+source,r.y+32,106,26,"Sources",Muted,Center);
        Label(r.x+change,r.y+32,94,26,"Change",Muted,Right);
        Label(r.x+current,r.y+32,86,26,preview==null?"Current":"Preview",Muted,Right);
        TooltipHandler.TipRegion(new Rect(r.x+change,r.y+32,186,26),
            DisplayText.Get(preview!=null?"Preview shows the combined ability changes after applying points, before equipment and stat limits.":
            "Change combines all contributing abilities. Current is the final RimWorld stat, including other modifiers and limits."));
        var list=Registry.Stats.Where(k=>(all || Effects.All[k.Key].Uses(a)) &&
            (!pawn.RaceProps.Animal || k.Value.showOnAnimals)).ToList();
        if(!all)
        {
            int lead=list.FindIndex(k=>k.Key==Signature[index]);
            if(lead>0) (list[lead],list[0])=(list[0],list[lead]);
        }
        var view=new Rect(r.x,r.y+60,r.width,r.height-60);
        const int step=30;
        var defender=pawn.GetComp<OriginComp>();
        bool showDodge=(all || a==Ability.DEX) && defender?.UsesEvasion==true;
        var active=all?defender.PowerLines(true):null;
        var damage=new[]{WeaponFamily.Melee,WeaponFamily.Finesse,WeaponFamily.Thrown,WeaponFamily.Bow,WeaponFamily.Crossbow}
            .Where(f=>all || (f==WeaponFamily.Finesse && a is Ability.STR or Ability.DEX) || (f is WeaponFamily.Melee or WeaponFamily.Thrown?a==Ability.STR:a==Ability.DEX)).ToArray();
        int rows=active?.Count>0?active.Count+1:0;
        bool gunPen=WeaponBonuses.NativeArmor && (all || a==Ability.DEX);
        Widgets.BeginScrollView(view,ref scroll,new Rect(0,0,width,64+(list.Count+damage.Length*(WeaponBonuses.NativeArmor?2:1)+(gunPen?1:0)+rows+(showDodge?1:0))*step));
        try
        {
            float y=0;
            if(rows>0){
                Label(8,y,width-16,step,"Active effects",Gold);
                y+=step;
                foreach(var effect in active){
                    OverviewWash(new Rect(0,y,width,step-1),Panel);
                    Label(12,y,width-24,step,effect,Light);
                    y+=step;
                }
            }
            foreach(var f in damage){
                Label(8,y,source-10,step,WeaponBonuses.Label(f),Light);
                Label(source,y,106,step,WeaponBonuses.AbilityLabel(f),Muted,Center);
                Label(change,y,94,step,WeaponBonuses.Signed(WeaponBonuses.Flat(b,f)),Gold,Right);
                Label(current,y,86,step,WeaponBonuses.Signed(WeaponBonuses.Flat(b,f,preview)),Light,Right);
                TooltipHandler.TipRegion(new Rect(0,y,width,step),WeaponBonuses.Rule(f));
                y+=step;
                if(WeaponBonuses.NativeArmor)PenRow(f);
            }
            if(gunPen)PenRow(WeaponFamily.Gun);
            void PenRow(WeaponFamily f){
                Label(8,y,source-10,step,"RR_BonusPen".Translate(WeaponBonuses.Label(f)),Light,raw:true);
                Label(source,y,106,step,WeaponBonuses.AbilityLabel(f),Muted,Center);
                Label(change,y,94,step,"+"+WeaponBonuses.Penetration(b,f).ToString("0%"),Gold,Right);
                Label(current,y,86,step,"+"+WeaponBonuses.Penetration(b,f,preview).ToString("0%"),Light,Right);
                TooltipHandler.TipRegion(new Rect(0,y,width,step),"RR_PenRule".Translate(WeaponBonuses.AbilityLabel(f),WeaponBonuses.PenPoints));
                y+=step;
            }
            for(int track=0;track<2;track++)
            {
                bool major=track==0;
                if(!list.Any(k=>Effects.All[k.Key].Major==major)) continue;
                string caption=major ? "Major effects" : "Minor effects";
                Label(7,y,120,32,caption,Gold);
                OverviewRule(120,y+16,width-260);
                Label(width-140,y,132,32,major ? "Every two points" : "Every point",Muted,Right);
                if(!all && major)
                    TooltipHandler.TipRegion(new Rect(0,y,width,32),
                        DisplayText.Get(Names[index]+" "+score+"   /   Next major improvement at "+(score+2-score%2)+
                        ".\nEach contributing ability uses its own even-score threshold."));
                y+=32;
                if(major && showDodge){
                    int dex=(int)Ability.DEX;
                    int bonus=OriginComp.DexDodge(b.Scores[dex],b.Baseline[dex]);
                    int shown=preview==null?defender.ShotEvasion:defender.RangedDodge(preview[dex],b.Baseline[dex]);
                    Label(8,y,source-10,step,"Ranged evasion",Light);
                    Label(source,y,106,step,"DEX",Muted,Center);
                    Label(change,y,94,step,"+"+bonus+"%",bonus>0?Good:Muted,Right);
                    Label(current,y,86,step,shown+"%",Light,Right);
                    TooltipHandler.TipRegion(new Rect(0,y,width,step),DisplayText.Get("Before enemy accuracy. Each Shooting level above 10 counters one point, up to 10. Critical hits bypass evasion. A pawn unable to move retains only magical avoidance."));
                    y+=step;
                }
                foreach(var item in list)
                {
                    var e=Effects.All[item.Key];
                    if(e.Major!=major) continue;
                    var row=new Rect(0,y,width,step-2);
                    y+=step;
                    if(row.yMax<scroll.y || row.y>scroll.y+view.height) continue;
                    if(item.Key=="IncomingDamageFactor"){
                        int bonus=defender.Contribution(b.Scores,b);
                        int projected=preview==null?bonus:defender.Contribution(preview,b);
                        if(Mouse.IsOver(row))OverviewWash(row,Panel);
                        Label(8,row.y,source-10,row.height,"RR_Vitality".Translate(),Light);
                        Label(source,row.y,106,row.height,"CON",Muted,Center);
                        Label(change,row.y,94,row.height,Signed(bonus),bonus<0?Bad:bonus>0?Good:Muted,Right);
                        Label(current,row.y,86,row.height,preview==null?defender.CurrentVitality.ToString():Signed(projected),
                            projected==bonus?Light:projected>bonus?Good:Bad,Right);
                        if(Mouse.IsOver(row))TooltipHandler.TipRegion(row,defender.VitalityTip);
                        continue;
                    }
                    var stat=item.Value;
                    bool off=stat.Worker.IsDisabledFor(pawn);
                    double value=b.Value(e);
                    double gain=(value-(e.Offset?0:1))*(LowerBetter.Contains(item.Key)?-1:1);
                    Color tint=off || Math.Abs(gain)<0.000001 ? Muted : gain>0 ? Good : Bad;
                    if(Mouse.IsOver(row))OverviewWash(row,Panel);
                    Label(8,row.y,source-10,row.height,stat.LabelCap.ToString(),off ? Muted : Light);
                    Label(source,row.y,106,row.height,e.Sources(),Muted,Center);
                    Label(change,row.y,94,row.height,off?"—":e.Format(value),tint,Right);
                    string next=preview==null?null:e.Format(b.Value(e,preview));
                    Label(current,row.y,86,row.height,off?"Disabled":next??stat.Worker.ValueToStringFor(pawn),
                        off?Muted:next!=null && next!=e.Format(value)?Good:Light,Right);
                    if(Mouse.IsOver(row))
                    {
                        string tip=stat.LabelCap+"\n"+stat.description+"\n";
                        if(b.Kind=="Species" && MonsterProfile.For(pawn.def)==null && RimDndMod.Settings.normalizeAnimals){
                            tip+="\nHuman baseline   "+e.Format(e.Value(b.Scores,null))+
                                "\nTypical "+pawn.def.label+"   "+e.Format(e.Value(b.Baseline,null))+
                                "\nAfter normalization   "+e.Format(value)+"\n";
                        }
                        else for(int i=0;i<6;i++) if(e.Uses((Ability)i))
                        {
                            double weight=e.Weight(b.Scores,b.Baseline,(Ability)i);
                            tip+="\n"+(Ability)i+"   "+e.Describe((Ability)i)+"   ("+weight.ToString("0.##")+")";
                        }
                        tip+="\n\n"+(major?"Changes at even ability scores.":"Changes with each ability point.")+
                            "\npp = percentage points. Ratings apply before the vanilla curve.";
                        string sources=stat.parts?.OfType<ClassPart>().FirstOrDefault()?.ExplanationPart(StatRequest.For(pawn));
                        TooltipHandler.TipRegion(row,DisplayText.Get(tip)+(sources==null?"":"\n\n"+sources));
                    }
                }
            }
        }
        finally { Widgets.EndScrollView(); }
    }

    void OriginsPanel(Rect r,Pawn pawn,Block b)
    {
        bool human=b.Kind=="Natural";
        var template=MonsterProfile.For(pawn.def)?.Scores??b.Baseline;
        string[] heads=human ? new[]{"Base","Childhood","Adulthood",(pawn.GetComp<OriginComp>().Build.ChampionAbility(0) || pawn.GetComp<OriginComp>().Build.ChampionAbility(1))?"ASI + class":"ASI","Score","Modifier"} :
            new[]{"Baseline","Variation","Score","Modifier"};
        float step=(r.width-187)/heads.Length;
        Label(r.x+13,r.y,164,29,"Ability",Muted);
        for(int j=0;j<heads.Length;j++) Label(r.x+187+j*step,r.y,step,29,heads[j],Muted,Center);
        float stride=Math.Min(51,(r.height-(human?96:68))/6);
        bool compact=stride<31;
        for(int i=0;i<6;i++)
        {
            Rect row=new(r.x,r.y+31+i*stride,r.width,stride-3);
            if(Mouse.IsOver(row))OverviewWash(row,Panel);
            float icon=Math.Min(26,row.height-3);
            if(!SheetStyle.Vanilla)AbilityMarks.Draw(i,row.x+14,row.center.y-icon/2,icon,Gold);
            Label(row.x+(SheetStyle.Vanilla?10:54),row.y,130,row.height,Names[i],Light);
            if(Widgets.ButtonInvisible(row)){index=i;page=0;scroll=Vector2.zero;CharacterSheet.ReturnToScores(pawn);}
            int[] values=human ? new[]{b.Base[i],b.Child[i],b.Adult[i],b.Scores[i]-b.Base[i]-Math.Min(3,b.Child[i]+b.Adult[i]),b.Scores[i],Effects.Mod(b.Scores[i])} :
                new[]{template[i],b.Scores[i]-template[i],b.Scores[i],Effects.Mod(b.Scores[i])};
            for(int j=0;j<values.Length;j++)
            {
                bool total=j==values.Length-2;
                int v=values[j];
                string text=total || j==0 ? v.ToString() : v==0 && j<values.Length-1 ? "—" : Signed(v);
                Label(row.x+187+j*step,row.y,step,row.height,text,total ? Gold : j==0 || j==values.Length-1 ? Light :
                    v>0 ? Good : v<0 ? Bad : Muted,Center,total && !compact ? Large : GameFont.Small);
            }
        }
        float foot=r.y+33+6*stride;
        OverviewRule(r.x,foot,r.width);
        if(human)
        {
            Label(r.x+8,foot+4,r.width/2-10,27,"Childhood   /   "+(pawn.story?.Childhood?.TitleCapFor(pawn.gender) ?? "—"),Gold);
            Label(r.center.x,foot+4,r.width/2-8,27,"Adulthood   /   "+(pawn.story?.Adulthood?.TitleCapFor(pawn.gender) ?? "—"),Gold);
            Label(r.x+8,foot+31,r.width-16,27,"Backstories add up to 3 points per ability. Ability score improvements (ASI) apply afterward.",Muted);
        }
        else Label(r.x+8,foot+6,r.width-16,25,b.Kind=="Species" ? (RimDndMod.Settings.normalizeAnimals
            ? "Effects compare final bonuses with those of a typical animal of this species."
            : "Effects use the difference from each species score before combining ability bonuses.") : b.Kind+"   •   No attribute adjustments",Muted);
    }
}
