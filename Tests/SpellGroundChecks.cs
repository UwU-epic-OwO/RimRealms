using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeGroundTargetingAndIgnition(Action<bool,string> check){
        var saved=(build,usedCharges,spells,divineReady,unprepared,toLearn,policies,reactionUntil,pausedAutomation);
        var stance=Caster.stances.curStance;
        // An incidental native attack cooldown survives SetStance. These
        // are independent casts on the same paused tick, not a combat rotation.
        void ResetPose()=>Caster.stances.curStance=new Stance_Mobile(){stanceTracker=Caster.stances};
        var spawned=new List<Pawn>();
        var created=new List<Thing>();
        var firesBefore=new HashSet<int>();
        try{
            foreach(var fire in Caster.Map.listerThings.ThingsOfDef(ThingDefOf.Fire))firesBefore.Add(fire.thingIDNumber);
            build=OriginComp.AdventurerDraft(PathClass.Sorcerer,20,false,Enumerable.Repeat(10,6).ToArray());
            if(build==null)throw new Exception("Ground targeting probe Sorcerer draft");
            usedCharges=null;spells=new SpellState();divineReady=null;toLearn=null;policies=new();reactionUntil=0;pausedAutomation=false;
            unprepared=new(Pages.Select(p=>p.id));toLearn=new();Invalidate();ResetPose();ResetPreparation();
            string[] prepared={"iceKnife","chainLightning","slow","bolt","frostRay","acidSplash","magicMissile","chromaticOrb","fireStorm","meteorSwarm","coneCold","sunbeam","prismSpray","burningHands","colorSpray","fear","sleep","confusion","synapticStatic"};
            foreach(string id in prepared){
                int index=SpellLists.Index(id);
                if(!PlanFor(index).Fit(index,true))throw new Exception("Ground targeting probe could not prepare "+id);
                unprepared.Remove(id);
            }

            check(PrayerHint("slow",false)==null && PrayerHint("sleep",false)==null,
                "Point control spells remain available without a hostile pawn");
            check(SpellBalance.IgnitesGroundCell("strike") && SpellBalance.IgnitesGroundCell("delayedFireball") &&
                SpellBalance.IgnitesGroundCell("wallFire") && !SpellBalance.IgnitesGroundCell("faerieFire"),
                "Flame Strike and lingering flames can ignite, Faerie Fire cannot");
            var aim=IntVec3.Invalid;
            // RimWorld's radial helper returns the whole disc. Select a point 10 cells
            // away so the caster is outside an 8-cell blast and is not downed by the test.
            foreach(var cell in GenRadial.RadialCellsAround(Caster.Position,10,true)
                .Where(c=>c.DistanceToSquared(Caster.Position)>=100).OrderByDescending(c=>c.DistanceToSquared(Caster.Position))){
                if(!cell.InBounds(Caster.Map) || cell.Fogged(Caster.Map) || cell.Roofed(Caster.Map) ||
                    !GenSight.LineOfSight(Caster.Position,cell,Caster.Map,true))continue;
                aim=cell;break;
            }
            if(!aim.IsValid)throw new Exception("Ground targeting probe found no open aim cell");

            var near=GenRadial.RadialCellsAround(Caster.Position,4,false).First(c=>c.InBounds(Caster.Map) &&
                !c.Fogged(Caster.Map) && GenSight.LineOfSight(Caster.Position,c,Caster.Map,true));
            string[] pointStrikes={"divineWord","eruptEarth","tidalWave","vitriolicSphere","circleDeath","freezingSphere","moonbeam","callLightning","fireStorm","tsunami","meteorSwarm","weird","stormVengeance"};
            string[] directional={"burningHands","coneCold","prismSpray","gustWind","sunbeam"};
            string[] projectiles={"iceKnife","chainLightning","starryWisp","thornWhip","eldritch","frostRay","acidSplash","poisonSpray","produceFlame","magicMissile","chromaticOrb","acidArrow","sorcerousBurst","sicknessRay"};
            foreach(string id in pointStrikes)
                check(StrikeAreaPoint(id) && StrikePointValid(id,aim),$"Area strike can choose a world point: {id}");
            foreach(string id in directional)
                check(StrikeDirectional(id) && StrikePointValid(id,near),$"Cone/beam can choose a direction: {id}");
            foreach(string id in projectiles)
                check(StrikeProjectile(id) && StrikePointValid(id,near) && ProjectileAttack(id),$"Projectile can choose a world cell: {id}");
            check(!StrikeGroundCast("mindWhip") && !StrikeGroundCast("tollDead") && !StrikeGroundCast("scorchingSmite"),
                "Creature-only mental spells and weapon smites are not mislabeled as ground attacks");
            foreach(string id in new[]{"slow","antipathy","sleep","entangle","hypnoticPattern","confusion","synapticStatic","forcecage","colorSpray","fear"})
                check(ControlGroundCast(id) && ControlPointValid(id,aim),$"D&D point/cone control spell accepts an aimed world cell: {id}");
            check(!ControlGroundCast("dominatePerson") && !ControlGroundCast("hex") && !ControlGroundCast("holdMonster"),
                "Single-creature control spells remain single-creature targets");

            Pawn Spawn(PawnKindDef kind,Faction faction,IntVec3 cell,bool exposed=false){
                var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind,faction,tile:Caster.Map.Tile,
                    forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,mustBeCapableOfViolence:true,fixedBiologicalAge:25,
                    forcedXenotype:exposed && ModsConfig.BiotechActive?XenotypeDefOf.Baseliner:null));
                // A randomly armored pirate may legitimately take no damage. These
                // two checks require an actual wound, regardless of the hit location.
                if(exposed)p.apparel.DestroyAll();
                if(!cell.Standable(Caster.Map) || cell.GetFirstPawn(Caster.Map)!=null || cell.Fogged(Caster.Map))throw new Exception("Ground targeting probe cell unavailable");
                GenSpawn.Spawn(p,cell,Caster.Map);spawned.Add(p);return p;
            }

            // A real cast, not only a classifier: the centre is empty, but a creature just inside it is hit.
            var outer=GenRadial.RadialCellsAround(aim,2,true).Where(c=>c!=aim && c.Standable(Caster.Map) &&
                c.GetFirstPawn(Caster.Map)==null && !c.Fogged(Caster.Map)).OrderByDescending(c=>c.DistanceToSquared(Caster.Position)).First();
            var stormVictim=Spawn(PawnKindDefOf.Pirate,Faction.OfPirates,outer,exposed:true);
            stormVictim.health.overrideDeathOnDownedChance=0f;
            stormVictim.health.AddHediff(HediffDefOf.Anesthetic);
            check(stormVictim.Downed && !stormVictim.Dead && stormVictim.Spawned,"Downed Fire Storm target is alive");
            check(AreaRule.FireStorm.Resolve(Caster.Map,aim).Contains(stormVictim.Position),"Fire Storm victim is inside the exposed footprint");
            float stormBefore=stormVictim.health.summaryHealth.SummaryHealthPercent;
            bool stormStart=BeginSpell("fireStorm",7,null,aimCell:aim),stormRelease=stormStart && ReleaseSpell();
            check(stormStart && stormRelease && !StrikeFocused && !CastingSpell &&
                (stormVictim.Destroyed || stormVictim.Dead || stormVictim.health.summaryHealth.SummaryHealthPercent<stormBefore),
                $"Fire Storm resolves at a ground point with no creature at its centre and burns a creature within its area (start {stormStart}, release {stormRelease}, focus {StrikeFocused}, casting {CastingSpell}, problem {CastProblem("fireStorm",7)}, aim {aim} victim {stormVictim.thingIDNumber} health {stormBefore} -> {stormVictim.health.summaryHealth.SummaryHealthPercent})");
            EndConcentration();spells=new SpellState();divineReady=null;ResetPose();

            var enemy=Spawn(PawnKindDefOf.Pirate,Faction.OfPirates,Caster.Position+new IntVec3(2,0,0),exposed:true);
            float before=enemy.health.summaryHealth.SummaryHealthPercent;
            bool coneStart=BeginSpell("burningHands",1,null,aimCell:enemy.Position),coneRelease=coneStart && ReleaseSpell();
            check(coneStart && coneRelease && !CastingSpell && (enemy.Dead || enemy.health.summaryHealth.SummaryHealthPercent<before),
                $"Burning Hands fires in the selected direction and actually hits a creature in that cone without being aimed at a pawn (start {coneStart}, release {coneRelease}, casting {CastingSpell}, problem {CastProblem("burningHands",1)}, before {before}, after {(enemy.Dead?"dead":enemy.health.summaryHealth.SummaryHealthPercent.ToString())}, position {enemy.Position}, caster {Caster.Position}, cells {StrikeEffectCells("burningHands",enemy.Position).Count}, contains {StrikeEffectCells("burningHands",enemy.Position).Contains(enemy.Position)}, enemySpawned {enemy.Spawned}, downed {enemy.Downed}, lineage {LineageReady}, formBlock {FormBlocksCasting}, raging {Raging}, casterDead {Caster.Dead}, casterDowned {Caster.Downed}, stun {Caster.stances.stunner.Stunned}, health {Caster.health.summaryHealth.SummaryHealthPercent})");
            EndConcentration();spells=new SpellState();divineReady=null;ResetPose();

            // An adjacent pirate can trigger melee recovery during spawn. Keep
            // this ranged targeting check outside melee reach and reset after setup.
            var downCell=GenRadial.RadialCellsAround(Caster.Position,5,false).First(c=>c.InBounds(Caster.Map) &&
                c.DistanceToSquared(Caster.Position)>=16 && c.Standable(Caster.Map) && !c.Fogged(Caster.Map) && c.GetFirstPawn(Caster.Map)==null &&
                GenSight.LineOfSight(Caster.Position,c,Caster.Map,true));
            var down=Spawn(PawnKindDefOf.Pirate,Faction.OfPirates,downCell,exposed:true);
            down.health.overrideDeathOnDownedChance=0f;
            down.health.AddHediff(HediffDefOf.Anesthetic);
            check(down.Downed && !down.Dead && down.Spawned,"Downed Magic Missile target is alive");
            SetMode("magicMissile",AutoMode.Eager);
            check(!AutoOffenseCandidate("magicMissile",down),"Auto skips a downed target");
            check(ManualTarget("magicMissile",down),"Manual Magic Missile accepts downed target at "+downCell);
            ResetPose();
            var problem=CastProblem("magicMissile",1);
            check(problem==null,"Spell ready after target setup ("+Caster.stances.curStance.GetType().Name+", "+(problem??"ready")+")");
            check(OrderCast("magicMissile",1,down),"Manual Magic Missile starts on downed target");
            check(ReleaseSpell(),"Manual Magic Missile reaches release on a downed target while autocast skips it");
            spells=new SpellState();divineReady=null;ResetPose();
            var bushDef=ThingDef.Named("Plant_Bush");
            var bushCell=Caster.Map.AllCells.Where(c=>c!=Caster.Position && c.InBounds(Caster.Map) && !c.Fogged(Caster.Map) &&
                Caster.Position.InHorDistOf(c,8) && GenSight.LineOfSight(Caster.Position,c,Caster.Map,true) &&
                c.GetEdifice(Caster.Map)==null && c.GetFirstPawn(Caster.Map)==null &&
                !c.GetThingList(Caster.Map).Any(t=>t.def.category==ThingCategory.Plant)).OrderBy(c=>c.DistanceToSquared(Caster.Position)).First();
            var bush=ThingMaker.MakeThing(bushDef);GenSpawn.Spawn(bush,bushCell,Caster.Map);created.Add(bush);
            check(ValidAttackObject("bolt",bush) && ManualTarget("bolt",bush) && ValidAttackObject("frostRay",bush),
                "Projectile attacks accept a real bush/plant without requiring building hit points");
            bool bushStart=BeginSpell("frostRay",0,null,aimCell:bush.Position,objectTarget:bush);
            check(bushStart && spells.objectTarget==bush && spells.destination==bush.Position,
                "Ray of Frost persists a clicked bush as its physical projectile target through warmup");
            CancelCast();spells=new SpellState();divineReady=null;ResetPose();

            int groundBoltCount=Caster.Map.listerThings.ThingsOfDef(ThingDef.Named("RimDND_FireBolt")).Count;
            bool boltStart=BeginSpell("bolt",0,null,aimCell:aim),boltRelease=boltStart && ReleaseSpell();
            int launched=Caster.Map.listerThings.ThingsOfDef(ThingDef.Named("RimDND_FireBolt")).Count-groundBoltCount;
            check(boltStart && boltRelease && launched>0 && !CastingSpell &&
                Caster.Map.listerThings.ThingsOfDef(ThingDef.Named("RimDND_FireBolt")).OfType<ArcaneBolt>()
                    .Any(b=>b.intendedTarget.Cell==aim),
                "Fire Bolt launches a real projectile at an empty ground cell");
            foreach(var bolt in Caster.Map.listerThings.ThingsOfDef(ThingDef.Named("RimDND_FireBolt")).Skip(groundBoltCount).ToArray())created.Add(bolt);
            spells=new SpellState();divineReady=null;ResetPose();

            foreach(string id in new[]{"slow","iceKnife","chainLightning","acidSplash","magicMissile","chromaticOrb","fireStorm","meteorSwarm","coneCold","sunbeam","prismSpray","colorSpray","fear","sleep","confusion","synapticStatic"}){
                int index=SpellLists.Index(id),rank=Pages[index].rank;
                check(AvailablePage(index),$"Ground probe fixture knows {id}");
                if(!AvailablePage(index))continue;
                var point=ManualRange(id)<10?near:aim;
                bool started=BeginSpell(id,rank,null,aimCell:point),released=started && ReleaseSpell();
                check(started && released,"Ground/directional cast reaches release: "+id+(started?"":" · "+CastProblem(id,rank)));
                if(id=="sunbeam"){
                    check(StrikeFocused && strikePoint==point,"Sunbeam retains its selected direction after warmup");
                    CastStrike("frostRay",null,0,true,near);
                    strikeNext=PowerTick;
                    TickStrikeSpells();
                    check(StrikeFocused && strikePoint==point && strikeNext>PowerTick,"Casting another spell preserves Sunbeam's follow-up pulse");
                }
                EndConcentration();spells=new SpellState();divineReady=null;ResetPose();
            }
            build=OriginComp.AdventurerDraft(PathClass.Wizard,20,false,Enumerable.Repeat(10,6).ToArray());
            unprepared=new(Pages.Select(p=>p.id));toLearn=new();Invalidate();divineReady=null;spells=new SpellState();ResetPose();ResetPreparation();
            int cage=SpellLists.Index("forcecage");
            if(!PlanFor(cage).Fit(cage,true))throw new Exception("Ground targeting probe could not prepare forcecage");
            unprepared.Remove("forcecage");
            check(AvailablePage(cage) && BeginSpell("forcecage",7,null,aimCell:aim) && ReleaseSpell(),
                "Forcecage can be anchored at a ground cell without a creature in it");
            EndConcentration();spells=new SpellState();divineReady=null;ResetPose();

            // Verify the new ignition path on real spawned wood, away from the centre.
            var center=IntVec3.Invalid;
            int best=-1;
            foreach(var c in GenRadial.RadialCellsAround(Caster.Position,12,true)){
                if(c==Caster.Position || !c.InBounds(Caster.Map) || c.Fogged(Caster.Map) ||
                    c.ContainsStaticFire(Caster.Map) || c.GetThingList(Caster.Map).Count!=0 ||
                    FireUtility.ChanceToStartFireIn(c,Caster.Map)>0)continue;
                var score=GenRadial.RadialCellsAround(c,4,true).Count(x=>x.InBounds(Caster.Map) && !x.Fogged(Caster.Map) &&
                    x.GetEdifice(Caster.Map)==null && FireUtility.ChanceToStartFireIn(x,Caster.Map)<=0);
                if(score>best){center=c;best=score;}
                if(score>=18)break;
            }
            if(!center.IsValid)throw new Exception("Ignition probe found no area");
            var cells=BlastCells("fireball",center).Where(c=>c.DistanceToSquared(center)>=5 && c.GetEdifice(Caster.Map)==null).Take(28).ToArray();
            foreach(var c in cells){
                var log=ThingMaker.MakeThing(ThingDefOf.WoodLog);log.stackCount=1;GenSpawn.Spawn(log,c,Caster.Map);created.Add(log);
            }

            var beforeBlast=Caster.Map.listerThings.ThingsOfDef(ThingDefOf.Fire).Select(f=>f.thingIDNumber).ToHashSet();
            check(FireUtility.ChanceToStartFireIn(center,Caster.Map)<=0,"Fireball centre is nonflammable before impact");
            ReleaseBlast("fireball",3,center);
            var newFires=Caster.Map.listerThings.ThingsOfDef(ThingDefOf.Fire).Where(f=>!beforeBlast.Contains(f.thingIDNumber)).ToArray();
            int distinct=newFires.Where(f=>f.Position.InHorDistOf(center,4)).Select(f=>f.Position).Distinct().Count();
            check(distinct>=3 && newFires.Any(f=>f.Position!=center),
                $"Fireball ignites across its footprint, not just the centre tile (new fires {newFires.Length}, distinct {distinct})");
            check(!newFires.Any(f=>f.Position==center),
                "Fireball never forces a flame onto a nonflammable centre cell");

            var weakCell=GenRadial.RadialCellsAround(center,6,true).First(c=>c.InBounds(Caster.Map) && !c.Fogged(Caster.Map) && c.GetEdifice(Caster.Map)==null);
            var weakLog=ThingMaker.MakeThing(ThingDefOf.WoodLog);weakLog.stackCount=1;GenSpawn.Spawn(weakLog,weakCell,Caster.Map);created.Add(weakLog);
            int weakBefore=Caster.Map.listerThings.ThingsOfDef(ThingDefOf.Fire).Count;
            for(int i=0;i<40;i++)SpellIgnition.IgniteArea("heatMetal",new[]{weakCell},Caster.Map,Caster);
            check(Caster.Map.listerThings.ThingsOfDef(ThingDefOf.Fire).Count==weakBefore,"Heat Metal remains unable to seed fire even when called repeatedly");
        }finally{
            try{EndConcentration();}catch{}
            foreach(var f in Caster.Map?.listerThings.ThingsOfDef(ThingDefOf.Fire).Where(f=>!firesBefore.Contains(f.thingIDNumber)).ToArray()??Array.Empty<Fire>())
                if(f.Spawned&&!f.Destroyed)f.Destroy();
            foreach(var t in created)if(t!=null&&t.Spawned&&!t.Destroyed)t.Destroy();
            foreach(var p in spawned)if(!p.Destroyed)p.Destroy();
            (build,usedCharges,spells,divineReady,unprepared,toLearn,policies,reactionUntil,pausedAutomation)=saved;
            CancelCast();Caster.stances.curStance=stance;Invalidate();
        }
    }
}
