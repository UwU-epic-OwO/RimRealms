using System;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal const int BaseVitality=50;
    Progression VitalityLevels=>Active && !LostTraining?Build:null;
    internal static int VitalityModifier(Block data,int[] scores=null)=>
        data==null || RimDndMod.Settings?.mode==WorldMode.Neutral?0:
        (int)data.Value(Effects.All["IncomingDamageFactor"],scores);

    static int Pool(Progression levels,int modifier)=>BaseVitality+(levels?.VitalityBonus(modifier)??modifier);
    internal int InternalVitality=>Pool(VitalityLevels,VitalityModifier(Read()));
    internal double UnifiedIncomingDamageFactor=>SetupControls.BodyHealth?1d:(double)BaseVitality/InternalVitality;
    float NativeScale=>Caster.HealthScale/BodyMultiplierFor(Caster);
    internal int Contribution(int[] scores,Block data){
        var levels=VitalityLevels;
        return Pool(levels,VitalityModifier(data,scores))-Pool(levels,0);
    }
    static int ScaledVitality(int maximum,float scale,float health)=>
        Math.Max(1,(int)Math.Ceiling(maximum*(double)scale*Math.Clamp(health,0f,1f)-.00001));
    internal static int ScaledVitality(Progression levels,int constitution,float scale,float health)=>
        ScaledVitality(Pool(levels,Effects.Mod(constitution)),scale,health);

    // Injury changes thresholds, never the reduction applied to the next hit.
    internal int CurrentVitality=>HasForm?(int)Math.Ceiling(form.vitality):
        ScaledVitality(InternalVitality,NativeScale,Caster.health.summaryHealth.SummaryHealthPercent);
    int MaximumVitality=>HasForm?(int)Math.Ceiling((double)form.capacity):ScaledVitality(InternalVitality,NativeScale,1);
    internal string VitalityLabel=>"RR_Vitality".Translate().ToString()+"   "+CurrentVitality+" / "+MaximumVitality;
    internal string VitalityTip{
        get{
            string heading=VitalityLabel+"\n\n";
            if(HasForm)return heading+"RR_VitalityForm".Translate();
            var levels=VitalityLevels;
            int modifier=VitalityModifier(Read());
            int con=Pool(levels,modifier)-Pool(levels,0);
            string breakdown="RR_VitalityBreakdown".Translate(levels?.HitPoints??0,con.ToString("+0;-0;0"),
                Math.Max(1,levels?.Level??0),InternalVitality).ToString();
            return heading+breakdown+"\n"+(SetupControls.BodyHealth?
                "RR_BodyTip".Translate(BodyMultiplierFor(Caster).ToString("0.##")):
                "RR_VitalityReduction".Translate((1-UnifiedIncomingDamageFactor).ToString("0.##%")))+
                "\n\n"+"RR_VitalityHealth".Translate(NativeScale.ToString("0.##"),Caster.health.summaryHealth.SummaryHealthPercent.ToString("0.#%"));
        }
    }
}
