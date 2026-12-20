using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;
public sealed partial class OriginComp
{
    internal void ProbeCalls(Action<bool,string> check){
        var map=Caster.Map;
        var old=spiritsBound;
        spiritsBound=null;
        Thing cargo=null;
        try{
            foreach(var page in CallPages)
                check(DivineIndex(page.id)>=0 && GroundSpell(page.id) && CallSpell(page.id),"Summoning page · "+page.name);
            var cell=Arrivals(Caster.Position,9,false).First(c=>!c.GetThingList(map).Any());
            foreach(var id in new[]{"findSteed","phantomSteed","giantInsect","planarAlly","summonDragon","simulacrum","animateObjects"}){
                if(id=="animateObjects"){
                    cargo=ThingMaker.MakeThing(ThingDefOf.Steel);
                    cargo.stackCount=8;
                    GenSpawn.Spawn(cargo,cell,map);
                    cargo.SetForbidden(false,false);
                }
                check(CallAim(id,cell),"Valid summoning cell · "+id);
                CastCall(id,cell,Pages[DivineIndex(id)].rank);
                var p=Spirit(CallKind(id));
                check(p?.Spawned==true && p.drafter!=null && !CallAim(id,Arrivals(Caster.Position,9,false).First()),"Summon ownership and limit · "+id);
                if(id is "findSteed" or "phantomSteed" or "giantInsect"){
                    check(p.RaceProps.Animal && !p.RaceProps.Humanlike && p.GetGizmos().Any(g=>g is Command_Toggle),"Animal drafting · "+id);
                    check(p.RaceProps.body.defName==(id=="giantInsect"?"BeetleLikeWithClaw":"QuadrupedAnimalWithHooves"),"Animal anatomy · "+id);
                }
                if(id=="summonDragon")check(p.RaceProps.body.defName=="Bird" && p.Aspect=="dragon" && p.CallLifetime==60000,"Winged draconic spirit");
                if(id=="simulacrum")check(p.thingIDNumber!=Caster.thingIDNumber && p.equipment?.Primary==null &&
                    p.CallLifetime==60000 && Caster.skills.skills.All(skill=>p.skills.GetSkill(skill.def).Level==skill.Level),"Apprentice copies skills without gear or identity");
                if(id=="planarAlly"){
                    check(!CallAim("planarBinding",cell),"Cannot refresh a long binding early");
                    p.ExtendCall(1000);
                    CastCall("planarBinding",cell,5);
                    check(p.CallLifetime==300000,"Planar Binding extends an existing summon");
                }
                if(id=="animateObjects")check(cargo.stackCount==3,"Animated steel consumption");
                p.Dissolve();
                check(Spirit(CallKind(id))==null,"Dismissal frees summon limit · "+id);
            }
        }finally{
            if(spiritsBound!=null)foreach(var p in spiritsBound.ToArray())if(p.Spawned)p.Dissolve();
            if(cargo?.Spawned==true)cargo.Destroy();
            spiritsBound=old;
        }
    }
}
