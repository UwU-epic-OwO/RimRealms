using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    static DamageDef NecroticDamage => DefDatabase<DamageDef>.GetNamed("RimRealms_Necrotic");
    int chillEnd, enfeebleEnd;
    internal bool HealingBlocked => chillEnd>PowerTick;

    void ExposeGrave()
    {
        Scribe_Values.Look(ref chillEnd,"rdChillEnd");
        Scribe_Values.Look(ref enfeebleEnd,"rdEnfeebleEnd");
    }

    string GraveSummary
    {
        get {
            if(!HealingBlocked && enfeebleEnd<=PowerTick)return "";
            var parts=new List<string>();
            if(HealingBlocked)parts.Add("Chill Touch "+Remaining(chillEnd));
            if(enfeebleEnd>PowerTick)parts.Add("Enfeebled "+Remaining(enfeebleEnd));
            return string.Join(" · ",parts);
        }
    }

    bool GraveTarget(string id,Pawn target)=>GraveCandidate(id,target) && InCastPosition(id,target);
    bool GraveCandidate(string id,Pawn target)
    {
        if(id=="falseLife")return target==Caster && TempHP<16;
        if(!(id is "chill" or "drain"?DirectedAttack(target):OffensiveCandidate(target)))return false;
        return id switch {
            "chill" => target.GetComp<OriginComp>()!=null,
            "enfeeble" => target.GetComp<OriginComp>() is OriginComp foe &&
                foe.enfeebleEnd<=PowerTick,
            "drain" => Creatures.Of(target).LivingBody,
            "blight" => Creatures.Of(target).LivingBody,
            _ => false
        };
    }

    bool ResolveGrave(string id,Pawn target,bool manual=false,bool audible=true)
    {
        if(!GraveTarget(id,target))return false;
        switch(id){
            case "falseLife":
                if(GrantTemp(16,"False Life",PowerTick+1800))MartialLabel(Pages[DivineIndex(id)].name);
                SpellBursts.PrayerAt(target).Play(id,audible:audible);
                break;
            case "enfeeble":
                Weaken(target);
                SpellBursts.PrayerAt(target).Play(id,target.GetComp<OriginComp>().enfeebleEnd>PowerTick,audible);
                break;
            case "chill":
                target.GetComp<OriginComp>().chillEnd=PowerTick+360;
                PrayerHit(target,id,NecroticDamage,DirectPrayerPower(id,false),allowDowned:manual,audible:audible);
                break;
            case "drain":
                var point=SpellBursts.PrayerAt(target);
                var result=SpellHit(target,id,new DamageInfo(NecroticDamage,DirectPrayerPower(id,false),0f,-1,Caster));
                point.Play(id,result.totalDamageDealt>0,audible);
                int amount=(int)(result.totalDamageDealt/2);
                if(amount>0 && Caster.Spawned && !Caster.Dead && HealWounds(Caster,amount))
                    SpellBursts.PrayerAt(Caster).Play("drainHeal",audible:false);
                break;
            case "blight":
                PrayerHit(target,id,NecroticDamage,DirectPrayerPower(id,SpellSaved(id,target)),allowDowned:manual,audible:audible);
                break;
            default:return false;
        }
        return true;
    }

    void GraveDamage(ref DamageInfo hit,ref bool absorbed)
    {
        if(absorbed || hit.Amount<=0 || !hit.Def.harmsHealth)return;
        if(!hit.Def.isRanged && !hit.Def.isExplosive && hit.Instigator is Pawn source && source!=Caster &&
            source.Spawned && source.Map==Caster.Map && source.Position.AdjacentTo8WayOrInside(Caster.Position) &&
            hit.Weapon?.IsRangedWeapon!=true && hit.Def.armorCategory?.defName is "Sharp" or "Blunt" &&
            hit.Def.ExternalViolenceFor(Caster) && source.GetComp<OriginComp>() is OriginComp attacker &&
            attacker.enfeebleEnd>PowerTick)
            hit.SetAmount(hit.Amount*.5f);
    }
}
