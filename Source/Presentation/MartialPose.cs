using System;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // Presentation only. No changes to facing, equipment, stance, attack or save data.
    internal MartialPose.ActionPose gesture;
}

internal readonly record struct MartialFrame(Vector3 Forward,Vector3 Offset,float Tilt,
    float Lift,bool Empty,float Left,float Right,Rot4 Facing)
{
    internal Vector3? Footing { get; init; }

    // A landed verb can already push the sprite half a cell into its target.
    // Limit combined forward travel only for a planted empty-hand strike.
    // Preserve the provider's lateral motion, recoil, and altitude.
    internal Vector3 Root(Vector3 point){
        point+=Offset;
        if(Footing is {} center){
            float along=Vector3.Dot(point-center,Forward);
            if(along>.18f && along<1.35f)point-=Forward*(along-.18f);
        }
        return point;
    }
}

[StaticConstructorOnStartup]
internal static class MartialPose
{
    internal sealed class ActionPose
    {
        internal Motion Kind;
        internal int Start,Life,Weapon,Priority;
        internal float Reach;
        internal bool Provider;
        internal Vector3 Forward;
        internal Fists Hands;
        internal MartialFrame Frame;
        internal int Sampled=-1;
    }

    static int latest=-1;
    // Saves can rewind the tick counter. Never leave the fast path disabled
    // for an entire colony because a previous game had a later clock.
    static bool InWindow(int now)=>now<=latest && now>=latest-30;
    static readonly bool installed;
    static MartialPose(){
        var h=new Harmony(AppearanceCompatibility.Id);
        try{
            void Hook(string method,string prefix=null,string postfix=null){
                h.Patch(AccessTools.DeclaredMethod(typeof(PawnRenderer),method),
                    prefix:prefix==null?null:new HarmonyMethod(typeof(MartialPose),prefix),
                    postfix:postfix==null?null:new HarmonyMethod(typeof(MartialPose),postfix));
            }
            Hook("DynamicDrawPhaseAt",nameof(Prepare));
            Hook("ParallelGetPreRenderResults",nameof(UseTree));
            Hook("GetDrawParms",nameof(PoseBody));
            Hook("RenderPawnAt",postfix:nameof(Finish));
            h.Patch(AccessTools.DeclaredMethod(typeof(PawnRenderUtility),"DrawEquipmentAiming"),
                prefix:new HarmonyMethod(typeof(MartialPose),nameof(Weapon)){priority=Priority.First+50});
            installed=true;
        }catch(Exception e){Log.Warning("[RimRealms] Keeping default melee poses. "+e.Message);}
    }

    static bool Eligible(Pawn p,OriginComp comp)=>p.Spawned && !p.Downed && !p.Dead &&
        p.GetPosture()==PawnPosture.Standing && !p.Swimming && p.carryTracker?.CarriedThing==null &&
        !comp.CompositePortrait && !comp.ReplacesPawnArt && comp.ShowMotion && !MeleeAppearance.Captured(p);

    internal static void Begin(Motion kind,Pawn actor,Vector3 axis,float distance,int tick){
        if(!installed || actor?.RaceProps.Humanlike!=true ||
            actor.GetComp<OriginComp>() is not OriginComp c || !Eligible(actor,c))return;
        bool hands=kind is Motion.Flurry or Motion.Palm;
        // Native attacks already own their swing. Only add a follow-through at
        // close range. A ranged sneak attack must never lunge toward its target.
        if(kind is Motion.Radiant or Motion.Ambush or Motion.Hammer or Motion.Frenzy or Motion.Palm or Motion.Flurry &&
            distance>2.25f)return;
        int priority=kind switch{
            Motion.Bind or Motion.Turn or Motion.Slip=>4,
            Motion.Flurry or Motion.Palm=>3,
            Motion.Guard or Motion.Thrust or Motion.Fury=>2,_=>1
        };
        if(c.gesture is {} old && tick-old.Start<old.Life && old.Priority>priority)return;
        int life=kind switch{
            Motion.Flurry=>24,Motion.Palm=>20,Motion.Guard or Motion.Fury=>30,
            Motion.Slip=>20,Motion.Bind or Motion.Turn=>22,_=>15
        };
        var primary=actor.equipment?.Primary;
        bool fists=hands || primary==null && kind is Motion.Turn or Motion.Bind or Motion.Guard or Motion.Counter or Motion.Thrust or Motion.Hammer;
        c.gesture=new ActionPose{Kind=kind,Start=tick,Life=life,Priority=priority,
            Forward=axis,Provider=MeleeAppearance.HasSwing(actor),Weapon=primary?.thingIDNumber??-1,Hands=fists?MartialHands.For(actor):default,
            Reach=Mathf.Clamp(distance,.6f,1.42f)};
        latest=InWindow(tick)?Math.Max(latest,tick+life):tick+life;
    }

