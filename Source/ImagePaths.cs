using System.Collections.Generic;
using HarmonyLib;
using Unity.Collections;
using UnityEngine;
using Verse;
using RimWorld.Planet;
using Verse.AI;

namespace RimDND;

// Each path request owns its cost snapshot. Never mutate a shared path grid.
[StaticConstructorOnStartup]
internal sealed class ImagePath : PathRequest.IPathGridCustomizer
{
    static readonly ThingDef Rune=ThingDef.Named("RimRealms_Structure_rune");
    static ImagePath(){
        var h=new Harmony("rimrealms.mirage");
        h.Patch(AccessTools.Method(typeof(Pawn_PathFollower),"GenerateNewPathRequest"),
            postfix:new HarmonyMethod(typeof(ImagePath),nameof(Adjust)));
        h.Patch(AccessTools.Method(typeof(PathRequest),"Dispose"),
            prefix:new HarmonyMethod(typeof(ImagePath),nameof(Release)));
    }
    NativeArray<ushort> grid;
    public NativeArray<ushort> GetOffsetGrid()=>grid;
    static void Release(PathRequest __instance){
        if(__instance.customizer is ImagePath field){
            __instance.customizer=null;
            if(field.grid.IsCreated)field.grid.Dispose();
        }
    }
    static void Adjust(Pawn ___pawn,PathRequest __result){
        if(__result==null || __result.customizer!=null || ___pawn?.Spawned!=true)return;
        var map=___pawn.Map;
        foreach(var t in map.listerThings.ThingsOfDef(Rune)){
            if(t is not SpellStructure {Landscape:true} a || !a.believers.Contains(___pawn.thingIDNumber))continue;
            var field=__result.customizer as ImagePath;
            if(field==null){
                field=new ImagePath{grid=new NativeArray<ushort>(map.cellIndices.NumGridCells,Allocator.Persistent)};
                __result.customizer=field;
            }
            foreach(var c in GenRadial.RadialCellsAround(a.Position,a.ward=="mirageArcane"?8:5,true))
                if(c.InBounds(map))field.grid[map.cellIndices.CellToIndex(c)]=160;
        }
    }
}

public sealed class Apparitions : MapComponent
{
    public Apparitions(Map map):base(map){}
    static ThingDef rune;
    readonly Dictionary<string,Graphic> images=new();
    public override void MapComponentUpdate(){
        if(map!=Find.CurrentMap || WorldRendererUtility.WorldRendered)return;
        rune??=ThingDef.Named("RimRealms_Structure_rune");
        var runes=map.listerThings.ThingsOfDef(rune);
        if(runes.Count==0)return;
        var view=Find.CameraDriver.CurrentViewRect.ExpandedBy(3);
        foreach(var t in runes){
            if(t is not SpellStructure a || !view.Contains(a.Position) || !OriginComp.ImageSpell(a.ward) || a.Landscape ||
                a.Position.Fogged(map) || a.ward=="programmedIllusion" && !a.sprung)continue;
            if(a.guise=="simulacrum"){
                var point=a.DrawPos;
                point.y=AltitudeLayer.MoteOverhead.AltitudeFor();
                SpellPortrait.Draw(a.author,point,a.author?.Rotation??Rot4.South,SpellPortrait.Echo);
                continue;
            }
            if(string.IsNullOrEmpty(a.guise))continue;
            if(!images.TryGetValue(a.guise,out var image)){
                var size=Vector2.one*(a.guise=="dragon"?2.3f:1.55f);
                images[a.guise]=image=GraphicDatabase.Get<Graphic_Multi>("Things/RimRealms/Spirits/"+a.guise,
                    ShaderDatabase.Transparent,size,new Color(.65f,.86f,1f,.75f));
            }
            var pos=a.DrawPos;
            pos.y=AltitudeLayer.MoteOverhead.AltitudeFor();
            image.Draw(pos,Rot4.South,a,0f);
        }
    }
}
