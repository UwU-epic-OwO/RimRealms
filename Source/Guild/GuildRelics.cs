using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimDND;

public sealed class GuildReward : DefModExtension {}

public sealed partial class OriginComp
{
    internal bool GuildAttuned(PathClass path)=>UseMagicDeviceOwnership ||
        Active && !LostTraining && Build.Rank(path)>0;

    internal static void RelicContact(Pawn attacker,Pawn victim,DamageInfo hit){
        if(hit.Def.isRanged || victim.Dead || !victim.Spawned || attacker.Map!=victim.Map ||
            hit.Weapon!=attacker.equipment?.Primary?.def || !attacker.Position.AdjacentTo8WayOrInside(victim.Position))return;
        bool holy=hit.Weapon.defName=="RR_DawnOath";
        if(holy?attacker.GetComp<OriginComp>()?.GuildAttuned(PathClass.Paladin)!=true:
            hit.Weapon.defName!="RR_Cinder" && attacker.equipment.Primary.TryGetComp<GuildEnchantment>()?.ember!=true)return;
        var damage=holy?RadiantDamage:DamageDefOf.Burn;
        using(TypedResistance.Spell(victim,attacker,damage,holy?"blessedStrike":"elementalFury"))
            victim.TakeDamage(new DamageInfo(damage,holy?6:3,.2f,-1,attacker));
    }

    internal bool SealReady=>Ready && TempHP<30;
    internal bool BreakSeal(Apparel seal){
        if(seal?.def.defName!="RR_Seal" || seal.Destroyed || seal.Wearer!=Caster || !SealReady ||
            !GuildAttuned(PathClass.Cleric) || !GrantTemp(30,seal.LabelCap,PowerTick+3600))return false;
        seal.Destroy();
        return true;
    }
}

public sealed class GuildSeal : Apparel
{
    public override IEnumerable<Gizmo> GetWornGizmos(){
        foreach(var g in base.GetWornGizmos())yield return g;
        var user=Wearer?.GetComp<OriginComp>();
        if(user==null || Wearer.Faction!=Faction.OfPlayer)yield break;
        var action=new Command_Action{defaultLabel="RR_BreakSeal".Translate(),defaultDesc=def.description,
            icon=def.uiIcon,action=()=>user.BreakSeal(this)};
        if(!user.GuildAttuned(PathClass.Cleric))action.Disable(def.description);
        else if(!user.SealReady)action.Disable("RR_PowerReady".Translate());
        yield return action;
    }
}
