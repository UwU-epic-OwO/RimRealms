using System;
using System.Linq;
using System.Reflection;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeWildBodies(Action<bool,string> check){
        var map=Caster.Map;
        foreach(bool fox in new[]{true,false}){
            var spot=GenRadial.RadialCellsAround(Caster.Position,22,false).First(c=>c.InBounds(map) && !c.Fogged(map) &&
                c.Standable(map) && c.GetThingList(map).Count==0 && c.GetTerrain(map).fertility>=.7f);
            var p=fox?SummonedPawn.CallFey(Caster,Caster.Position):SummonedPawn.BindSpirit(Caster,"fiend",Caster.Position);
            var organ=p.RaceProps.body.AllParts.Single(t=>t.def.defName==(fox?"RR_BriarCrown":"RR_EmberTail"));
            var jaw=p.RaceProps.body.AllParts.Single(t=>t.def.defName=="AnimalJaw");
            bool home=map.areaManager.Home[spot];
            map.areaManager.Home[spot]=true;
            if(fox){
                var zone=new Zone_Growing(map.zoneManager);
                map.zoneManager.RegisterZone(zone);
                zone.AddCell(spot);
                var rice=ThingDef.Named("Plant_Rice");
                zone.SetPlantDefToGrow(rice);
                var plant=(Plant)GenSpawn.Spawn(rice,spot,map);
                plant.Growth=1f;
                try{
                    var harvest=SpiritWildWork.FindWork(p);
                    check(harvest?.def==JobDefOf.Harvest,"Briar fox recognizes ripe crops in a growing zone");
                }finally{
                    plant.Destroy();
                    map.zoneManager.DeregisterZone(zone);
                }
            }
            var target=GenSpawn.Spawn(fox?ThingDef.Named("Plant_Grass"):ThingDefOf.Fire,spot,map);
            if(fox)map.designationManager.AddDesignation(new Designation(target,DesignationDefOf.CutPlant));
            try{
                var job=SpiritWildWork.FindWork(p);
                check(job!=null && job.workGiverDef.defName==(fox?"PlantsCut":"FightFires"),"Native specialist job for "+p.LabelShort+" · "+job?.def);
                var task=job.def;
                p.jobs.StartJob(job,Verse.AI.JobCondition.InterruptForced);
                check(p.CurJob==job,"Specialist starts work");
                var cut=HediffMaker.MakeHediff(HediffDef.Named("Cut"),p,organ);
                cut.Severity=organ.def.GetMaxHealth(p)*.6f;
                p.health.AddHediff(cut);
                p.UpdateBodyWork();
                check(!p.GiftOrganReady && p.CanCarryCargo && SpiritWildWork.FindWork(p)==null && p.CurJob?.def!=task &&
                    p.MissingSprite=="",$"Injury stops specialist work and gift but leaves hauling · {p.CurJob?.def}, {p.GiftOrganReady}, {p.CanCarryCargo}, {p.MissingSprite}, {p.health.hediffSet.GetPartHealth(organ)}");
                p.health.RemoveHediff(cut);
                check(p.GiftOrganReady && SpiritWildWork.FindWork(p)!=null,"Healing restores specialist work");
                p.health.AddHediff(HediffDefOf.MissingBodyPart,organ);
                check(!p.GiftOrganReady && p.MissingSprite.EndsWith("_bare") && !p.Downed,"Lost organ changes outline");
                p.health.RestorePart(organ);
                p.health.AddHediff(HediffDefOf.MissingBodyPart,jaw);
                check(!p.CanCarryCargo && p.GiftOrganReady && p.MissingSprite=="","Lost jaw prevents cargo only");
            }finally{
                if(p.Spawned)p.Dissolve();
                if(!target.Destroyed)target.Destroy();
                map.areaManager.Home[spot]=home;
            }
        }
    }
    internal void ProbeFey(Action<bool,string> check){
        int left=SlotsLeft(3);
        check(!HasFey && BeginSpell("fey",3,Caster) && ReleaseSpell() && HasFey,"Summon Fey");
        var spirit=fey;
        check(spirit.Spawned && spirit.Map==Caster.Map && !spirit.IsColonist && spirit.needs.mood==null,"Fey outside colony census");
        check(spirit.def.defName==SummonedPawn.Briar && spirit.GiftOrganReady && spirit.CanCarryCargo &&
            spirit.skills.GetSkill(SkillDefOf.Plants).Level==12 && spirit.RaceProps.Animal,"Briar fox can tend crops and haul");
        var draft=spirit.GetGizmos().OfType<Command_Toggle>().First();
        draft.toggleAction();
        check(spirit.Drafted,"Draft fey");
        draft.toggleAction();
        check(!BeginSpell("fey",3,Caster) && !SummonFey() && fey==spirit && SlotsLeft(3)==left-1,"One fey per Wizard");
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var expiry=typeof(SummonedPawn).GetField("expires",flags);
        check((int)expiry.GetValue(spirit)==GenTicks.TicksGame+60000,"Fey lasts 24 hours");
        expiry.SetValue(spirit,GenTicks.TicksGame);
        typeof(SummonedPawn).GetMethod("TickInterval",flags).Invoke(spirit,new object[]{1});
        check(spirit.Destroyed && spirit.Corpse==null && fey==null,"Fey expires without corpse");
        check(SummonFey(),"Replace expired fey");
        fey.GetGizmos().OfType<Command_Action>().Single(g=>g.defaultLabel=="Dismiss").action();
        check(!HasFey,"Dismiss fey");
    }
}
