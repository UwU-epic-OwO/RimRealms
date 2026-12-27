using System;
using System.Collections.Generic;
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
    }

    internal static void Alarm(IncidentParms __0,bool __result){
        if(!__result || __0.target is not Map map || GuildWeaponWarning.Bearer(map)==null)return;
        // Waking a sleeper may rebuild the map pawn list during this callback.
        foreach(var p in map.mapPawns.FreeColonistsSpawned.ToArray())
            if(!p.Downed && !p.Awake() && (p.CurJobDef==JobDefOf.LayDown || p.CurJobDef==JobDefOf.LayDownResting))
                RestUtility.WakeUp(p,true);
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

    // The saved launch rate identifies the weapon class, including old shots.
    // Only the rune changes the final percentage and ceiling.
    internal static (int percent,int cap) Profile(string effect,float launchRate){
        bool burst=launchRate==.2f;
        return effect switch{
            "FlameTongue"=>(burst?20:40,12),
            "FrostBrand"=>(burst?15:30,10),
            "DragonSlayer"=>(burst?50:100,30),
            "Disruption"=>(burst?30:60,20),
            "LifeStealing"=>(burst?40:80,20),
            "Wounding"=>(burst?10:20,8),
            "Oathbow"=>(burst?30:60,18),
            _=>(0,0)
        };
    }

    internal static float RangedBonus(string effect,float dealt,float rate){
        var (percent,cap)=Profile(effect,rate);
        return Math.Min(cap,dealt*percent/100f);
    }

    internal static int MeleeBonus(string effect)=>effect switch{
        "FlameTongue"=>6, "Rime"=>1, "FrostBrand"=>4, "DragonSlayer"=>15,
        "Disruption" or "LifeStealing"=>10, "Wounding" or "Ember"=>3, "Oathbow"=>8, _=>0
    };

    // Flame Tongue shares Fire Bolt's terrain rules. Limit pellets and burst fire
    // to one roll per cell per second, even when the first roll fails.
    sealed class ScorchedCells {
        internal readonly HashSet<IntVec3> cells=new();
        internal readonly Queue<(IntVec3 cell,int until)> expiry=new();
    }
    static readonly ConditionalWeakTable<Map,ScorchedCells> scorched=new();
    internal static void Scorch(Map map,IntVec3 cell,Thing instigator){
        if(map==null || !cell.InBounds(map))return;
        int now=GenTicks.TicksGame;
        var state=scorched.GetOrCreateValue(map);
        while(state.expiry.Count>0 && state.expiry.Peek().until<=now)
            state.cells.Remove(state.expiry.Dequeue().cell);
        if(!state.cells.Add(cell))return;
        state.expiry.Enqueue((cell,now+60));
        SpellIgnition.IgniteArea("bolt",new[]{cell},map,instigator);
    }

    // The outer weapon hit has already penetrated. These are individual, typed
    // riders like Blessed Strikes. No weapon on the rider means no further procs.
    internal static void Contact(Pawn attacker,Pawn victim,DamageInfo hit,GuildEnchantment gear,float rate,bool critical,float dealt){
        if(gear?.effect==null || victim==null || victim.Dead || !victim.Spawned ||
            attacker==null || victim==attacker || dealt<=0 || hit.Amount<=0)return;
        float Extra(DamageDef def){
            // Use the physical damage that got through, once per projectile.
            // Melee keeps its fixed values. Leave fractional damage to RimWorld.
            float points=rate>0 ? RangedBonus(gear.effect,dealt,rate) : MeleeBonus(gear.effect);
            var map=victim.Map;
            var cell=victim.Position;
            var pos=victim.DrawPos;
            bool visible=victim.GetComp<OriginComp>()?.ShowMotion!=false;
            float damage=victim.TakeDamage(new DamageInfo(def,points,.2f,-1,attacker,
                    hit.HitPart!=null && !victim.health.hediffSet.PartIsMissing(hit.HitPart)?hit.HitPart:null)).totalDamageDealt;
            if(damage>0){
                if(gear.effect=="FlameTongue")Scorch(map,cell,attacker);
                if(visible)map.GetComponent<SpellBursts>().RuneImpact(gear.effect,pos);
            }
            return damage;
        }
        switch(gear.effect){
            case "Snaring":
                if(rate>0 && gear.parent?.GetComp<GuildEnchantment>() is {effect:"Snaring"} bow &&
                    bow.readyAt<=GuildLedger.Now && (victim.HostileTo(attacker) &&
                    (victim.CurJobDef==JobDefOf.Flee || victim.MentalStateDef==MentalStateDefOf.PanicFlee) ||
                    victim.RaceProps.Animal && attacker.CurJobDef==JobDefOf.Hunt && attacker.CurJob.targetA.Thing==victim) &&
                    victim.stances.stagger.StaggerFor(180,.8f))bow.readyAt=GuildLedger.Now+720;
                break;
            case "FlameTongue":
                if(Extra(DefDatabase<DamageDef>.GetNamed("RR_RiderFire"))>0 && victim.Spawned && !victim.Dead && Attempt(victim,true,.15f))
                    FireUtility.TryAttachFire(victim,.35f,attacker);
                break;
            case "Rime":
            case "FrostBrand":
                Extra(DefDatabase<DamageDef>.GetNamed("RR_RiderCold"));
                break;
            case "DragonSlayer":
                if(Creatures.Of(victim).Is(CreatureType.Dragon))Extra(DefDatabase<DamageDef>.GetNamed("RR_RiderForce"));
                break;
            case "Disruption":
                if(!Creatures.Of(victim).Is(CreatureType.Undead|CreatureType.Fiend))break;
                var radiant=DefDatabase<DamageDef>.GetNamed("RR_RiderRadiant");
                if(Extra(radiant)>0 && victim.Spawned && !victim.Dead &&
                    victim.health.summaryHealth.SummaryHealthPercent<=.2f && Attempt(victim,false,.25f))
                    victim.Kill(new DamageInfo(radiant,1,0,-1,attacker));
                break;
            case "LifeStealing":
                if(!critical || !attacker.HostileTo(victim) || !Creatures.Of(victim).LivingBody)break;
                float drained=Extra(DefDatabase<DamageDef>.GetNamed("RimRealms_Necrotic"));
                if(drained>0 && !attacker.Dead)attacker.GetComp<OriginComp>()?.StolenLife(drained);
                break;
            case "Wounding":
                Extra(DefDatabase<DamageDef>.GetNamed("RR_Wounding"));
                break;
            case "Oathbow":
                if(!attacker.HostileTo(victim))break;
                // Flight uses a detached snapshot. Only the same weapon can own
                // the oath, never a different bow equipped after firing.
                var owner=gear.parent?.TryGetComp<GuildEnchantment>();
                if(owner?.effect!="Oathbow")owner=gear;
                if(Marked(owner,victim))Extra(DefDatabase<DamageDef>.GetNamed("RR_RiderForce"));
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

// Keep the saved class and def names. Vanilla injury properties now own
// bleeding, tending and healing, including for pre-existing wounds.
public sealed class GuildWound : Hediff_Injury { }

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
