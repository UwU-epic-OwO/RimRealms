using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace RimDND;

// Disposable CE combat profile. The operator occupies the interaction cell
// south of the north-facing tripod. The firing lane runs east, through the
// embrasure, while the immediately adjacent solid wall obscures the operator.
public sealed partial class OriginComp
{
    sealed class CornerTrial
    {
        internal Pawn wizard,operatorPawn;
        internal Building_Turret turret;
        internal CompMannable crew;
        internal Func<int> magazine;
        internal int start,rounds,hp,spent;
        internal Func<float> pressure;
        internal float peak;
        internal bool suppressed;
        internal bool sight,operating;
        internal string aim;
        internal Vector3 gunCell,camera;
        internal int sampled;
        internal float size=10;
        internal void Frame(int ticks){
            if(ticks<=sampled || !wizard.Spawned || wizard.Dead || wizard.Downed || wizard.Map!=Find.CurrentMap)return;
            var pos=wizard.DrawPos;
            pos.y=gunCell.y;
            var delta=pos-gunCell;
            float aspect=(float)UI.screenWidth/Math.Max(1,UI.screenHeight);
            float wide=(Math.Abs(delta.x)*.5f+4f)/Math.Max(.75f,aspect);
            float tall=Math.Abs(delta.z)*.5f+3.5f;
            float target=Math.Max(10f,Math.Max(wide,tall));
            // Smooth in simulation time. Ignore recording frame rate and hold
            // the last view when the pawn goes down or leaves the map.
            float ease=1f-Mathf.Exp(-(ticks-sampled)/13f);
            sampled=ticks;
            camera=Vector3.Lerp(camera,gunCell+delta*.5f,ease);
            size=Mathf.Lerp(size,target,ease);
            Find.CameraDriver.SetRootPosAndSize(camera,size);
        }
        internal Action<string> report;
    }
    CornerTrial cornerTrial;

    static void CheckSuppressionPart(Pawn pawn,int level,Action<bool,string> check,Action<string> log){
        var stat=ExtendedSuppression.Stat;
        if(!ModsConfig.IsActive("CETeam.CombatExtended")){
            check(stat==null && !ExtendedSuppression.IsSuppressed(pawn),"No CE suppression adapter in vanilla");
            return;
        }
        var part=stat?.parts?.OfType<SuppressionPart>().SingleOrDefault();
        check(part!=null,"One CE suppression modifier");
        var req=StatRequest.For(pawn);
        float scaled=.25f,zero=0;
        part.TransformValue(req,ref scaled);
        part.TransformValue(req,ref zero);
        string explanation=part.ExplanationPart(req);
        log($"Suppression {pawn.Faction} level={level} factor={scaled*4:F3} live={pawn.GetStatValue(stat):F3} {explanation}");
        check(zero==0 && (level==0?scaled==.25f && explanation==null:
            scaled>0 && scaled*4<=LevelSuppression(level)+.0001 && explanation!=null &&
            !explanation.Contains("RR_CE") && !explanation.Contains("{")),
            "Respect CE baseline and immunity, reduce suppression on trained pawns");
    }

