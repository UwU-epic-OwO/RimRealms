using System;
using System.Linq;
using HarmonyLib;
using Verse;

namespace RimDND;

// ISEKAI 1.2.1 saves credited XP but omits the small awards waiting for its next
// flush. Keep that queue intact. Paying it during a save could trigger a level-up.
[StaticConstructorOnStartup]
internal static class IsekaiExperience
{
    static IsekaiExperience(){
        if(!ModsConfig.IsActive("JellyCreative.IsekaiLeveling"))return;
        try{
            var type=AccessTools.TypeByName("IsekaiLeveling.IsekaiComponent");
            if(type==null || !typeof(ThingComp).IsAssignableFrom(type))return;
            var expose=AccessTools.DeclaredMethod(type,nameof(ThingComp.PostExposeData),Type.EmptyTypes);
            var pending=AccessTools.DeclaredField(type,"pendingXP");
            var last=AccessTools.DeclaredField(type,"lastXPFlushTick");
            if(expose?.ReturnType!=typeof(void) || expose.IsStatic ||
               pending?.FieldType!=typeof(int) || pending.IsStatic || pending.IsInitOnly ||
               last?.FieldType!=typeof(int) || last.IsStatic || last.IsInitOnly)return;
            // Step aside if a newer provider handles these fields in its own serializer.
            if(PatchProcessor.GetOriginalInstructions(expose).Any(i=>pending.Equals(i.operand) || last.Equals(i.operand)))return;
            new Harmony("rimrealms.isekai.experience").Patch(expose,
                postfix:new HarmonyMethod(typeof(IsekaiExperience),nameof(ExposeQueue)));
        }catch(Exception e){Log.Warning("[RimRealms] ISEKAI queued XP integration unavailable. "+e.Message);}
    }

    static void ExposeQueue(ref int ___pendingXP,ref int ___lastXPFlushTick){
        if(Scribe.mode==LoadSaveMode.LoadingVars && (___pendingXP!=0 || ___lastXPFlushTick!=-999))return;
        Scribe_Values.Look(ref ___pendingXP,"rrIsekaiPendingXP",0);
        Scribe_Values.Look(ref ___lastXPFlushTick,"rrIsekaiLastXPFlushTick",-999);
    }
}
