using System;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal bool Veiled=>Misleading || HasBoon("invisibility") || HasBoon("greaterInvis") ||
        HasBoon("ethereal") || HasBoon("meldStone");
    internal bool Blurred=>HasBoon("blur") || DisplacingForm;
    internal Pawn PortraitSource=>Caster is SummonedPawn {Likeness:{Discarded:false} source} && !ReplacesPawnArt?source:null;
    internal bool CompositePortrait=>Veiled || Blurred || PortraitSource!=null;
}

// Reuse the game's dirty-frame handling and render tree. No proxy pawn,
// equipment copies or private render textures survive a change of appearance.
[StaticConstructorOnStartup]
internal static class SpellPortrait
{
    internal static readonly Color Echo=new(.61f,.88f,1f,.62f);
    static readonly Color Ice=new(.66f,.94f,1f,.9f),Veil=new(.72f,.95f,1f,.23f),
        Fringe=new(.62f,.78f,1f,.24f),Soft=new(1f,1f,1f,.72f);
    static readonly Func<PawnRenderer,PawnTextureAtlasFrameSet,Rot4,PawnDrawMode,Mesh> Frame=
        AccessTools.MethodDelegate<Func<PawnRenderer,PawnTextureAtlasFrameSet,Rot4,PawnDrawMode,Mesh>>(
            AccessTools.Method(typeof(PawnRenderer),"GetBlitMeshUpdatedFrame"));
    static readonly System.Reflection.FieldInfo Results=AccessTools.Field(typeof(PawnRenderer),"results");
    static SpellPortrait(){
        new Harmony("rimrealms.likeness").Patch(AccessTools.Method(typeof(PawnRenderer),"RenderPawnAt"),
            prefix:new HarmonyMethod(typeof(SpellPortrait),nameof(DrawEffect)));
    }

    internal static bool Draw(Pawn source,Vector3 pos,Rot4 facing,Color tint,float scale=1f,float angle=0f){
        if(source==null || source.Discarded || source.Drawer?.renderer is not PawnRenderer renderer ||
            !GlobalTextureAtlasManager.TryGetPawnFrameSet(source,out var frames,out _))return false;
        renderer.EnsureGraphicsInitialized();
        var mesh=Frame(renderer,frames,facing,PawnDrawMode.BodyAndHead);
        var mat=MaterialPool.MatFrom(new MaterialRequest(frames.atlas,ShaderDatabase.Transparent){color=tint});
        GenDraw.DrawMeshNowOrLater(mesh,Matrix4x4.TRS(pos,Quaternion.AngleAxis(angle,Vector3.up),Vector3.one*scale),mat,false,null);
        return true;
    }
    static bool DrawEffect(PawnRenderer __instance,Pawn ___pawn,Vector3 drawLoc,Rot4? rotOverride){
        Pawn p=___pawn;
        if(!p.Spawned || p.Dead || p.Map!=Find.CurrentMap || p.GetComp<OriginComp>() is not OriginComp comp)return true;
        var original=comp.PortraitSource;
        bool hidden=comp.Veiled,blur=!hidden && comp.Blurred;
        if(original==null && !hidden && !blur ||
            p.Position.Fogged(p.Map) || p.IsPsychologicallyInvisible())return true;
        var model=original??p;
        bool standing=p.GetPosture()==PawnPosture.Standing;
        var rot=rotOverride??(standing?p.Rotation:__instance.LayingFacing());
        float angle=standing?0:__instance.BodyAngle(PawnRenderFlags.None);
        if(!Draw(model,drawLoc,rot,hidden?Veil:blur?Soft:Ice,1,angle))return true;
        if(blur){
            float phase=(GenTicks.TicksGame%360)*Mathf.PI/18;
            var drift=new Vector3(.155f+.065f*Mathf.Sin(phase),.001f,.05f*Mathf.Cos(phase));
            Draw(model,drawLoc+drift,rot,Fringe,1,angle);
            Draw(model,drawLoc-drift,rot,Fringe,1,angle);
        }
        // The normal draw phase consumes the pre-rendered frame and clears it.
        Results.SetValue(__instance,null);
        p.stances?.StanceTrackerDraw();
        p.pather?.PatherDraw();
        p.roping?.RopingDraw();
        return false;
    }
}
