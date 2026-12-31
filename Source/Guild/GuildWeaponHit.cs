using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection.Emit;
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
        internal int level,jolt,attribute;
        internal bool magic;
        internal Adjustment turret;
        internal int remaining;
        internal float rate,physical,penetration,power=1;
        // Cosmetic caches only. The first frame after loading starts a fresh trail.
        internal Vector3 previous,direction;
        public void ExposeData(){
            Scribe_References.Look(ref weapon,"weapon");
            Scribe_Defs.Look(ref stuff,"stuff");
            Scribe_Values.Look(ref effect,"effect");
            Scribe_Values.Look(ref attribute,"rrFlat");
            Scribe_Values.Look(ref power,"rrWeaponPower",1f);
            Scribe_Values.Look(ref jolt,"rrJoltStamp");
            Scribe_Values.Look(ref level,"level");
            Scribe_Values.Look(ref magic,"magic");
            Scribe_Values.Look(ref turret,"rrTurret");
            Scribe_Values.Look(ref remaining,"rrTurretUses");
            Scribe_Values.Look(ref physical,"rrPhysical");
            Scribe_Values.Look(ref penetration,"rrPenetration");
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
    int stamp;
    float rate;

    static void FlightPen(Projectile __instance,ref float __result){
        if(shots.TryGetValue(__instance,out var shot))__result+=shot.penetration;
    }
    static GuildWeaponHit(){
        var h=new Harmony("rimrealms.guild.weapon");
        HarmonyMethod Hook(string name)=>new(typeof(GuildWeaponHit),name);
        if(WeaponBonuses.NativeArmor)h.Patch(AccessTools.PropertyGetter(typeof(Projectile),"ArmorPenetration"),postfix:Hook(nameof(FlightPen)));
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
            transpiler:Hook(nameof(FilterEquipment)));
        h.Patch(AccessTools.Method(typeof(StatDrawEntry),nameof(StatDrawEntry.GetExplanationText)),
            postfix:Hook(nameof(DamageReport)));
        h.Patch(AccessTools.DeclaredMethod(typeof(Bullet),"Impact",new[]{typeof(Thing),typeof(bool)}),
            prefix:Hook(nameof(Land)),postfix:Hook(nameof(Landed)));
        Flight(typeof(Projectile));
        if(!ModsConfig.IsActive("CETeam.CombatExtended")){
            h.Patch(AccessTools.PropertyGetter(typeof(Projectile),"DamageAmount"),postfix:Hook(nameof(TurretDamage)));
            if(ModsConfig.AnomalyActive)h.Patch(AccessTools.DeclaredMethod(typeof(Projectile_SpawnsThing),"Impact"),
                prefix:Hook(nameof(Deploy)),finalizer:Hook(nameof(Deployed)));
        }
        if(!ModsConfig.IsActive("CETeam.CombatExtended"))return;
        Flight(AccessTools.TypeByName("CombatExtended.ProjectileCE"));
        h.Patch(AccessTools.DeclaredMethod(typeof(ThingDef),nameof(ThingDef.SpecialDisplayStats)),
            postfix:Hook(nameof(AmmoRow)));
        var platform=AccessTools.TypeByName("CombatExtended.WeaponPlatform");
        var layers=platform==null?null:AccessTools.DeclaredMethod(platform,"DrawPlatform",
            new[]{typeof(Matrix4x4),typeof(bool),typeof(int)});
        if(layers!=null)h.Patch(layers,transpiler:Hook(nameof(FilterPlatform)));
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

    // CE usually removes the vanilla Damage row in favor of ammo definitions.
    // Only supply the missing row for a loaded, enchanted gun.
    static IEnumerable<StatDrawEntry> AmmoRow(IEnumerable<StatDrawEntry> __result,StatRequest req){
        if(req.Thing is not ThingWithComps w || !w.def.IsRangedWeapon ||
           w.TryGetComp<GuildEnchantment>() is not { } gear || (gear.effect==null && gear.level<=0))return __result;
        return AddAmmoDamage(__result,w);
    }
    static IEnumerable<StatDrawEntry> AddAmmoDamage(IEnumerable<StatDrawEntry> entries,ThingWithComps w){
        string label="Damage".Translate().ToString().CapitalizeFirst();
        bool found=false;
        foreach(var entry in entries){
            if(entry.LabelCap==label)found=true;
            yield return entry;
        }
        if(found || w.TryGetComp<CompEquippable>()?.PrimaryVerb is not Verb verb ||
           !ExtendedCombat.Loaded(verb) || ExtendedCombat.Ammunition(verb) is not ThingDef ammo ||
           ammo.projectile?.damageDef?.harmsHealth!=true || ammo.projectile.explosionRadius>0f)yield break;
        var report=new System.Text.StringBuilder();
        report.AppendLine("Stat_Thing_Damage_Desc".Translate());
        report.AppendLine();
        report.AppendLine(ammo.LabelCap);
        if(ammo.projectile.GetType().GetField("pelletCount")?.GetValue(ammo.projectile) is int count && count>1)
            report.AppendLine("RR_PerPellet".Translate(count));
        float amount=ammo.projectile.GetDamageAmount(w,report);
        yield return new StatDrawEntry(StatCategoryDefOf.Weapon_Ranged,label,amount.ToString("0.##"),report.ToString(),5500);
    }

    static void DamageReport(StatDrawEntry __instance,StatRequest __0,ref string __result){
        if(__0.Thing is not ThingWithComps w || !w.def.IsWeapon)return;
        var gear=w.TryGetComp<GuildEnchantment>();
        bool ranged=__instance.stat==null && __instance.LabelCap=="Damage".Translate().ToString().CapitalizeFirst();
        if(!ranged && (w.def.IsRangedWeapon || __instance.stat?.defName is not ("MeleeWeapon_AverageDPS" or "MeleeDamage" or "MeleeDamageAverage")))return;
        if(w.ParentHolder is Pawn_EquipmentTracker eq && eq.pawn is Pawn p){
            int bonus=WeaponBonuses.Flat(p.GetComp<OriginComp>()?.Read(),WeaponBonuses.Family(w.def));
            __result+="\n\n"+"RR_WeaponBonus".Translate()+"  "+WeaponBonuses.Signed(bonus)+"\n\n"+WeaponBonuses.DamageDetails(w,p);
        }
        if(gear!=null && (gear.effect!=null || gear.level>0 || (w.GetComp<WorkTune>()?.Physical??0)!=0))
            __result+=gear.DamageExplanation(ranged && w.ParentHolder is not Pawn_EquipmentTracker?__instance.ValueString:null,w.ParentHolder is Pawn_EquipmentTracker);
    }

    // Leave recoil, pose, flip and scale to the active renderer. Modify only
    // the material returned for this equipment draw, never the shared graphic.
    static IEnumerable<CodeInstruction> FilterEquipment(IEnumerable<CodeInstruction> instructions){
        foreach(var ins in instructions){
            yield return ins;
            if(ins.operand is System.Reflection.MethodInfo {Name:"MatSingleFor"} m && m.ReturnType==typeof(Material)){
                yield return new CodeInstruction(OpCodes.Ldarg_0);
                yield return CodeInstruction.Call(typeof(GuildRuneArt),nameof(GuildRuneArt.Tint));
            }
        }
    }

    // CE platforms submit separate material/mesh pairs for the gun and attachments.
    static IEnumerable<CodeInstruction> FilterPlatform(IEnumerable<CodeInstruction> instructions,ILGenerator generator){
        var layer=generator.DeclareLocal(typeof(int));
        var draw=AccessTools.Method(typeof(Graphics),nameof(Graphics.DrawMesh),
            new[]{typeof(Mesh),typeof(Matrix4x4),typeof(Material),typeof(int)});
        foreach(var ins in instructions){
            if(!ins.Calls(draw)){yield return ins;continue;}
            yield return new CodeInstruction(OpCodes.Stloc,layer).MoveLabelsFrom(ins);
            yield return new CodeInstruction(OpCodes.Ldarg_0);
            yield return CodeInstruction.Call(typeof(GuildRuneArt),nameof(GuildRuneArt.Tint));
            yield return new CodeInstruction(OpCodes.Ldloc,layer);
            yield return ins;
        }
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

    // The vanilla capsule owns the one-use adjustment until its own spawn call.
    [ThreadStatic] static Shot deploying;
    static void Deploy(Thing __instance,out Shot __state){
        __state=deploying;
        shots.TryGetValue(__instance,out deploying);
    }
    static void Deployed(Shot __state)=>deploying=__state;
    internal static void TransferPack(WorkTune target){
        if(deploying is not {remaining:>0} shot)return;
        target.mode=shot.turret;
        target.left=target.capacity=shot.remaining;
        shot.remaining=0;
    }
    static void TurretDamage(Projectile __instance,ref int __result){
        if(__instance is Bullet && shots.TryGetValue(__instance,out var s) && s.turret==Adjustment.Overpressure)
            __result=Mathf.RoundToInt(__result*1.15f);
    }
    static void Capture(Thing __instance,Thing launcher,Thing equipment){
        if(launcher is Building_TurretGun sighted && sighted.GetComp<WorkTune>() is {mode:Adjustment.Sights,left:>0} sights &&
            !shots.TryGetValue(__instance,out _)){
            shots.Add(__instance,new Shot{turret=sights.mode});
            sights.Spend(1);
            return;
        }
        if(launcher is Building_TurretGun turret && __instance is Bullet && __instance.def.projectile.explosionRadius<=0 &&
            turret.GetComp<WorkTune>() is {mode:Adjustment.Overpressure,left:>0} gun && !shots.TryGetValue(__instance,out _)){
            shots.Add(__instance,new Shot{turret=gun.mode});
            gun.Spend(1);
            return;
        }
        if(__instance.def.defName=="Grenade_TurretPack" && launcher is Pawn wearer && !shots.TryGetValue(__instance,out _)){
            var pack=equipment?.def.defName=="Apparel_PackTurret"?equipment:
                wearer.apparel?.WornApparel.FirstOrDefault(a=>a.def.defName=="Apparel_PackTurret");
            if(pack?.TryGetComp<WorkTune>() is {mode:Adjustment.Housing or Adjustment.Overpressure or Adjustment.Sights or Adjustment.Cycle or Adjustment.PackLife,left:>0} setup){
                shots.Add(__instance,new Shot{turret=setup.mode,remaining=setup.left});
                setup.Spend(setup.left);
            }
            return;
        }
        if(launcher is not Pawn p || equipment is not ThingWithComps w || !w.def.IsRangedWeapon ||
           __instance is ArcaneBolt || shots.TryGetValue(__instance,out _))return;
        var gear=w.TryGetComp<GuildEnchantment>();
        bool magic=gear?.level>0 || !string.IsNullOrEmpty(gear?.effect) || MagicalDamage.IsMagicWeapon(p,w);
        shots.Add(__instance,new Shot{weapon=w,stuff=w.Stuff,effect=gear?.effect,level=gear?.level??0,
            penetration=WeaponBonuses.ShotPen(p,w.def,__instance.def),
            attribute=WeaponBonuses.Ranged(p,w.def,__instance.def),power=WeaponBonuses.ProjectileFactor(w),
            jolt=OriginComp.JoltSource(p)?.JoltStamp(w)??0,
            physical=__instance is Bullet && p.equipment?.Primary==w?w.GetComp<WorkTune>()?.Physical??0:0,
            magic=magic,rate=Rate(w),previous=p.Spawned && (gear?.level>0 || gear?.effect!=null) &&
                p.GetComp<OriginComp>()?.ShowMotion!=false ? p.Position.ToVector3Shifted() : default});
    }

    internal static void CapturePilum(Thing shot,Pawn caster){
        if(shot==null || shots.TryGetValue(shot,out _))return;
        shots.Add(shot,new Shot{attribute=WeaponBonuses.Ranged(caster,ThingDef.Named("Pila"),shot.def),
            penetration=WeaponBonuses.ShotPen(caster,ThingDef.Named("Pila"),shot.def)});
    }
    internal static bool IsPilum(Thing shot)=>shot.def.defName=="Pilum_Thrown" && shots.TryGetValue(shot,out _);

    internal static void RecordCritical(Pawn attacker,Pawn victim){
        if(active!=null && active.attacker==attacker && active.victim==victim)active.critical=true;
    }

    static void Begin(Thing __instance,ref DamageInfo __0,out GuildWeaponHit __state){
        __state=null;
        if(__instance is not Pawn victim || __0.Instigator is not Pawn attacker || attacker==victim ||
           __0.Amount<=0 || __0.Def.isExplosive || TypedResistance.IsSpellImpact(victim,__0) ||
           __0.Def.armorCategory?.defName is not ("Sharp" or "Blunt"))return;
        GuildEnchantment gear;
        bool magic;
        ThingDef stuff;
        int stamp;
        float rate=0,physical=0;
        if(CombatConversions.GuildShot(victim,attacker,__0) is Thing projectile){
            if(!shots.TryGetValue(projectile,out var shot))return;
            gear=shot.effect==null && shot.level==0?null:new GuildEnchantment{parent=shot.weapon,effect=shot.effect,level=shot.level};
            stuff=shot.stuff;
            magic=shot.magic;
            rate=shot.rate;
            int points=shot.attribute+WeaponBonuses.Enhancement(shot.weapon?.def,shot.level);
            if(points!=0)__0.SetAmount(Math.Max(1,__0.Amount+points*shot.power));
            physical=shot.physical;
            stamp=shot.jolt;
        }else{
            var weapon=attacker.equipment?.Primary;
            if(__0.Weapon==null || __0.Def.isRanged || weapon?.def!=__0.Weapon || attacker.Map!=victim.Map ||
                !attacker.Position.AdjacentTo8WayOrInside(victim.Position))return;
            gear=weapon.TryGetComp<GuildEnchantment>();
            magic=gear?.level>0 || !string.IsNullOrEmpty(gear?.effect) ||
                weapon.def.defName is "RR_Cinder" or "RR_DawnOath" || MagicalDamage.IsMagicWeapon(attacker,weapon);
            stuff=weapon.Stuff;
            stamp=OriginComp.JoltSource(attacker)?.JoltStamp(weapon)??0;
            // The live melee verb already included the rune and workbench adjustment.
        }
        // Even an ordinary, stuffless shot must override buffs gained during flight.
        if(physical==0 && !magic && stuff==null && !__0.Def.isRanged && __0.Weapon?.IsRangedWeapon!=true && stamp==0)return;
        if(physical!=0)__0.SetAmount(__0.Amount*(1+physical));
        __state=active=new GuildWeaponHit{attacker=attacker,victim=victim,stamp=stamp,gear=gear,rate=rate,previous=active,
            scope=MagicalDamage.Impact(victim,attacker,__0.Def,magic,stuff)};
    }

    static void Resolve(GuildWeaponHit __state,DamageInfo __0,DamageWorker.DamageResult __result){
        var x=__state;
        if(x==null || __result==null || __result.totalDamageDealt<=0 || __result.deflected ||
           x.victim.Dead || !x.victim.Spawned)return;
        if(x.stamp>0)OriginComp.JoltSource(x.attacker)?.JoltHit(x.victim,x.stamp);
        if(x.gear==null || x.victim.Dead || !x.victim.Spawned)return;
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
