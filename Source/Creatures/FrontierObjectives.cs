using System.Linq;
using Verse;

namespace RimDND;

internal sealed partial class FrontierRun
{
    // Keep the marked leader in the authored room. Overflow goes to the existing
    // side rooms, never the prison, entrance, trap or another defender's cell.
    IntVec3 GuardCell(Map map,int i){
        var anchor=i==0?job==GuildJob.Mine?At(map,14,14):At(map,0,13):
            (i%5) switch{1=>At(map,0,1),2=>At(map,-3,13),3=>At(map,3,13),
                4=>At(map,-14,0),_=>At(map,14,0)};
        return GenRadial.RadialCellsAround(anchor,8,true).First(c=>c.InBounds(map) && c.Standable(map) &&
            c.GetFirstPawn(map)==null && c.GetEdifice(map)==null && !c.GetThingList(map).Any(t=>t is Building));
    }
}
