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
                && def.thingClass==typeof(SpellStructure) && !def.holdsRoof &&
                !def.leaveResourcesWhenKilled && (SolidPanel(page.id)?def.passability==Traversability.Impassable:
                def.HasComp(typeof(CompGlower))),"Magic structure · "+page.name);
        }
        check(!StructureAim("light",Caster.Position),"Never displace a pawn with a spell building");
        var map=Caster.Map;
        foreach(string id in new[]{"light","wallStone"}){
            var aim=GenRadial.RadialCellsAround(Caster.Position,StructureRange(id),false).First(c=>StructureAim(id,c));
            var cells=SpellFootprint(id,aim);
            try{
                CastStructure(id,aim,1);
                check(cells.All(c=>c.GetEdifice(map) is SpellStructure magic &&
                    (id=="light"?magic.GetComp<CompGlower>()?.GlowRadius==8:!c.Walkable(map))) &&
                    !StructureAim(id,aim),"Physical footprint · "+id);
                foreach(var c in cells){
                    var piece=(SpellStructure)c.GetEdifice(map);
                    piece.expires=PowerTick;
                    piece.ExpireMagic();
                }
                check(cells.All(c=>c.GetEdifice(map)==null && c.Walkable(map)),"Magic structure expires · "+id);
            }finally{
                foreach(var c in cells)if(c.GetEdifice(map) is SpellStructure piece)piece.Destroy();
            }
        }
    }
}
