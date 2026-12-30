using System;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

internal sealed class ScoreWindow : Window
{
    readonly OriginComp owner;
    readonly Pawn pawn;
    readonly bool setup,locked;
    readonly Block origin;
    readonly int[] previous;
    readonly int[][] sets=new int[3][];
    internal static readonly string[] Names={"Strength","Dexterity","Constitution","Intelligence","Wisdom","Charisma"};
    internal static string AbilityHelp(int index)=>("RR_ScoreHelp_"+Names[index]).Translate().ToString();
    static Color Gold=>SheetStyle.Accent(new Color(1,.82f,.53f));
    static readonly Color Paper=new(.95f,.95f,.9f),Good=new(.6f,.95f,.78f),Bad=new(1,.54f,.49f);
    const TextAnchor Center=TextAnchor.MiddleCenter;
    SheetStyle Style=>owner.PawnStyle;
    int selected=-1;
    ScoreSource source;
    internal int[] Values=>sets[(int)source];
    bool Once=>OriginComp.Policy(setup)==ScoreAccess.Once;
    bool Buy=>source==ScoreSource.Buy;
    int Left=>RimDndMod.Settings.buyBudget-Origins.BuyTotal(Values);
    protected override float Margin=>0;
    public override Vector2 InitialSize=>new(Math.Min(UI.screenWidth-24,846),Math.Min(UI.screenHeight-24,700));
    internal ScoreWindow(OriginComp c,Pawn target,bool creating){
        owner=c;pawn=target;setup=creating;locked=setup && !c.MayEditScores(true);
        forcePause=!setup;absorbInputAroundWindow=doCloseX=true;closeOnAccept=false;
        if(setup)layer=WindowLayer.Super;
        origin=c.GeneratedScores();
        previous=(int[])origin.Base.Clone();
        sets[0]=(int[])previous.Clone();
        if(c.Offer(setup)!=null)sets[1]=(int[])c.Offer(setup).Clone();
        sets[2]=Enumerable.Repeat(8,6).ToArray();
    }
    internal void Select(ScoreSource next){
        if(locked)return;
        if(next==ScoreSource.Buy && !RimDndMod.Settings.pointBuy)return;
        if(next==ScoreSource.Roll && sets[1]==null)sets[1]=owner.RequestRoll(setup);
        if(sets[(int)next]==null)return;
        source=next;selected=-1;
    }
    internal void Swap(int i){
        if(locked || (uint)i>=6 || Buy)return;
        if(selected<0){selected=i;return;}
        (Values[selected],Values[i])=(Values[i],Values[selected]);
        selected=-1;
    }
    internal void Adjust(int i,int delta){
        if(!Buy || (uint)i>=6 || Math.Abs(delta)!=1)return;
        int cost=Origins.BuyCost(Values[i]+delta);
        if(cost>=0 && cost-Origins.BuyCost(Values[i])<=Left)Values[i]+=delta;
    }
    internal bool Apply()=>!Values.SequenceEqual(previous) && owner.CommitScores(setup,previous,Values,source);
    static void Label(Rect r,string text,Color ink,bool big=false,TextAnchor anchor=Center,bool raw=false){
        Text.Font=big?GameFont.Medium:GameFont.Small;
        Text.Anchor=anchor;GUI.color=ink;
        string shown=(raw?text:DisplayText.Get(text)).Truncate(r.width);
        Widgets.Label(r,shown);
        if(shown!=(raw?text:DisplayText.Get(text)))TooltipHandler.TipRegion(r,raw?text:DisplayText.Get(text));
        Text.Anchor=TextAnchor.UpperLeft;Text.Font=GameFont.Small;GUI.color=Color.white;
    }
    bool Button(Rect r,string label,bool chosen=false,bool active=true,string tip=null){
        bool over=active && Mouse.IsOver(r);
        ClassWindow.OverviewWash(r,chosen||over?Style.Selected:Style.Row);
        if(chosen)ClassWindow.OverviewRule(r.x,r.yMax-2,r.width);
        Label(r,label,!active?Style.Muted:chosen||over?Gold:Paper);
        if(tip!=null)TooltipHandler.TipRegion(r,DisplayText.Get(tip));
        return active && Widgets.ButtonInvisible(r);
    }
    bool Step(Rect rect,string sign,bool enabled,string tip=null){
        if(tip!=null)TooltipHandler.TipRegion(rect,DisplayText.Get(tip));
        bool over=enabled && Mouse.IsOver(rect);
        ClassWindow.OverviewWash(rect,over?Style.Selected:Style.Row);
        Label(rect,sign,enabled?over?Gold:Paper:new Color(.52f,.58f,.6f),true);
        return enabled && Widgets.ButtonInvisible(rect);
    }
    public override void DoWindowContents(Rect r){
        if(setup && Find.GameInitData?.startingAndOptionalPawns?.Contains(pawn)!=true || !setup && !owner.CanAdvance){
            Close();return;
        }
        var color=GUI.color;var font=Text.Font;var anchor=Text.Anchor;bool wrap=Text.WordWrap;
        try{
            Text.WordWrap=false;GUI.color=Color.white;
            using var palette=Style.Enter();
            Style.Paint(r.size);
            float w=r.width,h=r.height;
            float l=42,span=w-2*l;
            ClassWindow.OverviewWash(new Rect(-70,-40,w+140,230),new Color(.01f,.025f,.035f,.86f));
            GUI.DrawTexture(new Rect(l,17,78,78),PortraitsCache.Get(pawn,new Vector2(128,128),Rot4.South,cameraZoom:1.45f));
            Label(new(l+88,20,span-302,36),pawn.LabelShortCap,Gold,true,TextAnchor.MiddleLeft,raw:true);
            Label(new(l+88,55,span-300,30),setup?"Starting ability scores":"Ability scores",Paper,false,TextAnchor.MiddleLeft);
            Label(new(w-l-216,29,216,30),locked?"View only":Once?"One change remaining":"Unlimited rerolls",Gold);
            Label(new(w-l-216,55,216,25),Buy?$"Budget   ·   {RimDndMod.Settings.buyBudget} points":RimDndMod.Settings.heroicRolls?"4d6   ·   drop lowest":"Average   ·   8–12",Style.Muted);
            ClassWindow.OverviewRule(l,96,span);
            if(locked){
                Label(new(l,109,span,34),"Current scores",Gold,true);
                Label(new(l,150,span,34),"This pawn’s starting scores are locked.",Style.Muted);
            }else{
                bool canBuy=RimDndMod.Settings.pointBuy;
                float col=span/(canBuy?3:2);
                if(Button(new(l,105,col-3,38),"Current scores",source==ScoreSource.Current))Select(ScoreSource.Current);
                if(Button(new(l+col,105,col-3,38),sets[1]==null?"Roll new scores":"Rolled scores",source==ScoreSource.Roll))
                    Select(ScoreSource.Roll);
                if(canBuy && Button(new(l+2*col,105,col-3,38),"Point buy",Buy))Select(ScoreSource.Buy);
                string hint=Buy?$"{Left} points left     ·     1 point per step to 13, then 2 per step":
                    selected>=0?"Select another ability to swap with "+Names[selected]+".":"Choose two abilities to swap their base scores.";
                Label(new(l,150,span-158,34),hint,Buy?Gold:Style.Muted,false,TextAnchor.MiddleLeft);
                var reset=new Rect(w-l-152,150,152,34);
                if(source==ScoreSource.Roll && !Once){
                    if(Button(reset,"Roll again",true)){
                        sets[1]=owner.RequestRoll(setup)??sets[1];selected=-1;
                    }
                }else if(Button(reset,Buy?"Reset to 8":"Reset order")){
                    sets[(int)source]=Buy?Enumerable.Repeat(8,6).ToArray():(int[])(source==ScoreSource.Current?previous:owner.Offer(setup)).Clone();
                    selected=-1;
                }
            }
            float baseX=l+span*.30f,bw=span*.23f,storyX=l+span*.54f,sw=span*.14f;
            Label(new(l+9,189,baseX-l-9,30),"Ability",Gold,false,TextAnchor.MiddleLeft);
            Label(new(baseX,189,bw,30),"Base",Gold);
            Label(new(storyX,189,sw,30),"Backstory",Gold);
            Label(new(storyX+sw,189,sw,30),"Total",Gold);
            Label(new(storyX+2*sw,189,sw,30),"Modifier",Gold);
            ClassWindow.OverviewRule(l,221,span);
            float stride=(h-353)/6;
            bool invalid=false;
            for(int i=0;i<6;i++){
                float y=225+i*stride;
                Rect row=new(l,y,span,stride-2);
                if(i==selected || (!locked && !Buy && Mouse.IsOver(row)))ClassWindow.OverviewWash(row,Style.Selected);
                else if(i%2==0)ClassWindow.OverviewWash(row,Style.Row);
                float icon=Math.Min(34,stride-9);
                AbilityMarks.Draw(i,l+4,y+(stride-icon)/2,icon,Color.white);
                Label(new(l+icon+9,y,baseX-l-icon-10,stride),Names[i],i==selected?Gold:Paper,false,TextAnchor.MiddleLeft);
                int value=Values[i],bonus=Math.Min(3,origin.Child[i]+origin.Adult[i]);
                if(Buy){
                    float side=Math.Min(stride-5,38);
                    if(Step(new(baseX+6,row.center.y-side/2,side,side),"−",value>8))Adjust(i,-1);
                    int cost=Origins.BuyCost(value+1)-Origins.BuyCost(value);
                    if(Step(new(baseX+bw-side-6,row.center.y-side/2,side,side),"+",value<15 && cost<=Left,
                        value<15?"Cost   ·   "+cost:"Maximum base score"))Adjust(i,1);
                }else if(!locked && Widgets.ButtonInvisible(row))Swap(i);
                value=Values[i];
                int total=owner.ScorePreview(origin,Values,i);
                bool blocked=owner.BreaksAllocation(origin,Values,i);invalid|=blocked;
                Label(new(baseX,y,bw,stride),value.ToString(),Gold,true);
                Label(new(storyX,y,sw,stride),bonus==0?"—":"+"+bonus,Style.Muted);
                int old=origin.Scores[i];
                Label(new(storyX+sw,y,sw,stride),total==old?total.ToString():$"{old} → {total}",
                    blocked?Bad:total>old?Good:total<old?Bad:Paper,false);
                Label(new(storyX+2*sw,y,sw,stride),Effects.Mod(total).ToString("+0;-0;0"),Paper);
                string damage="";
                if(i is 0 or 1){
                    var scores=(int[])origin.Scores.Clone();
                    scores[i]=total;
                    var family=i==0?WeaponFamily.Melee:WeaponFamily.Bow;
                    damage="\n"+WeaponBonuses.Label(family)+"   "+WeaponBonuses.Signed(WeaponBonuses.Flat(origin,family,scores));
                    if(i==1)damage+="\n"+WeaponBonuses.Label(WeaponFamily.Crossbow)+"   "+WeaponBonuses.Signed(WeaponBonuses.Flat(origin,WeaponFamily.Crossbow,scores));
                }
                TooltipHandler.TipRegion(row,AbilityHelp(i)+damage+"\n\n"+DisplayText.Get($"Current total   {origin.Scores[i]}\nChildhood   +{origin.Child[i]}     Adulthood   +{origin.Adult[i]}\nClass and improvements   +{total-value-bonus}"));
            }
            ClassWindow.OverviewRule(l,h-122,span);
            if(locked){
                Label(new(l,h-115,span,30),"Hover over an ability to see its sources.",Style.Muted);
                if(Button(new(w/2-90,h-76,180,39),"Close",true))Close();
                return;
            }
            string note=invalid?"An invested score would exceed its cap. Rearrange scores or refund ASI first.":
                Buy && Left>0?$"You have {Left} unspent points. Applying now forfeits them.":
                Once?"You can confirm once. Cancel keeps your scores and any roll you’ve seen.":
                setup?"Backstory bonuses stay with each ability.":"Only base scores change. Backstory bonuses and earned increases stay in place.";
            Label(new(l,h-115,span,30),note,invalid?Bad:Buy && Left>0?Gold:Style.Muted);
            if(Button(new(l+6,h-76,130,39),"Cancel"))Close();
            bool changed=!Values.SequenceEqual(previous);
            Label(new(l+140,h-76,span-353,39),$"Base total   {previous.Sum()}  →  {Values.Sum()}",Paper);
            bool ready=changed && !invalid && owner.ScoreAccessNow(setup);
            if(Button(new(w-l-207,h-76,202,39),"Apply scores",ready,ready) && Apply())Close();
        }finally{GUI.color=color;Text.Font=font;Text.Anchor=anchor;Text.WordWrap=wrap;}
    }
}
