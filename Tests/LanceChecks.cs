using System;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

static partial class PsychicLanceSaves
{
    internal static Thing probeItem;
    internal static int rolls;
    internal static bool insanityRoll;
    static partial void ProbeOutcome(Thing item,bool insanity,ref bool saved){
        if(item!=probeItem)return;
        rolls++;
        insanityRoll=insanity;
        saved=true;
    }
}

public sealed partial class OriginComp
{
    internal void ProbeLances(Action<bool,string> check){
        var pawn=Caster;
        var user=pawn.Map.mapPawns.FreeColonistsSpawned.FirstOrDefault(p=>p!=pawn) ?? pawn;
        var health=pawn.health.hediffSet;
        var brain=health.GetBrain();
        foreach(bool insanity in new[]{false,true}){
            string id=insanity?"Apparel_PsychicInsanityLance":"Apparel_PsychicShockLance";
            var item=(ThingWithComps)ThingMaker.MakeThing(ThingDef.Named(id));
            try{
                var device=item.GetComp<CompApparelReloadable>();
                var verb=device.AllVerbs.OfType<Verb_CastTargetEffectLances>().Single();
                verb.caster=user;
                AccessTools.Field(typeof(Verb),"currentTarget").SetValue(verb,new LocalTargetInfo(pawn));
                // Only this disposable item gets guaranteed collateral damage.
                item.GetComp<CompTargetEffect_BrainDamageChance>().props=
                    new CompProperties_TargetEffect_BrainDamageChance{brainDamageChance=1f};
                int before=device.RemainingCharges;
                float hp=health.GetPartHealth(brain);
                PsychicLanceSaves.probeItem=item;
                PsychicLanceSaves.rolls=0;
                bool fired=(bool)AccessTools.Method(typeof(Verb_CastTargetEffect),"TryCastShot").Invoke(verb,null);
                check(fired && device.RemainingCharges==before-1 && PsychicLanceSaves.rolls==1 &&
                    PsychicLanceSaves.insanityRoll==insanity,id+" spends one charge and rolls once");
                check(!pawn.InMentalState && !health.HasHediff(HediffDefOf.PsychicShock) &&
                    health.GetPartHealth(brain)==hp,id+" save blocks primary and collateral effects");
            }finally{
                PsychicLanceSaves.probeItem=null;
                if(!item.Destroyed)item.Destroy();
            }
        }
    }
}
