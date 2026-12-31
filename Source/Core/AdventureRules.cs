using System;
using Verse;

namespace RimDND;

public sealed partial class Options
{
    public AdventureRules balance=new();
}

public sealed class AdventureRules : IExposable
{
    internal static AdventureRules Now=>RimDndMod.Settings.balance;
    internal int start=1;
    internal int trade=100;
    internal int loot=100;
    internal int quest=100;
    internal int work=100;
    internal int fight=100;
    internal int jobs=100;
    internal int damage=100;
    internal int accuracy=100;
    internal int dodge=100;
    internal int auto=50;
    internal int semi=75;
    internal int other=100;
    internal bool badges=true;
    internal bool recovery=true;
    internal AdventureRules Copy()=>(AdventureRules)MemberwiseClone();
    public void ExposeData(){
        Scribe_Values.Look(ref start,"start",1);
        Scribe_Values.Look(ref trade,"trade",100);
        Scribe_Values.Look(ref loot,"loot",100);
        Scribe_Values.Look(ref quest,"quest",100);
        Scribe_Values.Look(ref work,"work",100);
        Scribe_Values.Look(ref fight,"fight",100);
        Scribe_Values.Look(ref jobs,"jobs",100);
        Scribe_Values.Look(ref damage,"damage",100);
        Scribe_Values.Look(ref accuracy,"accuracy",100);
        Scribe_Values.Look(ref dodge,"dodge",100);
        Scribe_Values.Look(ref auto,"auto",50);
        Scribe_Values.Look(ref semi,"semi",75);
        Scribe_Values.Look(ref other,"other",100);
        Scribe_Values.Look(ref badges,"badges",true);
        Scribe_Values.Look(ref recovery,"recovery",true);
        start=Math.Clamp(start,0,10);
        trade=Math.Clamp(trade,0,300);loot=Math.Clamp(loot,0,300);quest=Math.Clamp(quest,0,300);
        work=Math.Clamp(work,0,300);fight=Math.Clamp(fight,0,300);jobs=Math.Clamp(jobs,0,300);
        damage=Math.Clamp(damage,0,200);accuracy=Math.Clamp(accuracy,0,200);dodge=Math.Clamp(dodge,0,200);
        auto=Math.Clamp(auto,0,100);semi=Math.Clamp(semi,0,100);other=Math.Clamp(other,0,100);
    }

    internal static void Preset(Options o,int index){
        bool story=index==0,hard=index==2;
        var b=o.balance=new AdventureRules{badges=!story};
        b.trade=b.loot=b.quest=hard?50:100;
        b.work=b.fight=b.jobs=story?150:hard?75:100;
        o.risingPyramid=true;
        o.raidShare=story?50:100;
        o.classCostPercent=100;
        o.fixedRaidLevel=0;
        o.raidWeights.Clear();
        o.enemyLevelPercent=story?75:hard?125:100;
        o.enemyAbilityActivity=index;
        o.enemySpellCap=story?3:9;
        o.blastSaves=o.forceSaves=o.trapSaves=o.lanceSaves=o.foodSaves=o.woundSaves=o.outbreakSaves=true;

    }

    internal static int Match(Options o){
        var b=o.balance;
        int i=o.enemyAbilityActivity;
        int xp=i==0?150:i==2?75:100,supply=i==2?50:100;
        return o.blastSaves && o.trapSaves && o.forceSaves && o.lanceSaves && o.foodSaves && o.woundSaves && o.outbreakSaves &&
            b.badges==(i!=0) && b.start==1 && b.recovery && b.damage==100 && b.accuracy==100 && b.dodge==100 &&
            b.auto==50 && b.semi==75 && b.other==100 && b.work==xp && b.fight==xp && b.jobs==xp &&
            b.trade==supply && b.loot==supply && b.quest==supply && o.risingPyramid && o.raidShare==(i==0?50:100) &&
            o.classCostPercent==100 && o.fixedRaidLevel==0 && o.raidWeights.Count==0 && o.bannedSpells.Count==0 &&
            o.enemyLevelPercent==75+i*25 && o.enemySpellCap==(i==0?3:9)?i:3;
    }
}
