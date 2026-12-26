using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

internal static class GuildCryptChecks
{
    internal static void Verify(Map map,Action<bool,string> check){
        var all=map.listerThings.AllThings;
        check(all.OfType<GuildChest>().Any(c=>c.def.defName=="RR_GuildCache" && c.loot!=null) &&
            all.Any(t=>t.def==ThingDefOf.Silver),"Sealed crate and loose treasure");
        check(all.Count(t=>t.def.defName=="TrapSpike" && t.Faction==Faction.OfAncientsHostile)>=6 &&
            map.GetComponent<GuildAmbush>().Armed,"Hostile traps and concealed sentry");

        // Use a spare chest. The live cache and potential mimic must survive for the save test.
        var cell=map.Center+new IntVec3(2,0,-17);
        var chest=(GuildChest)GenSpawn.Spawn(ThingDef.Named("RR_GuildChest"),cell,map);
        chest.loot="RR_Holding";
        int Count()=>all.Count(t=>t.def.defName=="RR_Holding");
        int before=Count();
        chest.TakeDamage(new DamageInfo(DamageDefOf.Bullet,1000f,10f));
        check(chest.Destroyed && chest.loot==null && Count()==before+1,"Shooting the chest releases its item exactly once");
    }
}
