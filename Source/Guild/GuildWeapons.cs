using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void StolenLife(float amount)=>GrantTemp(amount,"Life Stealing",PowerTick+3600);
}

[StaticConstructorOnStartup]
internal static class GuildWeapons
{
    static GuildWeapons(){
        var h=new Harmony("rimrealms.guild.weapons");
        h.Patch(AccessTools.DeclaredMethod(typeof(IncidentWorker_RaidEnemy),"TryExecuteWorker"),
            postfix:new HarmonyMethod(typeof(GuildWeapons),nameof(Alarm)));
        h.Patch(AccessTools.Method(typeof(HediffUtility),nameof(HediffUtility.CanHealNaturally)),
            postfix:new HarmonyMethod(typeof(GuildWeapons),nameof(Seal)));
    }

    internal static void Alarm(IncidentParms __0,bool __result){
        if(!__result || __0.target is not Map map || GuildWeaponWarning.Bearer(map)==null)return;
        // Waking a sleeper may rebuild the map pawn list during this callback.
        foreach(var p in map.mapPawns.FreeColonistsSpawned.ToArray())
            if(!p.Downed && !p.Awake() && (p.CurJobDef==JobDefOf.LayDown || p.CurJobDef==JobDefOf.LayDownResting))
                RestUtility.WakeUp(p,true);
    }

    static void Seal(Hediff __0,ref bool __result){
        if(__0 is GuildWound {treated:false})__result=false;
    }

    // At most one attempt per target per second, even on a failed roll.
    sealed class Attempts { internal int fire,execution; }
    static readonly ConditionalWeakTable<Pawn,Attempts> attempts=new();
    static bool Attempt(Pawn target,bool fire,float chance){
        var state=attempts.GetOrCreateValue(target);
        ref int next=ref (fire ? ref state.fire : ref state.execution);
        int now=GenTicks.TicksGame;
        if(now<next)return false;
        next=now+60;
        return Rand.Chance(chance);
    }

    internal static float RangedBonus(float dealt,float rate)=>Math.Min(12f,dealt*rate);

    // The outer weapon hit has already penetrated. These are individual, typed
    // riders like Blessed Strikes. No weapon on the rider means no further procs.
    internal static void Contact(Pawn attacker,Pawn victim,DamageInfo hit,GuildEnchantment gear,float rate,bool critical,float dealt){
        if(gear?.effect==null || victim==null || victim.Dead || !victim.Spawned ||
            attacker==null || victim==attacker || dealt<=0 || hit.Amount<=0)return;
        float Extra(int amount,DamageDef def){
            // Use the physical damage that got through, once per projectile.
            // Melee keeps its fixed values. Leave fractional damage to RimWorld.
            float points=rate>0 ? RangedBonus(dealt,rate) : amount;
            return victim.TakeDamage(new DamageInfo(def,points,.2f,-1,attacker,
                    hit.HitPart!=null && !victim.health.hediffSet.PartIsMissing(hit.HitPart)?hit.HitPart:null)).totalDamageDealt;
        }
        switch(gear.effect){
            case "FlameTongue":
                if(Extra(6,DefDatabase<DamageDef>.GetNamed("RR_RiderFire"))>0 && victim.Spawned && !victim.Dead && Attempt(victim,true,.15f))
                    FireUtility.TryAttachFire(victim,.35f,attacker);
                break;
            case "FrostBrand":
                Extra(4,DefDatabase<DamageDef>.GetNamed("RR_RiderCold"));
                break;
            case "DragonSlayer":
                if(Creatures.Of(victim).Is(CreatureType.Dragon))Extra(15,DefDatabase<DamageDef>.GetNamed("RR_RiderForce"));
                break;
            case "Disruption":
                if(!Creatures.Of(victim).Is(CreatureType.Undead|CreatureType.Fiend))break;
                var radiant=DefDatabase<DamageDef>.GetNamed("RR_RiderRadiant");
                if(Extra(10,radiant)>0 && victim.Spawned && !victim.Dead &&
                    victim.health.summaryHealth.SummaryHealthPercent<=.2f && Attempt(victim,false,.25f))
                    victim.Kill(new DamageInfo(radiant,1,0,-1,attacker));
                break;
            case "LifeStealing":
                if(!critical || !attacker.HostileTo(victim) || !Creatures.Of(victim).LivingBody)break;
                float drained=Extra(10,DefDatabase<DamageDef>.GetNamed("RimRealms_Necrotic"));
                if(drained>0 && !attacker.Dead)attacker.GetComp<OriginComp>()?.StolenLife(drained);
                break;
            case "Wounding":
                Extra(3,DefDatabase<DamageDef>.GetNamed("RR_Wounding"));
                break;
            case "Oathbow":
                if(!attacker.HostileTo(victim))break;
                // Flight uses a detached snapshot. Only the same weapon can own
                // the oath, never a different bow equipped after firing.
                var owner=gear.parent?.TryGetComp<GuildEnchantment>();
                if(owner?.effect!="Oathbow")owner=gear;
                if(Marked(owner,victim))Extra(8,DefDatabase<DamageDef>.GetNamed("RR_RiderForce"));
                break;
        }
    }

