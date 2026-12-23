using System;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeMeleeAppearance(Action<bool,string> check){
        bool installed=ModsConfig.IsActive(MeleeAppearance.Package);
        check(MeleeAppearance.Installed==installed,"Melee Animation adapter follows mod availability");
        if(!installed)return;
        var p=Caster;
        bool Visible()=>MeleeAppearance.AllowHands(p.RaceProps.Humanlike,p);
        check(Visible() && !MeleeAppearance.AllowHands(false,p),"Normal hands preserve the animation renderer's own gate");
        try{
            check(AssumeInnateForm("Bear_Grizzly",600) && p.RaceProps.Humanlike && !Visible(),
                "Melee Animation hides hands without altering the original race");
        }finally{ClearForms();}
        check(Visible(),"Melee Animation restores hand eligibility on reversion");
    }
}
