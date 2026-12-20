using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeCelestial(Action<bool,string> check){
        var map=Caster.Map;
        var old=spiritsBound;
        var start=GenRadial.RadialCellsAround(Caster.Position,30,false).First(c=>c.InBounds(map) &&
            !c.Fogged(map) && !c.Roofed(map) && c.Standable(map) && c.GetFirstPawn(map)==null &&
            !c.ContainsStaticFire(map) && GenAdj.CardinalDirections.Any(d=>(c+d).InBounds(map) &&
            !(c+d).Roofed(map) && !(c+d).Fogged(map) && (c+d).Standable(map) && (c+d).GetFirstPawn(map)==null &&
            !(c+d).ContainsStaticFire(map)));
        var lion=SummonedPawn.BindSpirit(Caster,"celestial",start);
        spiritsBound=new(){lion};
        try{
            var wings=lion.RaceProps.body.AllParts.Where(p=>p.def.defName=="RR_SeraphWing").ToArray();
            check(wings.Length==2 && lion.WingsSound && lion.RaceProps.Animal && !lion.RaceProps.Humanlike &&
                lion.def.defName==SummonedPawn.Seraph && lion.def.tools.Count>=3 &&
                lion.GetGizmos().OfType<Command_Action>().Any(g=>g.defaultLabel=="Soar"),"Celestial lion has paired wings, natural attacks and flight");
            lion.champion=true;
            var protection=lion.GetComp<OriginComp>().Protection();
            check(lion.Aspect=="celestial" && protection.Factor(DamageFamily.Radiant)==.5f &&
                protection.Factor(DamageFamily.Necrotic)==.5f &&
                lion.GetGizmos().OfType<Command_Toggle>().Any(g=>g.defaultLabel=="Interpose"),
                "Champion keeps celestial defenses and interposes");
            lion.drafter.Drafted=true;
            var wound=HediffMaker.MakeHediff(HediffDef.Named("Cut"),lion,wings[0]);
            wound.Severity=wings[0].def.GetMaxHealth(lion)*.55f;
            lion.health.AddHediff(wound);
            check(!lion.WingsSound && lion.health.capacities.CapableOf(PawnCapacityDefOf.Moving) &&
                lion.GetGizmos().OfType<Command_Action>().Any(g=>g.defaultLabel=="Soar" && g.Disabled),
                "A badly injured wing grounds the lion without disabling walking");
            check(Patient(lion) && HealWounds(lion,100),"Divine healing mends the original wing");
            check(lion.WingsSound,"Healing a wing restores flight");
            var target=GenAdj.CardinalDirections.Select(d=>start+d).First(c=>c.InBounds(map) && !c.Roofed(map) &&
                !c.Fogged(map) && c.Standable(map) && c.GetFirstPawn(map)==null && !c.ContainsStaticFire(map));
            lion.stances.CancelBusyStanceHard();
            check(lion.Soar(target),"Drafted lion launches on native flyer");
            var flyer=target.GetThingList(map).OfType<PawnFlyer>().First(f=>f.FlyingPawn==lion);
            for(int tick=0;tick<240 && flyer.Spawned;tick++)flyer.DoTick();
            check(lion.Spawned && lion.Position==target && Spirit("celestial")==lion &&
                !lion.Soar(start),"Landing preserves the bond and flight cooldown");
            lion.health.AddHediff(HediffDefOf.MissingBodyPart,wings[1]);
            lion.CheckPlumage();
            check(!lion.WingsSound && !lion.Downed && lion.Plumage=="_rightgone","Missing right wing grounds the lion and changes its appearance");
            var renderer=lion.Drawer.renderer;
            renderer.EnsureGraphicsInitialized();
            var body=renderer.renderTree.rootNode.children.OfType<PawnRenderNode_AnimalPart_Body>().First();
            check(body.GraphicFor(lion)?.path=="Things/RimRealms/Spirits/seraph_rightgone",
                "Native animal renderer resolves the injured silhouette");
            lion.health.AddHediff(HediffDefOf.MissingBodyPart,wings[0]);
            check(lion.Plumage=="_grounded","Losing both wings selects the wingless animal");
            lion.health.RestorePart(wings[1]);
            check(lion.Plumage=="_leftgone","Regrowing the right wing preserves the missing left wing");
            lion.health.RestorePart(wings[0]);
            check(lion.Plumage=="" && lion.WingsSound && body.GraphicFor(lion)?.path=="Things/RimRealms/Spirits/seraph",
                "Wing restoration restores the full silhouette");
        }finally{
            if(lion.Spawned)lion.Dissolve();
            spiritsBound=old;
        }
    }
}
