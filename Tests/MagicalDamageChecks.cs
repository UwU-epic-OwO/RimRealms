using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using D=RimDND.DamageFamily;

namespace RimDND;

public sealed partial class OriginComp
{
    void ProbeMagicalDamage(Action<bool,string> check){
        var p=Caster;
        var kind=p.kindDef;
        var old=kind.modExtensions;
        var original=p.equipment.Primary;
        var blade=(ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("MeleeWeapon_LongSword"),ThingDefOf.Steel);
        var benefits=boons;
        var rule=new NonmagicalProtection{resistance=D.Piercing|D.Fire,immunity=D.Slashing,
            bypassMaterials=new(){ThingDefOf.Silver}};
        float Hit(DamageDef def,ThingDef weapon=null){
            var hit=new DamageInfo(def,20,instigator:p,weapon:weapon);
            bool absorbed=false;
            var family=TypedDamage(ref hit,ref absorbed);
            check(family==TypedResistance.Family(def),"Weapon preserves damage family "+family);
            return absorbed?0:hit.Amount;
        }
        try{
            kind.modExtensions=old==null?new():new List<DefModExtension>(old);
            kind.modExtensions.Add(rule);
            boons=null;
            if(original!=null)p.equipment.Remove(original);
            p.equipment.AddEquipment(blade);
            check(Hit(DamageDefOf.Bullet)==10 && Hit(DamageDefOf.Cut,blade.def)==0 &&
                Hit(DamageDefOf.Blunt)==20 && Hit(DamageDefOf.Burn)==20,"Only listed nonmagical physical families stop");
            check(ResistanceSummary.Contains(ThingDefOf.Silver.LabelCap.ToString()),"Scouting identifies bypass material");
            using(MagicalDamage.Impact(p,p,DamageDefOf.Cut,true)){
                using(MagicalDamage.Impact(p,p,DamageDefOf.Bullet,false,ThingDefOf.Silver))
                    check(Hit(DamageDefOf.Bullet)==20,"Material bypass without spell status");
                check(Hit(DamageDefOf.Bullet)==10 && Hit(DamageDefOf.Cut)==20 && Hit(DamageDefOf.Cut)==0,
                    "Nested magic scope isolated by wound and consumed once");
            }
            using(TypedResistance.Spell(p,p,DamageDefOf.Cut,"daggers")){
                var hit=new DamageInfo(DamageDefOf.Cut,20,instigator:p);
                bool absorbed=false;
                var type=TypedDamage(ref hit,ref absorbed);
                check((type&D.Spell)!=0 && hit.Amount==20 && !absorbed,"Physical spells bypass the conditional defense");
            }
            CastBoon("magicWeapon",p,2);
            check(MagicalDamage.IsMagicWeapon(p,blade) && Hit(DamageDefOf.Cut,blade.def)==20 &&
                Hit(DamageDefOf.Cut)==0,"Magic Weapon applies only to the equipped weapon");
            using(MagicalDamage.Impact(p,p,DamageDefOf.Cut,false,ThingDefOf.Steel))
                check(Hit(DamageDefOf.Cut,blade.def)==0,"Ordinary launch stays ordinary after enchantment");
            p.equipment.Remove(blade);
            check(!MagicalDamage.IsMagicWeapon(p,blade) && Hit(DamageDefOf.Cut,blade.def)==0,
                "A removed weapon loses the wielder's magic");
            p.equipment.AddEquipment(blade);
            BenefitFor("magicWeapon").end=PowerTick;
            check(!MagicalDamage.IsMagicWeapon(p,blade) && Hit(DamageDefOf.Cut,blade.def)==0,"Expired enchantment");
            using(MagicalDamage.Impact(p,p,DamageDefOf.Cut,true))
                check(Hit(DamageDefOf.Cut,blade.def)==20,"Magical launch stays magical after expiry");
        }finally{
            kind.modExtensions=old;
            boons=benefits;
            if(p.equipment.Primary==blade)p.equipment.Remove(blade);
            if(original!=null && p.equipment.Primary==null)p.equipment.AddEquipment(original);
            blade.Destroy();
            Invalidate();
        }
    }
}
