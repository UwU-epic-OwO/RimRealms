using System;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using Verse;
using UnityEngine;

namespace RimDND;

// Snapshot the firing weapon, never the shooter's equipment at impact. A weak key
// lets misses and destroyed projectiles disappear without a map component sweep.
[StaticConstructorOnStartup]
internal sealed class GuildWeaponHit
{
    sealed class Shot : IExposable
    {
        internal ThingWithComps weapon;
        internal ThingDef stuff;
        internal string effect;
        internal int level;
        internal bool magic;
        internal float rate;
        // Cosmetic caches only. The first frame after loading starts a fresh trail.
        internal Vector3 previous,direction;
        public void ExposeData(){
            Scribe_References.Look(ref weapon,"weapon");
            Scribe_Defs.Look(ref stuff,"stuff");
            Scribe_Values.Look(ref effect,"effect");
            Scribe_Values.Look(ref level,"level");
            Scribe_Values.Look(ref magic,"magic");
            Scribe_Values.Look(ref rate,"rrRate");
            if(Scribe.mode==LoadSaveMode.PostLoadInit && rate<=0)rate=Rate(weapon);
        }
    }
    static readonly ConditionalWeakTable<Thing,Shot> shots=new();
    internal static float Rate(ThingWithComps weapon)=>
        weapon?.TryGetComp<CompEquippable>()?.PrimaryVerb?.verbProps?.burstShotCount>1 ? .2f : .4f;
    [ThreadStatic] static GuildWeaponHit active;
    GuildWeaponHit previous;
    IDisposable scope;
    Pawn attacker,victim;
    GuildEnchantment gear;
    bool critical;
    float rate;

    static GuildWeaponHit(){
        var h=new Harmony("rimrealms.guild.weapon");
        HarmonyMethod Hook(string name)=>new(typeof(GuildWeaponHit),name);
        h.Patch(AccessTools.DeclaredMethod(typeof(Thing),nameof(Thing.TakeDamage)),prefix:Hook(nameof(Begin)),
            postfix:Hook(nameof(Resolve)),finalizer:Hook(nameof(End)));
        void Flight(Type t){
            if(t==null)return;
            foreach(var m in AccessTools.GetDeclaredMethods(t).Where(m=>m.Name is "Launch" or "RayCast" or "Throw")){
                var args=m.GetParameters();
                if(args.Any(p=>p.Name=="launcher" && p.ParameterType==typeof(Thing)) &&
                   args.Any(p=>p.Name=="equipment" && p.ParameterType==typeof(Thing)))
                    h.Patch(m,prefix:Hook(nameof(Capture)));
            }
            var draw=AccessTools.DeclaredMethod(t,"DrawAt",new[]{typeof(Vector3),typeof(bool)});
            if(draw!=null)h.Patch(draw,postfix:Hook(nameof(DrawShot)));
            var expose=AccessTools.DeclaredMethod(t,"ExposeData");
            if(expose!=null)h.Patch(expose,postfix:Hook(nameof(Save)));
        }
        h.Patch(AccessTools.DeclaredMethod(typeof(PawnRenderUtility),"DrawEquipmentAiming"),
            postfix:Hook(nameof(DrawWeapon)));
        h.Patch(AccessTools.DeclaredMethod(typeof(Bullet),"Impact",new[]{typeof(Thing),typeof(bool)}),
            prefix:Hook(nameof(Land)),postfix:Hook(nameof(Landed)));
        Flight(typeof(Projectile));
        if(!ModsConfig.IsActive("CETeam.CombatExtended"))return;
        Flight(AccessTools.TypeByName("CombatExtended.ProjectileCE"));
        var bullet=AccessTools.TypeByName("CombatExtended.BulletCE");
        var impact=bullet==null?null:AccessTools.DeclaredMethod(bullet,"Impact",new[]{typeof(Thing)});
        if(impact!=null)h.Patch(impact,prefix:Hook(nameof(LandExtended)),postfix:Hook(nameof(Landed)));
    }

    // Only a real impact can kindle a tile. Pawn contacts are handled after
    // resistance in GuildWeapons.Contact. Never ignite through a shield.
    readonly record struct Landing(Map Map,IntVec3 Cell,Thing Launcher);
    static void Land(Bullet __instance,Thing __0,bool __1,out Landing __state)=>
        __state=__1?default:Ground(__instance,__0,__instance.Launcher);
    static void LandExtended(Thing __instance,Thing __0,Thing ___launcher,out Landing __state)=>
        __state=Ground(__instance,__0,___launcher);
    static Landing Ground(Thing shot,Thing hit,Thing source){
        if(hit is Pawn || !shot.Spawned || !shots.TryGetValue(shot,out var data) ||
           data.effect!="FlameTongue" || shot.def.projectile?.explosionRadius>0)return default;
        return new Landing(shot.Map,shot.Position,source);
    }
    static void Landed(Landing __state,bool __runOriginal){
        if(!__runOriginal || __state.Map==null)return;
        GuildWeapons.Scorch(__state.Map,__state.Cell,__state.Launcher);
        __state.Map.GetComponent<SpellBursts>().RuneImpact("FlameTongue",__state.Cell.ToVector3Shifted());
    }

    static void DrawWeapon(Thing eq,Vector3 drawLoc,float aimAngle,bool __runOriginal){
        if(!__runOriginal || eq?.ParentHolder is not Pawn_EquipmentTracker holder ||
           eq.TryGetComp<GuildEnchantment>() is not { } gear || (gear.effect==null && gear.level<=0))return;
        GuildRuneArt.Weapon(holder.pawn,gear,drawLoc,aimAngle);
    }

