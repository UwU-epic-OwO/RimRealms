using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    bool CanIntercept=>PhysicalShield || Caster.equipment?.Primary?.def.IsWeapon==true;
    bool interceptStyle=true,protectStyle=true;
    void ExposeStyles(){
        Scribe_Values.Look(ref interceptStyle,"rrInterceptStyle",true);
        Scribe_Values.Look(ref protectStyle,"rrProtectStyle",true);
    }

    IEnumerable<CombatAction> StyleActions(){
        CombatAction Guard(string id,string name,int icon,bool on,Action flip)=>new(){
            Id=id,Name=name,Description=ClassCatalog.Choice(name).Description+
                "\nOnly the strongest eligible guard responds. Uses the shared 6-second reaction.",
            Kind=TrayKind.Reactions,Icon=icon,Toggle=true,CanAuto=false,Use=flip,
            Count=!on?"Off":id=="styleProtect" && !PhysicalShield?"No shield":id=="styleIntercept" && !CanIntercept?"Unarmed":reactionUntil>PowerTick?Remaining(reactionUntil):"On"
        };
        if(Build.HasStyle("Interception"))
            yield return Guard("styleIntercept","Interception",46,interceptStyle,()=>interceptStyle=!interceptStyle);
        if(Build.HasStyle("Protection"))
            yield return Guard("styleProtect","Protection",FeatureArt.Armor,protectStyle,()=>protectStyle=!protectStyle);
    }

    // Pila use the standard shoot verb. Modded weapons can opt in via a weapon tag.
    static bool StyleThrown(ThingDef weapon){
        if(weapon==null)return false;
        static bool Named(string name)=>name!=null && (name.Equals("Pila",StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Throw",StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Javelin",StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Pilum",StringComparison.OrdinalIgnoreCase));
        return Named(weapon.defName) || weapon.weaponTags?.Exists(Named)==true;
    }
    bool BlindStyleActive()=>Build.HasStyle("Blind Fighting") &&
        (Caster.Map.glowGrid.PsychGlowAt(Caster.Position)==PsychGlow.Dark ||
         Caster.health.capacities.GetLevel(PawnCapacityDefOf.Sight)<.5f);

    // Called once for a hostile, physical weapon impact before class riders.
    void StyleStrike(Pawn victim,ref DamageInfo hit,bool melee){
        if(!Ready || victim.Dead || victim.Downed || hit.Amount<=0)return;
        ResolveStyleStrike(ref hit,melee,Caster.equipment?.Primary==null,melee && BlindStyleActive());
    }
    void ResolveStyleStrike(ref DamageInfo hit,bool melee,bool empty,bool blind){
        if(!melee){
            if(Build.HasStyle("Thrown Weapon Fighting") && StyleThrown(hit.Weapon))hit.SetAmount(hit.Amount+8);
            return;
        }
        if(hit.Weapon?.IsMeleeWeapon==true){
            if(Build.HasStyle("Great Weapon Fighting") && hit.Weapon.GetStatValueAbstract(StatDefOf.Mass)>=2f)
                hit.SetAmount(hit.Amount*1.25f);
        }else if(empty && Build.HasStyle("Unarmed Fighting"))hit.SetAmount(hit.Amount+6);
        if(blind)hit.SetAmount(hit.Amount*1.25f);
    }

    float GuardBlock(float damage){
        if(damage<8 || reactionUntil>PowerTick || AutoPaused || !Ready || Caster.stances?.stunner?.Stunned==true)return 0;
        float intercept=interceptStyle && Build.HasStyle("Interception") && CanIntercept?10+Proficiency:0;
        float protect=protectStyle && Build.HasStyle("Protection") && PhysicalShield?damage*.5f:0;
        return Math.Min(damage,Math.Max(intercept,protect));
    }

    void StyleGuard(ref DamageInfo hit){
        if(!Caster.Spawned || Caster.Dead || Caster.Faction==null || hit.Amount<=0 || hit.Def.isExplosive ||
            hit.Def.armorCategory?.defName is not ("Sharp" or "Blunt") || TypedResistance.IsSpellImpact(Caster,hit) ||
            hit.Instigator is not Pawn attacker || !attacker.Spawned || attacker.Map!=Caster.Map || !attacker.HostileTo(Caster))return;
        if(RangerLevel>=7 && Active && Ready)hit.SetAmount(hit.Amount*HunterGuard(attacker));
        if(Active && Ready && attacker.Position.AdjacentTo8WayOrInside(Caster.Position) && BlindStyleActive())
            hit.SetAmount(hit.Amount*.75f);
        if(hit.Amount<8)return;
        OriginComp guard=null;
        float best=0;
        foreach(var offset in GenAdj.AdjacentCells){
            var cell=Caster.Position+offset;
            if(!cell.InBounds(Caster.Map))continue;
            var candidate=cell.GetFirstPawn(Caster.Map);
            if(candidate==null || candidate.Faction!=Caster.Faction || candidate.GetComp<OriginComp>() is not OriginComp c ||
                !c.Active || !(c.interceptStyle && c.Build.HasStyle("Interception") || c.protectStyle && c.Build.HasStyle("Protection")) || !InSight(candidate,Caster,1.5f))continue;
            float block=c.GuardBlock(hit.Amount);
            if(block<=best)continue;
            best=block;
            guard=c;
            if(best>=hit.Amount)break;
        }
        if(guard==null)return;
        guard.reactionUntil=PowerTick+360;
        hit.SetAmount(Math.Max(0,hit.Amount-best));
        guard.Respond(Motion.Bind,attacker,false);
        SpellBursts.AccentAt(Signature.Intercede,Caster,guard.Caster);
        MartialLabel($"Guard −{best:0.#}");
    }
}
