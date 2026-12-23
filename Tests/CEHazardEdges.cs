using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // Run inside ProbeHazards while the disposable pawn's damage sink is active.
    internal void ProbeCEHazardEdges(Action<bool,string> check){
        if(!ModsConfig.IsActive("CETeam.CombatExtended"))return;
        var victim=Caster;
        if(hazardSubject!=victim)throw new InvalidOperationException("Missing CE damage sink");
        var map=victim.Map;
        var user=map.mapPawns.FreeColonistsSpawned.First(p=>p!=victim && p.Position!=victim.Position);
        var rows=SaveHistory.Current.Rows;
        rows.Clear();
        impacts.Clear();
        var grenade=ThingDef.Named("Proj_GrenadeFrag");
        var blastDef=DefDatabase<ThingDef>.AllDefsListForReading.First(d=>d.thingClass?.FullName=="CombatExtended.ExplosionCE");
        var blast=(Explosion)GenSpawn.Spawn(blastDef,victim.Position,map);
        try{
            // Limit the live pressure wave to the probe cell.
            blast.damType=grenade.projectile.damageDef;
            blast.damAmount=8;
            blast.radius=.5f;
            blast.instigator=user;
            blast.weapon=ThingDef.Named("Weapon_GrenadeFrag");
            blast.projectile=grenade;
            var skip=victim.Position.GetThingList(map).Where(t=>t!=victim).ToList();
            AccessTools.Method(blast.GetType(),"StartExplosionCE").Invoke(blast,new object[]{null,skip});
            AccessTools.Method(blast.GetType(),"Tick").Invoke(blast,null);
            check(impacts.Count==1 && rows.Count==1 && rows[0].effect=="Explosion","Live CE grenade pressure wave rolls once");
        }finally{
            if(!blast.Destroyed)blast.Destroy();
        }

        void Impact(Thing bullet){
            try{
                int before=impacts.Count;
                AccessTools.Method(bullet.GetType(),"Impact",new[]{typeof(Thing)}).Invoke(bullet,new object[]{victim});
                check(impacts.Count>before && rows.Count==1,bullet.def.defName+" hits without an extra blast save");
            }finally{
                if(!bullet.Destroyed)bullet.Destroy();
            }
        }
        var props=grenade.comps.First(c=>c.compClass.FullName=="CombatExtended.CompFragments");
        var fragments=(List<ThingDefCountClass>)AccessTools.Field(props.GetType(),"fragments").GetValue(props);
        var def=fragments.First().thingDef;
        var existing=map.listerThings.ThingsOfDef(def).ToList();
        // CE launches and ticks one real fragment. Keep that first step clear
        // of bystanders, then force the collision so the test needs no frames.
        var routine=(IEnumerator)AccessTools.Method(props.compClass,"FragRoutine").Invoke(null,new object[]{
            user.Position.ToVector3Shifted(),map,1f,user,new ThingDefCountClass(def,1),1f,0f,
            new FloatRange(5,5),new FloatRange(0,0),100f,false});
        try{
            routine.MoveNext();
            Impact(map.listerThings.ThingsOfDef(def).Except(existing).Single());
        }finally{
            (routine as IDisposable)?.Dispose();
            foreach(var stray in map.listerThings.ThingsOfDef(def).Except(existing).ToList())stray.Destroy();
        }
        Impact(ExtendedCombat.ThrowPilum(ThingDef.Named("Bullet_12Gauge_Slug"),user,victim));
    }
}
