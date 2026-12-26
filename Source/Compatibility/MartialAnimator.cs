using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace RimDND;

// Melee Animation owns a separate mesh hierarchy for both the weapon and
// its grips. Only StartAnim creates the idle/movement layer. Its attacks,
// duels and executions use other entry points and retain full ownership.
[StaticConstructorOnStartup]
internal static class MartialAnimator
{
    static readonly ConditionalWeakTable<object,Pawn> idle=new();
    internal static bool Ready {get;private set;}

    static MartialAnimator(){
        if(!ModsConfig.IsActive(MeleeAppearance.Package))return;
        try{
            var comp=AccessTools.TypeByName("AM.Idle.IdleControllerComp");
            var renderer=AccessTools.TypeByName("AM.AnimRenderer");
            var start=comp==null?null:AccessTools.DeclaredMethod(comp,"StartAnim");
            var draw=renderer==null?null:AccessTools.DeclaredMethod(renderer,"Draw");
            if(start is not {IsStatic:false} || start.ReturnType!=typeof(void) ||
                !typeof(ThingComp).IsAssignableFrom(comp) || draw is not {IsStatic:false} ||
                draw.ReturnType!=typeof(void) || draw.GetParameters().Length!=5 ||
                draw.GetParameters()[3].ParameterType!=typeof(bool) ||
                AccessTools.DeclaredField(comp,"currentAnimation")?.FieldType!=renderer ||
                AccessTools.DeclaredField(renderer,"RootTransform")?.FieldType!=typeof(Matrix4x4) ||
                AccessTools.DeclaredField(renderer,"MirrorHorizontal")?.FieldType!=typeof(bool))
                throw new MissingMemberException("Idle renderer signature changed.");
            var h=new Harmony(AppearanceCompatibility.Id);
            h.Patch(start,postfix:new HarmonyMethod(typeof(MartialAnimator),nameof(Track)));
            h.Patch(draw,prefix:new HarmonyMethod(typeof(MartialAnimator),nameof(Pose)),
                finalizer:new HarmonyMethod(typeof(MartialAnimator),nameof(Restore)));
            Ready=true;
        }catch(Exception e){
            Log.Warning("[RimRealms] Melee Animation guard poses unavailable. "+e.Message);
        }
    }

    static void Track(ThingComp __instance,object ___currentAnimation){
        if(___currentAnimation!=null && __instance.parent is Pawn pawn)
            idle.AddOrUpdate(___currentAnimation,pawn);
    }

    static void Pose(object __instance,ref bool __3,bool ___MirrorHorizontal,
        ref Matrix4x4 ___RootTransform,out Matrix4x4? __state){
        __state=null;
        if(__3 || !idle.TryGetValue(__instance,out var pawn) || !MartialPose.Read(pawn,out var f))return;
        // Cull the idle equipment only. AM still advances its animation clock.
        if(f.Empty){__3=true;return;}
        var root=___RootTransform;
        var pos=root.MultiplyPoint3x4(Vector3.zero);
        bool inherited=(pos-pawn.DrawPos).MagnitudeHorizontalSquared()>.00001f;
        if(inherited && f.Lift<=0)return;
        var advance=f.Forward*(.17f*f.Lift)+(inherited?Vector3.zero:f.Offset);
        float turn=(___MirrorHorizontal?36f:-36f)*f.Lift+(inherited?0f:f.Tilt);
        __state=root;
        ___RootTransform=Matrix4x4.TRS(pos+advance,Quaternion.AngleAxis(turn,Vector3.up),Vector3.one)
            *Matrix4x4.Translate(-pos)*root;
    }

    static void Restore(ref Matrix4x4 ___RootTransform,Matrix4x4? __state){
        if(__state.HasValue)___RootTransform=__state.Value;
    }
}
