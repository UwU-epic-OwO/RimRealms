using System;
using System.IO;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class GameProbe
{
    Window panel;
    Pawn candidateHero;
    ThingWithComps weapon;
    void AdventureProbe(int frame,Action<bool,string> check,Action<string> log){
        void Show(Window next){
            panel?.Close(false);
            panel=next;
            Find.WindowStack.Add(next);
        }
        void Shot(string id)=>ScreenCapture.CaptureScreenshot(Path.Combine(GenFilePaths.SaveDataFolderPath,id+".png"));
        if(frame==14){
            Find.TickManager.Pause();
            candidateHero=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p.Awake() && !p.Downed && !p.WorkTagIsDisabled(WorkTags.Violent));
            bool zh=GenCommandLine.CommandLineArgPassed("rrchinese");
            check("RR_Quick".Translate().ToString()==(zh?"快速开始":"Quick start"),"Correct language");
            if(GenCommandLine.CommandLineArgPassed("rimdndreload"))candidateHero=Find.CurrentMap.mapPawns.FreeColonistsSpawned.Single(p=>p.GetComp<OriginComp>()?.HasClassLevels==true);
            var c=candidateHero.GetComp<OriginComp>();
            var b=AdventureRules.Now;
            if(GenCommandLine.CommandLineArgPassed("rimdndreload")){
                check(b.badges && b.work==75 && c.HasClassLevels && !GuildBadge.Available(candidateHero,GuildBadge.Def).Any(),"Colony rules and badge consumption saved");
                log("Reload complete");
                Application.Quit();
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrlegacy")){
                check(!b.badges,"Existing colony keeps free entry");
                b.badges=true;
                GenPlace.TryPlaceThing(GuildBadge.Create(),candidateHero.Position,candidateHero.Map,ThingPlaceMode.Near);
            }
            check(b.badges && !ReferenceEquals(RimDndMod.Defaults.balance,b),"Independent colony settings");
            for(int i=0;i<3;i++){
                var copy=RimDndMod.Settings.Copy();
                copy.bannedSpells.Add("meteorSwarm");
                AdventureRules.Preset(copy,i);
                check(copy.bannedSpells.Contains("meteorSwarm") && AdventureRules.Match(copy)==3,
                    "Preset preserves custom spell bans "+i);
                copy.bannedSpells.Clear();
                check(AdventureRules.Match(copy)==i && copy.balance.badges==(i!=0),"Preset "+i);
            }
            var control=Current.Game.GetComponent<SetupControls>();
            check(GuildBadge.Available(candidateHero,GuildBadge.Def).Sum(t=>t.stackCount)==1,"One starting badge");
            check(!control.NeedsRelief(),"No recovery while badge available");
            var badge=GuildBadge.Available(candidateHero,GuildBadge.Def).First();
            badge.Destroy();
            c.StorePlan(c.TrialRoute());
            check(!c.TakePlannedLevel() && !c.HasClassLevels,"Plan cannot bypass missing badge");
            check(control.NeedsRelief(),"Worldwide check permits recovery");
            b.badges=false;
            check(GuildBadge.Check(c,out var free) && free==null && !control.NeedsRelief(),"Free entry needs no badge");
            b.badges=true;
            control.CheckRelief();
            var steel=ThingMaker.MakeThing(ThingDefOf.Steel);
            steel.stackCount=25;
            GenPlace.TryPlaceThing(steel,candidateHero.Position,candidateHero.Map,ThingPlaceMode.Near);
            check(control.Supply(candidateHero,ThingDefOf.Steel,25) && !control.Supply(candidateHero,ThingDefOf.Steel,25),"One recovery payout");
            check(c.TakePlannedLevel() && c.Build.Level==1 && !GuildBadge.Available(candidateHero,GuildBadge.Def).Any(),"First class spends one badge");
            check(!control.NeedsRelief(),"Classed pawn prevents recovery");
            c.Build.XP=c.Build.Cost;
            check(c.TakePlannedLevel() && c.Build.Level==2,"Next level needs no badge");
            b.work=75;
            int xp=c.Build.XP;
            for(int i=0;i<4;i++)c.AwardWork(GenTicks.TicksGame);
            check(c.Build.XP-xp==3*Experience.WorkRate(c.Build.Level),"Fractional work XP preserved");
            b.work=100;
            var d=new Block{Scores=new[]{18,16,10,10,10,10}};
            check(WeaponBonuses.Flat(d,WeaponFamily.Melee)==16 && WeaponBonuses.Flat(d,WeaponFamily.Bow)==12 &&
                WeaponBonuses.Flat(d,WeaponFamily.Crossbow)==6 && WeaponBonuses.Flat(d,WeaponFamily.Automatic)==0,"Flat damage by family");
            if(WeaponBonuses.NativeArmor){
                check(WeaponBonuses.Penetration(d,WeaponFamily.Melee)==.4f &&
                    WeaponBonuses.Penetration(d,WeaponFamily.Automatic)==.3f &&
                    WeaponBonuses.Penetration(d,WeaponFamily.Finesse,new[]{8,16})==.3f &&
                    WeaponBonuses.Penetration(d,WeaponFamily.Thrown,new[]{8,16})==0,"Physical penetration by modifier");
            }
            check(WeaponBonuses.Share(ThingDef.Named("Gun_AssaultRifle"))==50 &&
                WeaponBonuses.Share(ThingDef.Named("Gun_Autopistol"))==75 && WeaponBonuses.Share(ThingDef.Named("Bow_Short"))==100,"Weapon speed shares");
            check(WeaponBonuses.Family(ThingDef.Named("Pila"))==WeaponFamily.Thrown &&
                WeaponBonuses.Ranged(candidateHero,ThingDef.Named("Bow_Short"),ThingDef.Named("Pilum_Thrown"))==
                WeaponBonuses.Flat(c.Read(),WeaponFamily.Bow),"Physical ranged weapon bonus");
            var stock=DefDatabase<TraderKindDef>.GetNamed("Orbital_Exotic").stockGenerators.OfType<BadgeStock>().Single();
            var rewards=DefDatabase<ThingSetMakerDef>.GetNamed("Reward_ItemsStandard").root;
            var ruins=DefDatabase<ThingSetMakerDef>.GetNamed("MapGen_AncientTempleContents").root;
            int trade=0,quests=0,loot=0,components=0;
            for(int n=0;n<100;n++){
                if(stock.GenerateThings(PlanetTile.Invalid).Any())trade++;
                if(rewards.Generate(new ThingSetMakerParams{totalMarketValueRange=new FloatRange(1000,1150)}).Any(t=>t.def==GuildBadge.Def))quests++;
                var items=ruins.Generate();
                if(items.Any(t=>t.def==GuildBadge.Def))loot++;
                if(items.Any(t=>t.def.defName=="ComponentSpacer"))components++;
            }
            log($"100 rolls · exotic {trade}, rewards {quests}, ancient {loot}, ancient advanced components {components}");
            check(trade>0 && quests>0 && loot>0,"All supply routes");
            b.badges=false;
            check(!stock.GenerateThings(PlanetTile.Invalid).Any() && !GuildBadge.Roll(100,300),"Free entry disables badge supply");
            b.badges=true;
            var g=GuildLedger.CurrentLedger;
            var stage=g.stage;
            g.stage=GuildStage.Offered;
            AccessTools.Field(typeof(GuildLedger),"badgeRoll").SetValue(g,9900);
            check(g.OffersBadge(GuildJob.Fallen) && !g.OffersBadge(GuildJob.Survey) && g.OffersBadge(GuildJob.Fallen),
                "Switching jobs preserves guaranteed promotion and repeat odds");
            g.stage=stage;
            candidateHero.equipment.DestroyAllEquipment();
            weapon=(ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("MeleeWeapon_LongSword"),ThingDefOf.Steel);
            candidateHero.equipment.AddEquipment(weapon);
            check(weapon.def.SpecialDisplayStats(StatRequest.For(weapon)).Any(r=>r.LabelCap.ToString().Contains("RR_WeaponBonus".Translate().ToString())),"Weapon card");
            check(candidateHero.def.SpecialDisplayStats(StatRequest.For(candidateHero)).Any(r=>r.LabelCap.ToString().Contains("RR_HitPlus".Translate().ToString())),"Pawn card");
            var stats=c.Read();
            int saved=stats.Scores[0];
            try{
                stats.Scores[0]=18;
                var verb=candidateHero.equipment.PrimaryEq.AllVerbs.First(v=>v.verbProps.IsMeleeAttack && v.tool!=null);
                var method=AccessTools.Method(verb.GetType(),"DamageInfosToApply");
                var foe=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p!=candidateHero);
                DamageInfo Sample(int rate){
                    b.damage=rate;
                    Rand.PushState(123);
                    try{
                        object[] args=method.GetParameters().Length==2?new object[]{new LocalTargetInfo(foe),false}:new object[]{new LocalTargetInfo(foe)};
                        return ((System.Collections.Generic.IEnumerable<DamageInfo>)method.Invoke(verb,args)).First();
                    }finally{Rand.PopState();}
                }
                float before=Sample(0).Amount,after=Sample(100).Amount;
                if(WeaponBonuses.NativeArmor){
                    float high=Sample(100).ArmorPenetrationInt;
                    stats.Scores[0]=stats.Baseline[0];
                    float low=Sample(100).ArmorPenetrationInt;
                    stats.Scores[0]=18;
                    log($"Steel sword AP {low} -> {high}");
                    check(Math.Abs(high-low-WeaponBonuses.Penetration(stats,WeaponFamily.Melee))<.001 && high>low,"Single AP bonus on actual hit");
                }
                log($"Melee {verb.GetType().Name} {before} -> {after}");
                float factor=verb.verbProps.GetDamageFactorFor(verb,candidateHero);
                check(after>before && Math.Abs(WeaponBonuses.Flat(stats,WeaponFamily.Melee)*factor-
                    (verb.verbProps.AdjustedMeleeDamageAmount(verb,candidateHero)-Base()))<.01,"One primary damage bonus before factors");
                float Base(){
                    b.damage=0;
                    try{return verb.verbProps.AdjustedMeleeDamageAmount(verb,candidateHero);}
                    finally{b.damage=100;}
                }
                log(WeaponBonuses.DamageDetails(weapon,candidateHero));
            }finally{stats.Scores[0]=saved;b.damage=100;}
            if(ModsConfig.IsActive("DankPyon.Medieval.Overhaul"))
                check(WeaponBonuses.Family(ThingDef.Named("DankPyon_Crossbow"))==WeaponFamily.Crossbow &&
                    WeaponBonuses.Family(ThingDef.Named("DankPyon_Bow_Hunting"))==WeaponFamily.Bow,"Medieval weapon families");
            Messages.Clear();
            Show(new RulesWindow());
        }
        if(frame==26)Shot("Quick");
        if(frame==30)AccessTools.Field(typeof(RulesPanel),"tab").SetValue(AccessTools.Field(typeof(RulesWindow),"panel").GetValue(panel),5);
        if(frame==39)Shot("Advanced");
        if(frame==43)Show(new Dialog_InfoCard(weapon));
        if(frame==55)Shot("Weapon");
        if(frame==59)Show(new Dialog_InfoCard(candidateHero));
        if(frame==71)Shot("Pawn");
        if(frame==74){
            panel.Close(false);
            candidateHero.equipment.DestroyAllEquipment();
            weapon=(ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("Gun_AssaultRifle"));
            candidateHero.equipment.AddEquipment(weapon);
            check(Math.Abs(WeaponBonuses.Delay(candidateHero,.5)-.75)<.001,"Half automatic reduction");
            if(WeaponBonuses.NativeArmor){
                var data=candidateHero.GetComp<OriginComp>().Read();
                int original=data.Scores[1];
                var ammo=weapon.GetComp<CompEquippable>().PrimaryVerb.verbProps.defaultProjectile;
                var bullet=(Projectile)GenSpawn.Spawn(ammo,candidateHero.Position,candidateHero.Map);
                try{
                    data.Scores[1]=data.Baseline[1]+6;
                    bullet.Launch(candidateHero,candidateHero.Position+IntVec3.East,candidateHero.Position+IntVec3.East,ProjectileHitFlags.All,false,weapon);
                    data.Scores[1]=data.Baseline[1];
                    check(Math.Abs(bullet.ArmorPenetration-ammo.projectile.GetArmorPenetration(weapon)-.3f)<.001,"Rifle retains launch Dexterity");
                }finally{data.Scores[1]=original;bullet.Destroy();}
            }
            Show(new Dialog_InfoCard(weapon));
        }
        if(frame==85)Shot("Rifle");
        if(frame==88){
            panel.Close(false);
            candidateHero.GetComp<OriginComp>().CheckAttackRates(check,log);
            AdventureRules.Now.work=75;
            GameDataSaveLoader.SaveGame("AdventureCheck");
            log("Adventure complete");
            Application.Quit();
        }
    }
}

