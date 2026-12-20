using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void CheckJoeRepair(Action<bool,string> check,Pawn war){
        var c=war.GetComp<OriginComp>();
        var owner=war.genes.Xenotype;
        var parts=war.RaceProps.body.AllParts;
        var arms=parts.Where(x=>x.def==BodyPartDefOf.Arm).ToArray();
        var implant=war.health.AddHediff(HediffDef.Named("BionicArm"),arms[0]);
        var missing=war.health.AddHediff(HediffDefOf.MissingBodyPart,arms[1]);
        var status=war.health.AddHediff(HediffDef.Named("BadBack"),parts.First(x=>x.def.defName=="Spine"));
        var damage=HediffMaker.MakeHediff(HediffDef.Named("Bruise"),war,war.RaceProps.body.corePart);
        damage.Severity=7;
        war.health.AddHediff(damage);
        var steel=ThingMaker.MakeThing(ThingDefOf.Steel);
        var component=ThingMaker.MakeThing(ThingDefOf.ComponentIndustrial);
        try{
            war.stances.CancelBusyStanceHard();
            check(c.WarforgedRepairCommand()!=null && !c.autoWarforgedRepair &&
                !SpiritMechanic.CanService(war,false) && SpiritMechanic.CanService(war,true) &&
                SpiritMechanic.Plan(war,war,true)==null,"Warforged repairs require a separate crafter and default to manual");
            c.autoWarforgedRepair=true;
            check(SpiritMechanic.CanService(war,false) && SpiritMechanic.Target(war,true)==null &&
                !FieldRepairDriver.Apply(war,component) && !component.Destroyed,"Components cannot replace a Warforged limb");
            steel.stackCount=4;
            check(!FieldRepairDriver.Apply(war,steel) && steel.stackCount==4,"No partial spend on insufficient steel");
            steel.stackCount=11;
            check(FieldRepairDriver.Apply(war,steel) && steel.stackCount==6 && damage.Severity<=0 &&
                war.genes.Xenotype==owner && new[]{implant,missing,status}.All(h=>war.health.hediffSet.hediffs.Contains(h)),
                "Five steel repair a Warforged injury without changing implants, missing limbs, conditions or xenotype");
            check(!FieldRepairDriver.Apply(war,steel) && steel.stackCount==6,"A redundant repair spends nothing");
        }finally{
            c.autoWarforgedRepair=false;
            if(!steel.Destroyed)steel.Destroy();
            if(!component.Destroyed)component.Destroy();
        }
    }
}
