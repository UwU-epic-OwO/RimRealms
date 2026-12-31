using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void StrikeBuild(C path,int level,bool rage=false){
        build=new Progression{XP=355000};
        for(int n=1;n<=level;n++)
            if(!build.Take(path,n==1?Progression.Trainings(path)[0]:"",path==C.Fighter && n==1?"Dueling":"",
                n==3?(path==C.Fighter?"Champion":path==C.Barbarian?"Berserker":"Thief"):""))
                throw new Exception(path+" level "+n);
        reckless=rage;
        heroUntil=rage?new(){{C.Barbarian,PowerTick+1000}}:null;
        Invalidate();
    }
}

public sealed partial class FrontierChecks
{
    Pawn striker;
    Window card;
    void StrikeTest(){
        if(frame==5){
            var map=Find.CurrentMap;
            var target=map.mapPawns.FreeColonistsSpawned.First();
            Rand.PushState(1267);
            try{striker=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                fixedBiologicalAge:25,forceGenerateNewPawn:true,mustBeCapableOfViolence:true));}
            finally{Rand.PopState();}
            GenSpawn.Spawn(striker,CellFinder.RandomClosewalkCellNear(target.Position,map,5),map);
            var p=striker;
            var c=p.GetComp<OriginComp>();
            var data=c.Read();
            p.skills.GetSkill(SkillDefOf.Melee).Level=12;
            var balance=AdventureRules.Now;
            void Equip(string id){
                p.equipment.DestroyAllEquipment();
                if(id!=null){
                    var def=ThingDef.Named(id);
                    var weapon=(ThingWithComps)ThingMaker.MakeThing(def,def.MadeFromStuff?ThingDefOf.Steel:null);
                    p.equipment.AddEquipment(weapon);
                }
                c.Invalidate();
            }
            void Trial(string id,C path,int level,int str,int dex,bool rage=false,int rune=0){
                c.StrikeBuild(path,level,rage);
                Equip(id);
                data.Scores[0]=str;data.Scores[1]=dex;
                if(rune>0)p.equipment.Primary.GetComp<GuildEnchantment>().level=rune;
                float last=0;
                foreach(int x in new[]{2,3,4}){
                    balance.damage=x*25;
                    StatDefOf.MeleeDPS.Worker.ClearCacheForThing(p);
                    var preview=CombatReadout.Melee(p);
                    var actual=p.GetStatValue(StatDefOf.MeleeDPS);
                    LogLine($"TRIAL {id??"Fist"} {path}{level} rage={rage} rune={rune} x{x} damage={preview.damage:F3} hit={preview.accuracy:F4} seconds={preview.interval:F4} dps={preview.dps:F3} native={actual:F3}");
                    LogLine(preview.details);
                    Check(Math.Abs(preview.dps-actual)<.02 && actual>last,"DPS and ordering");
                    last=actual;
                    // Sample real first physical injuries with the same rolls at each scale.
                    var verbs=p.meleeVerbs.GetUpdatedAvailableVerbsList(false).Where(e=>e.IsMeleeAttack && e.GetSelectionWeight(null)>0).ToArray();
                    double total=0,seconds=0;
                    Rand.PushState(1267);
                    try{
                        for(int i=0;i<1200;i++){
                            var v=verbs.RandomElementByWeight(e=>e.GetSelectionWeight(null)).verb;
                            var method=AccessTools.Method(v.GetType(),"DamageInfosToApply");
                            object[] args=method.GetParameters().Length==2?new object[]{new LocalTargetInfo(target),false}:new object[]{new LocalTargetInfo(target)};
                            var hit=((IEnumerable<DamageInfo>)method.Invoke(v,args)).First();
                            total+=hit.Amount;seconds+=v.verbProps.AdjustedCooldownTicks(v,p)/60d;
                        }
                    }finally{Rand.PopState();}
                    LogLine($"SAMPLE x{x} n=1200 mean={total/1200:F3} dps={total*preview.accuracy/seconds:F3}");
                }
            }
            c.ProbeStyles(Check);
            Trial("MeleeWeapon_LongSword",C.Fighter,1,16,12);
            Trial("MeleeWeapon_LongSword",C.Fighter,5,18,12);
            Trial("MeleeWeapon_Knife",C.Rogue,5,10,18);
            Trial("MeleeWeapon_LongSword",C.Barbarian,9,20,12,true);
            var swing=p.equipment.PrimaryEq.AllVerbs.First(v=>v.verbProps.IsMeleeAttack && v.tool!=null);
            var props=swing.verbProps;
            var basis=props.AdjustedMeleeDamageAmount(swing.tool,p,swing.EquipmentSource,swing.HediffCompSource);
            float factor=props.GetDamageFactorFor(swing,p);
            Check(Math.Abs(props.AdjustedMeleeDamageAmount(swing,p)-basis-32*factor)<.02 && factor>1,"20 STR + 12 rage before Reckless x"+factor);
            Trial("MeleeWeapon_Spear",C.Fighter,14,19,14,false,3);
            Equip(null);
            c.StrikeBuild(C.Monk,1);
            data.Scores[0]=10;data.Scores[1]=18;
            Check(c.Build.SetGrant("Origin","Tavern Brawler"),"Tavern Brawler granted");
            var fist=p.meleeVerbs.GetUpdatedAvailableVerbsList(false).First(e=>e.IsMeleeAttack).verb;
            Check(WeaponBonuses.Strike(p,fist).flat==26 && WeaponBonuses.Strike(p,fist).flat==26,"DEX 16, martial arts 2 and tavern 8 on each fist");
            Trial("MeleeWeapon_Spear",C.Fighter,14,19,14);
            Check(WeaponBonuses.Flat(data,WeaponFamily.Bow)==8 && WeaponBonuses.Flat(data,WeaponFamily.Crossbow)==4,"Bow and crossbow");
            if(!ExtendedCombat.Enabled){
                Equip("Bow_Short");
                var ranged=CombatReadout.Ranged(p,p.equipment.Primary);
                LogLine(ranged.details);
                Check(ranged.dps>0,"Ranged cycle");
                Equip("MeleeWeapon_Spear");
            }
            Check("RR_DamageMelee".Translate().ToString()==(GenCommandLine.CommandLineArgPassed("rrchinese")?"近战与徒手":"Melee and unarmed"),"UI language");
            Find.Selector.ClearSelection();
            card=new SheetWindow(p);
            Find.WindowStack.Add(card);
        }
        if(frame==44){
            var entries=(List<StatDrawEntry>)AccessTools.Field(typeof(StatsReportUtility),"cachedDrawEntries").GetValue(null);
            var row=entries.Single(e=>e.LabelCap.ToString()=="RR_WielderDps".Translate().ToString().CapitalizeFirst());
            AccessTools.Method(typeof(StatsReportUtility),"SelectEntry",new[]{typeof(StatDrawEntry),typeof(bool)})
                .Invoke(null,new object[]{row,false});
        }
        if(frame==72)StatsReportUtility.SelectEntry(StatDefOf.MeleeDPS,false);
        if(frame==87 && !ExtendedCombat.Enabled){
            card.Close(false);
            striker.equipment.DestroyAllEquipment();
            striker.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("Bow_Short")));
            striker.GetComp<OriginComp>().Invalidate();
            card=new SheetWindow(striker);
            Find.WindowStack.Add(card);
        }
        if(frame==25 || frame==53 || frame==82 || (frame==110 && !ExtendedCombat.Enabled))ScreenCapture.CaptureScreenshot(Path.Combine(Dir,"DPS"+frame+".png"));
        if(frame==32 || frame==61){
            card.Close(false);
            card=new Dialog_InfoCard(frame==32?(Thing)striker.equipment.Primary:striker);
            Find.WindowStack.Add(card);
        }
    }
}
