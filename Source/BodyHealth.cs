using System;
using System.Linq;
using HarmonyLib;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // The getter runs during pawn generation and deserialization. Do not generate
    // scores, look up a stat, or modify an injury inside the health getter.
    int recordedBodyPool,legacyBodyPool;
    int BodyPool=>recordedBodyPool>0?recordedBodyPool:legacyBodyPool>0?legacyBodyPool:BaseVitality;
    internal static float BodyMultiplierFor(Pawn pawn)=>SetupControls.BodyHealth?
        (pawn?.GetComp<OriginComp>()?.BodyPool??BaseVitality)/(float)BaseVitality:1f;

    // Resize all wounds together. Calling Heal or Severity setters one at a time
    // would check for death against a half-converted set of injuries.
    static class WoundUnits {
        internal static readonly AccessTools.FieldRef<Hediff,float> Severity=
            AccessTools.FieldRefAccess<Hediff,float>("severityInt");
    }
    bool syncingBody;
    internal void SyncBody(){
        if(syncingBody || !SetupControls.BodyHealth || Scribe.mode!=LoadSaveMode.Inactive ||
           parent is not Pawn p || p.Dead || p.health?.hediffSet==null || p.thingIDNumber<=0)return;
        syncingBody=true;
        try{
            // Transformations have their own pool. Keep the underlying body stable.
            int next=Pool(Active?build:null,VitalityModifier(ReadOriginal()));
            int before=BodyPool;
            if(before==next){recordedBodyPool=next;return;}
            var set=p.health.hediffSet;
            var wounds=set.hediffs.OfType<Hediff_Injury>().Where(w=>w.Part!=null && w.Severity>0)
                .GroupBy(w=>w.Part).Select(g=>(part:g.Key,oldMax:g.Key.def.GetMaxHealth(p),
                    health:set.GetPartHealth(g.Key),total:g.Sum(w=>w.Severity),items:g.ToArray())).ToArray();
            recordedBodyPool=next;
            foreach(var group in wounds){
                float max=group.part.def.GetMaxHealth(p);
                if(group.oldMax<=0 || group.health<=0 || max==group.oldMax)continue;
                float ratio=max/group.oldMax;
                // Vanilla rounds remaining health to an integer. A living part
                // must not round to zero solely because its maximum shrank.
                if(max<group.oldMax)ratio=Math.Min(ratio,(max-.51f)/group.total);
                foreach(var wound in group.items)WoundUnits.Severity(wound)*=ratio;
            }
            set.DirtyCache();
        }finally{syncingBody=false;}
    }
}
