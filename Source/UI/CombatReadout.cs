using System;
using System.Collections.Generic;
using System.Text;
using RimWorld;
using Verse;

namespace RimDND;

// A sustained, target-independent estimate. No simulated hits or random rolls in UI.
internal readonly struct CombatReadout
{
    internal readonly string title,details,penetration;
    internal readonly float dps,damage,interval,accuracy;
    CombatReadout(string title,string details,float damage,float interval,float accuracy,string penetration){
        this.penetration=penetration;
        this.title=title;this.details=details;this.damage=damage;this.interval=interval;this.accuracy=accuracy;
        dps=interval>0?damage*accuracy/interval:0;
    }
    static string N(float n)=>n.ToString("0.##");
    static string Pair(float s,float b)=>N(s)+" mm / "+N(b)+" MPa";
    internal static CombatReadout Melee(Pawn p,bool detail=true){
        if(p?.meleeVerbs==null)return default;
        var verbs=p.meleeVerbs.GetUpdatedAvailableVerbsList(false);
        float weight=0,total=0,ticks=0,sharp=0,blunt=0,ceWeight=0;
        var report=detail?new StringBuilder():null;
        var lines=detail?new List<string>():null;
        string previous=null;
        float allWeights=0;
        if(detail)foreach(var e in verbs)if(e.IsMeleeAttack)allWeights+=e.GetSelectionWeight(null);
        foreach(var entry in verbs){
            if(!entry.IsMeleeAttack)continue;
            float w=entry.GetSelectionWeight(null);
            if(w<=0)continue;
            var v=entry.verb;
            var props=v.verbProps;
            float amount=props.AdjustedMeleeDamageAmount(v,p);
            int delay=props.AdjustedCooldownTicks(v,p);
            total+=amount*w;ticks+=delay*w;weight+=w;
            if(WeaponBonuses.NativeArmor)sharp+=props.AdjustedArmorPenetration(v,p)*w;
            else if(ExtendedCombat.TryPenetration(v,out float s,out float b)){
                sharp+=s*w;blunt+=b*w;ceWeight+=w;
            }
            if(!detail)continue;
            lines.Clear();
            var hit=WeaponBonuses.Strike(p,v,lines);
            float factor=props.GetDamageFactorFor(v,p);
            float basis=props.AdjustedMeleeDamageAmount(v.tool,p,v.EquipmentSource,v.HediffCompSource);
            if(props.meleeDamageDef?.armorCategory?.defName is not ("Sharp" or "Blunt")){
                hit=new WeaponBonuses.Hit(0,1);
                lines.Clear();
            }
            string group=string.Join("\n",lines);
            if(group!=previous)report.AppendLine().AppendLine(group);
            previous=group;
            string attack=v.tool?.label??p.LabelShort;
            if(props.meleeDamageDef!=null)attack+=" · "+props.meleeDamageDef.label;
            report.AppendLine((w/allWeights).ToString("0.#%")+"  "+"RR_HitMath".Translate(attack,N(factor>0?basis/factor:0),
                WeaponBonuses.Signed(hit.flat),(factor*hit.gearFactor).ToString("0.###"),N(amount),N(delay/60f)));
        }
        if(weight<=0 || ticks<=0)return default;
        float avg=total/weight,seconds=ticks/weight/60f,chance=p.GetStatValue(StatDefOf.MeleeHitChance);
        string text=detail?"RR_DpsMath".Translate(N(avg),chance.ToString("0.#%"),seconds.ToString("0.000"),(avg*chance/seconds).ToString("0.00"))
            +"\n"+report+"\n"+"RR_DpsScope".Translate():null;
        if(detail && MonsterProfile.For(p.def)!=null)text+="\n"+"RR_PrimaryOnly".Translate();
        return new CombatReadout("RR_WielderDps".Translate(),text,avg,seconds,chance,
            WeaponBonuses.NativeArmor?(sharp/weight).ToString("0.#%"):ceWeight>0?Pair(sharp/ceWeight,blunt/ceWeight):"—");
    }
    internal static CombatReadout Ranged(Pawn p,ThingWithComps w){
        var v=w?.TryGetComp<CompEquippable>()?.PrimaryVerb;
        if(v==null || !ExtendedCombat.Loaded(v) || ExtendedCombat.Ammunition(v) is not {projectile:{} proj} ammo ||
            proj.explosionRadius>0 || proj.damageDef?.harmsHealth!=true)return default;
        int attr=WeaponBonuses.Ranged(p,w.def,ammo);
        int rune=WeaponBonuses.Enhancement(w.def,w.TryGetComp<GuildEnchantment>()?.level??0);
        float tune=typeof(Bullet).IsAssignableFrom(ammo.thingClass)?w.TryGetComp<WorkTune>()?.Physical??0:0;
        int pellets=proj.GetType().GetField("pelletCount")?.GetValue(proj) is int count?Math.Max(1,count):1;
        int shots=Math.Max(1,v.BurstShotCount);
        float seconds=(v.verbProps.AdjustedCooldownTicks(v,p)+(shots-1)*v.TicksBetweenBurstShots)/60f+
            v.WarmupTime*p.GetStatValue(StatDefOf.AimingDelayFactor);
        float basis=proj.GetDamageAmount(w);
        float power=WeaponBonuses.ProjectileFactor(w);
        float per=Math.Max(1,basis+(attr+rune)*power)*(1+tune);
        string text=ammo.LabelCap+"\n"+"RR_RangedMath".Translate(N(power>0?basis/power:basis),WeaponBonuses.Signed(attr),WeaponBonuses.Signed(rune),N(power*(1+tune)),N(per))+
            "\n"+"RR_RangedCycle".Translate(shots,pellets,N(seconds))+"\n"+"RR_RangedScope".Translate();
        string ap;
        if(WeaponBonuses.NativeArmor){
            float pen=WeaponBonuses.ShotPen(p,w.def,ammo);
            float totalPen=proj.GetArmorPenetration(w)+pen;
            ap=totalPen.ToString("0.#%");
            text+="\n"+WeaponBonuses.PenLine(totalPen,pen);
        }else ap=ExtendedCombat.TryPenetration(proj,out float s,out float b)?Pair(s,b):"—";
        return new CombatReadout("RR_RangedDps".Translate(),text,per*shots*pellets,seconds,1,ap);
    }
}
