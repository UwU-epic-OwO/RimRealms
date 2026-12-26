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
    internal static readonly AreaRule MeteorSwarm=new("meteorSwarm",3,false,BattleCue.Infall,BattleCue.Bombardment,105);
    internal static AreaRule For(string id)=>id switch{
        "fireStorm"=>FireStorm,"strike"=>FlameStrike,"sun"=>Sunburst,"meteorSwarm"=>MeteorSwarm,_=>null
    };
    internal SpellArea Resolve(Map map,IntVec3 center)=>new(this,map,center);
}

internal sealed class SpellArea
{
    internal readonly AreaRule Rule;
    internal readonly IntVec3 Center;
    internal readonly List<IntVec3> Terrain;
    internal readonly List<IntVec3> Cells;
    HashSet<IntVec3> reached;
    internal bool Contains(IntVec3 cell)=> (reached??=new(Cells)).Contains(cell);

    internal SpellArea(AreaRule rule,Map map,IntVec3 center){
        Rule=rule;
        Center=center;
        Terrain=SpellGeometry.Disc(map,center,rule.Radius);
        Cells=Terrain;
        if(rule.WalkableVictims){
            Cells=new(Terrain.Count);
            foreach(var cell in Terrain)if(cell.Walkable(map))Cells.Add(cell);
        }
    }

    internal void Impact(Map map,Pawn caster,bool audible=true){
        SpellIgnition.IgniteArea(Rule.Id,Terrain,map,caster);
        if(audible)CombatFeedback.Play(Rule.Impact,Center.ToVector3Shifted(),map);
        if(map==Find.CurrentMap && !Center.Fogged(map))map.GetComponent<SpellBursts>().ShowArea(this);
    }
}
