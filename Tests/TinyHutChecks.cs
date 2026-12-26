using System;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeTinyHut(Action<bool,string> check){
        var map=Caster.Map;
        const string id="tinyHut";
        var hutDef=StructureDef(id);
        bool zh=GenCommandLine.CommandLineArgPassed("rrchinese");
        check(hutDef.label==(zh?"微型小屋":"Tiny Hut") &&
            DisplayText.Get(StructurePages.First(x=>x.id==id).detail).Contains(zh?"右键点击":"right-click"),
            "Tiny Hut definition and spellbook language "+hutDef.label);
        if(GenCommandLine.CommandLineArgPassed("rimdndreload")){
            var loaded=map.listerThings.ThingsOfDef(hutDef).OfType<TinyHut>().Single();
            var sleeper=loaded.GetCurOccupant(0);
            var normal=sleeper?.ownership?.OwnedBed;
            check(sleeper!=null && normal?.Spawned==true && normal!=loaded &&
                sleeper.CurJobDef.defName=="RimRealms_HutRest" && loaded.expires>PowerTick && loaded.expires<PowerTick+20000,
                "Saved sleep keeps the normal bed and original remaining lifetime");
            float rest=sleeper.needs.rest.CurLevelPercentage;
            for(int i=0;i<320;i++)Find.TickManager.DoSingleTick();
            check(sleeper.CurrentBed()==loaded && !sleeper.Awake() && sleeper.needs.rest.CurLevelPercentage>rest &&
                TinyHut.Blocks(sleeper,new DamageInfo(DamageDefOf.Blunt,45,1,-1,Caster)),
                "Sleeping job, protection and rest resume after load");
            loaded.expires=PowerTick+1;
            for(int i=0;i<10;i++)Find.TickManager.DoSingleTick();
            check(loaded.Destroyed && sleeper.ownership.OwnedBed==normal && normal.IsOwner(sleeper),
                "Saved sleep expires without disturbing home assignment");
            return;
        }
        var cell=GenRadial.RadialCellsAround(Caster.Position,10,false)
            .First(x=>StructureAim(id,x) && Caster.CanReach(x,PathEndMode.OnCell,Danger.Some));
        var footprint=SpellFootprint(id,cell);
        var other=footprint.Single(c=>c!=cell);
        var obstacle=GenSpawn.Spawn(ThingDefOf.Steel,other,map);
        check(!StructureAim(id,cell),"Second bedroll cell blocks placement");
        obstacle.Destroy();
        CastStructure(id,cell,3);
        var hut=cell.GetThingList(map).OfType<TinyHut>().Single();
        check(hut.Spawned && hut.expires==PowerTick+20000 && !hut.def.useHitPoints &&
            hut.OccupiedRect().Cells.All(c=>footprint.Contains(c)) && hut.SleepingSlotsCount==1,
            "One walkable bed for eight colony hours");
        hut.TakeDamage(new DamageInfo(DamageDefOf.Blunt,999,1,-1,Caster));
        check(hut.Spawned && !hut.Destroyed,"Direct damage leaves the shelter intact");
        var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
            tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,fixedBiologicalAge:25));
        p.health.Reset();
        GenSpawn.Spawn(p,hut.GetSleepingSlotPos(0),map);
        var homeCell=GenRadial.RadialCellsAround(Caster.Position,10,false).First(x=>StructureAim(id,x));
        var home=(Building_Bed)ThingMaker.MakeThing(ThingDef.Named("SleepingSpot"));
        home.SetFaction(Faction.OfPlayer);
        GenSpawn.Spawn(home,homeCell,map,Rot4.South);
        try{
            p.ownership.ClaimBedIfNonMedical(home);
            p.needs.rest.CurLevelPercentage=.15f;
            var hit=new DamageInfo(DamageDefOf.Blunt,45,1,-1,Caster);
            check(!TinyHut.Blocks(p,hit) && hut.GetFloatMenuOptions(p).Any(o=>!o.Disabled &&
                o.Label.Contains("RR_HutRest".Translate().ToString())) && hut.OrderRest(p),
                "Right-click sleep order available and no immunity while standing");
            for(int i=0;i<340;i++)Find.TickManager.DoSingleTick();
            check(p.CurrentBed()==hut && !p.Awake() && p.needs.rest.CurLevelPercentage>.15f &&
                p.ownership.OwnedBed==home && p.GetComp<OriginComp>().Sheltered,
                "Sleeping in the hut restores rest and preserves the home bed");
            check(TinyHut.Blocks(p,hit) && !TinyHut.Blocks(p,new DamageInfo(DamageDefOf.Burn,5)),
                "Sleeping occupant wards off an attack but not ambient harm");
            var temp=p.GetComp<OriginComp>().TempHP;
            var before=p.health.summaryHealth.SummaryHealthPercent;
            p.TakeDamage(hit);
            check(!p.Dead && p.health.summaryHealth.SummaryHealthPercent==before &&
                p.GetComp<OriginComp>().TempHP==temp,"Attack shield precedes temporary HP");
            using(TypedResistance.Spell(p,Caster,RadiantDamage,"mindSliver"))
                p.TakeDamage(new DamageInfo(RadiantDamage,4,.4f,-1,Caster));
            check(temp>0 && p.GetComp<OriginComp>().TempHP<temp,"Psychic attack bypasses the hut and reaches temporary HP");
            p.jobs.EndCurrentJob(JobCondition.InterruptForced);
            check(!TinyHut.Blocks(p,hit) && !hut.IsOwner(p) && p.ownership.OwnedBed==home,
                "Leaving the shelter releases the sleeping slot and ends immunity");
            check(hut.OrderRest(p),"Rest can be ordered again");
            for(int i=0;i<45;i++)Find.TickManager.DoSingleTick();
            check(p.CurrentBed()==hut && !p.Awake(),"Occupied shelter before expiry");
            GameDataSaveLoader.SaveGame("TinyHut050");
            hut.expires=PowerTick+1;
            for(int i=0;i<10;i++)Find.TickManager.DoSingleTick();
            check(hut.Destroyed && p.CurrentBed()!=hut && !TinyHut.Blocks(p,hit) && p.ownership.OwnedBed==home,
                "Expiry during sleep removes the shelter and leaves home ownership intact");
        }finally{
            if(hut.Spawned)hut.Destroy();
            if(p.Spawned)p.DeSpawn();
            if(home.Spawned)home.Destroy();
        }
    }
}
