using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

// The current lead owns one immutable set of rewards. Attachments to the actual
// site and gate are saved by GuildDepths. Old leads have no manifest.
internal sealed class GuildFind : IExposable
{
    internal CryptPlan plan;
    internal string target,primary,alternative,east,north;
    internal int count=1;
    internal bool generated,westFallback;
    internal string Clue=>(westFallback?"RR_FindWest":"RR_FindPlace"+plan).Translate();
    internal string Title=>("RR_FindMap"+plan).Translate();
    internal string Prize=>target==null?"RR_FindExplore".Translate().ToString():GuildLoot.Label(target,count);
    public void ExposeData(){
        Scribe_Values.Look(ref plan,"layout");
        Scribe_Values.Look(ref target,"target");
        Scribe_Values.Look(ref primary,"primary");
        Scribe_Values.Look(ref alternative,"alternative");
        Scribe_Values.Look(ref east,"east");
        Scribe_Values.Look(ref north,"north");
        Scribe_Values.Look(ref count,"quantity",1);
        Scribe_Values.Look(ref generated,"generated");
        Scribe_Values.Look(ref westFallback,"fallback");
    }
}

internal static class GuildLoot
{
    internal static readonly string[] Targets={GuildLedger.Part,"RR_Holding","RR_RuneResistanceCold",
        "RR_Jug","RR_RuneFlameTongue","RR_RuneFrostBrand","RR_RunePlusTwo"};
    internal static CryptPlan Usual(string id)=>id switch{
        "RR_Holding"=>CryptPlan.Gatehouse,
        "RR_Jug"=>CryptPlan.Toxic,
        "RR_RuneFlameTongue"=>CryptPlan.Volcanic,
        "RR_RunePlusTwo"=>CryptPlan.Cloister,
        "RR_RuneFrostBrand" or "RR_RuneResistanceCold"=>CryptPlan.Ice,
        _=>CryptPlan.Foundry
    };
    internal static string Label(string id,int count=1)=>ThingDef.Named(id).LabelCap.ToString()+(count==1?"":" ×"+count);
    internal static (string side,string rune,string a,int n,string b,int m) Local(CryptPlan plan)=>plan switch{
        CryptPlan.Aisles=>("RR_Rod","RR_RuneWarning","Steel",50,"ComponentIndustrial",4),
        CryptPlan.Split=>("RR_Holding","RR_RuneCastOff","Cloth",60,"DevilstrandCloth",30),
        CryptPlan.Winding=>("RR_Oil","RR_RuneFeatherFall","MedicineIndustrial",8,"Neutroamine",12),
        CryptPlan.Gatehouse=>("RR_Holding","RR_RuneWarning","MealSurvivalPack",12,"MedicineHerbal",6),
        CryptPlan.Cloister=>("RR_Pigments","RR_RuneGlamoured","Jade",40,"Gold",10),
        CryptPlan.Foundry=>("RR_Mending","RR_RuneAdamantine","Plasteel",40,"ComponentIndustrial",6),
        CryptPlan.Ice=>("RR_Cleansing","RR_RuneResistanceCold","Plasteel",40,"Jade",35),
        CryptPlan.Toxic=>("RR_Jug","RR_RuneFreedom","Neutroamine",20,"MedicineHerbal",6),
        CryptPlan.Volcanic=>("RR_EmberRune","RR_RuneResistance","Plasteel",25,"Chemfuel",40),
        _=>throw new ArgumentOutOfRangeException(nameof(plan))
    };
    internal static string Materials(CryptPlan plan){
        var local=Local(plan);
        return Label(local.a,local.n)+" + "+Label(local.b,local.m);
    }
    internal static GuildFind Roll(CryptPlan plan,string target,List<string> sides,List<string> runes,int seed){
        var lot=new GuildFind{plan=plan,target=target,count=target==GuildLedger.Part?2:1};
        var local=Local(plan);
        var options=new List<string>(GuildGoods.Tools){"RR_Holding","RR_EmberRune"};
        var north=GuildGoods.Runes.ToList();
        options.Remove(target);
        north.Remove(target);
        string Draw(List<string> pool,List<string> history,string favored){
            var available=pool.Except(history).ToList();
            string id=available.Count==0?history.First(pool.Contains):
                available.RandomElementByWeight(x=>x==favored?3f:1f);
            pool.Remove(id);
            return id;
        }
        Rand.PushState(seed);
        try{
            lot.primary=target??Draw(options,sides,local.side);
            if(target==null)lot.alternative=Draw(options,sides,local.side);
            lot.east=GuildBadge.Roll(target==null?20:35,AdventureRules.Now.loot)?"RR_GuildBadge":Draw(options,sides,local.side);
            lot.north=Draw(north,runes,local.rune);
            return lot;
        }finally{Rand.PopState();}
    }
}

public sealed partial class GuildLedger
{
    internal GuildFind find;
    List<CryptPlan> layouts=Enum.GetValues<CryptPlan>().ToList();
    List<string> pastSides=new(),pastRunes=new();
    int lastLayout=-1,lootSeed;
    void ExposeFinds(){
        Scribe_Deep.Look(ref find,"rrFind");
        Scribe_Collections.Look(ref layouts,"rrLayoutOrder",LookMode.Value);
        Scribe_Collections.Look(ref pastSides,"rrSideHistory",LookMode.Value);
        Scribe_Collections.Look(ref pastRunes,"rrRuneHistory",LookMode.Value);
        Scribe_Values.Look(ref lastLayout,"rrLastLayout",-1);
        Scribe_Values.Look(ref lootSeed,"rrLootSeed");
        if(Scribe.mode==LoadSaveMode.PostLoadInit){
            layouts??=Enum.GetValues<CryptPlan>().ToList();
            pastSides??=new();
            pastRunes??=new();
        }
    }
    internal (CryptPlan first,CryptPlan second) RoutesFor(string target){
        var first=target==null?layouts.First(p=>(int)p!=lastLayout):GuildLoot.Usual(target);
        return (first,layouts.First(p=>p!=first && (int)p!=lastLayout));
    }
    internal bool Seek(Map home,Thing board,string target,CryptPlan chosen){
        if(target!=null && !GuildLoot.Targets.Contains(target))return false;
        var options=RoutesFor(target);
        if(chosen!=options.first && chosen!=options.second)return false;
        // No draws or movement of the queue on a failed request.
        if(!Locate(home,board))return false;
        if(lootSeed==0)lootSeed=Rand.Int;
        find=GuildLoot.Roll(chosen,target,pastSides,pastRunes,lootSeed);
        lootSeed=Gen.HashCombineInt(lootSeed,59141);
        void Rotate(CryptPlan plan){
            layouts.Remove(plan);
            layouts.Add(plan);
        }
        if(target==null)Rotate(options.first);
        Rotate(options.second);
        lastLayout=(int)chosen;
        return true;
    }
    internal void RecordLoot(string id,bool rune){
        var history=rune?pastRunes:pastSides;
        history.Remove(id);
        history.Add(id);
        if(history.Count>2)history.RemoveAt(0);
    }
}
