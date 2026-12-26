using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using Verse;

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
        internal float scale=1;
        public void ExposeData(){
            Scribe_References.Look(ref weapon,"weapon");
            Scribe_Defs.Look(ref stuff,"stuff");
            Scribe_Values.Look(ref effect,"effect");
            Scribe_Values.Look(ref level,"level");
            Scribe_Values.Look(ref magic,"magic");
            Scribe_Values.Look(ref scale,"scale",1f);
        }
    }
    static readonly ConditionalWeakTable<Thing,Shot> shots=new();
    static readonly FieldInfo pellets;
    [ThreadStatic] static GuildWeaponHit active;
    GuildWeaponHit previous;
    IDisposable scope;
    Pawn attacker,victim;
    GuildEnchantment gear;
    bool critical;
    float scale;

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
            var expose=AccessTools.DeclaredMethod(t,"ExposeData");
            if(expose!=null)h.Patch(expose,postfix:Hook(nameof(Save)));
        }
        Flight(typeof(Projectile));
        if(!ModsConfig.IsActive("CETeam.CombatExtended"))return;
        var props=AccessTools.TypeByName("CombatExtended.ProjectilePropertiesCE");
        pellets=props?.GetField("pelletCount");
        Flight(AccessTools.TypeByName("CombatExtended.ProjectileCE"));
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
        int burst=w.TryGetComp<CompEquippable>()?.PrimaryVerb?.verbProps?.burstShotCount??1;
        var props=__instance.def.projectile;
        int count=pellets?.DeclaringType.IsInstanceOfType(props)==true && pellets.GetValue(props) is int n?n:1;
        shots.Add(__instance,new Shot{weapon=w,stuff=w.Stuff,effect=gear?.effect,level=gear?.level??0,
            magic=magic,scale=1f/(Math.Max(1,burst)*Math.Max(1,count))});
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
        float scale=1f;
        if(CombatConversions.GuildShot(victim,attacker,__0) is Thing projectile){
            if(!shots.TryGetValue(projectile,out var shot))return;
            gear=shot.effect==null && shot.level==0?null:new GuildEnchantment{parent=shot.weapon,effect=shot.effect,level=shot.level};
            stuff=shot.stuff;
            magic=shot.magic;
            scale=shot.scale;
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
        __state=active=new GuildWeaponHit{attacker=attacker,victim=victim,gear=gear,scale=scale,previous=active,
            scope=MagicalDamage.Impact(victim,attacker,__0.Def,magic,stuff)};
    }

    static void Resolve(GuildWeaponHit __state,DamageInfo __0,DamageWorker.DamageResult __result){
        var x=__state;
        if(x==null || string.IsNullOrEmpty(x.gear?.effect) || x.gear.effect=="Ember" ||
           __result==null || __result.totalDamageDealt<=0 || __result.deflected ||
           x.victim.Dead || !x.victim.Spawned)return;
        GuildWeapons.Contact(x.attacker,x.victim,__0,x.gear,x.scale,x.critical);
    }
    static void End(GuildWeaponHit __state){
        if(__state==null)return;
        active=__state.previous;
        __state.scope.Dispose();
    }
}
