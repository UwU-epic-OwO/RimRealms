using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

// Mirrors RimWorld's flame explosion and fire-spew handling. Every affected cell gets
// its own flammability roll; fire is never forced onto a nonflammable centre cell.
internal static class SpellIgnition
{
    internal static void IgniteArea(string id,IEnumerable<IntVec3> cells,Map map,Thing instigator){
        float factor=SpellBalance.IgnitionChance(id);
        if(factor<=0 || map==null || cells==null)return;
        var seen=new HashSet<IntVec3>();
        foreach(var cell in cells){
            if(!seen.Add(cell) || !cell.InBounds(map) || cell.Fogged(map) || cell.ContainsStaticFire(map))continue;
            float chance=FireUtility.ChanceToStartFireIn(cell,map)*factor;
            if(chance>0 && Rand.Chance(Mathf.Clamp01(chance)))
                FireUtility.TryStartFireIn(cell,map,Rand.Range(.15f,.85f),instigator);
        }
    }
}
