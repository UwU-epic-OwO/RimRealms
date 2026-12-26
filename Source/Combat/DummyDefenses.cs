using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

internal sealed class DummyDefenses
{
    internal bool creature=true;
    internal int sharp,blunt,heat;
    internal readonly int[] saves=new int[6];
    internal string Name(Ability a)=>("RR_Dummy"+a).Translate();
    internal string Summary=>creature?"RR_DummyRatings".Translate(sharp,blunt,heat):"RR_DummyBuilding".Translate();
    internal float Armor(StatDef rating)=>.01f*(rating==StatDefOf.ArmorRating_Sharp?sharp:
        rating==StatDefOf.ArmorRating_Blunt?blunt:rating==StatDefOf.ArmorRating_Heat?heat:0);
    internal void Copy(DummyDefenses other){
        creature=other.creature;
        sharp=other.sharp;blunt=other.blunt;heat=other.heat;
        other.saves.CopyTo(saves,0);
    }
    internal void ExposeData(){
        void Read(ref int value,string key,bool armor){
            Scribe_Values.Look(ref value,"rrDummy"+key);
            value=Mathf.Clamp(value,armor?0:-10,armor?200:30);
        }
        Scribe_Values.Look(ref creature,"rrDummyCreature",true);
        Read(ref sharp,"Sharp",true);Read(ref blunt,"Blunt",true);Read(ref heat,"Heat",true);
        for(int i=0;i<saves.Length;i++)Read(ref saves[i],((Ability)i).ToString(),false);
    }
}
