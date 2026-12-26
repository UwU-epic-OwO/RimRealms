using System;
using System.Collections.Generic;
using Verse;
using D=RimDND.DamageFamily;

namespace RimDND;

// Optional on a race, PawnKindDef or CreatureProfileDef. Each material list
// bypasses only the rule on that Def, never unconditional defenses or armor.
public sealed class NonmagicalProtection : DefModExtension
{
    public D resistance,immunity;
    public List<ThingDef> bypassMaterials;
}

public static class MagicalDamage
{
    internal const D Physical=D.Bludgeoning|D.Piercing|D.Slashing;
    [ThreadStatic] static Tag active;

    // Scope exactly one primary wound. Matching a miss, a different victim or
    // a secondary effect by attacker alone would leak an enchantment.
    sealed class Tag : IDisposable
    {
        internal Tag prior;
        internal Thing victim,source;
        internal DamageDef wound;
        internal ThingDef material;
        internal bool magical,used;
        public void Dispose(){if(active==this)active=prior;}
    }

    public static IDisposable Impact(Thing target,Thing instigator,DamageDef wound,bool magical,ThingDef material=null)
        =>active=new Tag{prior=active,victim=target,source=instigator,wound=wound,magical=magical,material=material};

    // Called when launching a projectile or resolving a melee hit. Equipment
    // providers combine this spell state with their own enchantment flags.
    public static bool IsMagicWeapon(Pawn wielder,Thing weapon)=>
        weapon?.def.IsWeapon==true && wielder?.equipment?.Primary==weapon &&
        wielder.GetComp<OriginComp>()?.MagicWeaponActive==true;

    internal static bool Nonmagical(Pawn target,DamageInfo hit,D family,out ThingDef material){
        material=null;
        if((family&Physical)==0 || (family&D.Spell)!=0)return false;
        var tag=active;
        if(tag!=null && !tag.used && tag.victim==target && tag.source==hit.Instigator && tag.wound==hit.Def){
            tag.used=true;
            material=tag.material;
            return !tag.magical;
        }
        // Fallback for Core alone. Do not imbue a bare fist, a trap, or a
        // different weapon simply because its instigator has a buff.
        if(hit.Instigator is Pawn p && p.equipment?.Primary is Thing weapon &&
            (hit.Weapon==weapon.def || CombatConversions.FromWeapon(target,p,hit,weapon.def))){
            material=weapon.Stuff;
            return !IsMagicWeapon(p,weapon);
        }
        return true;
    }
}

public sealed partial class OriginComp
{
    internal bool MagicWeaponActive=>HasBoon("magicWeapon");
}
