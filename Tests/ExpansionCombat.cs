using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeExpansionCombat(Action<bool,string> check){
        var map=Caster.Map;
        var spawned=new List<Pawn>();
        var start=GenRadial.RadialCellsAround(Caster.Position,60,false).First(c=>
            c.DistanceToSquared(Caster.Position)>900 && Enumerable.Range(0,6).All(i=>{
                var cell=c+IntVec3.East*i;
                return cell.InBounds(map) && cell.Standable(map) && !cell.Fogged(map) &&
                    cell.GetEdifice(map)==null && cell.GetFirstPawn(map)==null && cell.GetCover(map)==null;
            }));
        OriginComp Spawn(int index,C path,string branch,int level,bool recruit=false){
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Pirate,Faction.OfPirates,
                tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,
                mustBeCapableOfViolence:true,fixedBiologicalAge:25));
            spawned.Add(p);
            var c=p.GetComp<OriginComp>();
            if(!c.MakeAdventurer(path,level,branch))throw new InvalidOperationException("Cannot draft "+branch);
            GenSpawn.Spawn(p,start+IntVec3.East*index,map);
            if(recruit)p.SetFaction(Faction.OfPlayer);
            return c;
        }
        try{
            var target=Spawn(0,C.Fighter,"Champion",3,true);
            var other=Spawn(1,C.Fighter,"Champion",3,true);
            var ally=Spawn(2,C.Fighter,"Champion",3);
            var foe=target.Caster;
            OriginComp actor=null;
            OriginComp Raider(C path,string branch,int level=18){
                actor?.Caster.Destroy();
                return actor=Spawn(4,path,branch,level);
            }
            var settings=RimDndMod.Settings;
            var previous=settings.Copy();
            try{
                foreach(var (path,sub) in new[]{(C.Monk,"Warrior of the Open Hand"),(C.Rogue,"Thief")}){
                    var agile=Raider(path,sub,7);
                    var pawn=agile.Caster;
                    check(SaveDamage(pawn,Ability.DEX,34,true)==0 && SaveDamage(pawn,Ability.DEX,34,false)==17 &&
                        SaveDamage(pawn,Ability.CON,34,true)==17 && SaveDamage(pawn,Ability.CON,34,false)==34,
                        path+" Evasion only improves Dexterity saves for half damage");
                    pawn.stances.stunner.StunFor(60,foe);
                    check(SaveDamage(pawn,Ability.DEX,34,true)==17 && !agile.AvoidProjectile(1),
                        path+" cannot evade while stunned");
                }
                var champion=Raider(C.Fighter,"Champion",3);
                settings.criticals=CombatScope.All;
                check(champion.BasicCriticalChance==0 && target.BasicCriticalChance==0,"Champion never rolls a second basic critical");
                var basic=Raider(C.Fighter,"Battle Master",3);
                basic.build=new Progression();
                check(basic.build.Take(C.Fighter,Progression.Trainings(C.Fighter)[0],"Defense") &&
                    basic.build.HasStyle("Defense"),"Defense style learned");
                basic.Caster.apparel.DestroyAll();
                float Physical(){
                    var hit=new DamageInfo(DamageDefOf.Bullet,20,.1f,-1,foe);
                    basic.FeatDefense(ref hit);
                    return hit.Amount;
                }
                check(Physical()==20,"Defense does not protect an unarmored torso");
                basic.Caster.apparel.Wear((Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_PlateArmor"),ThingDefOf.Steel));
                check(Physical()==19,"Defense rewards torso armor on physical hits");
                check(basic.BasicCriticalChance==5 && DexDodge(20,10)==25 && DexDodge(19,19)==0,"Baseline critical chance and species Dexterity");
                settings.criticals=settings.evasion=CombatScope.Off;
                check(basic.BasicCriticalChance==0 && !basic.UsesEvasion,"Combat toggles disable baseline rolls");
            }finally{settings.Use(previous);}
            var moon=Raider(C.Bard,MoonCollege);
            int songs=moon.SongLeft;
            check(moon.AdventurerTactics(foe,16) && ally.images==1 && ally.TempHP==moon.BardDie &&
                target.images==0 && target.TempHP==0 && !moon.DivineInvoke("xdMoon") && moon.SongLeft==songs-1,
                "Moonlit March protects the raid, excludes colonists and pays once");
            var knowledge=Raider(C.Cleric,"Knowledge");
            check(knowledge.AdventurerTactics(foe,16) && ally.guidanceUntil==PowerTick+10000 &&
                ally.blessEnd>PowerTick && target.blessEnd<=PowerTick,"Knowledge blesses only allies");
            var banner=Raider(C.Fighter,"Banneret");
            banner.BannerRally(true);
            check(banner.TempHP==24 && ally.TempHP==24 && target.TempHP==0,"Inspiring Surge protects Banneret and ally");
            var vestige=Raider(C.Warlock,"Vestige");
            check(!vestige.OccultUse("xoRelic",foe) && vestige.OccultUse("xoRelic",ally.Caster) &&
                ally.TempHP==26 && vestige.TempHP==15 && vestige.Charges("xoRelic",3)==2,"Shared Sanctuary protects both recipients");
            var grave=Raider(C.Cleric,"Grave");
            check(!grave.DivineInvoke("xdGrave",ally.Caster) && grave.AdventurerTactics(foe,16) &&
                target.guideEnd>PowerTick && !grave.DivineAim("xdGrave",foe),"Path to the Grave rejects allies and existing marks");
            DamageInfo Blow()=>new DamageInfo(DamageDefOf.Cut,20,instigator:foe);
            var hit=Blow();
            bool absorbed=false;
            ally.PrayerDamage(ref hit,ref absorbed);
            check(absorbed && ally.images==0 && hit.Amount==0,"Moonlit double intercepts one direct attack");
            absorbed=false;
            hit=new DamageInfo(DamageDefOf.Cut,20,instigator:grave.Caster);
            target.PrayerDamage(ref hit,ref absorbed);
            check(!absorbed && hit.Amount==30 && target.guideEnd==0,"Grave mark increases the next hit by half and expires");
            hit=Blow();
            grave.ReviewDefense(ref hit);
            var again=Blow();
            grave.ReviewDefense(ref again);
            check(hit.Amount==10 && again.Amount==20 && grave.sentinelReady==PowerTick+720,"Grave Sentinel halves one heavy blow");
            var singer=Raider(C.Wizard,"Bladesinger");
            singer.Caster.apparel.DestroyAll();
            singer.Caster.equipment.DestroyAllEquipment();
            singer.Caster.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("MeleeWeapon_Knife"),ThingDefOf.Steel));
            singer.songDefense=true;
            int slots=singer.SlotsLeft(1);
            bool started=singer.AdventurerTactics(foe,16);
            hit=Blow();
            again=Blow();
            singer.WardImpact(ref hit,ref absorbed);
            singer.WardImpact(ref again,ref absorbed);
            check(started && !absorbed && hit.Amount==10 && again.Amount==20 && singer.SlotsLeft(1)==slots-1,
                "Song of Defense spends the lowest slot and respects reaction recovery");

            // Absorb real damage without random body-part loss disrupting later checks.
            foreach(var c in new[]{target,other,ally})c.GrantTemp(500,"Probe",PowerTick+600);
            // Player attacks do not pass through AdventurerFoe's raid-only visibility checks.
            var hidden=Raider(C.Ranger,"Winter Walker");
            hidden.cloakEnd=PowerTick+360;
            check(!target.AdjacentFoes(ally.Caster,3,2).Contains(hidden.Caster),"Automatic follow-up attacks skip veiled foes");
            hidden.cloakEnd=0;
            check(target.AdjacentFoes(ally.Caster,3,2).Contains(hidden.Caster),"A revealed enemy becomes eligible for follow-up attacks");
            var archer=Raider(C.Fighter,"Arcane Archer");
            archer.shotMode=1;
            archer.WeaponMagic(ally.Caster,false);
            check(archer.arcaneShotNext<=PowerTick,"Friendly fire cannot spend Arcane Shot");
            archer.WeaponMagic(foe,false);
            check(archer.arcaneShotNext==PowerTick+360 && target.TempHP<500 && other.TempHP<500 && ally.TempHP==500,
                "Bursting Shot damages both colonists and spares a closer raid ally");
            float before=other.TempHP;
            archer.WeaponMagic(foe,false);
            check(other.TempHP==before,"Arcane Shot cannot burst twice during recovery");
            var monk=Raider(C.Monk,"Warrior of the Mystic Arts");
            check(!monk.DistantPalm(ally.Caster) && monk.AdventurerTactics(foe,16) &&
                !monk.DistantPalm(foe) && monk.Charges("focus",18)==16,"Distant Palm spends two Focus on a valid target only");
            var genie=Raider(C.Paladin,GenieOath);
            bool pledged=genie.AdventurerTactics(foe,16);
            genie.WeaponMagic(foe,false);
            check(pledged && genie.TempHP==20 && genie.efreetNext==PowerTick+180,"Efreeti's Gift protects the paladin and ignites a hit");
            var winter=Raider(C.Ranger,"Winter Walker");
            winter.WeaponMagic(foe,false);
            check(other.TempHP<before && ally.TempHP==500 && winter.TempHP==10,"Rime Strike chains to the second enemy only");
            var hollow=Raider(C.Ranger,"Hollow Warden");
            hollow.WeaponMagic(foe,false);
            check(hollow.TempHP==12 && hollow.wardenNext==PowerTick+360,"Hollow Hunger grants its upgraded protection");
            var phantom=Raider(C.Rogue,"Phantom");
            before=other.TempHP;
            int extra=0;
            phantom.OccultSneak(foe,ref extra);
            check(extra==10 && phantom.TempHP==8 && other.TempHP<before && ally.TempHP==500,"Phantom wails at a second foe and gains a token");
            var fire=Raider(C.Sorcerer,"Spellfire");
            fire.PayCast("guiding",1);
            fire.PayCast("strike",5);
            check(fire.xoSparks==6 && !fire.OccultUse("xoFlare",ally.Caster) && fire.AdventurerTactics(foe,16) &&
                fire.xoSparks==0 && fire.TempHP==24,"Spellfire stores ranked spells and spends all sparks on a hostile flare");
            var shadow=Raider(C.Sorcerer,"Shadow");
            before=target.TempHP;
            bool marked=shadow.AdventurerTactics(foe,16);
            shadow.xoHoundNext=PowerTick;
            shadow.TickExpansionOccult();
            check(marked && shadow.xoPulses==3 && target.TempHP<before && !shadow.OccultUse("xoHound",other.Caster),
                "Shadow hound damages the quarry and cannot be redirected");
            var arcana=Raider(C.Cleric,"Arcana");
            arcana.silenceEnd=ally.silenceEnd=PowerTick+600;
            before=target.TempHP;
            check(!arcana.DivineInvoke("xdArcana",ally.Caster) && arcana.AdventurerTactics(foe,16) &&
                !ally.Silenced && !arcana.Silenced && target.TempHP<before,
                "Arcane Abjuration lifts allied silence and deals damage even on a save");
            var spirits=Raider(C.Bard,SpiritsCollege);
            before=target.TempHP;
            check(!spirits.DivineInvoke("xdAvenger",ally.Caster) && spirits.DivineInvoke("xdAvenger",foe) &&
                target.TempHP<before && target.guideEnd==PowerTick+600 && !spirits.DivineInvoke("xdAvenger",foe),
                "Tale of the Avenger damages and marks only a foe");
            var scion=Raider(C.Rogue,"Scion of the Three");
            extra=0;
            scion.OccultSneak(ally.Caster,ref extra);
            check(extra==0 && scion.TempHP==0,"Threefold Vow cannot trigger on an ally");
            scion.OccultSneak(foe,ref extra);
            check(extra==8 && scion.TempHP==12,"Unholy Trinity combines doubled Bhaal and Myrkul blessings");
            var dread=Raider(C.Warlock,"Undead");
            bool transformed=dread.OccultUse("xoDread");
            hit=Blow();
            dread.PatronHit(ref hit,ref absorbed);
            check(transformed && dread.TempHP==28 && hit.Amount==14 && dread.xoFrightReady==PowerTick+360,
                "Form of Dread reduces direct damage and attempts retaliation");
            var defender=Spawn(3,C.Warlock,"Undead",16,true);
            defender.Caster.drafter.Drafted=true;
            defender.Caster.mindState.enemyTarget=dread.Caster;
            var form=defender.Actions().Single(a=>a.Id=="xoDread");
            check(form.CanAuto && form.CanReserve && !defender.AutoTalents(),"Form of Dread defaults to manual");
            defender.SetMode("xoDread",AutoMode.Eager);
            defender.SetReserve("xoDread",true);
            defender.PersonalPaused=true;
            check(!defender.AutoTalents(),"Pause blocks automatic Form of Dread");
            defender.PersonalPaused=false;
            check(defender.AutoTalents() && defender.Charges("xoDread",2)==1,"Engaged warlock activates Form of Dread once");
            defender.xoDreadEnd=0;
            check(!defender.AutoTalents() && defender.Charges("xoDread",2)==1,"Reserve preserves the last Form of Dread");
            defender.Caster.Destroy();
            var necro=Spawn(5,C.Wizard,"Necromancer",16,true);
            var victim=Raider(C.Fighter,"Champion",3).Caster;
            victim.Kill(null);
            var corpse=victim.Corpse;
            try{
                var ward=corpse.GetComp<ReposeComp>();
                necro.Caster.stances.SetStance(new Stance_Mobile());
                int slotsBefore=necro.SlotsLeft(3);
                if(!necro.BeginReturn("animate",3,corpse) || !necro.ReleaseSpell())
                    throw new InvalidOperationException("Necromancer could not bind the fresh corpse. "+necro.CastProblem("animate",3)+" target="+necro.ReturnTarget("animate",corpse));
                var servant=ward.Servant;
                spawned.Add(servant);
                check(servant.BoundMaster==necro.Caster && servant.GetComp<OriginComp>()?.TempHP==45 &&
                    necro.SlotsLeft(3)==slotsBefore,"Necromancer raises a protected servant with the daily grant");
                var blade=(ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("MeleeWeapon_Knife"),ThingDefOf.Steel);
                servant.equipment.AddEquipment(blade);
                float friendlyBefore=other.TempHP;
                before=ally.TempHP;
                servant.Kill(null);
                check(ally.TempHP<before && other.TempHP==friendlyBefore,"Death burst hits enemies and spares nearby colonists");
                check(!ward.Bound && corpse.Spawned && blade.Spawned,"Death releases the original corpse and drops the servant's weapon");
                if(blade.Spawned)blade.Destroy();
                if(!ward.Bind(necro.Caster))throw new InvalidOperationException("Cannot bind a released corpse");
                before=ally.TempHP;
                ward.Servant.Dissolve();
                check(!ward.Bound && ally.TempHP==before,"Voluntary dismissal cannot trigger a death burst");
            }finally{
                if(corpse?.Spawned==true)corpse.Destroy();
            }
        }finally{
            foreach(var p in spawned)if(!p.Destroyed && !p.Dead)p.Destroy();
        }
    }
}
