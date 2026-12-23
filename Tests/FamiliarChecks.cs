using System;
using System.Linq;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeFamiliar(Action<bool,string> check){
        int left=SlotsLeft(1);
        check(!HasFamiliar && BeginSpell("familiar",0,Caster) && ReleaseSpell() && HasFamiliar,"Conjure familiar");
        var cat=familiar;
        check(cat.Spawned && SharesSight && Caster.health.hediffSet.HasHediff(SpiritCat.Sight),"Spirit cat shares sight");
        check(!BeginSpell("familiar",1,Caster) && !SummonFamiliar() && familiar==cat && SlotsLeft(1)==left,"One familiar, no slot cost");
        ((Command_Action)cat.GetGizmos().Single()).action();
        check(cat.Destroyed && familiar==null && !Caster.health.hediffSet.HasHediff(SpiritCat.Sight),"Dismiss familiar and remove sight");
        check(SummonFamiliar() && familiar!=cat && SharesSight,"Replace dismissed familiar");
        familiar.Destroy();
    }
}