    // Vanilla adds the parabolic offset inside DrawAt. CE supplies its own
    // drawing location. Read the two vanilla properties once via open delegates.
    static readonly Func<Projectile,float> height=ArcProperty("ArcHeightFactor"),fraction=ArcProperty("DistanceCoveredFractionArc");
    static Func<Projectile,float> ArcProperty(string name)=>
        AccessTools.PropertyGetter(typeof(Projectile),name)?.CreateDelegate(typeof(Func<Projectile,float>)) as Func<Projectile,float>;

    static void DrawShot(Thing __instance,Vector3 __0,bool __runOriginal){
        if(!__runOriginal || !shots.TryGetValue(__instance,out var shot) || (shot.effect==null && shot.level<=0))return;
        var point=__0;
        if(__instance is Projectile p && height!=null && fraction!=null)
            point.z+=height(p)*GenMath.InverseParabola(fraction(p));
        var axis=point-shot.previous;
        axis.y=0;
        if(shot.previous!=default && axis.sqrMagnitude>.0001f)shot.direction=axis.normalized;
        shot.previous=point;
        if(shot.direction.sqrMagnitude>.001f)GuildRuneArt.Trail(__instance,shot.effect,point,shot.direction);
    }

    static void Save(Thing __instance){
        shots.TryGetValue(__instance,out var shot);
        if(shot==null && Scribe.mode!=LoadSaveMode.LoadingVars)return;
        Scribe_Deep.Look(ref shot,"rrGuildShot");
        if(Scribe.mode==LoadSaveMode.LoadingVars && shot!=null)shots.Add(__instance,shot);
    }

    static void Capture(Thing __instance,Thing launcher,Thing equipment){
        if(launcher is not Pawn p || equipment is not ThingWithComps w || !w.def.IsRangedWeapon ||
           __instance is ArcaneBolt || shots.TryGetValue(__instance,out _))return;
        var gear=w.TryGetComp<GuildEnchantment>();
        bool magic=gear?.level>0 || !string.IsNullOrEmpty(gear?.effect) || MagicalDamage.IsMagicWeapon(p,w);
        shots.Add(__instance,new Shot{weapon=w,stuff=w.Stuff,effect=gear?.effect,level=gear?.level??0,
            magic=magic,rate=Rate(w),previous=p.Spawned && (gear?.level>0 || gear?.effect!=null) &&
                p.GetComp<OriginComp>()?.ShowMotion!=false ? p.Position.ToVector3Shifted() : default});
    }

    internal static void RecordCritical(Pawn attacker,Pawn victim){
        if(active!=null && active.attacker==attacker && active.victim==victim)active.critical=true;
    }

    static void Begin(Thing __instance,ref DamageInfo __0,out GuildWeaponHit __state){
        __state=null;
        if(__instance is not Pawn victim || __0.Instigator is not Pawn attacker || attacker==victim ||
           __0.Amount<=0 || __0.Weapon==null || __0.Def.isExplosive || TypedResistance.IsSpellImpact(victim,__0) ||
           __0.Def.armorCategory?.defName is not ("Sharp" or "Blunt"))return;
        GuildEnchantment gear;
        bool magic;
        ThingDef stuff;
        float rate=0;
        if(CombatConversions.GuildShot(victim,attacker,__0) is Thing projectile){
            if(!shots.TryGetValue(projectile,out var shot))return;
            gear=shot.effect==null && shot.level==0?null:new GuildEnchantment{parent=shot.weapon,effect=shot.effect,level=shot.level};
            stuff=shot.stuff;
            magic=shot.magic;
            rate=shot.rate;
        }else{
            var weapon=attacker.equipment?.Primary;
            if(__0.Def.isRanged || weapon?.def!=__0.Weapon || attacker.Map!=victim.Map ||
                !attacker.Position.AdjacentTo8WayOrInside(victim.Position))return;
            gear=weapon.TryGetComp<GuildEnchantment>();
            magic=gear?.level>0 || !string.IsNullOrEmpty(gear?.effect) ||
                weapon.def.defName is "RR_Cinder" or "RR_DawnOath" || MagicalDamage.IsMagicWeapon(attacker,weapon);
            stuff=weapon.Stuff;
        }
        // Even an ordinary, stuffless shot must override buffs gained during flight.
        if(!magic && stuff==null && !__0.Def.isRanged && !__0.Weapon.IsRangedWeapon)return;
        if(gear?.level>0)__0.SetAmount(__0.Amount*(1+.05f*gear.level));
        __state=active=new GuildWeaponHit{attacker=attacker,victim=victim,gear=gear,rate=rate,previous=active,
            scope=MagicalDamage.Impact(victim,attacker,__0.Def,magic,stuff)};
    }

    static void Resolve(GuildWeaponHit __state,DamageInfo __0,DamageWorker.DamageResult __result){
        var x=__state;
        if(x?.gear==null || __result==null || __result.totalDamageDealt<=0 || __result.deflected ||
           x.victim.Dead || !x.victim.Spawned)return;
        // Ember's damage is owned by RelicContact. Pure enhancement has no
        // secondary wound, so its feedback follows the physical hit directly.
        if(x.gear.effect is null or "Ember" or "Warning"){
            if((x.gear.level>0 || x.gear.ember) && x.victim.GetComp<OriginComp>()?.ShowMotion!=false)
                x.victim.Map.GetComponent<SpellBursts>().RuneImpact(x.gear.effect,x.victim.DrawPos);
            return;
        }
        GuildWeapons.Contact(x.attacker,x.victim,__0,x.gear,x.rate,x.critical,__result.totalDamageDealt);
    }
    static void End(GuildWeaponHit __state){
        if(__state==null)return;
        active=__state.previous;
        __state.scope.Dispose();
    }
}
