using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

internal enum ScoreSource { Current, Roll, Buy }

public sealed partial class OriginComp
{
    // Setup and recruitment are independent. Only the latter is needed after landing.
    bool setupUsed,joinUsed;
    int setupRolls,joinRolls;
    int[] setupOffer,joinOffer;
    string OriginSeed=>"v1|"+Current.Game?.World?.info?.seedString+"|"+parent.thingIDNumber;

    void ExposeScoreChoices(){
        Scribe_Values.Look(ref joinUsed,"rrAdjustedScores");
        Scribe_Values.Look(ref joinRolls,"rrScoreRolls");
        string offer=Scribe.mode==LoadSaveMode.Saving && joinOffer!=null?string.Join(",",joinOffer):null;
        Scribe_Values.Look(ref offer,"rrScoreOffer");
        if(Scribe.mode!=LoadSaveMode.LoadingVars)return;
        joinOffer=null;
        if(offer==null)return;
        var parts=offer.Split(',');
        if(parts.Length!=6)return;
        var scores=new int[6];
        for(int i=0;i<6;i++)
            if(!int.TryParse(parts[i],out scores[i]) || scores[i] is <3 or >18)return;
        joinOffer=scores;
    }
    static int[] SpeciesScores(string seed,int[] template){
        var opt=RimDndMod.Settings;
        if(!opt.rollSpecies)return Origins.Animal(seed,template);
        var scores=Origins.Generate(seed,opt.heroicRolls);
        int center=opt.heroicRolls?12:10;
        for(int i=0;i<6;i++)scores[i]=Math.Clamp(template[i]+scores[i]-center,1,100);
        return scores;
    }
    internal void RefreshCandidate(){
        // An accepted draft belongs to the pawn even if global defaults subsequently change.
        if(setupUsed || !Caster.RaceProps.Humanlike || Caster.Spawned)return;
        setupOffer=null;
        if(origin?.Kind!="Natural")return;
        origin.Base=Origins.Generate(OriginSeed,RimDndMod.Settings.heroicRolls);
        ApplySpent(origin);
        Invalidate();
    }
    internal static ScoreAccess Policy(bool setup)=>setup?RimDndMod.Settings.setupAccess:RimDndMod.Settings.joinAccess;
    internal bool CanViewScores(bool setup){
        if(!RimDndMod.Included(Caster) || !Caster.RaceProps.Humanlike || Caster.Dead || HasForm ||
           Caster.thingIDNumber<=0 || RimDndMod.Settings.mode==WorldMode.Neutral)return false;
        if(setup){
            if(Find.GameInitData?.startingAndOptionalPawns?.Contains(Caster)!=true)return false;
        }else if(!CanAdvance || Caster.IsQuestLodger())return false;
        return true;
    }
    internal bool MayEditScores(bool setup){
        if(!CanViewScores(setup))return false;
        return Policy(setup) switch{
            ScoreAccess.Once=>!(setup?setupUsed:joinUsed),
            ScoreAccess.Unlimited=>true,
            _=>false
        };
    }
    internal bool ScoreAccessNow(bool setup)=>MayEditScores(setup) && (setup || CanRetrain);
    internal int[] Offer(bool setup)=>setup?setupOffer:joinOffer;
    internal int[] RequestRoll(bool setup){
        if(!ScoreAccessNow(setup))return null;
        if(Policy(setup)==ScoreAccess.Once && Offer(setup)!=null)return (int[])Offer(setup).Clone();
        int n=setup?++setupRolls:++joinRolls;
        var scores=Origins.Generate(OriginSeed+(setup?"|start|":"|join|")+n,RimDndMod.Settings.heroicRolls);
        if(setup)setupOffer=scores;else joinOffer=scores;
        return (int[])scores.Clone();
    }
    internal int ScorePreview(Block block,int[] scores,int i){
        int n=scores[i]+Math.Min(3,block.Child[i]+block.Adult[i])+(build?.Spent(i)??0);
        if(build?.ChampionAbility(i)==true)n+=Math.Clamp(25-n,0,4);
        return n;
    }
    internal bool BreaksAllocation(Block b,int[] values,int i){
        int invested=build?.Spent(i)??0;
        return invested>0 && values[i]>b.Base[i] &&
            values[i]+Math.Min(3,b.Child[i]+b.Adult[i])+invested>20;
    }
    internal bool CommitScores(bool setup,int[] previous,int[] values,ScoreSource source){
        if(!ScoreAccessNow(setup) || values?.Length!=6 || previous?.Length!=6)return false;
        var b=GeneratedScores();
        if(b?.Kind!="Natural" || !previous.SequenceEqual(b.Base))return false;
        if(source==ScoreSource.Buy){
            int cost=Origins.BuyTotal(values);
            if(!RimDndMod.Settings.pointBuy || cost<0 || cost>RimDndMod.Settings.buyBudget)return false;
        }else if(source is not (ScoreSource.Roll or ScoreSource.Current) ||
            !Origins.Arrangement(source==ScoreSource.Roll?Offer(setup):b.Base,values))return false;
        for(int i=0;i<6;i++)if(BreaksAllocation(b,values,i))return false;
        b.Base=(int[])values.Clone();
        ApplySpent(b);
        if(setup){setupUsed=true;setupOffer=null;}
        else{joinUsed=true;joinOffer=null;}
        Invalidate();
        return true;
    }
    internal void OpenScores(bool setup=false){
        if(setup?CanViewScores(true):ScoreAccessNow(false))Find.WindowStack.Add(new ScoreWindow(this,Caster,setup));
    }
}
