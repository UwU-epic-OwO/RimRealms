using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    void ProbeRaidReactions(Action<bool,string> check,Func<int,int,bool,Pawn> spawn){
        var settings=RimDndMod.Settings;
        int oldActivity=settings.enemyAbilityActivity,oldCap=settings.enemySpellCap;
        try{
            settings.enemyAbilityActivity=1;
            settings.enemySpellCap=9;
            var enemy=spawn(0,0,true).GetComp<OriginComp>();
            var attacker=spawn(4,0,false);
            var player=attacker.GetComp<OriginComp>();
            check(enemy.MakeAdventurer(PathClass.Wizard,12,"Evocation") && enemy.Prepared("shield") &&
                enemy.Prepared("magicalSilence") && !enemy.CanAutomate,"Undrafted raider has both reactions without player automation");
            int slots=enemy.SlotsLeft(1);
            bool blocked=false;
            var graze=new DamageInfo(DamageDefOf.Bullet,4,0,-1,attacker);
            enemy.ShieldHit(ref graze,ref blocked,true);
            check(!blocked && enemy.SlotsLeft(1)==slots,"Raider ignores a glancing hit");
            var heavy=new DamageInfo(DamageDefOf.Bullet,26,0,-1,attacker);
            settings.enemySpellCap=0;
            enemy.ShieldHit(ref heavy,ref blocked,true);
            check(!blocked && !enemy.Shielded,"Cantrip-only cap blocks even immediate Shield");
            settings.enemySpellCap=9;
            enemy.Ledger.hasteUntil=PowerTick+300;
            enemy.ShieldHit(ref heavy,ref blocked,true);
            check(blocked && enemy.Shielded && enemy.SlotsLeft(1)==slots-1 &&
                enemy.Ledger.shield==ShieldCapacity-26 && enemy.HasteConcentrationActive,
                "Enemy Shield pays once, blocks the triggering shot and preserves concentration");
            player.spells=new SpellState{cast="ray",target=enemy.Caster,rank=2,release=PowerTick+90};
            check(!enemy.RaidCounterIncoming(),"Shield locks the shared reaction against Counterspell");
            enemy.reactionUntil=0;
            enemy.spells.shieldUntil=0;
            enemy.spells.nextRaidCast=PowerTick+240;
            int counter=enemy.SlotsLeft(3);
            check(enemy.RaidCounterIncoming() && enemy.spells.adventurerCast && enemy.ReleaseSpell() &&
                enemy.SlotsLeft(3)==counter-1 && enemy.reactionUntil==PowerTick+360 &&
                enemy.spells.nextRaidCast==PowerTick+240 && enemy.HasteConcentrationActive,
                "Counterspell leaves the attack timer and concentration intact, even on a save");
            check(enemy.Mode("shield")==AutoMode.Off && enemy.Mode("magicalSilence")==AutoMode.Off,
                "Hostile spell reactions leave recruitable player settings untouched");
            player.CancelCast();
            var warlock=spawn(0,2,true).GetComp<OriginComp>();
            check(warlock.MakeAdventurer(PathClass.Warlock,11,"Fiend") && warlock.Prepared("rebuke"),"Warlock has Hellish Rebuke");
            var wound=new DamageInfo(DamageDefOf.Bullet,22,0,-1,attacker);
            int pact=warlock.PactUsed;
            warlock.RecordRebuke(wound,22);
            check(warlock.spells?.cast=="rebuke" && warlock.spells.target==attacker && warlock.ReleaseSpell() &&
                warlock.PactUsed==pact+1 && warlock.reactionUntil==PowerTick+360,
                "Raider returns fire with the original attacker as target, spending one Pact slot and reaction");
        }finally{
            settings.enemyAbilityActivity=oldActivity;
            settings.enemySpellCap=oldCap;
        }
    }

    void ProbeSharedReaction(Action<bool,string> check,Pawn enemy,OriginComp foe){
        var saved=(build,spells,divineReady,unprepared,toLearn,policies,reactionUntil,pausedAutomation,featDisabled);
        var stance=Caster.stances.curStance;
        bool fire=Caster.drafter.FireAtWill,drafted=Caster.Drafted;
        try{
            // The focused cooldown probe starts with a civilian. Player automation
            // requires a drafted caster, even for reactions while holding fire.
            Caster.drafter.Drafted=true;
            Caster.drafter.FireAtWill=false;
            build=new Progression{XP=355000};
            const PathClass path=PathClass.Wizard;
            for(int n=1;n<=8;n++)
                if(!build.Take(path,build.NeedsTraining(path)?build.AvailableTrainings(path).First():"","",
                    n==3?"Evocation":"",null,n==4?"War Caster":n==8?"Spell Sniper":""))
                    throw new Exception("Reaction probe wizard "+n);
            const string counter="magicalSilence";
            spells=new SpellState();
            policies=new();
            divineReady=null;
            toLearn=null;
            featDisabled=null;
            pausedAutomation=false;
            unprepared=new(Pages.Where(p=>p.id!=counter && p.id!="shield" && p.id!="shockGrasp").Select(p=>p.id));
            ResetPreparation();
            reactionUntil=0;
            Caster.stances.SetStance(new Stance_Mobile());
            check(ManualRange("bolt")==36 && ManualRange("frostRay")==24 && ManualRange("shockGrasp")==1.5f &&
                ManualRange("cure")==1.5f && ManualRange("hold")==BaseSpellRange("hold"),"Spell Sniper changes only single ranged attacks");
            SetMode("bolt",AutoMode.Eager);
            check(AutoReach("bolt")==36 && !NeedsVoice(counter) && NeedsHands(counter),"Sniper eager range and somatic counter");
            SetMode("bolt",AutoMode.Off);
            SetMode(counter,AutoMode.Balanced);
            foe.spells=new SpellState{cast="ray",target=Caster,rank=2,release=PowerTick+180};
            check(CanAutomate && Prepared(counter) && Prepared("shockGrasp"),
                "Drafted reaction caster has Counterspell and Shocking Grasp ready");
            check(CounterIncoming(),"Counterspell starts automatically against an incoming spell");
            check(RaiseShield() && !ReleaseSpell() && spells.Used(3)==0 && foe.CastingSpell,
                "Shield during Counterspell consumes the reaction without losing the counter slot");
            check(!CounterIncoming() && !BeginSpell(counter,3,enemy),"Both Counterspell controls respect the spent reaction");
            reactionUntil=0;
            spells=new SpellState();
            check(!CastingSpell,"Counterspell lost to Shield leaves no spell in progress");
            // Advance to the next idle reaction window without ticking the entire map.
            Caster.stances.SetStance(new Stance_Mobile());
            var problem=CastProblem(counter,3)+" / "+Caster.stances.curStance.GetType().Name;
            bool started=BeginSpell(counter,3,enemy);
            bool released=started && ReleaseSpell();
            check(released && reactionUntil==PowerTick+360 && spells.Used(3)==1 &&
                !RaiseShield(),$"Manual Counterspell (start {started}, release {released}, reason {problem}, reaction {reactionUntil-PowerTick}, slots {spells.Used(3)}, foe casting {foe.CastingSpell})");
            SetMode("shockGrasp",AutoMode.Eager);
            check(!TryWarCantrip(enemy),"War Caster cannot reuse a spent reaction");
            reactionUntil=0;
            pausedAutomation=true;
            check(!TryWarCantrip(enemy),"Pausing automation stops War Caster");
            pausedAutomation=false;
            Caster.stances.SetStance(new Stance_Mobile());
            check(TryWarCantrip(enemy) && !CastingSpell && reactionUntil==PowerTick+360 &&
                divineReady["shockGrasp"]==PowerTick+180 && spells.Used(3)==1,"War Caster releases an enabled cantrip immediately and respects its cooldown");
        }finally{
            (build,spells,divineReady,unprepared,toLearn,policies,reactionUntil,pausedAutomation,featDisabled)=saved;
            Caster.drafter.Drafted=drafted;
            Caster.drafter.FireAtWill=fire;
            Caster.stances.SetStance(stance);
            ResetPreparation();
        }
    }

    internal void ProbeTargetingRules(Action<bool,string> check){
        var saved=(build,usedCharges,spells,divineReady,unprepared,toLearn,policies,reactionUntil,pausedAutomation);
        var stance=Caster.stances.curStance;
        var spawned=new System.Collections.Generic.List<Pawn>();
        Thing wall=null;
        try{
            build=OriginComp.AdventurerDraft(PathClass.Wizard,20,false,Enumerable.Repeat(10,6).ToArray());
            if(build==null)throw new Exception("Targeting probe Wizard draft");
            usedCharges=null;spells=new SpellState();divineReady=null;toLearn=null;policies=new();reactionUntil=0;pausedAutomation=false;
            unprepared=new(Pages.Select(p=>p.id));ResetPreparation();
            foreach(string id in new[]{"haste","armor","bolt","ray"}){
                int index=SpellLists.Index(id);
                if(PlanFor(index).Fit(index,true))unprepared.Remove(id);
                check(Prepared(id),"Targeting probe prepared "+id);
            }
            Invalidate();Caster.stances.SetStance(new Stance_Mobile());
            Pawn Spawn(PawnKindDef kind,Faction faction,int offset){
                var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind,faction,tile:Caster.Map.Tile,
                    forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,mustBeCapableOfViolence:true,fixedBiologicalAge:25));
                var cell=Caster.Position+new IntVec3(offset,0,0);
                if(!cell.Standable(Caster.Map) || cell.GetFirstPawn(Caster.Map)!=null || cell.Fogged(Caster.Map))throw new Exception("Targeting probe cell unavailable");
                GenSpawn.Spawn(p,cell,Caster.Map);spawned.Add(p);return p;
            }
            var enemy=Spawn(PawnKindDefOf.Pirate,Faction.OfPirates,2);
            var ally=Spawn(PawnKindDefOf.Colonist,Faction.OfPlayer,3);
            var allyComp=ally.GetComp<OriginComp>();
            allyComp.build=OriginComp.AdventurerDraft(PathClass.Fighter,5,false,Enumerable.Repeat(10,6).ToArray());
            allyComp.Invalidate();
            var foe=enemy.GetComp<OriginComp>();
            enemy.health.AddHediff(HediffDefOf.Anesthetic);
            ally.health.AddHediff(HediffDefOf.Anesthetic);
            check(enemy.Downed && ally.Downed,"Targeting probe enemies and allies are actually downed");
            check(ManualTarget("magicMissile",enemy) && !AutoOffenseCandidate("magicMissile",enemy),
                "Manual Magic Missile accepts a downed enemy while auto target search still skips them");
            check(ManualTarget("guiding",enemy),"Manual Guiding Bolt accepts a downed enemy");
            check(ManualTarget("bless",ally),"Manual Bless accepts a downed willing ally");
            check(HasteTarget(ally) && ManualTarget("haste",ally) && !ManualTarget("haste",enemy),
                "Haste targets a willing downed ally and rejects an enemy");
            var map=Caster.Map;
            var near=ally.Position;
            var effect=SpellBursts.PrayerAt(ally);
            check(effect.Map==map && effect.Position==ally.DrawPos,"Prayer impact snapshots the beneficiary’s visible position");
            int sounds=CombatFeedback.SoundSequence;
            effect.Play("sacred",applied:false);
            effect.Play("sacred",audible:false);
            check(CombatFeedback.SoundSequence==sounds+1,"A blocked prayer and a silent twin emit one release sound");
            allyComp.cloakEnd=PowerTick+60;
            check(SpellBursts.PrayerAt(ally).Map==null,"A concealed recipient leaves no impact marker");
            allyComp.cloakEnd=0;
            var far=GenRadial.RadialCellsAround(Caster.Position,30,false).First(c=>c.InBounds(map) && !c.Fogged(map) &&
                c.Standable(map) && c.GetFirstPawn(map)==null && !c.InHorDistOf(Caster.Position,ManualRange("haste")));
            foreach(var (id,rank) in new[]{("haste",3),("armor",1)}){
                int available=CastSlots(id,rank);
                var command=SpellActions(true,TrayKind.Spells).Single(a=>a.Id==id);
                check(command.Description.Contains(SpellRange(id)) && SpellRange(id).Contains(ManualRange(id).ToString()) &&
                    !command.Description.Contains("RR_FireRange".Translate(ManualRange("bolt")).ToString()),
                    "Beneficial spell range and tray agree without a fire warning "+id);
                check(BeginSpell(id,rank,ally),"Begin ally buff "+id);
                ally.Position=far;
                ally.Notify_Teleported();
                check(!ReleaseSpell() && !CastingSpell && CastSlots(id,rank)==available && Cooldown(id)==0 &&
                    !allyComp.Armored && !allyComp.Hasted && !BeginSpell(id,rank,ally),
                    "Out-of-range ally refunds "+id+" and cannot start another cast");
                ally.Position=near;
                ally.Notify_Teleported();
                check(BeginSpell(id,rank,ally),"Retry ally buff "+id);
                spells.target=null; // missing reference on load
                check(!ReleaseSpell() && !CastingSpell && CastSlots(id,rank)==available && Cooldown(id)==0 &&
                    !Armored && !Hasted && !HasteConcentrationActive,"Lost recipient never redirects "+id+" to caster");
            }
            float before=enemy.health.summaryHealth.SummaryHealthPercent;
            CastStrike("magicMissile",enemy,1,true);
            check(enemy.Dead || enemy.health.summaryHealth.SummaryHealthPercent<before,
                "Manual spell damage resolves against a downed enemy");
            bool hasteStarted=BeginSpell("haste",3,ally,false),hasteReleased=hasteStarted && ReleaseSpell();
            check(hasteReleased && !CastingSpell && allyComp.Hasted && !Hasted &&
                Math.Abs(allyComp.PowerFactor("MoveSpeed")-2f)<.001f && allyComp.spells.hasteSource==Caster,
                "Casting Haste grants the ally, not the caster, the self-haste stat profile");
            check(!FocusFree && FocusName=="Haste" && allyComp.FocusFree && allyComp.FocusName==null &&
                CastProblem("hold",2,automatic:true)=="RR_KeepFocus".Translate().ToString() &&
                spells.hasteUntil-PowerTick==HasteTicks && Duration("haste")=="20 seconds",
                "Haste on an ally blocks automatic replacement and marks concentration only on the caster");
            allyComp.CheckConcentration(24);
            check(allyComp.Hasted && !FocusFree,"Damage to a beneficiary cannot break the caster’s Haste");
            check(!HasteTarget(ally) && !BeginSpell("haste",3,ally,false),"Haste cannot stack on an already hasted ally");
            EndConcentration();
            check(!allyComp.Hasted && Math.Abs(allyComp.PowerFactor("MoveSpeed")-1f)<.001f,
                "Ending the caster’s concentration ends Haste on the ally");
            spells.hasteUntil=PowerTick+HasteTicks+360;
            check(!allyComp.Hasted,"A later concentration deadline cannot revive a stale Haste grant");
            EndConcentration();
            check(FormCandidate("poly",ally) && ManualTarget("poly",ally),
                "Polymorph accepts a downed willing ally as a valid body");
            allyComp.build=null;allyComp.Invalidate();
            check(ArmorTarget(ally) && BeginSpell("armor",1,ally,false) && ReleaseSpell() && allyComp.Armored && !Armored,
                "Mage Armor protects a willing non-classed ally, not only the caster");
            allyComp.build=OriginComp.AdventurerDraft(PathClass.Fighter,5,false,Enumerable.Repeat(10,6).ToArray());allyComp.Invalidate();

            var wallDef=ThingDef.Named("Wall");
            wall=ThingMaker.MakeThing(wallDef,ThingDefOf.Steel);
            GenSpawn.Spawn(wall,Caster.Position+new IntVec3(0,0,2),Caster.Map);
            wall.SetFaction(Faction.OfPlayer);
            check(GroundTarget("shatter",wall.Position) && GroundTarget("fireball",wall.Position) && SpecialSite("disintegrate","breach",wall.Position),
                "Shatter and Fireball can aim directly at a wall and Disintegrate can breach it");
            check(ManualTarget("bolt",wall),"Fire Bolt accepts a visible building as an object target");
            check(ManualTarget("ray",wall),"Scorching Ray accepts a visible building as an object target");
            Caster.stances.SetStance(new Stance_Mobile());spells.boltReady=0;
            int availableRays=CastSlots("ray",2);
            check(BeginSpell("ray",2,objectTarget:wall,aimCell:wall.Position),"Aim Scorching Ray at the wall");
            spells.objectTarget=null; // lost cross-reference on load, original preview cell remains
            check(!ReleaseSpell() && !CastingSpell && Cooldown("ray")==0 && CastSlots("ray",2)==availableRays,
                "A lost object target cannot turn into a paid ground shot");
            string boltProblem=CastProblem("bolt",0);
            bool boltStarted=BeginSpell("bolt",0,objectTarget:wall);
            check(boltStarted && spells.objectTarget==wall,"Fire Bolt persists the building target through warmup · started "+boltStarted+" object "+(spells?.objectTarget?.LabelCap??"null")+" problem "+boltProblem);
            CancelCast();
            check(FriendlyBuildingWarning("shatter",wall)==null && FriendlyBuildingWarning("disintegrate",wall)==null &&
                FriendlyBuildingWarning("fireball",wall)==null && FriendlyBuildingWarning("ray",wall)==null,
                "Friendly claimed buildings no longer block or warn manual spell fire");
            int wallHp=wall.HitPoints;
            ReleaseBlast("lightningBolt",3,wall.Position);
            check(!wall.Destroyed && wall.HitPoints<wallHp,"Area damage spells actually damage structures in the blast");
            Pawn enemy2=null;
            for(int attempt=0;attempt<8 && enemy2==null;attempt++){
                var candidate=Spawn(PawnKindDefOf.Pirate,Faction.OfPirates,4);
                if(candidate.GetStatValue(StatDefOf.PsychicSensitivity)>0 && candidate.GetComp<OriginComp>()!=null)enemy2=candidate;
                else candidate.Destroy();
            }
            if(enemy2==null)throw new Exception("Targeting probe could not generate a psychically sensitive pirate");
            enemy2.health.AddHediff(HediffDefOf.Anesthetic);
            check(!ManualTarget("holdMonster",enemy2),"Physical hold rejects a downed target");
            check(ManualTarget("command",enemy2),"Command can reach a downed target");
            check(ManualTarget("charmPerson",enemy2),"Charm Person can reach a downed target");
            check(ManualTarget("mockery",enemy2),"Damaging control can still execute a downed target");
            check(SpellBalance.Ignites("fireball") && SpellBalance.Ignites("fireStorm") && SpellBalance.Ignites("meteorSwarm") &&
                SpellBalance.Ignites("burningHands") && SpellBalance.Ignites("scorchingSmite") &&
                SpellBalance.Ignites("chainLightning") && SpellBalance.Ignites("callLightning") &&
                SpellBalance.Ignites("lightningBolt") && SpellBalance.Ignites("stormVengeance"),
                "Fire bursts, Searing Smite target and strong lightning remain registered for ignition");
            check(!SpellBalance.Ignites("heatMetal") && !SpellBalance.Ignites("flameBlade") && !SpellBalance.Ignites("shockGrasp") &&
                !SpellBalance.Ignites("lightningArrow") && !SpellBalance.Ignites("produceFlame"),
                "Heat Metal, weak lightning and non-flaming fire magic do not ignite via the spell-hit blanket");
            check(SpellBalance.IgnitesGroundCell("fireball") && SpellBalance.IgnitesGroundCell("lightningBolt") &&
                !SpellBalance.IgnitesGroundCell("scorchingSmite") && !SpellBalance.IgnitesGroundCell("heatMetal"),
                "Searing Smite ignites its target only while actual bursts and strong lightning may seed ground fires");
            wall.SetFaction(Faction.OfPirates);
            check(FriendlyBuildingWarning("mending",ThingMaker.MakeThing(wallDef,ThingDefOf.Steel))==null,
                "Mending remains comfort-build safe with no damage warning");
            int priorArmor=armorUntil;
            bool drafted=Caster.Drafted;
            try{
                Caster.drafter.Drafted=true;
                SetMode("haste",AutoMode.Eager);
                SetMode("armor",AutoMode.Eager);
                foreach(bool automatic in new[]{false,true}){
                    armorUntil=0;
                    spells=new SpellState();
                    Caster.stances.SetStance(new Stance_Mobile());
                    check(BeginSpell("haste",3,automatic:automatic) && spells.target==Caster && ReleaseSpell() && Hasted,
                        "Haste preserves explicit self recipient, automatic="+automatic);
                    EndConcentration();
                    check(BeginSpell("armor",1,automatic:automatic) && spells.target==Caster && ReleaseSpell() && Armored,
                        "Mage Armor preserves explicit self recipient, automatic="+automatic);
                }
            }finally{armorUntil=priorArmor;Caster.drafter.Drafted=drafted;}
        }finally{
            (build,usedCharges,spells,divineReady,unprepared,toLearn,policies,reactionUntil,pausedAutomation)=saved;
            if(wall!=null && !wall.Destroyed)wall.Destroy();
            foreach(var p in spawned)if(!p.Destroyed)p.Destroy();
            Caster.stances.SetStance(stance);
            ResetPreparation();Invalidate();
        }
    }

    internal void ProbeDuplicateAuto(Action<bool,string> check){
        var map=Caster.Map;
        var cell=GenAdj.CellsAdjacent8Way(Caster).First(c=>c.Standable(map) && c.GetFirstPawn(map)==null &&
            !c.Fogged(map) && GenSight.LineOfSight(Caster.Position,c,map,true));
        var enemy=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfAncientsHostile,map.Tile);
        var saved=policies;int previousMark=markUntil;
        try{
            GenSpawn.Spawn(enemy,cell,map);
            policies=new();markUntil=0;
            SetMode("parry",AutoMode.Balanced);
            SetMode("magicalSilence",AutoMode.Eager);
            check(AutoAttackChoices()==(false,false,false),"Martial and counter toggles require no offensive target scan");
            for(int rank=2;rank<=9;rank++){
                var id=CastId("ray",rank);
                SetMode(id,AutoMode.Eager);
                check(id==(rank==2?"ray":"ray"+rank) && AutoAttackChoices()==(false,false,true),"Ray autocast policy "+rank);
                policies.Remove(id);
            }
            SetMode("armor",AutoMode.Eager);
            SetMode("mirror",AutoMode.Cautious);
            check(AutoAttackChoices()==(true,true,false),"Basic and defensive policies share a target");
            policies.Clear();
            SetMode("hold",AutoMode.Eager);SetMode("chill",AutoMode.Eager);
            check(AutoAttackChoices()==(true,false,false),"Offense policies update immediately");
            foreach(string id in new[]{"flare","sun"}){
                int radius=PrayerRadius(id);
                check(EnoughPrayerEnemies(enemy,radius,2)==(PrayerEnemies(enemy,radius).Length>=2),
                    "Autocast target count matches full prayer area "+id);
            }
            check(AutoOffenseCandidate("hold",enemy),"Hold Person eligible for autocast on a free humanoid");
            enemy.stances.stunner.StunFor(300,Caster);
            check(!AutoOffenseCandidate("hold",enemy),"Auto skips Hold Person on an already incapacitated target");
            var foe=enemy.GetComp<OriginComp>();
            foe.chillEnd=0;
            check(AutoOffenseCandidate("chill",enemy),"Chill Touch eligible for autocast when healing block is inactive");
            foe.chillEnd=PowerTick+300;
            check(!AutoOffenseCandidate("chill",enemy),"Auto skips Chill Touch while its healing block is already active");
            foe.chillEnd=0;
            if(LanguageDatabase.activeLanguage.folderName.StartsWith("ChineseSimplified")){
                check(DisplayText.Get("Extra Attack")=="额外攻击" && DisplayText.Get("Extra Attack ×2")=="额外攻击 ×2" &&
                    DisplayText.Get("Extra Attack ×3")=="额外攻击 ×3" && DisplayText.Get("Extra Attack ×4")=="额外攻击 ×4",
                    "All Extra Attack progression labels are Simplified Chinese");
                check(DisplayText.Get("Gain self haste for 6 seconds: move and work twice as fast, aim faster and recover from melee and ranged attacks twice as fast. Does not interrupt an action already in progress.").StartsWith("获得持续6秒的自身加速"),
                    "New Action Surge description is Simplified Chinese");
                check(DisplayText.Get("Engaged hostile in combat. Use whenever available.")=="交战中存在敌对目标时，可用即自动使用。",
                    "New Action Surge auto policy is Simplified Chinese");
            }
        }finally{
            policies=saved;markUntil=previousMark;
            if(enemy.Spawned)enemy.DeSpawn();
        }
    }

    internal void ProbeAutoSpells(Action<bool,string> check)
    {
        var map=Caster.Map;
        var cell=GenAdj.CellsAdjacent8Way(Caster).First(c=>c.Standable(map) && c.GetFirstPawn(map)==null &&
            !c.Fogged(map) && GenSight.LineOfSight(Caster.Position,c,map,true));
        var enemy=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfAncientsHostile,map.Tile);
        var saved=policies;
        int previousMark=markUntil;
        try{
            policies=new();
            GenSpawn.Spawn(enemy,cell,map);
            foreach(string id in OffensiveOrder){
                check(DivineIndex(id)>=0 && AutomaticPrayer(id),"Auto spell entry "+id);
                check(!DivineTarget(id,enemy,true),"No default auto "+id);
                SetMode(id,AutoMode.Eager);
                check(!DivineTarget(id,Caster,true),"Reject self "+id);
            }
            check(!AutomaticPrayer("food") && !AutomaticPrayer("cloudkill") && !AutomaticPrayer("strike"),
                "Utility and hazardous areas stay manual");
            check(DivineTarget("hold",enemy,true),$"Hold Person targets hostile humanoid (offense {OffensiveCandidate(enemy)}, person {enemy.GetComp<OriginComp>()?.IsPerson}, focus {FocusFree}, stunned {enemy.stances.stunner.Stunned}, range {InCastPosition("hold",enemy)}, mode {Mode("hold")}, hostile {enemy.HostileTo(Caster)}, factions {enemy.Faction?.Name}/{Caster.Faction?.Name}, down {enemy.Downed}, hidden {enemy.IsPsychologicallyInvisible()}/{Caster.IsPsychologicallyInvisible()})");
            markUntil=PowerTick+600;
            check(!DivineTarget("hold",enemy,true) && DivineTarget("hold",enemy,false),"Auto preserves concentration");
            check(!DivineTarget("silence",enemy,true),"Skip idle enemy");
            var foe=enemy.GetComp<OriginComp>();
            foe.CastBoon("greaterInvis",enemy,4);
            check(!AutoTarget(enemy) && !ManualTarget("bolt",enemy) && !OffensiveCandidate(enemy),"Concealment blocks direct spells");
            (utilityEffects??=new())["trueSeeing"]=PowerTick+600;
            check(AutoTarget(enemy) && ManualTarget("bolt",enemy),"Truesight overrides concealment");
            utilityEffects.Remove("trueSeeing");
            foe.EndBoonFocus();
            foe.spells=new SpellState{cast="ray",target=Caster};
            check(DivineTarget("silence",enemy,true),"Silence verbal casting");
            foe.guideEnd=PowerTick+600;
            check(!DivineTarget("guiding",enemy,true),"Preserve unconsumed guiding mark");
            foe.guideEnd=0;
            foe.spells=new SpellState();
            markUntil=0;
            enemy.stances.stunner.StunFor(300,Caster);
            check(foe.Controlled(Condition.Incapacitated) && !enemy.Downed,"Stunned enemy remains a standing spell target");
            check(!DivineTarget("hold",enemy,true) && DivineTarget("hold",enemy,false),
                "Auto skips Hold Person on an already incapacitated target; manual refresh remains available");
            enemy.stances.stunner.StopStun();
            foe.chillEnd=0;
            check(DivineTarget("chill",enemy,true),"Chill Touch eligible when its healing block is inactive");
            foe.chillEnd=PowerTick+300;
            check(!AutoOffenseCandidate("chill",enemy) && DivineTarget("chill",enemy,false),
                "Auto skips Chill Touch while healing block is active; manual refresh remains available");
            foe.chillEnd=0;
            // War Caster actually hits the target. A lethal or disabling hit
            // must not change any of the standing-target eligibility checks.
            ProbeSharedReaction(check,enemy,foe);
        }finally{
            policies=saved;
            markUntil=previousMark;
            if(enemy.Spawned)enemy.DeSpawn();
            else if(enemy.Corpse?.Spawned==true)enemy.Corpse.Destroy();
        }
    }
}