    internal Pawn SetupCorner(Action<bool,string> check,Action<string> log,out IntVec3 center,
        out List<Pawn> defenders,out List<Thing> structures)
    {
        check(ExtendedArmor.Enabled,"Corner KPV requires Combat Extended");
        var map=Caster.Map;
        var origin=PrepareCombatField(map);
        center=origin;
        var pieces=new List<Thing>();
        structures=pieces;
        IntVec3 At(int x,int z)=>origin+new IntVec3(x,0,z);
        Building Build(string name,int x,int z){
            var def=ThingDef.Named(name);
            var piece=(Building)ThingMaker.MakeThing(def,def.MadeFromStuff?ThingDefOf.Steel:null);
            piece.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(piece,At(x,z),map,Rot4.North);
            pieces.Add(piece);
            return piece;
        }
        for(int x=-14;x<=-10;x++)
            for(int z=-3;z<=3;z++)
                map.terrainGrid.SetTerrain(At(x,z),x==-10?TerrainDefOf.MetalTile:TerrainDefOf.Concrete);
        for(int z=-7;z<=7;z++)Build(z==0?"CE_Embrasure":"Wall",-9,z);
        for(int x=-14;x<=-10;x++){
            Build("Wall",x,4);
            Build("Wall",x,-4);
        }
        var turret=(Building_Turret)Build("Turret_KPV",-10,0);
        var crew=turret.GetComp<CompMannable>();
        check(crew!=null && turret.InteractionCell==At(-10,-1),"Perpendicular gunner behind solid wall");
        check(map.listerBuildings.allBuildingsColonistCombatTargets.Contains(turret),
            "CE KPV is registered as a colony combat target");
        // Use the real CE gun and its ordinary magazine. Only buy one belt.
        var ammo=AccessTools.Property(turret.GetType(),"CompAmmo").GetValue(turret);
        var count=AccessTools.Property(ammo.GetType(),"CurMagCount");
        int Magazine()=>(int)count.GetValue(ammo);
        var round=ThingDef.Named("Ammo_145x114mm_FMJ");
        AccessTools.Method(ammo.GetType(),"ResetAmmoCount").Invoke(ammo,new object[]{round});
        check(Magazine()>0,"KPV loaded with "+Magazine()+" rounds of "+round.defName);

        Pawn Spawn(bool hostile,IntVec3 pos){
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(hostile?PawnKindDefOf.Pirate:PawnKindDefOf.Colonist,
                hostile?Faction.OfPirates:Faction.OfPlayer,tile:map.Tile,forceGenerateNewPawn:true,
                canGeneratePawnRelations:false,allowPregnant:false,mustBeCapableOfViolence:true,fixedBiologicalAge:25));
            p.equipment.DestroyAllEquipment();
            p.apparel.DestroyAll();
            void Wear(string id,ThingDef fabric=null){
                var def=ThingDef.Named(id);
                p.apparel.Wear((Apparel)ThingMaker.MakeThing(def,def.MadeFromStuff?fabric??ThingDefOf.Cloth:null));
            }
            Wear("Apparel_Pants");
            Wear("Apparel_BasicShirt");
            Wear("Apparel_FlakVest",ThingDefOf.Steel);
            if(!hostile)Wear("Apparel_SimpleHelmet",ThingDefOf.Steel);
            else{
                Wear("Apparel_Duster",ThingDefOf.Leather_Plain);
                p.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("Gun_AssaultRifle")));
            }
            p.skills.GetSkill(SkillDefOf.Shooting).Level=14;
            GenSpawn.Spawn(p,pos,map);
            p.Drawer.tweener.ResetTweenedPosToRoot();
            return p;
        }
        var op=Spawn(false,turret.InteractionCell);
        defenders=new(){op};
        op.drafter.Drafted=true;
        var order=JobMaker.MakeJob(JobDefOf.ManTurret,turret);
        order.playerForced=true;
        order.expiryInterval=6000;
        op.jobs.TryTakeOrderedJob(order,requestQueueing:false);
        // Finish the genuine manning toil before the hostile enters play.
        for(int tick=0;tick<90 && !crew.MannedNow;tick++)Find.TickManager.DoSingleTick();
        log($"KPV placed at {turret.Position}, operator {op.Position}, task {op.CurJobDef}, manned={crew.MannedNow}");
        check(crew.ManningPawn==op && crew.MannedNow && op.Position==turret.InteractionCell,
            "Colonist is operating the mounted KPV");
        bool close=GenCommandLine.CommandLineArgPassed("rrclose");
        var mage=Spawn(true,At(close?7:13,0));
        center=At(close?-2:1,0);
        LoadTestMagazine(mage.equipment.PrimaryEq.PrimaryVerb,log);
        var comp=mage.GetComp<OriginComp>();
        check(comp.MakeAdventurer(PathClass.Wizard,20,"Evocation"),"Level 20 Evocation specialist");
        CheckSuppressionPart(op,0,check,log);
        CheckSuppressionPart(mage,20,check,log);
        var ce=mage.AllComps.Single(c=>c.GetType().FullName=="CombatExtended.CompSuppressable");
        var pressure=AccessTools.Property(ce.GetType(),"CurrentSuppression").GetMethod.CreateDelegate<Func<float>>(ce);
        comp.raidSiege=GenCommandLine.CommandLineArgPassed("rrcornerbreach");
        LordMaker.MakeNewLord(Faction.OfPirates,new LordJob_AssaultColony(Faction.OfPirates,false,false,false,false,false),map,new[]{mage});
        bool gunSight=GenSight.LineOfSight(mage.Position,turret.Position,map,true);
        bool opSight=GenSight.LineOfSight(mage.Position,op.Position,map,true);
        log($"Wizard {mage.Position}, siege={comp.raidSiege}, cap={EnemyTuning.SpellCap}, activity={EnemyTuning.Activity},"+
            $" gun LOS={gunSight}, operator LOS={opSight}, verb={turret.AttackVerb?.GetType().Name}, CE firing solution={turret.AttackVerb?.CanHitTarget(mage)}");
        check(gunSight && !opSight,"Weapon exposed through embrasure, operator hidden");
        log($"Wizard turret check magicMissile={comp.TurretShot("magicMissile",turret)} acidArrow={comp.TurretShot("acidArrow",turret)}");
        cornerTrial=new CornerTrial{wizard=mage,operatorPawn=op,turret=turret,crew=crew,magazine=Magazine,
            pressure=pressure,
            gunCell=turret.Position.ToVector3Shifted(),camera=center.ToVector3Shifted(),
            start=GenTicks.TicksGame,rounds=Magazine(),hp=turret.HitPoints,report=log,operating=true};
        // Normal player order. Do not direct the hostile, force a hit, skip
        // warmup or bypass CE's sight, suppression and ammunition rules.
        turret.OrderAttack(mage);
        return mage;
    }

    internal void CornerFrame(bool final){
        var state=cornerTrial;
        if(state==null)return;
        var mage=state.wizard;
        var op=state.operatorPawn;
        var gun=state.turret;
        int ticks=GenTicks.TicksGame-state.start;
        void Log(string msg)=>state.report($"Corner +{ticks} {msg}");
        state.Frame(ticks);
        float pressure=state.pressure();
        state.peak=Math.Max(state.peak,pressure);
        bool suppressed=ExtendedSuppression.IsSuppressed(mage);
        if(state.suppressed!=suppressed){
            state.suppressed=suppressed;
            Log($"CE suppressed={suppressed}, pressure={pressure:F1}");
        }
        bool visible=mage.Spawned && op.Spawned && mage.Map==op.Map &&
            GenSight.LineOfSight(mage.Position,op.Position,mage.Map,true);
        if(visible!=state.sight){state.sight=visible;Log($"operator LOS={visible}, mage {mage.Position}, operator {op.Position}");}
        bool operating=gun.Spawned && state.crew.MannedNow;
        if(operating!=state.operating){state.operating=operating;Log($"manned={operating}, operator job={op.CurJobDef}");}
        var cast=mage.GetComp<OriginComp>()?.spells;
        if(state.aim!=cast?.cast){
            state.aim=cast?.cast;
            if(state.aim!=null)Log($"aim {cast.cast} at {cast.objectTarget?.def.defName??cast.target?.def.defName??"cell"} from {mage.Position}, operator LOS={visible}");
        }
        int hp=gun.Spawned?gun.HitPoints:0;
        if(state.hp!=hp){Log($"KPV HP {state.hp} -> {hp}");state.hp=hp;}
        if(gun.Spawned){
            int count=state.magazine();
            if(count<state.rounds){
                state.spent+=state.rounds-count;
                Log($"KPV belt {state.rounds} -> {count}, manned={operating}, operator LOS={visible}");
            }
            state.rounds=count;
        }
        if(!final)return;
        Log($"Peak CE suppression {state.peak:F1}");
        Log($"KPV rounds spent={state.spent}, HP={hp}, manned={operating}, wizard down={mage.Downed}, dead={mage.Dead}, gunner down={op.Downed}, dead={op.Dead}");
        cornerTrial=null;
    }
}