    static float Pulse(float age,float peak,float duration){
        float f=age<peak?age/peak:(duration-age)/(duration-peak);
        f=Mathf.Clamp01(f);
        return f*f*(3-2*f);
    }
    internal static MartialFrame Sample(ActionPose pose,int age){
        var axis=pose.Forward;
        var side=new Vector3(axis.z,0,-axis.x);
        float turn=axis.x<-.01f?-1:1;
        float left=0,right=0,lift=0,lean=0,sway=0,tilt=0;
        float wave=Pulse(age,5,pose.Life);
        switch(pose.Kind){
            case Motion.Flurry:
                right=Mathf.Max(Pulse(age,4,10),Pulse(age-14,4,10));
                left=Pulse(age-7,4,10);
                lean=.055f*wave+.115f*(left+right);
                sway=.046f*(left-right);
                tilt=12*(right-left);
                break;
            case Motion.Palm:
                right=Pulse(age,6,17);left=.23f*right;
                tilt=14*right;lean=.19f*right;
                break;
            case Motion.Slip:
                lean=-.17f*wave;sway=.14f*turn*wave;tilt=-16*wave;
                break;
            case Motion.Bind:
            case Motion.Turn:
                lift=Pulse(age+2,7,pose.Life+2);
                lean=-.10f*Pulse(age,8,pose.Life);
                sway=(pose.Kind==Motion.Turn?.13f:.045f)*turn*wave;
                tilt=-13*wave;
                left=.72f*lift;right=.43f*lift;
                break;
            case Motion.Guard:
                lift=.7f*wave;tilt=-7*wave;lean=-.065f*wave;
                left=right=.32f*wave;
                break;
            case Motion.Fury:
                tilt=8*wave;lean=.08f*wave;
                break;
            default:
                // Leave the native hit, counter and weapon arc to the game.
                float power=pose.Kind==Motion.Thrust?1.45f:pose.Provider?.34f:.73f;
                lean=.14f*power*wave;tilt=12*power*wave;right=.94f*wave;
                break;
        }
        Rot4 facing=Mathf.Abs(axis.x)>=Mathf.Abs(axis.z)?
            (axis.x<0?Rot4.West:Rot4.East):(axis.z<0?Rot4.South:Rot4.North);
        return new(axis,axis*lean*pose.Reach+side*sway,tilt*turn,lift,pose.Hands.Ready,left,right,facing);
    }

    // Resolve visibility, mod ownership and timing on the main thread. The
    // parallel render tree only reads the resulting frame for this tick.
    static void Prepare(Pawn ___pawn,DrawPhase phase){
        if(phase!=DrawPhase.EnsureInitialized || !InWindow(GenTicks.TicksGame) ||
           ___pawn.GetComp<OriginComp>() is not OriginComp c || c.gesture is not {} g)return;
        int now=GenTicks.TicksGame,age=now-g.Start;
        if(age<0 || age>=g.Life || (___pawn.equipment?.Primary?.thingIDNumber??-1)!=g.Weapon || !Eligible(___pawn,c)){
            c.gesture=null;
            return;
        }
        var sample=Sample(g,age);
        if(g.Kind is Motion.Flurry or Motion.Palm && ___pawn.pather?.Moving!=true)
            sample=sample with{Footing=___pawn.Position.ToVector3Shifted()};
        g.Frame=sample;
        g.Sampled=now;
    }
    internal static bool Read(Pawn pawn,out MartialFrame f){
        f=default;
        int now=GenTicks.TicksGame;
        if(!InWindow(now) || pawn?.GetComp<OriginComp>()?.gesture is not {} g || g.Sampled!=now)return false;
        f=g.Frame;
        return true;
    }
    internal static bool FreeHands(Pawn pawn)=>Read(pawn,out var f) && f.Empty;
    static void UseTree(Pawn ___pawn,ref bool disableCache){
        if(Read(___pawn,out _))disableCache=true;
    }
    static void PoseBody(Pawn ___pawn,ref Vector3 rootLoc,ref float angle,ref Rot4 bodyFacing,PawnRenderFlags flags){
        if((flags&(PawnRenderFlags.Portrait|PawnRenderFlags.Statue|PawnRenderFlags.Cache|PawnRenderFlags.Invisible))!=0 ||
           !Read(___pawn,out var f))return;
        rootLoc=f.Root(rootLoc);
        angle+=f.Tilt;
        bodyFacing=f.Facing;
    }
    static void Finish(Pawn ___pawn,Vector3 drawLoc){
        if(!Read(___pawn,out var f) || !f.Empty)return;
        var g=___pawn.GetComp<OriginComp>().gesture;
        g.Hands.Draw(drawLoc+MeleeAppearance.BodyOffset(___pawn),f);
    }
    // Modify only the actual weapon request, before its hand provider samples
    // the grip. Never equip a prop, move the pawn, or launch an extra verb.
    static bool Weapon(Thing eq,ref Vector3 drawLoc,ref float aimAngle){
        if(!InWindow(GenTicks.TicksGame) || eq.ParentHolder is not Pawn_EquipmentTracker holder ||
            !Read(holder.pawn,out var f) || holder.Primary!=eq)return true;
        if(f.Empty)return false;
        if(f.Lift<=0)return true;
        float sign=f.Forward.x<-.01f?-1:1;
        var target=holder.pawn.DrawPos+f.Offset+f.Forward*.41f;
        target.z+=.02f;
        target.y=drawLoc.y;
        drawLoc=Vector3.Lerp(drawLoc,target,f.Lift);
        float guard=f.Forward.AngleFlat()-sign*(eq.def.IsMeleeWeapon?10:28);
        aimAngle=Mathf.Repeat(aimAngle+Mathf.DeltaAngle(aimAngle,guard)*f.Lift,360);
        return true;
    }
}
