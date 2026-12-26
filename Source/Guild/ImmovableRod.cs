using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed class ImmovableRod : Building
{
    // Same cardinal roof connectivity and support radius as RoofCollapseUtility,
    // ignoring this single anchor without mutating the live edifice grid.
    bool Supported(IntVec3 root){
        bool found=false;
        Map.floodFiller.FloodFill(root,c=>c.Roofed(Map) && c.InHorDistOf(root,RoofCollapseUtility.RoofMaxSupportDistance),c=>{
            foreach(var delta in GenAdj.CardinalDirectionsAndInside){
                var at=c+delta;
                if(!at.InBounds(Map) || !at.InHorDistOf(root,RoofCollapseUtility.RoofMaxSupportDistance))continue;
                var b=at.GetEdifice(Map);
                if(b!=null && b!=this && b.def.holdsRoof){found=true;break;}
            }
            return found;
        });
        return found;
    }
    internal List<IntVec3> Risk()=>GenRadial.RadialCellsAround(Position,RoofCollapseUtility.RoofMaxSupportDistance,true)
        .Where(c=>c.InBounds(Map) && c.GetRoof(Map)?.canCollapse==true && !Supported(c)).ToList();
    List<IntVec3> preview;
    int previewTick;
    internal void Preview(){
        if(preview==null || GuildLedger.Now>=previewTick){
            preview=Risk();
            previewTick=GuildLedger.Now+15;
        }
        if(preview.Count>0)GenDraw.DrawFieldEdges(preview,UnityEngine.Color.red);
    }
    public override void DrawExtraSelectionOverlays(){
        base.DrawExtraSelectionOverlays();
        Preview();
    }
    internal void Confirm(System.Action action){
        var risk=Risk();
        var allies=Map.mapPawns.AllPawnsSpawned.Where(p=>!p.HostileTo(Faction.OfPlayer) && risk.Contains(p.Position)).ToList();
        if(allies.Count==0){action();return;}
        Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("RR_RodDanger".Translate(
            string.Join(", ",allies.Select(p=>p.LabelShortCap.ToString()))),()=>{if(Spawned)action();},true));
    }
    internal void Release(){
        if(!Spawned)return;
        var map=Map;
        var cell=Position;
        // A collapsed mountain destroys the inner thing of a minified building
        // before vanilla reads its label for the collapse letter. Pack clear of it.
        var falling=Risk();
        DeSpawn();
        var packed=this.MakeMinified();
        bool Safe(IntVec3 c)=>!falling.Contains(c) && !map.roofCollapseBuffer.IsMarkedToCollapse(c);
        if(!GenPlace.TryPlaceThing(packed,cell,map,ThingPlaceMode.Near,null,Safe))packed.Destroy();
    }
}
