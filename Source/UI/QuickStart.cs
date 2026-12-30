using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

internal sealed partial class RulesPanel
{
    static string T(string id)=>("RR_"+id).Translate();
    static void AncestryControls(Options o,float w,ref float y){
        float left=Math.Max(190,w*.35f);
        Widgets.Label(new Rect(10,y+4,left-10,28),T("AncestryShare"));
        o.ancestryPercent=Mathf.RoundToInt(Widgets.HorizontalSlider(new Rect(left,y+7,w-left-84,24),o.ancestryPercent,0,100));
        Widgets.Label(new Rect(w-70,y+4,68,30),o.ancestryPercent+"%");
        y+=36;
        Widgets.CheckboxLabeled(new Rect(10,y,w-24,32),T("AdventurerAncestries"),ref o.adventurerAncestries);
        y+=36;
    }
    float Quick(Options o,float w,SheetStyle style,bool advanced){
        float y=0,left=w*.36f;
        var world=Current.ProgramState==ProgramState.Playing?Current.Game.GetComponent<SetupControls>():null;
        void Note(string key){
            string text=T(key);
            float h=Text.CalcHeight(text,w-24)+6;
            GUI.color=style.Muted;
            Widgets.Label(new Rect(10,y,w-24,h),text);
            GUI.color=Color.white;
            y+=h+4;
        }
        void Label(string key){
            GUI.color=Gold;
            Widgets.Label(new Rect(10,y+5,left-14,30),T(key));
            GUI.color=Color.white;
        }
        int Pick(string key,int current,params string[] values){
            Label(key);
            float size=(w-left-8)/values.Length;
            for(int i=0;i<values.Length;i++){
                if(Choice(new Rect(left+i*size,y,size-3,32),values[i],style,current==i))current=i;
            }
            y+=38;
            return current;
        }
        void Range(string key,ref int value,int max=300,int step=25){
            Label(key);
            float x=left;
            if(Choice(new Rect(x,y,36,30),"−",style,false))value=Math.Max(0,value-step);
            float pos=Widgets.HorizontalSlider(new Rect(x+44,y+5,w-left-170,24),value,0,max);
            value=Math.Clamp(Mathf.RoundToInt(pos/step)*step,0,max);
            Widgets.Label(new Rect(w-114,y+4,64,30),value+(step==1?"":"%"));
            if(Choice(new Rect(w-48,y,36,30),"+",style,false))value=Math.Min(max,value+step);
            y+=36;
        }
        void Toggle(string key,ref bool flag){
            Widgets.CheckboxLabeled(new Rect(10,y,w-24,30),T(key),ref flag);
            y+=34;
        }
        var b=o.balance;
        if(advanced){
            Note("TuneTip");
            RaidControls(o,w,ref y);
            if(b.badges){
                Range("TradeRate",ref b.trade);
                Range("LootRate",ref b.loot);
                Range("QuestRate",ref b.quest);
                Toggle("RecoveryOffer",ref b.recovery);
            }
            Range("WorkRate",ref b.work);Range("FightRate",ref b.fight);Range("JobRate",ref b.jobs);
            Range("DamageRate",ref b.damage,200);Range("AimRate",ref b.accuracy,200);Range("DodgeRate",ref b.dodge,200);
            Note("SpeedNote");
            Range("AutoRate",ref b.auto,100,5);Range("SemiRate",ref b.semi,100,5);Range("OtherRate",ref b.other,100,5);
            return y;
        }
        if(world==null){
            Note("BeforeLanding");
            o.newColonyHealth=Pick("VitalModel",o.newColonyHealth?1:0,T("ResistModel"),T("BodyModel"))==1;
            Note(o.newColonyHealth?"BodyHint":"ResistHint");
            o.heroicRolls=Pick("BaseRoll",o.heroicRolls?1:0,"8–12",T("DropLowest"))==1;
            o.setupAccess=(ScoreAccess)Pick("SetupEdit",(int)o.setupAccess,"Once","Unlimited","Locked");
        }else{
            Label("VitalModel");
            Widgets.Label(new Rect(left,y+5,w-left,30),T(SetupControls.BodyHealth?"BodyModel":"ResistModel")+"  ·  "+T("LockedRule"));
            y+=36;
        }
        o.mode=(WorldMode)Pick("WorldMode",(int)o.mode,"Living world","Neutral","Classes only");
        int preset=AdventureRules.Match(o);
        int choice=Pick("Preset",preset,T("StoryMode"),T("NormalMode"),T("HardMode"),T("CustomMode"));
        if(choice==3 && choice!=preset){tab=5;scroll=Vector2.zero;}
        if(choice!=preset && choice<3){
            AdventureRules.Preset(o,choice);
            b=o.balance;
        }
        b.badges=Pick("Entry",b.badges?1:0,T("FreeEntry"),T("BadgeEntry"))==1;
        Note(b.badges?"BadgeTip":"FreeTip");
        if(b.badges){
            if(world==null)Range("StartBadges",ref b.start,10,1);
            int supply=b.trade==b.loot && b.trade==b.quest?Array.IndexOf(new[]{0,50,100,200},b.trade):-1;
            int selected=Pick("Supply",supply,"Off",T("Scarce"),T("NormalMode"),T("Abundant"));
            if(selected!=supply)b.trade=b.loot=b.quest=new[]{0,50,100,200}[selected];
            else if(supply<0)Note("MixedRule");
        }
        Note("AdjustLater");
        int xp=b.work;
        Range("EarnXP",ref xp);
        if(xp!=b.work)b.work=b.fight=b.jobs=xp;
        if(b.work!=b.fight || b.work!=b.jobs)Note("MixedRule");
        RaidControls(o,w,ref y);
        o.enemyLevelPercent=75+25*Pick("Power",(o.enemyLevelPercent-75)/25,"75%","100%","125%","150%");
        o.enemyAbilityActivity=Pick("Aggression",o.enemyAbilityActivity,T("EnemyActivityMeasured"),T("EnemyActivityStandard"),T("EnemyActivityAggressive"));
        if(world==null){
            Toggle("BeastsOn",ref o.newColonyBestiary);
            if(Heritage.NativeEnabled)Toggle("FolkOn",ref o.newColonyLineages);
        }else{
            Toggle("BeastsOn",ref world.bestiaryEncounters);
            if(Heritage.NativeEnabled)Toggle("FolkOn",ref world.nativeLineages);
        }
        if(Heritage.NativeEnabled && (world?.nativeLineages??o.newColonyLineages)){
            Toggle("FolkFactions",ref o.ancestryFactions);
            if(o.ancestryFactions){
                AncestryControls(o,w,ref y);
                Note("FolkTip");
            }
        }
        bool all=o.blastSaves && o.trapSaves && o.lanceSaves && o.foodSaves && o.woundSaves && o.outbreakSaves && o.forceSaves;
        if(!all && (o.blastSaves || o.trapSaves || o.lanceSaves || o.foodSaves || o.woundSaves || o.outbreakSaves || o.forceSaves))Note("MixedRule");
        bool enabled=all;
        Toggle("SavesOn",ref enabled);
        if(enabled!=all)o.blastSaves=o.trapSaves=o.lanceSaves=o.foodSaves=o.woundSaves=o.outbreakSaves=o.forceSaves=enabled;
        if(Choice(new Rect(10,y,w-24,34),T("FineBalance"),style,false)){tab=5;scroll=Vector2.zero;}
        y+=42;
        if(Choice(new Rect(10,y,w-24,34),T("ResetBalance"),style,false)){
            AdventureRules.Preset(o,1);
        }
        return y+42;
    }
}
