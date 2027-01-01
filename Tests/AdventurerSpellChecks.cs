using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI.Group;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void AdventurerSpellChecks(Action<bool,string> check,Action<string> log){
        var map=Caster.Map;
        var classes=(C[])Enum.GetValues(typeof(C));
        var allowed=classes.SelectMany(RaidKit).Distinct().ToList();
        var legal=allowed.Where(id=>SpellLists.Index(id)>=0 && classes.Any(c=>RaidKit(c).Contains(id) &&
            ClassCatalog.Options(c).Any(branch=>SpellLists.Required(c,branch,SpellLists.Index(id))>0))).ToList();
        log($"Hostile spells · {legal.Count}/{allowed.Count} accessible · unreachable {string.Join(", ",allowed.Except(legal))}");
        check(legal.Count==allowed.Count && legal.Contains("pwk") && legal.All(id=>SilverCost(id)==0 || ReusableFocus(id) || id=="revivify"),
            "Raid spell choices have legal class sources and only the carried Revivify consumable");
        var spawned=new List<Pawn>();
        // Team blasts can target a cluster anywhere in range of the raider,
        // even when the intended victim stands alone.
        var locals=map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
        int reach=allowed.Where(Blast).Max(GroundRange);
        var center=GenRadial.RadialCellsAround(Caster.Position,64,false).First(c=>
            !locals.Any(p=>p.Position.InHorDistOf(c+IntVec3.East*10,reach)) &&
            c.DistanceToSquared(Caster.Position)>900 && Enumerable.Range(0,11).All(i=>{
                var cell=c+IntVec3.East*i;
                return cell.InBounds(map) && cell.Standable(map) && !cell.Fogged(map) &&
                    cell.GetEdifice(map)==null && cell.GetFirstPawn(map)==null && cell.GetCover(map)==null && !cell.Roofed(map);
            }) && !map.mapPawns.AllPawnsSpawned.Any(p=>p.Position.InHorDistOf(c,7)) &&
            GenRadial.RadialCellsAround(c,FieldRadius("fireball")+1,true).All(cell=>cell.InBounds(map) && SafeFireCell(cell)));
        Pawn Spawn(int offset,bool hostile=true){
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(hostile?PawnKindDefOf.Pirate:PawnKindDefOf.Colonist,
                hostile?Faction.OfPirates:Faction.OfPlayer,tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,
                allowPregnant:false,mustBeCapableOfViolence:true,fixedBiologicalAge:25));
            GenSpawn.Spawn(p,center+IntVec3.East*offset,map);
            spawned.Add(p);
            return p;
        }
        OriginComp Raider(C path,int level,string branch=null){
            var c=Spawn(10).GetComp<OriginComp>();
            check(c.MakeAdventurer(path,level,branch) && c.Ready && !c.AvailablePage(SpellLists.Index("pwk")),"Hostile spell list · "+path);
            return c;
        }
        try{
            var medic=Raider(C.Cleric,11,"Life");
            var casualty=Spawn(8);
            casualty.health.Reset();
            var wound=HediffMaker.MakeHediff(HediffDefOf.Cut,casualty,casualty.RaceProps.body.corePart);
            wound.Severity=7;casualty.health.AddHediff(wound);
            check(medic.RaidMedicine() && medic.spells.cast=="word" && medic.spells.target==casualty &&
                medic.ReleaseSpell() && (!casualty.health.hediffSet.hediffs.Contains(wound) || wound.Severity<7),
                "Field medic heals an ally without a visible enemy");
            medic.Caster.Destroy();
            var rescue=Raider(C.Cleric,11,"Life");
            var party=LordMaker.MakeNewLord(Faction.OfPirates,new LordJob_AssaultColony(Faction.OfPirates,false,false,false,false,false),map,new[]{rescue.Caster,casualty});
            casualty.health.Reset();
            casualty.Kill(null);
            int price=SilverCost("revivify"),stock=rescue.SlotsLeft(3);
            check(rescue.Prepared("revivify") && stock>0,"Rescue cleric prepared Revivify with a rank 3 slot");
            check(rescue.RaidSilver(price,false),"Rescue cleric carries the silver payment");
            check(rescue.RaidBody(casualty.Corpse),"Fresh allied corpse in range and eligible for rescue");
            // Forming the assault group can put the new medic into a weapon warmup.
            // Verify that veto before testing reservation with an idle medic.
            if(rescue.Caster.stances.FullBodyBusy && !rescue.WeaponRecovery){
                check(rescue.CastProblem("revivify",3,automatic:true)=="Busy with another action",
                    "Busy medic waits before rescue "+rescue.Caster.stances.curStance.GetType().Name);
                // JobDriver_Wait immediately aims again when notified of a mobile stance.
                rescue.Caster.jobs.StopAll();
                rescue.Caster.stances.CancelBusyStanceHard();
            }
            var problem=rescue.CastProblem("revivify",3,automatic:true);
            check(problem==null,"Rescue cleric can cast Revivify "+problem);
            check(rescue.RaidSilver(price,false) && rescue.RaidMedicine() && rescue.spells.cast=="revivify" &&
                rescue.spells.body==casualty.Corpse && rescue.spells.adventurerCast,"Corpse reserved with real components");
            var otherMedic=Raider(C.Druid,11);
            check(!otherMedic.RaidMedicine(),"Second medic skips a reserved corpse");
            rescue.CancelCast();
            check(rescue.RaidSilver(price,false) && rescue.SlotsLeft(3)==stock,"Interrupt keeps slot and silver");
            rescue.nextRaidTriage=0;
            check(rescue.RaidMedicine() && rescue.spells.cast=="revivify","Interrupted rescue can retry");
            check(rescue.ReleaseSpell() && casualty.Spawned && !casualty.Dead &&
                casualty.Faction==Faction.OfPirates && !rescue.RaidSilver(price,false) && rescue.SlotsLeft(3)==stock-1,
                "Revivify spends one payment and one slot on success");
            log($"Rescue group: medic attached={rescue.Caster.GetLord()==party}, patient lord={casualty.GetLord()?.LordJob?.GetType().Name}, downed={casualty.Downed}, same={casualty.GetLord()==party}");
            // Vanilla can create a new assault lord during resurrection. Do not steal
            // that pawn or leave it attached to two groups just to preserve a lord ID.
            check(casualty.GetLord() is Lord activeParty && activeParty.faction==Faction.OfPirates &&
                activeParty.LordJob is LordJob_AssaultColony && activeParty.ownedPawns.Contains(casualty) &&
                (activeParty==party || !party.ownedPawns.Contains(casualty)),"Revived pawn has one active assault order");
            casualty.Destroy();rescue.Caster.Destroy();otherMedic.Caster.Destroy();
            var victim=Spawn(0,false);
            var visitor=Spawn(10).GetComp<OriginComp>();
            check(visitor.MakeAdventurer(C.Wizard,11,"Evocation"),"Inspection fixture has a class");
            victim.GetComp<OriginComp>().CheckVisitor(visitor,check);
            var settings=RimDndMod.Settings;
            int priorCap=settings.enemySpellCap;
            try{
                for(int limit=0;limit<=9;limit++){
                    settings.enemySpellCap=limit;
                    check(legal.All(id=>visitor.EnemySpellAllowed(id)==
                        (Pages[SpellLists.Index(id)].rank<=limit && !settings.bannedSpells.Contains(id))),
                        $"Hostile spell filter at rank {limit} across {legal.Count} spells");
                }
            }finally{settings.enemySpellCap=priorCap;}
            visitor.Caster.Destroy();
            foreach(var path in new[]{C.Bard,C.Warlock,C.Wizard,C.Sorcerer}){
                var enemy=Spawn(10).GetComp<OriginComp>();
                int cap=RimDndMod.Settings.enemySpellCap;
                try{
                    RimDndMod.Settings.enemySpellCap=9;
                    check(enemy.MakeAdventurer(path,20) && enemy.Prepared("pwk") && enemy.AvailablePage(SpellLists.Index("pwk")),
                        "All ranks grants an eligible killing word · "+path);
                    int slots=enemy.CastSlots("pwk",9);
                    check(slots>0 && enemy.RaidCast("pwk",victim),"All ranks permits a real killing word warmup · "+path);
                    RimDndMod.Settings.enemySpellCap=0;
                    check(!enemy.Prepared("pwk"),"Blocked preparation");
                    check(!enemy.ReleaseSpell(),"Blocked release");
                    check(enemy.CastSlots("pwk",9)==slots,$"Refund {slots} vs {enemy.CastSlots("pwk",9)}");
                    check(!enemy.RaidCast("pwk",victim),"Lowering cap cancels killing word without charge · "+path);
                }finally{RimDndMod.Settings.enemySpellCap=cap;enemy.Caster.Destroy();}
            }
            foreach(var path in new[]{C.Bard,C.Sorcerer,C.Druid,C.Warlock,C.Wizard,C.Cleric}){
                // Use a cleric without the Life domain's opening Death Ward.
                var c=Raider(path,9,path==C.Cleric?"Light":path==C.Druid?"Stars":null);
                check(c.RaidTargets().Count(p=>p.Position.InHorDistOf(c.Caster.Position,reach) && c.AdventurerFoe(p))==1,
                    "One visible foe in blast range · "+path);
                c.TryRaidSpell(victim);
                log($"{path} chooses {c.spells?.cast}");
                check(c.CastingSpell && c.spells.adventurerCast && c.spells.target==victim && !Blast(c.spells.cast) &&
                    c.ActiveRaidKit.Contains(c.spells.cast),"Single isolated opponent warrants a targeted spell · "+path);
                c.CancelCast();
                c.Caster.Destroy();
            }
            foreach(var (path,branch,id) in new[]{
                (C.Rogue,"Arcane Trickster","mirror"), (C.Wizard,"Illusion","mirror"),
                (C.Cleric,"Life","deathWard"), (C.Cleric,"Arcana","magicMissile"), (C.Wizard,"Abjuration","falseLife"),
                (C.Fighter,"Eldritch Knight","magicMissile"), (C.Druid,"Stars","guiding")}){
                var c=Spawn(10).GetComp<OriginComp>();
                check(c.MakeAdventurer(path,9,branch),"Hostile spellcasting · "+branch);
                c.TryRaidSpell(victim);
                log($"{branch} chooses {c.spells?.cast}");
                check(c.spells?.cast==id && c.spells.adventurerCast,"Signature choice · "+branch);
                if(id=="mirror" || id=="falseLife")
                    check(c.ReleaseSpell() && (id=="mirror"?c.images>=3:c.TempHP==16),"Self defense resolves · "+branch);
                else c.CancelCast();
                c.Caster.Destroy();
            }
            // Deliberately reverse kit order. A free attack must not mask the
            // signature, and a visible Shield must not waste a missile slot.
            foreach(bool raid in new[]{true,false}){
                var c=Spawn(10,raid).GetComp<OriginComp>();
                var target=Spawn(2,!raid);
                // Level ten grants the third cantrip. At nine the kit only
                // prepares Shocking Grasp and Ray of Frost, leaving Fire Bolt out.
                if(raid)check(c.MakeAdventurer(C.Fighter,10,"Eldritch Knight"),"Hostile knight");
                else{
                    c.Caster.drafter.Drafted=true;
                    c.build=AdventurerDraft(C.Fighter,10,true,null,"Eldritch Knight");
                    c.PrepareAdventurer(C.Fighter);
                    c.Invalidate();
                    c.PersonalPaused=true;
                    c.SetDelegate(3);
                }
                c.Caster.jobs.StopAll();
                c.Caster.stances.SetStance(new Stance_Mobile());
                string[] pool={"bolt","frostRay","magicMissile"};
                bool Attack()=>raid?c.RaidOffense(pool,target):c.AutoOffensiveSpell(target);
                log($"Knight raid={raid} prepared={c.Prepared("magicMissile")} slots={c.SlotsLeft(1)} ready={c.SpellReady}");
                check(Attack() && c.spells.cast=="magicMissile","Signature before filler raid="+raid+" choice="+c.spells?.cast);
                c.CancelCast();
                var ward=target.GetComp<OriginComp>().Ledger;
                ward.shield=30;ward.shieldUntil=PowerTick+360;
                int beforeMissile=c.SlotsLeft(1);
                check(Attack() && c.spells.cast!="magicMissile" && c.SlotsLeft(1)==beforeMissile,
                    "Shield prompts another attack raid="+raid+" choice="+c.spells?.cast);
                c.CancelCast();
                ward.shieldUntil=0;
                if(!raid){
                    c.SetDelegate(1);
                    check(Attack() && c.spells.rank==0,"Conservative skips ranked signature despite personal profile");
                    c.CancelCast();
                }else{
                    var peers=new[]{"bolt","frostRay"};
                    check(peers.All(id=>c.RaidReady(id) && c.AdventurerCastValid(id,target)),"Both cantrips prepared, safe and in range");
                    int tick=GenTicks.TicksGame;
                    try{
                        check(c.RaidOffense(peers,target),"First cantrip");
                        string first=c.spells.cast;
                        c.CancelCast();
                        Find.TickManager.DebugSetTicksGame(tick+180);
                        check(c.RaidOffense(peers,target) && c.spells.cast!=first,"Equal-priority attacks rotate");
                        c.CancelCast();
                    }finally{Find.TickManager.DebugSetTicksGame(tick);}
                }
                c.Caster.Destroy();target.Destroy();
            }
            var restrained=Spawn(7);
            var protector=Raider(C.Wizard,9);
            var controller=victim.GetComp<OriginComp>();
            controller.held=restrained;
            try{
                check(protector.ChallengeHold(mageKit) && protector.spells.target==victim && protector.spells.cast=="magicMissile",
                    "Visible Hold Person caster draws Magic Missile");
                protector.CancelCast();
            }finally{controller.held=null;restrained.Destroy();protector.Caster.Destroy();}
            var other=Spawn(1,false);
            foreach(var (path,branch) in new[]{(C.Cleric,"Light"),(C.Warlock,"Fiend"),(C.Bard,"Lore")}){
                var gifted=Raider(path,6,branch);
                check(gifted.SafeRaidBlast("fireball",center) && gifted.Prepared("fireball") && (gifted.SlotsLeft(3)>0 || gifted.PactAvailable("fireball",3)),
                    "Clear fireball site and available slot · "+branch);
                gifted.TryRaidSpell(victim);
                log(branch+" chooses "+gifted.spells?.cast);
                check(gifted.spells?.cast=="fireball" && gifted.spells.adventurerCast && gifted.AlwaysReady(SpellLists.Index("fireball")),
                    "Gifted blast against a cluster · "+branch);
                var priorBans=settings.bannedSpells;
                try{
                    settings.bannedSpells=new(priorBans??new()){"fireball"};
                    check(!gifted.ReleaseSpell(),"Ban cancels a gifted spell · "+branch);
                }finally{settings.bannedSpells=priorBans;gifted.Caster.Destroy();}
            }
            // A random illusionist may legitimately open with Mirror Image.
            var mage=Raider(C.Wizard,9,"Evocation");
            int before=mage.SlotsLeft(3);
            mage.TryRaidSpell(victim);
            log($"Fireball probe: choice={mage.spells?.cast} health={mage.Caster.health.summaryHealth.SummaryHealthPercent} safe={mage.SafeRaidBlast("fireball",center)} slots={before} cap={RimDndMod.Settings.enemySpellCap} prepared={mage.Prepared("fireball")} targets={mage.RaidTargets().Count}");
            check(mage.spells?.cast=="fireball" && mage.spells.adventurerCast,"Packed enemies justify Fireball");
            var ally=Spawn(2);
            check(!mage.SafeRaidBlast("fireball",center) && !mage.SafeRaidBlast("iceStorm",center) && !mage.SafeRaidBlast("shatter",center),"Friendly pawn vetoes either blast");
            check(!mage.ReleaseSpell() && mage.SlotsLeft(3)==before,"Moving ally cancels area spell with full refund");
            ally.Destroy();
            var recovery=new Stance_Cooldown(120,victim,null);
            mage.Caster.stances.SetStance(recovery);
            mage.TryRaidSpell(victim);
            check(mage.spells.weaving && mage.Caster.stances.curStance==recovery,"Area casting preserves weapon recovery");
            check(mage.spells?.cast=="fireball" && mage.ReleaseSpell() && mage.SlotsLeft(3)==before-1,"Safe Fireball spends exactly one slot");
            check(mage.spells.nextRaidCast==PowerTick+mage.RaidCastDelay(true),"Area spells use configured pause");
            mage.Caster.Destroy();
            var healer=Raider(C.Cleric,15,"Life");
            var friend=Spawn(9);
            log("Holy Aura eligibility · "+(healer.CastProblem("holyAura",8)??"ready"));
            healer.TryRaidSpell(victim);
            log("Cleric selects "+healer.spells?.cast);
            check(healer.spells?.cast=="holyAura" && healer.ReleaseSpell() && friend.GetComp<OriginComp>().holyEnd>PowerTick,
                "High-level Cleric wards nearby allies");
            check(healer.spells.nextRaidCast==PowerTick+healer.RaidCastDelay(false) && healer.CastProblem("holyAura",8)!=null,
                "Enemy can switch spells after the raid pause while the first spell stays on cooldown");
        }finally{
            foreach(var p in spawned)if(!p.Destroyed)p.Destroy();
        }
    }
    internal void CheckVisitor(OriginComp visitor,Action<bool,string> check){
        var original=build;
        bool drafted=Caster.Drafted;
        var rules=RimDndMod.Settings;
        bool setting=rules.showVisitorBuilds;
        try{
            rules.showVisitorBuilds=false;
            var foe=visitor.Caster;
            string branch=DisplayText.Specialization(C.Wizard,visitor.Build.Subclass(C.Wizard));
            string summary=foe.GetInspectString();
            check(visitor.Visitor && !visitor.RevealBuild && !visitor.ScoutedSpells().Any() &&
                summary.Contains(visitor.VisitorClass) && !summary.Contains(branch),
                "Selecting an unscouted hostile shows class and level only · "+summary);
            string stable=visitor.ClassRecord;
            rules.showVisitorBuilds=true;
            check(visitor.RevealBuild && visitor.ScoutedSpells().Any() &&
                visitor.ScoutedSpells().All(i=>visitor.AvailablePage(i) && visitor.Prepared(Pages[i].id)) &&
                foe.GetInspectString().Contains(branch),"Global reveal shows specialization and prepared pages");
            rules.showVisitorBuilds=false;
            check(!visitor.RevealBuild,"Global override never grants permanent intelligence");
            build=AdventurerDraft(C.Fighter,6,false,null,"Battle Master");Invalidate();
            Caster.drafter.Drafted=true;
            InspectEnemy(foe);
            check(!visitor.RevealBuild,"Unqualified inspection cannot scout");
            build=AdventurerDraft(C.Fighter,7,false,null,"Battle Master");Invalidate();
            InspectEnemy(foe);
            check(visitor.RevealBuild && visitor.ScoutedSpells().Any() && visitor.ClassRecord==stable &&
                !visitor.CanAdvance,"Battle Master unlocks a read-only build without changing the enemy");
        }finally{
            rules.showVisitorBuilds=setting;
            build=original;Invalidate();
            Caster.drafter.Drafted=drafted;
        }
    }
}
