using System;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    int nextAdventurerDecision;

    internal void PrepareAdventurer(C path){
        if(path is not (C.Wizard or C.Cleric))return;
        // Newly recruited adventurers follow the same higher-rank page rules as colonists.
        UnlockPages(new int[Pages.Length]);
        string id=path==C.Wizard?"bolt":"word";
        toLearn?.Remove(id);
        unprepared?.Remove(id);
    }

    bool AdventurerFoe(Pawn p)=>p?.Faction==Faction.OfPlayer && !p.IsPrisoner &&
        p.HostileTo(Caster) && !p.Downed && !p.Dead && !p.IsPsychologicallyInvisible() &&
        p.GetComp<OriginComp>()?.Controlled(Condition.Veiled)!=true &&
        (p.RaceProps.Humanlike || p.RaceProps.IsMechanoid || p.mindState?.enemyTarget!=null || p.Drafted || p is SummonedPawn);

    // An AI warmup has no player policy. Repeat safety checks on release,
    // including the side of the fight, before committing a slot or projectile.
    bool AdventurerCastValid(string id,Pawn target)=>HostileAdventurer && target?.Spawned==true &&
        target.Map==Caster.Map && !target.Dead && (id switch{
            "bolt"=>build.Rank(C.Wizard)>0 && AdventurerFoe(target) && SafeShot(target,false),
            "word"=>build.Rank(C.Cleric)>0 && Friendly(target) && CanMend(id,target),
            _=>false
        });

    bool AdventurerPatient(Pawn p){
        if(!Friendly(p) || p.IsPrisoner || !CanMend("word",p) || !DivineTarget("word",p,false))return false;
        if(!p.Downed && !BleedingPatient(p) && WorstWound(p)?.Severity<4)return false;
        // Leave another cleric's patient alone until their warmup has resolved.
        return !Caster.Map.mapPawns.SpawnedPawnsInFaction(Caster.Faction).Any(other=>
            other!=Caster && other.GetComp<OriginComp>()?.spells is {adventurerCast:true,cast:"word"} s && s.target==p);
    }

    internal void TickHostileAdventurer(int delta){
        if(!HostileAdventurer){
            if(spells?.adventurerCast==true)CancelCast();
            return;
        }
        if(!Ready || CastingSpell || PowerTick<nextAdventurerDecision || Caster.stances.stunner.Stunned)return;
        nextAdventurerDecision=PowerTick+20+Caster.thingIDNumber%11;
        if(Caster.Position.Fogged(Caster.Map) || Caster.CurJobDef==JobDefOf.Flee || Controlled(Condition.Fleeing))return;
        var foes=Caster.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
        Pawn closest=null;
        int best=24*24+1;
        foreach(var p in foes){
            int d=p.Position.DistanceToSquared(Caster.Position);
            if(d>=best || !AdventurerFoe(p) || !ValidSpellTarget(p))continue;
            closest=p;best=d;
        }
        if(closest==null)return;
        if(build.Rank(C.Barbarian)>0 && !Raging && best<=9*9 && TryHero(C.Barbarian))return;
        if(build.Rank(C.Fighter)>0){
            if(WorstWound(Caster) is Hediff_Injury h &&
                (h.Severity>=4 || BleedingPatient(Caster)) && TryHero(C.Fighter))return;
            if(Fighter>=2 && best<=2 && ExtraSwing("surge",closest))return;
        }
        if(Caster.pather.Moving || !SpellReady || Caster.stances.FullBodyBusy && !WeaponRecovery)return;
        if(build.Rank(C.Cleric)>0 && CastProblem("word",1,automatic:true)==null){
            var ally=Caster.Map.mapPawns.SpawnedPawnsInFaction(Caster.Faction)
                .Where(AdventurerPatient).OrderByDescending(MendPriority).ThenBy(p=>p.health.summaryHealth.SummaryHealthPercent).FirstOrDefault();
            if(ally!=null && BeginSpell("word",1,ally,adventurer:true))return;
        }
        if(build.Rank(C.Wizard)>0 && CastProblem("bolt",0,automatic:true)==null){
            var preferred=Caster.mindState?.enemyTarget as Pawn;
            var target=AdventurerCastValid("bolt",preferred)?preferred:
                foes.Where(p=>AdventurerCastValid("bolt",p)).OrderBy(p=>p.Position.DistanceToSquared(Caster.Position)).FirstOrDefault();
            if(target!=null)BeginSpell("bolt",0,target,adventurer:true);
        }
    }
}
