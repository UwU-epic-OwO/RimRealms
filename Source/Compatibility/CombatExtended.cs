using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

// CE's Verb_LaunchProjectileCE and ProjectileCE do not inherit the vanilla
// projectile classes. Keep CE optional and let its own launch utility own flight.
internal static class ExtendedCombat
{
    const BindingFlags Members=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static readonly Type Gun,Missile,Strike,Round;
    static readonly PropertyInfo Sharp,Blunt;
    static readonly FieldInfo SharpRound,BluntRound;
    internal static bool TryPenetration(object source,out float sharp,out float blunt){
        sharp=blunt=0;
        if(Strike?.IsInstanceOfType(source)==true && Sharp?.GetValue(source) is float s && Blunt?.GetValue(source) is float b){
            sharp=s;blunt=b;return true;
        }
        if(Round?.IsInstanceOfType(source)==true && SharpRound?.GetValue(source) is float rs && BluntRound?.GetValue(source) is float rb){
            sharp=rs;blunt=rb;return true;
        }
        return false;
    }
    static readonly PropertyInfo Magazine,Empty,Projectile,Gravity;
    static readonly MethodInfo Launch,Angle;
    static ExtendedCombat(){
        if(!ModsConfig.IsActive("CETeam.CombatExtended"))return;
        Gun=AccessTools.TypeByName("CombatExtended.Verb_LaunchProjectileCE");
        Missile=AccessTools.TypeByName("CombatExtended.ProjectileCE");
        Magazine=Gun?.GetProperty("CompAmmo",Members);
        Empty=Magazine?.PropertyType.GetProperty("EmptyMagazine",Members);
        Projectile=Gun?.GetProperty("Projectile",Members);
        Strike=AccessTools.TypeByName("CombatExtended.Verb_MeleeAttackCE");
        Sharp=Strike?.GetProperty("ArmorPenetrationSharp",Members);
        Blunt=Strike?.GetProperty("ArmorPenetrationBlunt",Members);
        Round=AccessTools.TypeByName("CombatExtended.ProjectilePropertiesCE");
        SharpRound=Round?.GetField("armorPenetrationSharp",Members);
        BluntRound=Round?.GetField("armorPenetrationBlunt",Members);
        Gravity=Round?.GetProperty("Gravity",Members);
        var utility=AccessTools.TypeByName("CombatExtended.CE_Utility");
        Launch=utility?.GetMethod("LaunchProjectileCE",new[]{typeof(ThingDef),typeof(Vector2),typeof(LocalTargetInfo),
            typeof(Thing),typeof(float),typeof(float),typeof(float),typeof(float)});
        Angle=utility?.GetMethod("GetShotAngle",new[]{typeof(float),typeof(float),typeof(float),typeof(bool),typeof(float)});
    }

    internal static bool Enabled=>Gun!=null;
    internal static bool FiresProjectile(Verb v)=>v is Verb_LaunchProjectile || Gun?.IsInstanceOfType(v)==true;
    internal static bool Loaded(Verb v)=>Gun?.IsInstanceOfType(v)!=true ||
        Magazine?.GetValue(v) is not object ammo || Empty?.GetValue(ammo) is not true;
    internal static ThingDef Ammunition(Verb v)=>Gun?.IsInstanceOfType(v)==true?
        Projectile?.GetValue(v) as ThingDef:v.verbProps.defaultProjectile;

    internal static Thing ThrowPilum(ThingDef def,Pawn caster,Pawn target){
        if(def?.thingClass==null)return null;
        if(typeof(Verse.Projectile).IsAssignableFrom(def.thingClass)){
            var bolt=(Verse.Projectile)GenSpawn.Spawn(def,caster.Position,caster.Map);
            bolt.Launch(caster,target,target,ProjectileHitFlags.All,false,null);
            GuildWeaponHit.CapturePilum(bolt,caster);
            return bolt;
        }
        // Check the entire CE contract before spawning anything or spending a die.
        if(Missile?.IsAssignableFrom(def.thingClass)!=true || Launch==null || Angle==null ||
            Gravity?.DeclaringType?.IsInstanceOfType(def.projectile)!=true)return null;
        var origin=caster.Position.ToVector3Shifted();
        var delta=target.Position.ToVector3Shifted()-origin;
        float speed=def.projectile.speed,gravity=Convert.ToSingle(Gravity.GetValue(def.projectile));
        float rotation=(Mathf.Atan2(delta.z,delta.x)*Mathf.Rad2Deg-90f)%360f;
        const float height=.8f;
        float angle=(float)Angle.Invoke(null,new object[]{speed,delta.magnitude,0f,false,gravity});
        if(!float.IsFinite(angle))return null;
        var missile=Launch.Invoke(null,new object[]{def,new Vector2(origin.x,origin.z),(LocalTargetInfo)target,
            caster,angle,rotation,height,speed}) as Thing;
        GuildWeaponHit.CapturePilum(missile,caster);
        return missile;
    }
}
