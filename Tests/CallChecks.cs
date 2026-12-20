using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;
public sealed partial class OriginComp
{
    void ProbeEcho(OriginComp maker,Action<bool,string> check){
        var map=Caster.Map;
        var cell=GenRadial.RadialCellsAround(Caster.Position,5,false).First(c=>c.InBounds(map) &&
            c.Standable(map) && c.GetFirstPawn(map)==null && !c.Fogged(map) && GenSight.LineOfSight(Caster.Position,c,map,true));
        check(echoPool==6 && echoPages.Contains("magicMissile") && !echoPages.Contains("simulacrum") &&
            EchoCommands().Any(),"Echo learns prepared attacks · "+string.Join(",",echoPages));
        Pawn foe=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
        try{
            GenSpawn.Spawn(foe,cell,map);
            int slots=maker.SlotsLeft(1);
            Caster.drafter.Drafted=true;
            check(StartEcho("magicMissile",foe),"Echo starts a cast · "+ComponentProblem("magicMissile"));
            Caster.stances.SetStance(new Stance_Mobile());
            TickEcho();
            check(echoPool==6 && !EchoBusy && StartEcho("magicMissile",foe),"Interrupted echoes cost nothing");
            echoRelease=PowerTick;
            TickEcho();
            Imprint(maker);
            check(echoPool==5 && EchoBusy && maker.SlotsLeft(1)==slots && !StartEcho("magicMissile",foe),
                "Echo spends once without drawing on its maker or refreshing");
        }finally{if(foe.Spawned)foe.Destroy();}
    }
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
                if(id=="summonDragon"){
                    check(p.def.defName==SummonedPawn.Skywyrm && p.Aspect=="dragon" && p.CallLifetime==60000 &&
                        p.WingsSound && p.GiftOrganReady && p.CanCarryCargo && !p.Repairable &&
                        p.GetComp<OriginComp>().Protection().Factor(DamageFamily.Fire)==.5f,"Summon a fire-resistant skywyrm");
                    var parts=p.RaceProps.body.AllParts;
                    var wing=parts.First(x=>x.def.defName=="RR_DrakeWing");
                    var jaw=parts.Single(x=>x.def.defName=="AnimalJaw");
                    var sac=parts.Single(x=>x.def.defName=="RR_FlameSac");
                    p.health.AddHediff(HediffDefOf.MissingBodyPart,wing);
                    check(!p.WingsSound && p.MissingSprite=="skywyrm_leftgone" && p.GiftOrganReady && p.CanCarryCargo,
                        "A broken wing only grounds the dragon");
                    p.health.RestorePart(wing);
                    p.health.AddHediff(HediffDefOf.MissingBodyPart,sac);
                    check(!p.GiftOrganReady && p.WingsSound && p.CanCarryCargo,"A lost flame sac only blocks fire");
                    p.health.RestorePart(sac);
                    p.health.AddHediff(HediffDefOf.MissingBodyPart,jaw);
                    check(!p.GiftOrganReady && !p.CanCarryCargo && p.WingsSound,"Jaw loss stops dragon breath and hauling");
                    p.health.RestorePart(jaw);
                    check(p.GiftOrganReady && p.WingsSound && p.CanCarryCargo && p.MissingSprite=="","Skywyrm recovers");
                }
                if(id=="simulacrum")check(p.thingIDNumber!=Caster.thingIDNumber && p.equipment?.Primary==null &&
                    p.CallLifetime==60000 && Caster.skills.skills.All(skill=>p.skills.GetSkill(skill.def).Level==skill.Level),"Apprentice copies skills without gear or identity");
                if(id=="simulacrum")p.GetComp<OriginComp>().ProbeEcho(this,check);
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
