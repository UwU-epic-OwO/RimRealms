using System;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // Disposable map only. Drive the normal building damage worker and spell
    // resolution paths on real definitions, without forging a pawn victim.
    internal void ProbeTrainingDummy(Action<bool,string> check){
        var map=Caster.Map;
        var def=ThingDef.Named("RimRealms_TrainingDummy");
        check(def.designationCategory?.defName=="Security" && def.blueprintDef!=null &&
            def.frameDef!=null && def.minifiedDef!=null,"Training dummy can be built and reinstalled");
        var center=GenRadial.RadialCellsAround(map.Center,65,true).First(pos=>
            GenRadial.RadialCellsAround(pos,5,true).All(cell=>cell.InBounds(map) && cell.Standable(map) &&
                !cell.Fogged(map) && cell.GetEdifice(map)==null && cell.GetFirstPawn(map)==null));
        var dummy=(TrainingDummy)ThingMaker.MakeThing(def);
        dummy.SetFaction(Faction.OfPlayer);
        GenSpawn.Spawn(dummy,center,map);
        var user=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
            tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,
            allowPregnant:false,mustBeCapableOfViolence:true,fixedBiologicalAge:25));
        GenSpawn.Spawn(user,center+IntVec3.East*5,map);
        try{
            var actor=user.GetComp<OriginComp>();
            actor.build=AdventurerDraft(PathClass.Wizard,9,false,actor.GeneratedScores().Scores);
            actor.Invalidate();
            user.drafter.Drafted=true;
            user.equipment.DestroyAllEquipment();
            bool ce=ModsConfig.IsActive("CETeam.CombatExtended");
            user.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(ThingDef.Named(ce?"Gun_PumpShotgun":"Gun_AssaultRifle")));
            if(ce){
                check(ExtendedArmor.Enabled,"CE armor integration active");
                var verb=user.equipment.PrimaryEq.PrimaryVerb;
                var ammo=AccessTools.Property(verb.GetType(),"CompAmmo").GetValue(verb);
                AccessTools.Method(ammo.GetType(),"ResetAmmoCount").Invoke(ammo,new object[]{ThingDef.Named("Ammo_12Gauge_Slug")});
            }
            check(center.GetEdifice(map)==dummy && dummy.GetFloatMenuOptions(user).Count(o=>!o.Disabled)>=2,
                "Drafted colonist can practice a strike or one burst");
            var defenses=dummy.Defenses;
            check(defenses.creature && actor.ManualTarget("bolt",dummy) && actor.ManualTarget("magicMissile",dummy) &&
                actor.PrayerTargets("hold").CanTarget(dummy) && actor.ManualTarget("chill",dummy) &&
                !actor.ManualTarget("cure",dummy) && !actor.ManualTarget("poly",dummy),
                "Creature mode accepts offensive magic without exposing healing or transformation");
            int full=dummy.HitPoints;
            dummy.TakeDamage(new DamageInfo(DamageDefOf.Blunt,15));
            int damaged=dummy.HitPoints;
            check(damaged<full && dummy.Impacts==0,"Outside damage persists and does not count as practice");
            dummy.TakeDamage(new DamageInfo(DamageDefOf.Blunt,16,.1f,-1,user));
            check(dummy.Impacts==1 && dummy.Total==16 && dummy.HitPoints==damaged,
                $"Creature practice records one raw blow without structural multipliers ({dummy.Impacts}, {dummy.Total})");
            if(ce)actor.ProbePracticeArmor(dummy,check);
            else{
                defenses.sharp=200;
                dummy.TakeDamage(new DamageInfo(DamageDefOf.Bullet,24,0,-1,user));
                check(dummy.Impacts==2 && dummy.Total==16,"200% sharp armor stops zero penetration bullets");
                dummy.TakeDamage(new DamageInfo(DamageDefOf.Bullet,24,2,-1,user));
                check(dummy.Total==40,"Penetration bypasses the matching armor layer");
                defenses.sharp=0;
            }
            dummy.ClearReadings();
            actor.build=AdventurerDraft(PathClass.Sorcerer,20,false,Enumerable.Repeat(10,6).ToArray());
            actor.unprepared=new(Pages.Select(p=>p.id));actor.toLearn=new();
            actor.spells=new SpellState();actor.Invalidate();actor.ResetPreparation();
            foreach(var id in new[]{"magicMissile","hold","disintegrate"}){
                int i=SpellLists.Index(id);
                check(actor.PlanFor(i).Fit(i,true),"Prepare "+id);
                actor.unprepared.Remove(id);
            }
            int xp=actor.Build.XP;
            bool started=actor.BeginSpell("magicMissile",1,objectTarget:dummy,aimCell:center);
            check(started && actor.ReleaseSpell() && dummy.Impacts==3 &&
                dummy.Total==3*SpellBalance.Damage("magicMissile",actor.StrikeAmount("magicMissile",1)),
                $"One real missile cast resolves exactly three hits (start {started}, {actor.CastProblem("magicMissile",1)})");
            dummy.ClearReadings();
            var originalSharp=defenses.sharp;
            defenses.sharp=200;
            actor.PracticeHit(dummy,"mindSpike",RadiantDamage,24);
            defenses.sharp=originalSharp;
            check(dummy.Impacts==1 && dummy.Total==SpellBalance.Damage("mindSpike",24) &&
                dummy.HitPoints==damaged,"Psychic practice bypasses armor and records one hit");
            dummy.ClearReadings();
            defenses.saves[(int)Ability.CON]=30;
            actor.ReleaseBlast("shatter",2,center);
            check(dummy.Impacts==1 && dummy.Total==SpellBalance.Damage("shatter",BlastDamage("shatter",2)/2) && dummy.HitPoints==damaged,
                "Shatter uses the creature save and scaled half damage exactly once");
            dummy.ClearReadings();
            defenses.saves[(int)Ability.WIS]=30;
            int slots=actor.CastSlots("hold",2);
            check(actor.OrderCast("hold",2,dummy),"Begin creature practice with a reserved slot");
            defenses.creature=false;
            check(!actor.ReleaseSpell() && actor.CastSlots("hold",2)==slots && !actor.CastingSpell,
                "Switching to building mode during warmup cancels without charging a slot");
            defenses.creature=true;
            check(actor.OrderCast("hold",2,dummy) && actor.ReleaseSpell() && dummy.Impacts==0 && actor.CastSlots("hold",2)==slots-1 &&
                dummy.GetInspectString().Contains("RR_DummyPass".Translate().ToString()) && actor.held==null,
                $"Hold Person rolls a real save without creating a captive ({actor.CastProblem("hold",2)})");
            defenses.saves[(int)Ability.DEX]=-10;
            check(actor.OrderCast("disintegrate",6,dummy) && actor.ReleaseSpell() && dummy.Impacts==1 &&
                dummy.Total==SpellBalance.Damage("disintegrate",actor.StrikeAmount("disintegrate",6)) &&
                dummy.GetInspectString().Contains("RR_DummyFail".Translate().ToString()),"Disintegrate uses the failed Dexterity save");
            check(actor.Build.XP==xp && actor.combatToday==0,"Practice awards no class XP");
            dummy.ClearReadings();
            defenses.creature=false;
            check(!actor.ManualTarget("hold",dummy) && actor.ManualTarget("magicMissile",dummy),"Building mode restores object targeting");
            var blow=dummy.TakeDamage(new DamageInfo(DamageDefOf.Blunt,16,.1f,-1,user));
            check(blow.totalDamageDealt>0 && dummy.Total==blow.totalDamageDealt && dummy.HitPoints==damaged,
                "Building mode reports worker damage and restores only the practice hit");
            dummy.TakeDamage(new DamageInfo(DamageDefOf.Blunt,5000));
            check(dummy.Destroyed,"The dummy cannot withstand lethal damage");
        }finally{
            if(!dummy.Destroyed)dummy.Destroy();
            user.Destroy();
        }
    }

    void ProbePracticeArmor(TrainingDummy dummy,Action<bool,string> check){
        var profile=dummy.Defenses;
        var body=ThingDefOf.Human.race.body.corePart;
        var direct=AccessTools.DeclaredMethod(AccessTools.TypeByName("CombatExtended.ArmorUtilityCE"),"GetAfterArmorDamage");
        var victim=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
            tile:Caster.Map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,fixedBiologicalAge:25));
        GenSpawn.Spawn(victim,CellFinder.RandomClosewalkCellNear(Caster.Position,Caster.Map,5),Caster.Map);
        try{
            victim.apparel.DestroyAll();
            victim.GetComp<OriginComp>().CastBoon("barkskin",victim,2);
            profile.ceSharp=Barkskin.Rating(StatDefOf.ArmorRating_Sharp);
            profile.ceBlunt=Barkskin.Rating(StatDefOf.ArmorRating_Blunt);
            profile.heat=(int)Math.Round(100*Barkskin.Rating(StatDefOf.ArmorRating_Heat));
            void Compare(DamageDef def,float ap,string page=null){
                var hit=new DamageInfo(def,36,ap,-1,Caster,body);
                DamageInfo reference;
                using(var tag=page==null?null:TypedResistance.Spell(victim,Caster,def,page))
                    reference=(DamageInfo)direct.Invoke(null,new object[]{hit,victim,body,false,false,false});
                float measured;
                using(var tag=page==null?null:TypedResistance.Spell(dummy,Caster,def,page))
                    measured=dummy.Measure(Caster,hit);
                check(Math.Abs(reference.Amount-measured)<.001f,
                    $"CE {def} AP {ap} {page} matched pawn torso {reference.Amount} vs {measured} ({profile.Summary})");
            }
            Compare(DamageDefOf.Blunt,1);
            Compare(DamageDefOf.Blunt,12);
            Compare(DamageDefOf.Blunt,.45f,"shatter");
            Compare(DamageDefOf.Burn,0,"fireball");
            Compare(DamageDefOf.Cut,.15f,"daggers");
            var slug=ThingDef.Named("Bullet_12Gauge_Slug");
            var info=new DamageInfo(slug.projectile.damageDef,30,8,-1,Caster,null,slug);
            profile.ceSharp=4;profile.ceBlunt=0;
            float partial=dummy.Measure(Caster,info);
            profile.ceBlunt=300;
            float protectedHit=dummy.Measure(Caster,info);
            check(partial>protectedHit && Math.Abs(protectedHit-15)<.01f,$"CE partial penetration counts blunt trauma once ({partial} vs {protectedHit})");
            profile.ceSharp=20;
            float blocked=dummy.Measure(Caster,info);
            check(blocked<protectedHit,$"CE thick armor stops the slug ({blocked})");
            info.SetIgnoreArmor(true);
            check(dummy.Measure(Caster,info)==30,"CE respects ignored armor");
        }finally{victim.Destroy();profile.Copy(new DummyDefenses());}
    }
}