    static bool Marked(GuildEnchantment owner,Pawn victim){
        int now=GenTicks.TicksGame;
        if(owner.quarryUntil>now && !string.IsNullOrEmpty(owner.quarry)){
            if(owner.quarry==victim.ThingID)return true;
            foreach(var p in victim.Map.mapPawns.AllPawnsSpawned)
                if(p.ThingID==owner.quarry && !p.Dead)return false;
        }
        owner.quarry=victim.ThingID;
        owner.quarryUntil=now+1800;
        MoteMaker.ThrowText(victim.DrawPos,victim.Map,"RR_OathQuarry".Translate());
        return true;
    }
}

// Treatment breaks the curse permanently, even after the bandage expires.
// Distinct injuries cannot merge with an already treated wound.
public sealed class GuildWound : Hediff_Injury
{
    internal bool treated;
    public override void Tended(float quality,float maxQuality,int batchPosition){
        treated=true;
        base.Tended(quality,maxQuality,batchPosition);
    }
    public override void ExposeData(){
        base.ExposeData();
        Scribe_Values.Look(ref treated,"rrWoundTreated");
    }
}

public sealed class GuildWeaponWarning : MapComponent
{
    int announced;
    public GuildWeaponWarning(Map map):base(map){}
    public override void ExposeData(){
        base.ExposeData();
        Scribe_Values.Look(ref announced,"rrGuildWeaponWarning");
    }
    internal static Pawn Bearer(Map map){
        // Waking a sleeper may rebuild the map pawn list during this callback.
        foreach(var p in map.mapPawns.FreeColonistsSpawned.ToArray())
            if(!p.Downed && p.equipment?.Primary?.TryGetComp<GuildEnchantment>()?.effect=="Warning")return p;
        return null;
    }
    internal static int Next(Map map,IncidentQueue queue,int now){
        int earliest=int.MaxValue;
        foreach(QueuedIncident entry in queue){
            var incident=entry?.FiringIncident;
            if(incident?.def==IncidentDefOf.RaidEnemy && incident.parms?.target==map &&
               entry.FireTick>now && entry.FireTick<=now+7500 && entry.FireTick<earliest)
                earliest=entry.FireTick;
        }
        return earliest==int.MaxValue?0:earliest;
    }
    public override void MapComponentTick(){
        int now=GenTicks.TicksGame;
        if(now%250!=0 || Find.Storyteller?.incidentQueue is not {Count:>0} queue)return;
        int next=Next(map,queue,now);
        if(next==0 || next==announced || Bearer(map) is not Pawn bearer)return;
        announced=next;
        Messages.Message("RR_WarningRaid".Translate(bearer.LabelShortCap,
            (next-now).ToStringTicksToPeriod()),bearer,MessageTypeDefOf.ThreatBig);
    }
}
