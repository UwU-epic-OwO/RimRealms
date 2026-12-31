using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

public enum CombatScope { Off, Classes, All }

public sealed partial class OriginComp
{
    bool Applies(CombatScope scope)=>scope!=CombatScope.Off && RimDndMod.Enabled(Caster) &&
        (scope==CombatScope.All || Active) && Caster.RaceProps.IsFlesh;
    internal const int EvasionCap=60;
    // Choose one unarmored discipline. Dexterity is always counted by the ordinary dodge rules.
    internal PathClass? UnarmoredPath {
        get {
            if(!Active || LostTraining || (BarbarianRank==0 && build.Rank(PathClass.Monk)==0) || TorsoArmor)return null;
            bool monk=build.Rank(PathClass.Monk)>0;
            if(BarbarianRank==0)return monk?PathClass.Monk:null;
            return monk && SaveMod(Ability.WIS)>SaveMod(Ability.CON)?PathClass.Monk:PathClass.Barbarian;
        }
    }
    int MonkDodge=>UnarmoredPath==PathClass.Monk?Math.Max(0,SaveMod(Ability.WIS))+2:0;
    internal int AgileDefense=>AgilitySources(null);
    internal int AgilitySources(StatNotes notes){
        if(!Active || LostTraining)return 0;
        int speed=Hasted||Surging?5:0,song=Singing?Math.Max(1,SaveMod(Ability.INT)):0,monk=MonkDodge;
        notes?.Offset(Hasted?"Haste":"Action Surge",speed);
        notes?.Offset("Bladesong",song);
        notes?.Offset("Unarmored Defense",monk);
        return speed+song+monk;
    }
    internal bool UsesEvasion=>Applies(RimDndMod.Settings.evasion);
    internal static int DexDodge(int score,int baseline)=> (int)Math.Round(5*Math.Max(0,Effects.Mod(score)-Effects.Mod(baseline))*AdventureRules.Now.dodge/100d);
    internal int MagicAvoidance=>(HasBoon("blur") || DisplacingForm?25:0)+(HasBoon("foresight")?35:0);
    internal int RangedDodge(int dex,int baseline)=>Math.Min(EvasionCap,
        DexDodge(dex,baseline)+2*AgileDefense+MagicAvoidance);
    internal int ShotEvasion=>UsesEvasion && Read() is Block data?
        RangedDodge(data.Scores[(int)Ability.DEX],data.Baseline[(int)Ability.DEX]):MagicAvoidance;
    internal static int AimCounter(int skill)=>Math.Clamp(skill-10,0,10);
    internal bool AvoidProjectile(int id,Pawn attacker=null){
        int percent=ShotEvasion;
        if(percent==0)return false;
        if(Controlled(Condition.Incapacitated|Condition.Prone|Condition.Grappled|
           Condition.Restrained|Condition.Halted) || !Caster.health.capacities.CapableOf(PawnCapacityDefOf.Moving))
            percent=MagicAvoidance;
        if(percent==0)return false;
        if(attacker?.skills is { } skills)percent-=AimCounter(skills.GetSkill(SkillDefOf.Shooting)?.Level??0);
        return percent>0 && Rand.ChanceSeeded(percent*.01f,Gen.HashCombineInt(id,Caster.thingIDNumber));
    }

    internal bool Elusive=>Active && !LostTraining && build.Rank(PathClass.Rogue)>=18 &&
        !Controlled(Condition.Incapacitated);
    internal int BasicCriticalChance=>Applies(RimDndMod.Settings.criticals) &&
        !(Active && !LostTraining && PathIs(PathClass.Fighter,3,"Champion"))?5:0;
    internal int WeaponCriticalChance=>Active && !LostTraining && PathIs(PathClass.Fighter,3,"Champion")
        ?(critOn?CritChance:0):BasicCriticalChance;
    internal bool RollWeaponCritical(int? projectile){
        int chance=WeaponCriticalChance;
        if(chance==0)return false;
        // A projectile keeps its roll across collision queries and the damage callback.
        return projectile.HasValue?Rand.ChanceSeeded(chance*.01f,Gen.HashCombineInt(projectile.Value,0x5ACED)):
            Rand.Chance(chance*.01f);
    }
    void BasicCritical(Pawn target,ref DamageInfo hit,bool? critical=null){
        if(hit.Amount<=0 || target.Downed || target.Dead || ExtendedCritical.Owns(Caster))return;
        int chance=BasicCriticalChance;
        if(chance==0 || !(critical??Rand.Chance(chance*.01f)))return;
        hit.SetAmount(hit.Amount*2);
        target.GetComp<OriginComp>()?.MartialLabel("Critical!");
    }
}

