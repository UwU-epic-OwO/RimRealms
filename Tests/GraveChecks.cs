using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeGrave(Action<bool,string> check)
    {
        var map=Caster.Map;
        var cell=GenAdj.CellsAdjacent8Way(Caster).First(c=>c.Standable(map) && c.GetFirstPawn(map)==null &&
            !c.Fogged(map) && GenSight.LineOfSight(Caster.Position,c,map,true));
        foreach(var id in new[]{"enfeeble","chill","drain","blight"}){
            var victim=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
            try {
                GenSpawn.Spawn(victim,cell,map);
                var foe=victim.GetComp<OriginComp>();
                if(id=="chill"){
                    // A random spell hit can destroy a small part and leave no injury to inspect.
                    var woundDef=DefDatabase<HediffDef>.GetNamed("RimRealms_Withering");
                    victim.TakeDamage(new DamageInfo(NecroticDamage,2,0,-1,Caster,victim.RaceProps.body.corePart));
                    check(NecroticDamage.armorCategory==null &&
                        victim.health.hediffSet.GetFirstHediffOfDef(woundDef) is Hediff_Injury injury && SafeInjury(injury),
                        "Necrotic damage bypasses armor and causes a healable necrotic wound");
                }
                check(GraveTarget(id,victim) && !GraveTarget(id,Caster),"Hostile targeting "+id);
                if(id=="enfeeble")WithDie(1,()=>check(ResolveGrave(id,victim),"Resolve "+id));
                else check(ResolveGrave(id,victim),"Resolve "+id);
                if(id=="chill" && !victim.Dead){
                    var wound=HediffMaker.MakeHediff(DefDatabase<HediffDef>.GetNamed("Bruise"),victim,victim.RaceProps.body.corePart);
                    wound.Severity=3;
                    victim.health.AddHediff(wound);
                    check(foe.HealingBlocked && !HealWounds(victim,1),"Chill blocks wound healing");
                    foe.chillEnd=PowerTick;
                    check(HealWounds(victim,1),"Healing resumes after Chill Touch");
                }
                if(id!="enfeeble")continue;
                bool absorbed=false;
                var hit=new DamageInfo(DamageDefOf.Blunt,10,0,-1,victim);
                GraveDamage(ref hit,ref absorbed);
                SpendTemp(ref hit,ref absorbed);
                check(hit.Amount==5 && !GraveTarget(id,victim),"Enfeebled melee and recast prevention");
                hit=new DamageInfo(DamageDefOf.Bullet,10,0,-1,victim);
                GraveDamage(ref hit,ref absorbed);
                SpendTemp(ref hit,ref absorbed);
                check(hit.Amount==10,"Enfeeblement leaves ranged damage unchanged");
                foe.enfeebleEnd=PowerTick;
                check(ResolveGrave("falseLife",Caster) && !ResolveGrave("falseLife",Caster) &&
                    !GraveTarget("falseLife",victim),"False Life self only, no stacking");
                hit=new DamageInfo(DamageDefOf.Blunt,10,0,-1,victim);
                GraveDamage(ref hit,ref absorbed);
                SpendTemp(ref hit,ref absorbed);
                check(absorbed && hit.Amount==0 && TempHP==6,"False Life absorbs after enfeeblement expires");
                absorbed=false;
                hit=new DamageInfo(DamageDefOf.Bullet,10);
                GraveDamage(ref hit,ref absorbed);
                SpendTemp(ref hit,ref absorbed);
                check(!absorbed && hit.Amount==4 && ResolveGrave("falseLife",Caster),"False Life overflow and renewal");
                temporary.end=PowerTick;
                GraveDamage(ref hit,ref absorbed);
                SpendTemp(ref hit,ref absorbed);
                check(hit.Amount==4 && TempHP==0,"Expired False Life");
            }finally{
                if(victim.Spawned)victim.DeSpawn();
                if(victim.Corpse?.Spawned==true)victim.Corpse.DeSpawn();
            }
        }
    }
}
