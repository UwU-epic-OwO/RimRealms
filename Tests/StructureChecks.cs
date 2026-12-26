using System;
using System.Linq;
using Verse;
using RimWorld;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeStructures(Action<bool,string> check){
        foreach(var page in StructurePages){
            var def=StructureDef(page.id);
            int i=DivineIndex(page.id);
            check(i>=0 && GroundSpell(page.id) && StructureSpell(page.id) &&
                StructureClasses(page.id).Split(' ').All(c=>SpellLists.Required(Enum.Parse<PathClass>(c),"",i)>0)
                && def.thingClass==(page.id=="tinyHut"?typeof(TinyHut):typeof(SpellStructure)) && !def.holdsRoof &&
                !def.leaveResourcesWhenKilled && (page.id=="tinyHut" ?
                def.IsBed && !def.useHitPoints && def.passability==Traversability.Standable :
                SolidPanel(page.id)?def.passability==Traversability.Impassable:
                def.HasComp(typeof(CompGlower))),"Magic structure · "+page.name);
        }
        check(!StructureAim("light",Caster.Position),"Never displace a pawn with a spell building");
        var map=Caster.Map;
        foreach(string id in new[]{"light","dancingLights","wallStone"}){
            var aim=GenRadial.RadialCellsAround(Caster.Position,StructureRange(id),false).First(c=>StructureAim(id,c));
            var cells=SpellFootprint(id,aim);
            var def=StructureDef(id);
            SpellStructure Piece(IntVec3 c)=>c.GetThingList(map).OfType<SpellStructure>().FirstOrDefault(t=>t.def==def);
            try{
                CastStructure(id,aim,1);
                // Light anchors appear on the thing grid, never in the edifice grid.
                check(cells.Count==(id=="light"?1:id=="dancingLights"?4:5) && cells.All(c=>Piece(c) is SpellStructure magic &&
                    (SolidPanel(id)?c.GetEdifice(map)==magic && !c.Walkable(map):
                    c.GetEdifice(map)==null && c.Walkable(map) && magic.GetComp<CompGlower>()?.GlowRadius==(id=="light"?8:6))) &&
                    !StructureAim(id,aim),"Physical footprint · "+id);
                foreach(var c in cells){
                    var piece=Piece(c);
                    piece.expires=PowerTick;
                    piece.ExpireMagic();
                }
                check(cells.All(c=>Piece(c)==null && c.GetEdifice(map)==null && c.Walkable(map)),"Magic structure expires · "+id);
            }finally{
                foreach(var c in cells)Piece(c)?.Destroy();
            }
        }
    }
}
