using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using Verse;

namespace RimDND;

// Melee Animation draws its own hands outside the pawn's render tree. Keep
// its vanilla checks and animation choices, including its own hide settings.
[StaticConstructorOnStartup]
internal static class MeleeAppearance
{
    internal const string Package="co.uk.epicguru.meleeanimation";
    internal static bool Installed {get;private set;}

    static MeleeAppearance(){
        if(!ModsConfig.IsActive(Package))return;
        try{
            var type=AccessTools.TypeByName("AM.AnimRenderer");
            var target=type==null?null:AccessTools.DeclaredMethod(type,"ConfigureHandsForPawn",new[]{typeof(Pawn),typeof(int)});
            if(target is {IsStatic:false} && target.ReturnType==typeof(void))
                new Harmony(AppearanceCompatibility.Id).Patch(target,transpiler:new HarmonyMethod(typeof(MeleeAppearance),nameof(GuardHands)));
            if(!Installed)Log.Warning("[RimRealms] Unrecognized Melee Animation hand renderer. Keeping its original visibility rules.");
        }catch(Exception e){
            Log.Warning("[RimRealms] Melee Animation hand filtering unavailable. "+e.Message);
        }
    }

    internal static bool AllowHands(bool humanlike,Pawn pawn)=>humanlike &&
        (pawn?.GetComp<OriginComp>() is not OriginComp c || !(c.ReplacesPawnArt || c.CompositePortrait));

    // Adjust just the local visual decision. Changing RaceProps itself would
    // affect every other pawn of the same race and unrelated combat checks.
    static IEnumerable<CodeInstruction> GuardHands(IEnumerable<CodeInstruction> instructions){
        Installed=false;
        var code=instructions.ToList();
        var getter=AccessTools.PropertyGetter(typeof(RaceProperties),nameof(RaceProperties.Humanlike));
        if(getter==null || code.Count(i=>i.Calls(getter))!=1)return code;
        int index=code.FindIndex(i=>i.Calls(getter));
        code.Insert(index+1,new CodeInstruction(OpCodes.Ldarg_1));
        code.Insert(index+2,CodeInstruction.Call(typeof(MeleeAppearance),nameof(AllowHands)));
        Installed=true;
        return code;
    }
}
