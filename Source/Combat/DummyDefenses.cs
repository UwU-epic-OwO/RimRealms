using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

internal sealed class DummyDefenses
{
    internal bool creature=true;
    internal int sharp,blunt,heat;
    // Native millimeters RHA and MPa. Never reinterpret vanilla percentages.
    internal float ceSharp,ceBlunt;
    internal readonly int[] saves=new int[6];
    internal string Name(Ability a)=>("RR_Dummy"+a).Translate();
    internal string Summary=>!creature?"RR_DummyBuilding".Translate():ExtendedArmor.Enabled?
        "RR_DummyRatingsCE".Translate(ceSharp.ToString("0.##"),ceBlunt.ToString("0.##"),heat):"RR_DummyRatings".Translate(sharp,blunt,heat);
    internal float Armor(StatDef rating){
        if(rating==StatDefOf.ArmorRating_Sharp)return ExtendedArmor.Enabled?ceSharp:sharp/100f;
        if(rating==StatDefOf.ArmorRating_Blunt)return ExtendedArmor.Enabled?ceBlunt:blunt/100f;
        return rating==StatDefOf.ArmorRating_Heat?heat/100f:0;
    }
    internal void Copy(DummyDefenses other){
        creature=other.creature;
        sharp=other.sharp;blunt=other.blunt;heat=other.heat;
        ceSharp=other.ceSharp;ceBlunt=other.ceBlunt;
        other.saves.CopyTo(saves,0);
    }
    internal void ExposeData(){
        void Read(ref int value,string key,bool armor){
            Scribe_Values.Look(ref value,"rrDummy"+key);
            value=Mathf.Clamp(value,armor?0:-10,armor?200:30);
        }
        Scribe_Values.Look(ref creature,"rrDummyCreature",true);
        Read(ref sharp,"Sharp",true);Read(ref blunt,"Blunt",true);Read(ref heat,"Heat",true);
        Scribe_Values.Look(ref ceSharp,"rrDummyCESharp");
        Scribe_Values.Look(ref ceBlunt,"rrDummyCEBlunt");
        ceSharp=Mathf.Clamp(ceSharp,0,60);ceBlunt=Mathf.Clamp(ceBlunt,0,300);
        for(int i=0;i<saves.Length;i++)Read(ref saves[i],((Ability)i).ToString(),false);
    }
}
