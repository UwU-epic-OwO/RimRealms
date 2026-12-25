using System.Collections.Generic;
using Verse;

namespace RimDND;

// Definitions are shared. A resolved area belongs to one preview or impact and
// records cover before any fires, injuries or destroyed structures change the map.
internal sealed record AreaRule(string Id,int Radius,bool WalkableVictims,BattleCue Charge,BattleCue Impact,int Lifetime)
{
    internal static readonly AreaRule FireStorm=new("fireStorm",7,false,BattleCue.Gale,BattleCue.FireStorm,104);
    internal static readonly AreaRule FlameStrike=new("strike",4,true,BattleCue.Descent,BattleCue.FlameStrike,68);
    internal static readonly AreaRule Sunburst=new("sun",8,true,BattleCue.Dawn,BattleCue.Sunburst,85);
    internal static AreaRule For(string id)=>id switch{
        "fireStorm"=>FireStorm,"strike"=>FlameStrike,"sun"=>Sunburst,_=>null
    };
    internal SpellArea Resolve(Map map,IntVec3 center)=>new(this,map,center);
}

internal sealed class SpellArea
{
    internal readonly AreaRule Rule;
    internal readonly IntVec3 Center;
    internal readonly List<IntVec3> Terrain;
    internal readonly List<IntVec3> Cells;
    readonly HashSet<IntVec3> reached;
    internal bool Contains(IntVec3 cell)=>reached.Contains(cell);

    internal SpellArea(AreaRule rule,Map map,IntVec3 center){
        Rule=rule;
        Center=center;
        int count=GenRadial.NumCellsInRadius(rule.Radius);
        Terrain=new(count);
        Cells=rule.WalkableVictims?new(count):Terrain;
        for(int i=0;i<count;i++){
            var cell=center+GenRadial.RadialPattern[i];
            if(!OriginComp.AreaReaches(center,cell,map))continue;
            Terrain.Add(cell);
            if(rule.WalkableVictims && cell.Walkable(map))Cells.Add(cell);
        }
        reached=new(Cells);
    }

    internal void Impact(Map map,Pawn caster){
        SpellIgnition.IgniteArea(Rule.Id,Terrain,map,caster);
        CombatFeedback.Play(Rule.Impact,Center.ToVector3Shifted(),map);
        if(map==Find.CurrentMap && !Center.Fogged(map))map.GetComponent<SpellBursts>().ShowArea(this);
    }
}
