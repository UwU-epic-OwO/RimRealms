using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace RimDND;

// Melee Animation draws its own hands outside the pawn's render tree. Keep
// its vanilla checks and animation choices, including its own hide settings.
[StaticConstructorOnStartup]
internal static class MeleeAppearance
{
    internal const string Package="co.uk.epicguru.meleeanimation";
    internal const string Squishy="local.gunrecoil.melee",Recoil="local.gunrecoil";
    internal static bool Installed {get;private set;}
    internal static bool InlineHands {get;private set;}
    internal static bool Holsters {get;private set;}
    internal static bool SquishyPose=>offset!=null;
    internal static bool Captures=>animator!=null;
    static readonly bool melee=ModsConfig.IsActive(Package),squishy=ModsConfig.IsActive(Squishy);
    delegate bool DrawOffset(Pawn pawn,out Vector3 position,out float angle,out bool active);
    static DrawOffset offset;
    static Func<Pawn,object> animator;

    static MeleeAppearance(){
        if(ModsConfig.IsActive(Recoil)){
            // Squishy may draw hands inline, outside both the pawn atlas
            // and Show Me Your Hands' usual end-of-frame renderer.
            if(ModsConfig.IsActive(AppearanceCompatibility.Hands))
                InlineHands=Filter("GunRecoil.HandBridge","DrawWeaponHandsInline");
            Holsters=Filter("GunRecoil.HolsterRenderer","Draw");
            if(squishy)offset=Bind<DrawOffset>("GunRecoil.MeleeAnimationBridge","TryGetDrawOffset",
                typeof(Pawn),typeof(Vector3).MakeByRefType(),typeof(float).MakeByRefType(),typeof(bool).MakeByRefType());
        }
        if(!melee)return;
        animator=Bind<Func<Pawn,object>>("AM.AnimRenderer","TryGetAnimator",typeof(Pawn));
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

    // These optional APIs are checked once. No reflective per-frame invocation,
    // state rewrites or extra animation requests, even on a failed bind.
    static T Bind<T>(string owner,string name,params Type[] args) where T:Delegate{
        try{
            var type=AccessTools.TypeByName(owner);
            var m=type==null?null:AccessTools.DeclaredMethod(type,name,args);
            if(m?.IsStatic==true)return (T)m.CreateDelegate(typeof(T));
        }catch(Exception e){Log.Warning($"[RimRealms] {owner}.{name} unavailable. "+e.Message);}
        return null;
    }
    static bool Filter(string owner,string method){
        try{
            var type=AccessTools.TypeByName(owner);
            var m=type==null?null:AccessTools.DeclaredMethod(type,method,new[]{typeof(Pawn)});
            if(m?.IsStatic!=true || m.ReturnType!=typeof(void))return false;
            new Harmony(AppearanceCompatibility.Id).Patch(m,prefix:new HarmonyMethod(typeof(MeleeAppearance),nameof(AllowEquipment)));
            return true;
        }catch(Exception e){
            Log.Warning($"[RimRealms] {owner}.{method} overlay filtering unavailable. "+e.Message);
            return false;
        }
    }
    internal static bool AllowEquipment(Pawn __0)=>AllowHands(true,__0) && !MartialPose.FreeHands(__0);

    // A captured pawn in a duel or execution is posed by AM away from its
    // normal DrawPos. Avoid drawing a second actor or striking its old cell.
    internal static bool Captured(Pawn pawn){
        if(animator==null)return false;
        try{return animator(pawn)!=null;}
        catch(Exception e){
            animator=null;
            Log.Warning("[RimRealms] Animation ownership unavailable. "+e.Message);
            return false;
        }
    }
    // Capture launch style at impact. A transient provider's motion may
    // begin on the next frame or end halfway through a reaction.
    internal static bool HasSwing(Pawn pawn)=>pawn?.RaceProps.Humanlike==true &&
        (squishy || melee && pawn.equipment?.Primary?.def.IsMeleeWeapon==true);

    internal static Vector3 BodyOffset(Pawn pawn){
        if(offset!=null){
            try{
                if(offset(pawn,out var value,out _,out bool active) && active &&
                    value.x*value.x+value.z*value.z<=1.44f)return new Vector3(value.x,0,value.z);
            }catch(Exception e){
                offset=null;
                Log.Warning("[RimRealms] Squishy pose tracking unavailable. "+e.Message);
            }
        }
        return Vector3.zero;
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