public sealed partial class OriginComp
{
    internal void CheckAttackRates(Action<bool,string> check,Action<string> log){
        var prior=(build,spells);
        var req=StatRequest.For(Caster);
        float Factor(string name){
            float value=1;
            StatDef.Named(name).parts.OfType<ClassPart>().Single().TransformValue(req,ref value);
            return value;
        }
        try{
            foreach(var (id,pct) in new[]{("MeleeWeapon_LongSword",100),("Bow_Short",100),("Gun_Autopistol",75),("Gun_AssaultRifle",50)}){
                Caster.equipment.DestroyAllEquipment();
                var def=ThingDef.Named(id);
                Caster.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(def,def.MadeFromStuff?GenStuff.DefaultStuffFor(def):null));
                build=new Progression{XP=355000};
                spells=new SpellState();
                for(int i=1;i<=20;i++){
                    if(!build.Take(PathClass.Fighter,i==1?"Athletics":"",i==1?"Defense":"",i==3?"Champion":"",i==7?"Protection":null))
                        throw new Exception("Fighter setup "+i);
                    if(i is not (1 or 5 or 11 or 20))continue;
                    int attacks=i==1?1:i==5?2:i==11?3:4;
                    foreach(bool haste in new[]{false,true}){
                        spells.grantedHasteUntil=spells.hasteUntil=haste?PowerTick+600:0;
                        double expected=1-(1-(haste?.5:1)/attacks)*pct/100;
                        string key=def.IsMeleeWeapon?"MeleeCooldownFactor":"RangedCooldownFactor";
                        float actual=Factor(key);
                        if(Math.Abs(actual-expected)>.001 || (!def.IsMeleeWeapon &&
                            Math.Abs(Factor("AimingDelayFactor")-(haste?1-pct/200d:1))>.001))
                            throw new Exception($"{id} Fighter {i} Haste {haste} expected {expected} got {actual}, aim {Factor("AimingDelayFactor")}");
                    }
                }
                check(true,id+" · Fighter 1/5/11/20 with and without Haste");
            }
        }finally{(build,spells)=prior;Invalidate();}
    }
}
