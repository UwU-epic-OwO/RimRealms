using Verse;

namespace RimDND;

public sealed partial class SummonedPawn
{
    // Arm order in RR_SentinelBody is the wearer's left, then right.
    (int arms, bool crystal, int lost) SentinelSystems(){
        var set=health.hediffSet;
        int arms=0,lost=0,side=1;
        bool crystal=false;
        foreach(var part in RaceProps.body.AllParts){
            bool arm=part.def.defName=="MechanicalArm";
            if(!arm && part.def.defName!="RR_WardCrystal")continue;
            bool missing=set.PartIsMissing(part);
            bool functional=!missing && set.GetPartHealth(part)>=part.def.GetMaxHealth(this)*.5f;
            if(arm){
                if(missing)lost|=side;
                if(functional)arms++;
                side<<=1;
            }else crystal=functional;
        }
        return (arms,crystal,lost);
    }
    internal bool GuardFunctional=>def.defName!="RimRealms_Sentinel" || SentinelSystems() is {arms:>0,crystal:true};
    internal bool ConstructCanHaul=>def.defName!="RimRealms_Sentinel" || SentinelSystems().arms==2;
    internal string SentinelParts=>SentinelSystems().lost switch{
        1=>"_leftgone",2=>"_rightgone",3=>"_grounded",_=>""
    };
}
