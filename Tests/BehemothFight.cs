using System;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    Pawn fireBehemoth;
    Pawn[] fireTargets;
    RimWorld.Ability nativeFire;

    internal void BehemothFight(Action<bool,string> check,Action<string> log){
        if(!ModsConfig.IsActive("sarg.alphaanimals"))return;
        var map=Caster.Map;
        bool Clear(IntVec3 c)=>c.InBounds(map) && c.Standable(map) && !c.Fogged(map) &&
            !c.Roofed(map) && !c.ContainsStaticFire(map) && c.GetFirstPawn(map)==null &&
            c.GetEdifice(map)==null && c.GetCover(map)==null;
        var origin=GenRadial.RadialCellsAround(Caster.Position,55,false).First(c=>
            c.DistanceToSquared(Caster.Position)>625 && Enumerable.Range(-3,17).All(i=>Clear(c+IntVec3.East*i)));
        Pawn Spawn(string kind,IntVec3 cell){
            bool attacker=kind=="AA_Behemoth";
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDef.Named(kind),
                attacker?Faction.OfPlayer:null,tile:map.Tile,forceGenerateNewPawn:true,
                canGeneratePawnRelations:false,allowPregnant:false,fixedBiologicalAge:5f));
            GenSpawn.Spawn(p,cell,map);
            if(!attacker)p.stances.stunner.StunFor(900,fireBehemoth);
            return p;
        }
        fireBehemoth=Spawn("AA_Behemoth",origin);
        fireBehemoth.AllComps.Single(c=>c.GetType().FullName=="VEF.AnimalBehaviours.CompInitialAbility").CompTickRare();
        nativeFire=fireBehemoth.abilities.AllAbilitiesForReading.Single(a=>a.def.defName=="AA_FlameBreathAnimated");
        // Capture the real VEF stream along its travel path, including short impacts.
        fireTargets=new[]{5,8,11}.Select(distance=>Spawn("Muffalo",origin+IntVec3.East*distance)).ToArray();
        var target=fireTargets.Last();
        check(nativeFire.verb.CanHitTarget(target) &&
            fireBehemoth.jobs.TryTakeOrderedJob(nativeFire.GetJob(target,LocalTargetInfo.Invalid),requestQueueing:false),
            "Behemoth begins native flame breath cast");
        log($"Behemoth firing lane {origin} to {target.Position}, {fireBehemoth.CurJobDef}");

        // A separate attacker avoids bypassing the caster's own recovery.
        var brawler=Spawn("AA_Behemoth",origin-IntVec3.East*3);
        var victim=Spawn("Muffalo",origin-IntVec3.East*2);
        var attack=brawler.meleeVerbs.TryGetMeleeVerb(victim);
        check(attack?.tool!=null && attack.CanHitTarget(victim) &&
            brawler.meleeVerbs.TryMeleeAttack(victim,attack,false),"Behemoth uses a native melee tool at close range");
    }

    internal void VerifyBehemothFight(Action<bool,string> check,Action<string> log){
        if(fireBehemoth==null)return;
        var burns=fireTargets.SelectMany(p=>p.health.hediffSet.hediffs.OfType<Hediff_Injury>())
            .Where(h=>h.def.defName=="Burn").ToArray();
        int ignited=fireTargets.Count(p=>p.Spawned && p.IsBurning());
        log($"Behemoth {fireBehemoth.CurJobDef}, cooldown {nativeFire.CooldownTicksRemaining}, burns {burns.Length}, ignited {ignited}");
        check(nativeFire.OnCooldown && fireBehemoth.abilities.AllAbilitiesForReading.Count(a=>a.def==nativeFire.def)==1,
            "Single provider flame breath on cooldown");
        check(burns.Length>0 || ignited>0,"Live flame stream burns or ignites a target");
    }
}
