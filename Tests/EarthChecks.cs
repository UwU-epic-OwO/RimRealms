using System;
using System.Linq;
using System.Reflection;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeEarth(Action<bool,string> check){
        int left=SlotsLeft(4);
        check(!HasEarth && BeginSpell("earth",4,Caster) && ReleaseSpell() && HasEarth,"Summon Elemental");
        var spirit=earth;
        check(spirit.Spawned && spirit.Map==Caster.Map && !spirit.IsColonist && spirit.needs.mood==null,"Earth outside colony census");
        check(spirit.def.defName==SummonedPawn.Terra && spirit.EarthFunctional && spirit.CanCarryCargo &&
            spirit.RaceProps.Animal && spirit.thinker.MainThinkTree.defName=="RR_TerraOrders","Elemental mining and hauling");
        check(spirit.GetStatValue(StatDefOf.ArmorRating_Sharp)>=0.6f && spirit.GetStatValue(StatDefOf.ArmorRating_Blunt)>=0.4f,"Stone armor");
        var draft=spirit.GetGizmos().OfType<Command_Toggle>().First();
        draft.toggleAction();
        check(spirit.Drafted,"Draft earth");
        draft.toggleAction();
        check(!BeginSpell("earth",4,Caster) && !SummonEarth() && earth==spirit && SlotsLeft(4)==left-1,"One earth per Wizard");
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var expiry=typeof(SummonedPawn).GetField("expires",flags);
        check((int)expiry.GetValue(spirit)==GenTicks.TicksGame+60000,"Earth lasts 24 hours");
        check(!spirit.GetGizmos().OfType<Command_Action>().Any(g=>g.defaultLabel=="Equip gear"),"Stone fists cannot wield equipment");
        expiry.SetValue(spirit,GenTicks.TicksGame);
        typeof(SummonedPawn).GetMethod("TickInterval",flags).Invoke(spirit,new object[]{1});
        check(spirit.Destroyed && spirit.Corpse==null && earth==null,"Earth expires without corpse");
        check(SummonEarth(),"Replace expired earth elemental");
        earth.GetGizmos().OfType<Command_Action>().Single(g=>g.defaultLabel=="Dismiss").action();
        check(!HasEarth,"Dismiss earth");
    }
}
