using System;
using System.Collections.Generic;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    bool omenEnabled=true,strokeEnabled=true;
    void ExposeLuck(){
        Scribe_Values.Look(ref omenEnabled,"rrCosmicOmen",true);
        Scribe_Values.Look(ref strokeEnabled,"rrStrokeOfLuck",true);
    }
    void StrokeOfLuck(SaveRoll roll){
        if(!strokeEnabled || AutoPaused || !Active || Build.Rank(PathClass.Rogue)<20 || !Ready ||
            roll.Passed || roll.dc-roll.modifier-roll.proficiency>20 || !SpendCharge("strokeOfLuck",1))return;
        roll.effect+=$" · Stroke of Luck ({roll.die} → 20)";
        roll.die=20;
        SpellBursts.AccentAt(Signature.Luck,Caster);
    }
    // TrySaveAid enforces visibility, reaction availability and the shared reaction lock.
    bool CosmicOmen(SaveRoll roll,int gap){
        if(!omenEnabled || gap is <1 or >6 || !PathIs(PathClass.Druid,6,"Stars") ||
            !SpendCharge("cosmicOmen",Proficiency))return false;
        int bonus=Rand.RangeInclusive(1,6);
        roll.modifier+=bonus;
        roll.effect+=$" · Cosmic Omen +{bonus} ({Caster.LabelShort})";
        return true;
    }
    IEnumerable<CombatAction> LuckActions(){
        CombatAction Toggle(string id,string name,string description,bool on,Action flip,int cap)=>new(){
            Id=id,Name=name,Kind=TrayKind.Reactions,Icon=FeatureArt.Recovery,Toggle=true,CanAuto=false,Use=flip,
            Count=on?$"{Charges(id,cap)}/{cap}":"Off",Description=description+"\n"+ChargeForecast(id)
        };
        if(PathIs(PathClass.Druid,6,"Stars"))
            yield return Toggle("cosmicOmen","Cosmic Omen","Use a reaction to add 1d6 when you or a visible ally within 10 cells fail a save by 6 or less. Daily uses equal your proficiency bonus.",
                omenEnabled,()=>omenEnabled=!omenEnabled,Proficiency);
        if(Build.Rank(PathClass.Rogue)>=20)
            yield return Toggle("strokeOfLuck","Stroke of Luck","Once per day, turn your failed saving die into a 20 if that would make the save succeed.",
                strokeEnabled,()=>strokeEnabled=!strokeEnabled,1);
    }
}
