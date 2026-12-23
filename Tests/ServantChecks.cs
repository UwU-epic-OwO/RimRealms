using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeServant(Action<bool,string> check){
        int left=SlotsLeft(1);
        check(!HasServant && BeginSpell("unseen",0,Caster) && ReleaseSpell() && HasServant,"Conjure unseen servant");
        var helper=unseenServant;
        check(helper.Spawned && helper.Map==Caster.Map && !helper.IsColonist && helper.needs.mood==null,"Servant outside colony census");
        foreach(var name in new[]{"Firefighter","BasicWorker","Hauling","Cleaning"}){
            var work=DefDatabase<WorkTypeDef>.GetNamed(name);
            check(!helper.WorkTypeIsDisabled(work) && helper.workSettings.WorkIsActive(work),"Servant enables "+name);
        }
        foreach(var work in DefDatabase<WorkTypeDef>.AllDefsListForReading)
            if(!work.relevantSkills.NullOrEmpty() || work.defName is "Patient" or "PatientBedRest")
                check(!helper.workSettings.WorkIsActive(work),"Servant skips "+work.defName);
        check(!helper.Drafted && helper.WorkTagIsDisabled(WorkTags.Violent) &&
              helper.GetGizmos().Single() is Command_Action {defaultLabel:"Dismiss"},"Peaceful servant controls");
        check(!BeginSpell("unseen",1,Caster) && !SummonServant() && unseenServant==helper && SlotsLeft(1)==left,"One servant, no slot cost");
        ((Command_Action)helper.GetGizmos().Single()).action();
        check(helper.Destroyed && !HasServant && unseenServant==null,"Dismiss servant");
        check(SummonServant(),"Replace dismissed servant");
        helper=unseenServant;
        helper.Kill(null);
        check(helper.Destroyed && helper.Corpse==null && !HasServant,"Servant vanishes without corpse");
    }
}
