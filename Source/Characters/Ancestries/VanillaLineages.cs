using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimDND;

// Official xenotypes retain their genes and names. The passive follows the
// current xenotype, so implanting a xenogerm never makes a heritable choice.
internal static class VanillaLineages
{
    internal sealed class Gift(string id,string stat,int percent,int art){
        internal readonly string[] paths={id};
        internal readonly string family=id,actionId="rrXeno"+id;
        internal string Power=>("RR_Xeno"+family+"Power").Translate();
        internal string Effect=>("RR_Xeno"+family+"Effect").Translate();
        internal readonly string statName=stat;
        internal readonly int bonus=percent,icon=art;
        internal string Label=>DefDatabase<XenotypeDef>.GetNamed(paths[0]).LabelCap.ToString();
        internal string Description=>DefDatabase<StatDef>.GetNamed(statName).LabelCap+"  "+bonus.ToString("+0;-0;0")+"%";
    }
    static readonly Dictionary<string,Gift> gifts=new();
    static VanillaLineages(){
        if(!ModsConfig.BiotechActive)return;
        void Add(string id,string stat,int percent,int art){
            if(DefDatabase<XenotypeDef>.GetNamedSilentFail(id)?.modContentPack?.IsOfficialMod==true)
                gifts.Add(id,new Gift(id,stat,percent,art));
        }
        Add("Dirtmole","MiningSpeed",15,43);
        Add("Genie","ResearchSpeed",12,47);
        Add("Hussar","AimingDelayFactor",-10,FeatureArt.Armor);
        Add("Sanguophage","InjuryHealingFactor",15,FeatureArt.Recovery);
        Add("Neanderthal","CarryingCapacity",15,41);
        Add("Pigskin","ImmunityGainSpeed",12,44);
        Add("Impid","MoveSpeed",5,FeatureArt.Haste);
        Add("Waster","PawnTrapSpringChance",-15,49);
        Add("Yttakin","TameAnimalChance",15,FeatureArt.Training);
        Add("Highmate","SocialImpact",15,FeatureArt.Boon);
        Add("Starjack","ConstructionSpeed",15,42);
    }
    internal static Gift For(string id)=>id!=null && gifts.TryGetValue(id,out var gift)?gift:null;
}
