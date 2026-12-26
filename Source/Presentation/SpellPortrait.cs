using System;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal bool Veiled=>Misleading || boons!=null && (HasBoon("invisibility") || HasBoon("greaterInvis") ||
        HasBoon("ethereal") || HasBoon("meldStone"));
    internal bool Blurred=>boons!=null && HasBoon("blur") || HasForm && DisplacingForm;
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
        if(!TryFrame(source,facing,tint,out var mesh,out var mat))return false;
        Blit(mesh,mat,pos,Quaternion.AngleAxis(angle,Vector3.up),Vector3.one*scale);
        return true;
    }
    static void Blit(Mesh mesh,Material mat,Vector3 pos,Quaternion rotation,Vector3 scale)=>
        GenDraw.DrawMeshNowOrLater(mesh,Matrix4x4.TRS(pos,rotation,scale),mat,false,null);
    static bool TryFrame(Pawn source,Rot4 facing,Color tint,out Mesh mesh,out Material mat){
        mesh=null;
        mat=null;
        if(source==null || source.Discarded || source.Drawer?.renderer is not PawnRenderer renderer ||
            !GlobalTextureAtlasManager.TryGetPawnFrameSet(source,out var frames,out _))return false;
        renderer.EnsureGraphicsInitialized();
        mesh=Frame(renderer,frames,facing,PawnDrawMode.BodyAndHead);
        mat=MaterialPool.MatFrom(new MaterialRequest(frames.atlas,ShaderDatabase.Transparent){color=tint});
        return true;
    }
    static bool DrawEffect(PawnRenderer __instance,Pawn ___pawn,Vector3 drawLoc,Rot4? rotOverride){
        Pawn p=___pawn;
        if(!p.Spawned || p.Dead || p.Map!=Find.CurrentMap || p.GetComp<OriginComp>() is not OriginComp comp)return true;
        if(TinyHut.Sheltered(p)){
            Results.SetValue(__instance,null);
            return false;
        }
        var original=comp.PortraitSource;
        bool hidden=comp.Veiled,blur=!hidden && comp.Blurred;
        if(original==null && !hidden && !blur ||
            p.Position.Fogged(p.Map) || p.IsPsychologicallyInvisible())return true;
        var model=original??p;
        bool standing=p.GetPosture()==PawnPosture.Standing;
        var rot=rotOverride??(standing?p.Rotation:__instance.LayingFacing());
        float angle=standing?0:__instance.BodyAngle(PawnRenderFlags.None);
        if(!TryFrame(model,rot,hidden?Veil:blur?Soft:Ice,out var mesh,out var material))return true;
        var rotation=Quaternion.AngleAxis(angle,Vector3.up);
        Blit(mesh,material,drawLoc,rotation,Vector3.one);
        if(blur){
            float phase=(GenTicks.TicksGame%360)*Mathf.PI/18;
            var drift=new Vector3(.155f+.065f*Mathf.Sin(phase),.001f,.05f*Mathf.Cos(phase));
            var fringe=MaterialPool.MatFrom(new MaterialRequest(material.mainTexture,ShaderDatabase.Transparent){color=Fringe});
            Blit(mesh,fringe,drawLoc+drift,rotation,Vector3.one);
            Blit(mesh,fringe,drawLoc-drift,rotation,Vector3.one);
        }
        // The normal draw phase consumes the pre-rendered frame and clears it.
        Results.SetValue(__instance,null);
        p.stances?.StanceTrackerDraw();
        p.pather?.PatherDraw();
        p.roping?.RopingDraw();
        return false;
    }
}
