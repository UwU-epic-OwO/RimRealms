using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal bool AgileFists=>Active && !LostTraining && Build.Rank(PathClass.Monk)>0;
    internal static int RagePoints(int rank)=>rank>=16?16:rank>=9?12:8;
    internal int WeaponTraining(ThingDef weapon){
        if(!Active || LostTraining)return 0;
        return (Build.HasFeat("Weapon Master")?4:0)+
            (Build.HasStyle("Thrown Weapon Fighting") && StyleThrown(weapon)?8:0);
    }
    internal int MeleePoints(ThingDef weapon,ref float factor,List<string> lines=null){
        int total=0;
        void Add(int value,string name){
            if(value==0)return;
            total+=value;
            if(lines!=null)lines.Add(DisplayText.Get(name)+"  "+WeaponBonuses.Signed(value));
        }
        bool armed=weapon?.IsMeleeWeapon==true;
        if(armed && BenefitFor("shillelagh")!=null)Add(6,"Shillelagh");
        if(armed && BenefitFor("magicWeapon")!=null)Add(4,"Magic Weapon");
        if(BenefitFor("crusader")!=null)Add(8,"Crusader’s Mantle");
        if(!Active || LostTraining)return total;
        if(Build.MeleeFlat!=0){
            total+=Build.MeleeFlat;
            if(lines!=null)Build.VisitModifiers((_,_,_,_,_)=>{},()=>{},
                (name,value)=>lines.Add(DisplayText.Get(name)+"  "+WeaponBonuses.Signed(value)));
        }
        if(Wizard>=14 && Singing)Add(2*System.Math.Max(1,SaveMod(Ability.INT)),"Song of Victory");
        if(Running(PathClass.Barbarian))Add(RagePoints(Build.Rank(PathClass.Barbarian)),"Rage");
        if(armed){
            if(Build.HasStyle("Dueling"))Add(8,"Dueling");
            if(Build.HasFeat("Weapon Master"))Add(4,"Weapon Master");
            if(Build.HasStyle("Great Weapon Fighting") && weapon.GetStatValueAbstract(StatDefOf.Mass)>=2f)
                factor*=1.25f;
        }else if(Caster.equipment?.Primary==null){
            if(Build.HasStyle("Unarmed Fighting"))Add(6,"Unarmed Fighting");
            if(FeatOn("Tavern Brawler"))Add(8,"Tavern Brawler");
        }
        return total;
    }
}
