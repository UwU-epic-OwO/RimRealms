using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimDND;

internal static class GuildEnchantChecks
{
    internal static void Run(Map home,Action<bool,string> check){
        bool ce=ModsConfig.IsActive("CETeam.CombatExtended");
        if(GenCommandLine.CommandLineArgPassed("rrenchload")){
            var p=home.mapPawns.FreeColonistsSpawned.First(x=>x.equipment?.Primary?.def.defName=="TA_Bow_SteppeBow");
            check(p.equipment.Primary.TryGetComp<GuildEnchantment>() is {level:2,effect:"FlameTongue"} &&
                p.apparel.WornApparel.Any(a=>a.def.defName=="TA_LamellarArmor" &&
                    a.TryGetComp<GuildEnchantment>() is {level:3,effect:"SelfRepair"}),"Saved modded bow and armor, CE="+ce);
            return;
        }
        var actor=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
            tile:home.Tile,forceGenerateNewPawn:true,mustBeCapableOfViolence:true,forceNoGear:true,fixedBiologicalAge:27));
        GenSpawn.Spawn(actor,CellFinder.RandomClosewalkCellNear(home.Center,home,12),home);
        Thing Spawn(string id)=>GenSpawn.Spawn(ThingDef.Named(id),actor.Position,home);
        void Bind(Thing gear,string id){
            var rune=Spawn("RR_Rune"+id);
            string reason=GuildEnchantment.Block(gear,rune.def);
            check(GuildEnchantment.Bind(actor,rune,gear) && rune.Destroyed,gear.def.defName+" receives "+id+" "+reason);
        }
        ThingWithComps Make(string id){
            var def=ThingDef.Named(id);
            return (ThingWithComps)ThingMaker.MakeThing(def,def.MadeFromStuff?GenStuff.DefaultStuffFor(def):null);
        }
        Pawn Target(){
            var p=PawnGenerator.GeneratePawn(PawnKindDef.Named("Bear_Grizzly"));
            GenSpawn.Spawn(p,GenAdj.CellsAdjacent8Way(actor).First(c=>c.Standable(home)),home);
            return p;
        }
        bool Burn(Pawn p)=>p.health.hediffSet.hediffs.Any(h=>h.def.defName=="Burn");
        var armor=(Apparel)Make("TA_LamellarArmor");
        actor.apparel.Wear(armor,true);
        Bind(armor,"SelfRepair");
        Bind(armor,"PlusThree");
        check(GuildArmor.WoundFactor(actor,actor.RaceProps.body.corePart,DamageDefOf.Cut)==.85f,"Modded torso coverage");
        var saber=Make("TA_SteppeSaber");
        var stuff=saber.Stuff;
        actor.equipment.AddEquipment(saber);
        Bind(saber,"PlusOne");
        Bind(saber,"FlameTongue");
        var invalid=Spawn("RR_RuneFrostBrand");
        check(!GuildEnchantment.Bind(actor,invalid,saber) && !invalid.Destroyed,"Occupied slot preserves rune");
        var beast=Target();
        var kind=beast.kindDef;
        var old=kind.modExtensions;
        try{
            kind.modExtensions=old==null?new():new List<DefModExtension>(old);
            kind.modExtensions.Add(new NonmagicalProtection{immunity=MagicalDamage.Physical});
            float Cut()=>beast.TakeDamage(new DamageInfo(DamageDefOf.Cut,6,10,-1,actor,beast.RaceProps.body.corePart,saber.def)).totalDamageDealt;
            check(Cut()>0 && Burn(beast),"Magical saber bypasses mundane immunity and burns");
            var scroll=Spawn("RR_Disenchant");
            check(GuildEnchantment.Extract(actor,scroll,saber,false) && scroll.Destroyed &&
                saber.TryGetComp<GuildEnchantment>() is {level:1,effect:null} && saber.Stuff==stuff &&
                actor.equipment.Primary==saber && Cut()>0,"Extract special, retain +1 and weapon identity");
            check(GuildEnchantment.Extract(actor,Spawn("RR_Disenchant"),saber,true) && Cut()==0,
                "After both extractions mundane protection applies");
        }finally{kind.modExtensions=old;}
        beast.Destroy();
        actor.equipment.Remove(saber);
        GenPlace.TryPlaceThing(saber,actor.Position,home,ThingPlaceMode.Near);
        var bow=Make("TA_Bow_SteppeBow");
        actor.equipment.AddEquipment(bow);
        Bind(bow,"PlusTwo");
        var recovered=home.listerThings.ThingsOfDef(ThingDef.Named("RR_RuneFlameTongue")).First();
        actor.Position=recovered.Position;
        check(GuildEnchantment.Bind(actor,recovered,bow),"Transfer recovered rune to warbow");
        void Fire(ThingWithComps firing,ThingWithComps swap){
            var victim=Target();
            var def=firing.TryGetComp<CompEquippable>().PrimaryVerb.verbProps.defaultProjectile;
            var shot=GenSpawn.Spawn(def,actor.Position,home);
            if(ce){
                var launch=AccessTools.GetDeclaredMethods(AccessTools.TypeByName("CombatExtended.ProjectileCE"))
                    .Single(m=>m.Name=="Launch" && m.GetParameters().Length==8);
                launch.Invoke(shot,new object[]{actor,new Vector2(actor.Position.x+.5f,actor.Position.z+.5f),
                    .01f,90f,.8f,def.projectile.speed,firing,1f});
            }else ((Projectile)shot).Launch(actor,victim,victim,ProjectileHitFlags.All,false,firing);
            actor.equipment.Remove(firing);
            actor.equipment.AddEquipment(swap);
            if(ce)AccessTools.Method(shot.GetType(),"Impact",new[]{typeof(Thing)}).Invoke(shot,new object[]{victim});
            else AccessTools.Method(shot.GetType(),"Impact",new[]{typeof(Thing),typeof(bool)}).Invoke(shot,new object[]{victim,false});
            check(Burn(victim),"Native "+def.defName+" retains enchantment after swap, CE="+ce);
            if(!victim.Destroyed)victim.Destroy();
            actor.equipment.DestroyEquipment(swap);
        }
        Fire(bow,Make("TA_Bow_SteppeBow"));
        var gun=Make(ce?"CE_Gun_AKM":"Gun_AssaultRifle");
        actor.equipment.AddEquipment(gun);
        var verb=gun.TryGetComp<CompEquippable>().PrimaryVerb;
        Bind(gun,"FlameTongue");
        check(verb==gun.TryGetComp<CompEquippable>().PrimaryVerb,"Original firearm verb preserved");
        Fire(gun,Make(gun.def.defName));
        gun.Destroy();
        actor.equipment.AddEquipment(bow);
        // Exercise actual hauling and 180-tick jobs with both loose and worn gear.
        var worker=actor;
        actor.Notify_Teleported();
        actor.drafter.Drafted=true;
        void Order(Thing target,string id,string output=null){
            var reagent=GenSpawn.Spawn(ThingDef.Named(id),worker.Position,home);
            var job=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed(output==null?"RR_GuildEngrave":"RR_GuildExtract"),reagent,target);
            job.count=1;
            if(output!=null)job.thingDefToCarry=ThingDef.Named(output);
            job.playerForced=true;
            int before=GuildLedger.Now;
            worker.jobs.StartJob(job,JobCondition.InterruptForced);
            int run=job.loadID;
            while(worker.CurJob?.loadID==run && GuildLedger.Now-before<3000)Find.TickManager.DoSingleTick();
            if(worker.Downed || worker.Dead)
                throw new Exception("Enchanter incapacitated during "+id+" at "+worker.Position+": "+
                    string.Join(", ",worker.health.hediffSet.hediffs.Select(h=>h.ToString())));
            check(reagent.Destroyed,"Pawn completed "+id+" on "+target.def.defName+" ticks="+(GuildLedger.Now-before)+
                " next="+worker.CurJobDef+" equipped="+GuildEnchantment.Equipped(worker,target)+" down="+worker.Downed);
        }
        var loose=Make("TA_SteppeSaber");
        GenSpawn.Spawn(loose,worker.Position,home);
        Order(loose,"RR_RuneWarning");
        Order(loose,"RR_Disenchant","RR_RuneWarning");
        check(loose.TryGetComp<GuildEnchantment>().effect==null,"Haul and extraction leave weapon intact");
        actor.drafter.Drafted=false;
        Order(armor,"RR_Disenchant","RR_RuneSelfRepair");
        Order(armor,"RR_RuneSelfRepair");
        GameDataSaveLoader.SaveGame("Enchanted");
        GuildArmorChecks.Run(home,actor,check);
        GuildWeaponChecks.Run(home,actor,check);
    }
}
