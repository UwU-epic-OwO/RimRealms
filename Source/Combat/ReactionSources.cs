using System.Collections.Generic;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

// A volley can deliver dozens of hits in one tick. Share only a shortlist of
// eligible classes, never a visibility result, reaction cost or damage value.
// Preserve FreeColonistsSpawned iteration order for simultaneous volunteers.
public sealed class ReactionSources : MapComponent
{
    internal readonly List<OriginComp> Divine=new(),Psi=new(),Words=new();
    int tick=-1,freeCount,playerCount;
    internal bool HasProjector;
    public ReactionSources(Map map):base(map){}
    internal void Dirty()=>tick=-1;
    internal static ReactionSources For(Map map){
        var index=map.GetComponent<ReactionSources>();
        var free=map.mapPawns.FreeColonistsSpawned;
        var player=map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
        int now=GenTicks.TicksGame;
        if(index.tick==now && index.freeCount==free.Count && index.playerCount==player.Count)return index;
        index.tick=now;
        index.freeCount=free.Count;
        index.playerCount=player.Count;
        index.Divine.Clear();
        index.Psi.Clear();
        index.Words.Clear();
        index.HasProjector=false;
        foreach(var p in free){
            if(p.GetComp<OriginComp>() is not {HasClassLevels:true} c)continue;
            var build=c.Build;
            bool Has(C path,int level,string sub)=>build.Rank(path)>=level && build.Subclass(path)==sub;
            if(Has(C.Cleric,3,"Light") || Has(C.Paladin,15,"Oath of Glory"))index.Divine.Add(c);
            if(Has(C.Fighter,3,"Psi Warrior"))index.Psi.Add(c);
            if(Has(C.Bard,3,"Lore"))index.Words.Add(c);
            if(Has(C.Wizard,6,"Abjuration"))index.HasProjector=true;
        }
        // Projected Ward also works for player pawns outside the free roster.
        if(!index.HasProjector && free.Count!=player.Count){
            foreach(var p in player){
                if(p.IsFreeColonist || p.GetComp<OriginComp>() is not {Wizard:>=6} c ||
                    c.Build.Subclass(C.Wizard)!="Abjuration")continue;
                index.HasProjector=true;
                break;
            }
        }
        return index;
    }
}
