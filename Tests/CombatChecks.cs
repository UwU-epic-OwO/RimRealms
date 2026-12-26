using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

// Run last, only in the disposable smoke colony. Real injury and death notifications are intentional.
public sealed partial class OriginComp
{
    internal void ProbeCombat(Action<bool,string> check)
    {
        var map = Caster.Map;
        Pawn Spawn(bool hostile)
        {
            var pawn = PawnGenerator.GeneratePawn(hostile ? PawnKindDefOf.Pirate : PawnKindDefOf.Colonist,
                hostile ? Faction.OfPirates : Faction.OfPlayer, map.Tile);
            GenSpawn.Spawn(pawn,CellFinder.RandomClosewalkCellNear(Caster.Position,map,6,null),map);
            pawn.health.forceDowned = true;
            pawn.health.overrideDeathOnDownedChance = 0f;
            return pawn;
        }
        var helper = map.mapPawns.FreeColonistsSpawned.FirstOrDefault(p => p != Caster && !p.Downed &&
            p.GetComp<OriginComp>()?.CanAdvance == true) ?? Spawn(false);
        var ally = helper.GetComp<OriginComp>();
        var original = build;
        var originalAlly = ally.build;
        var state = (xpDay,xpToday,combatToday,recentCombat,lastReward);
        var partnerState = (ally.xpDay,ally.xpToday,ally.combatToday,ally.recentCombat,ally.lastReward);
        void Prepare(OriginComp comp)
        {
            comp.build = new Progression();
            check(comp.build.Take(PathClass.Fighter,"Athletics","Defense"),"Combat test fighter setup");
            comp.Invalidate();
        }
        void Hit(Pawn victim,Pawn source)
        {
            victim.TakeDamage(new DamageInfo(DamageDefOf.Blunt,4f,5f,instigator:source,
                hitPart:victim.RaceProps.body.corePart,intendedTarget:victim));
        }
        void Defeat(Pawn victim)
        {
            // Real attacks record contributors. Force nonlethal downing to exercise both callbacks in order.
            if (!victim.Dead && !victim.Downed) HealthUtility.DamageUntilDowned(victim,false);
            check(victim.Downed && !victim.Dead,"Combat victim downed alive");
        }
        void Finish(Pawn victim)
        {
            if (!victim.Dead) victim.Kill(new DamageInfo(DamageDefOf.Blunt,100f,5f,instigator:Caster));
            check(victim.Dead,"Combat victim killed");
        }

        try
        {
            Prepare(this);
            Prepare(ally);
            int now=GenTicks.TicksGame;
            xpDay=now/60000;
            xpToday=2000;
            AwardWork(now);
            check(Today==2000 && Build.XP==0,"Legacy earnings above the new cap cause no grant or deduction");
            xpToday=0;
            for(int i=0;i<110;i++)AwardWork(now);
            check(Build.XP==200 && Today==200,"Work stops after ten qualifying hours at level one");
            Award(now,Experience.Combat,true);
            check(Build.XP==250 && Today==200,"Combat checks bypass the work limit");
            int before = Build.XP;
            check(Today == 200,"Work allowance exhausted before combat");
            var enemy = Spawn(true);
            check(enemy.HostileTo(Caster),"Pirate is hostile");
            Hit(enemy,Caster);
            check(Build.XP == before,"Hit alone gives no defeat XP");
            Defeat(enemy);
            int after = Build.XP;
            check(after > before && after-before == Experience.Defeat(enemy.kindDef.combatPower) && Today == 200,$"Defeat grants {after-before} XP past work cap");
            Finish(enemy);
            check(Build.XP == after,"No second XP award on death");

            var elite=Spawn(true);
            var eliteComp=elite.GetComp<OriginComp>();
            Prepare(eliteComp);
            before=Build.XP;
            elite.TakeDamage(new DamageInfo(DamageDefOf.Blunt,9999f,5f,instigator:Caster,
                hitPart:elite.RaceProps.body.corePart,intendedTarget:elite));
            check(elite.Dead && Build.XP-before==Experience.Defeat(elite.kindDef.combatPower,1),
                $"Classed pirate killed outright grants {Build.XP-before} XP");

            var shared = Spawn(true);
            before = Build.XP;
            int partnerBefore = ally.Build.XP;
            Hit(shared,helper);
            Hit(shared,Caster);
            Defeat(shared);
            int first = Build.XP-before, second = ally.Build.XP-partnerBefore;
            check(first > 0 && second > 0 && Math.Abs(first-second) <= 1 && first+second == Experience.Defeat(shared.kindDef.combatPower),$"Shared defeat XP {first} and {second}");
            Finish(shared);
            check(Build.XP == before+first && ally.Build.XP == partnerBefore+second,"Shared defeat paid once");

            var friendly = Spawn(false);
            before = Build.XP;
            Hit(friendly,Caster);
            Defeat(friendly);
            Finish(friendly);
            check(Build.XP == before,"Friendly down and death grant no XP");

            Build.XP=300;
            check(Build.Take(PathClass.Wizard,"","") && Build.Level==2,"Two classes share one work allowance");
            for(int i=0;i<40;i++)AwardWork(now);
            check(Build.XP==100 && Today==300 && XpSummary.Contains("+3 per work check"),
                "Same-day level-up raises only the remaining allowance, including a partial final check");
            AwardWork(now+60000);
            check(Build.XP==103 && xpToday==3 && combatToday==0,"Next day starts with the current rate");
            check(Experience.LegacyWorkToday(200)==2000 && Experience.LegacyWorkToday(17)==170,
                "Original save formats retain the old work conversion");
            build=AdventurerDraft(PathClass.Fighter,19,false,Read().Scores);
            build.XP=0;
            xpToday=0;
            for(int i=0;i<60;i++)AwardWork(now);
            check(Build.XP==2160 && Today==2160,"Six qualifying hours earn 2160 at level 19");
            for(int i=0;i<60;i++)AwardWork(now);
            check(Build.XP==3600 && Today==3600,"Level 19 cap");
            build=AdventurerDraft(PathClass.Fighter,20,false,Read().Scores);
            int bank=Build.XP;
            AwardWork(now);
            Award(now,500,true);
            check(Build.XP==bank && Today==3600,"Maximum level cannot earn more XP");
        }
        finally
        {
            build = original;
            ally.build = originalAlly;
            (xpDay,xpToday,combatToday,recentCombat,lastReward) = state;
            (ally.xpDay,ally.xpToday,ally.combatToday,ally.recentCombat,ally.lastReward) = partnerState;
            Invalidate();
            ally.Invalidate();
        }
    }
}