[StaticConstructorOnStartup]
internal static class CombatConversions
{
    internal static readonly bool CEFlight;
    static readonly Type ceBullet;
    static CombatConversions(){
        var h=new Harmony("rimrealms.combatconversion");
        HarmonyMethod Hook(string name)=>new HarmonyMethod(typeof(CombatConversions),name);
        h.Patch(AccessTools.PropertyGetter(typeof(Pawn),nameof(Pawn.HealthScale)),postfix:Hook(nameof(Health)));
        h.Patch(AccessTools.Method(typeof(Projectile),"CanHit",new[]{typeof(Thing)}),postfix:Hook(nameof(Vanilla)));
        h.Patch(AccessTools.DeclaredMethod(typeof(Bullet),"Impact",new[]{typeof(Thing),typeof(bool)}),
            prefix:Hook(nameof(BeginVanilla)),finalizer:Hook(nameof(EndImpact)));
        var melee=AccessTools.DeclaredMethod(typeof(Verb_MeleeAttack),"TryCastShot");
        if(melee?.ReturnType==typeof(bool))h.Patch(melee,postfix:Hook(nameof(StudiedMelee)));
        if(!ModsConfig.IsActive("CETeam.CombatExtended"))return;
        var type=AccessTools.TypeByName("CombatExtended.ProjectileCE");
        var check=type==null?null:AccessTools.DeclaredMethod(type,"CanCollideWith",new[]{typeof(Thing),typeof(float).MakeByRefType()});
        if(check?.ReturnType!=typeof(bool) || AccessTools.Field(type,"launcher")?.FieldType!=typeof(Thing) ||
           AccessTools.Field(type,"equipmentDef")?.FieldType!=typeof(ThingDef)){
            Log.Warning("[RimRealms] CE collision API changed. CE ranged evasion disabled.");return;
        }
        try{
            var ceMelee=AccessTools.TypeByName("CombatExtended.Verb_MeleeAttackCE");
            var strike=ceMelee==null?null:AccessTools.DeclaredMethod(ceMelee,"TryCastShot");
            if(strike?.ReturnType==typeof(bool))h.Patch(strike,postfix:Hook(nameof(StudiedMelee)));
            var field=AccessTools.Field(type,"intendedTarget");
            if(field?.FieldType==typeof(LocalTargetInfo))ceIntended=field;
            ceBullet=AccessTools.TypeByName("CombatExtended.BulletCE");
            var impact=AccessTools.DeclaredMethod(ceBullet,"Impact",new[]{typeof(Thing)});
            if(impact==null)throw new MissingMethodException("BulletCE.Impact");
            h.Patch(impact,prefix:Hook(nameof(BeginExtended)),finalizer:Hook(nameof(EndImpact)));
            h.Patch(check,postfix:Hook(nameof(Extended)));
            CEFlight=true;
        }catch(Exception e){Log.Warning("[RimRealms] CE ranged evasion unavailable. "+e.Message);}
    }
    static void Health(Pawn __instance,ref float __result){
        __result*=DragonScales.Health(__instance);
        if(SetupControls.BodyHealth)__result*=OriginComp.BodyMultiplierFor(__instance);
    }
    static void Vanilla(Projectile __instance,Thing __0,ref bool __result){
        if(__result && __instance is Bullet and not ArcaneBolt && __0 is Pawn p)
            __result=!Miss(__instance,p,__instance.Launcher,__instance.EquipmentDef);
    }
    static void Extended(Thing __instance,Thing __0,Thing ___launcher,ThingDef ___equipmentDef,ref bool __result){
        if(__result && __0 is Pawn p && ceBullet.IsInstanceOfType(__instance))__result=!Miss(__instance,p,___launcher,___equipmentDef);
    }
    // CE identifies primary damage by ammunition, vanilla by the firing weapon.
    // A scoped context also keeps secondary damage from rolling another critical.
    struct Flight {
        internal Pawn attacker,target;
        internal Thing shot;
        internal ThingDef weapon;
        internal bool used,guildUsed;
    }
    [ThreadStatic] static Flight current;
    static readonly System.Reflection.FieldInfo ceIntended;
    static void StudiedMelee(Verb __instance,bool __result){
        if(!__result && __instance.CurrentTarget.Pawn is Pawn victim && __instance.CasterPawn is Pawn p &&
           p.Spawned && !p.stances.FullBodyBusy)p.GetComp<OriginComp>()?.StudyMiss(victim);
    }
    static void StudiedShot(Thing shot,Thing struck,Thing launcher,ThingDef weapon){
        SpellBursts.NoteGunfire(shot);
        if(launcher is not Pawn p || weapon?.IsRangedWeapon!=true ||
           p.GetComp<OriginComp>() is not OriginComp c || c.Fighter<13 || !Physical(shot))return;
        var target=shot is Projectile projectile?projectile.intendedTarget:
            ceIntended?.GetValue(shot) is LocalTargetInfo t?t:default;
        if(target.Pawn is Pawn victim && victim!=struck)c.StudyMiss(victim);
    }
    static void BeginVanilla(Bullet __instance,Thing __0,out Flight __state){
        __state=current;
        if(__instance is not ArcaneBolt)StudiedShot(__instance,__0,__instance.Launcher,__instance.EquipmentDef);
        current=__instance is ArcaneBolt?default:Context(__instance,__0,__instance.Launcher,__instance.EquipmentDef);
    }
    static void BeginExtended(Thing __instance,Thing __0,Thing ___launcher,ThingDef ___equipmentDef,out Flight __state){
        __state=current;
        StudiedShot(__instance,__0,___launcher,___equipmentDef);
        current=Context(__instance,__0,___launcher,___equipmentDef);
    }
    static void EndImpact(Flight __state)=>current=__state;
    static Flight Context(Thing shot,Thing target,Thing launcher,ThingDef weapon)=>
        target is Pawn p && launcher is Pawn a && (weapon?.IsRangedWeapon==true || GuildWeaponHit.IsPilum(shot)) && Physical(shot)?
        new Flight{attacker=a,target=p,shot=shot,weapon=weapon}:default;
    internal static bool FromWeapon(Pawn target,Pawn attacker,DamageInfo hit,ThingDef weapon)=>
        current.target==target && current.attacker==attacker && current.weapon==weapon && current.shot?.def==hit.Weapon;
    // The first physical hit only. Leave the critical roll's used bit independent.
    internal static Thing GuildShot(Pawn target,Pawn attacker,DamageInfo hit){
        if(current.guildUsed || current.target!=target || current.attacker!=attacker || current.shot==null ||
           hit.Weapon!=current.weapon && hit.Weapon!=current.shot.def)return null;
        current.guildUsed=true;
        return current.shot;
    }
    internal static int? ProjectileId(Pawn target,Pawn attacker,DamageInfo hit,out bool secondary){
        secondary=false;
        if(current.target!=target || current.attacker!=attacker || current.shot==null ||
            hit.Weapon!=current.weapon && hit.Weapon!=current.shot.def)return null;
        secondary=current.used;
        current.used=true;
        return current.shot.thingIDNumber;
    }
    static bool Physical(Thing shot)=>shot.def.projectile is {explosionRadius:<=0} props &&
        props.damageDef?.isExplosive==false && props.damageDef.armorCategory?.defName is "Sharp" or "Blunt";
    internal static bool Miss(Thing shot,Pawn target,Thing launcher,ThingDef weapon){
        if(weapon?.IsRangedWeapon!=true || launcher is not Pawn attacker || attacker==target ||
           !target.Spawned || !attacker.HostileTo(target) || !Physical(shot))return false;
        int id=shot.thingIDNumber;
        var defender=target.GetComp<OriginComp>();
        return defender?.AvoidProjectile(id,attacker)==true &&
            (defender.Elusive || GuildArmor.Find(target,"Adamantine")!=null || attacker.GetComp<OriginComp>()?.RollWeaponCritical(id)!=true);
    }
}
