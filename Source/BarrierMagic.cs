using System;
using System.Linq;
using System.Collections.Generic;
using Verse;
using RimWorld;
using UnityEngine;
using HarmonyLib;

namespace RimDND;

public sealed partial class OriginComp
{
    IntVec3 bladeAnchor=IntVec3.Invalid;
    int bladeMap,bladeMove,hutCover;
    List<SpellStructure> prismPanels;
    void ExposeBarriers(){
        Scribe_Values.Look(ref bladeAnchor,"rrBladeAnchor",IntVec3.Invalid);
        Scribe_Values.Look(ref bladeMove,"rrBladeMove");
        Scribe_Values.Look(ref bladeMap,"rrBladeMap");
        Scribe_Values.Look(ref hutCover,"rrHutCover");
        if(Scribe.mode==LoadSaveMode.Saving)prismPanels?.RemoveAll(p=>p?.Spawned!=true);
        Scribe_Collections.Look(ref prismPanels,"rrPrismPanels",LookMode.Reference);
    }
    internal bool Sheltered=>hutCover>PowerTick;
    bool BladesPlaced=>bladeAnchor.IsValid && Caster.Spawned && bladeMap==Caster.Map.uniqueID;
    bool BladeSite(IntVec3 site)=>bladesLeft>0 && Caster.Spawned && site.InBounds(Caster.Map) &&
        site.InHorDistOf(Caster.Position,18) && !site.Fogged(Caster.Map) && FieldReaches(Caster.Position,site,Caster.Map);
    IEnumerable<Gizmo> BladeControl(){
        if(bladesLeft<=0 || !Caster.Spawned || Caster.Faction!=Faction.OfPlayer)yield break;
        var move=new Command_Action{defaultLabel=DisplayText.Get("Place blades"),defaultDesc=DisplayText.Get("Move the barrier to a visible point within 18 cells. The stationary blades cut allies too."),
            icon=DivineArt.Icon(122),groupable=false,action=()=>Find.Targeter.BeginTargeting(
                new TargetingParameters{canTargetLocations=true,canTargetBuildings=false,canTargetPawns=false,
                    validator=t=>Caster.Map==t.Map && BladeSite(t.Cell)},t=>{
                    if(!BladeSite(t.Cell) || bladeMove>PowerTick)return;
                    bladeMap=Caster.Map.uniqueID;bladeAnchor=t.Cell;bladeMove=PowerTick+120;
                },t=>{if(t.IsValid && BladeSite(t.Cell))GenDraw.DrawRadiusRing(t.Cell,3,Color.red,c=>FieldReaches(t.Cell,c,Caster.Map));})};
        if(bladeMove>PowerTick)move.Disable(Remaining(bladeMove));
        yield return move;
        if(BladesPlaced)yield return new Command_Action{defaultLabel=DisplayText.Get("Recall blades"),defaultDesc=DisplayText.Get("The barrier follows you and spares allies."),
            icon=DivineArt.Icon(122),groupable=false,action=()=>bladeAnchor=IntVec3.Invalid};
    }
    Pawn[] BladeVictims()=>Caster.Map.mapPawns.AllPawnsSpawned.Where(p=>!p.Dead && !p.Position.Fogged(Caster.Map) &&
        p.Position.InHorDistOf(bladeAnchor,3) && FieldReaches(bladeAnchor,p.Position,Caster.Map) && !Sculpted(p))
        .OrderBy(p=>p==Caster).ToArray();

    static readonly string[] LayerSpells={"produceFlame","frostRay","shockGrasp","acidArrow","shatter"};
    static readonly Color[] LayerColors={Color.red,Color.cyan,Color.yellow,Color.green,Color.magenta};
    static int Layer(SpellStructure p)=>Math.Clamp(5-(p.HitPoints+59)/60,0,4);
    void BuildPrism(){
        prismPanels=new();
        foreach(var cell in SpellFootprint("wallStone",zoneCenter)){
            var panel=(SpellStructure)ThingMaker.MakeThing(StructureDef("prismWall"));
            panel.expires=zoneEnd;
            GenSpawn.Spawn(panel,cell,Caster.Map);
            prismPanels.Add(panel);
        }
    }
    void FadePrism(){
        if(prismPanels==null)return;
        var old=prismPanels;
        prismPanels=null;
        foreach(var p in old)if(p?.Spawned==true)p.Destroy(DestroyMode.Vanish);
    }
    void PaintPrism(){
        if(prismPanels==null)return;
        foreach(var p in prismPanels)if(p?.Spawned==true){
            var f=FleckMaker.GetDataStatic(p.DrawPos,p.Map,FleckDefOf.LightningGlow,1.35f);
            f.instanceColor=LayerColors[Layer(p)];
            p.Map.flecks.CreateFleck(f);
        }
    }
    void PrismPulse(){
        if(prismPanels==null || !prismPanels.Any(p=>p?.Spawned==true)){EndZoneFocus();return;}
        var map=Caster.Map;
        var targets=prismPanels.Where(p=>p?.Spawned==true)
            .SelectMany(p=>GenRadial.RadialDistinctThingsAround(p.Position,map,1.5f,false).OfType<Pawn>()
                .Where(q=>q.Spawned && !q.Dead && !q.Position.Fogged(map) && GenSight.LineOfSight(p.Position,q.Position,map,true))
                .Select(q=>(q,p))).GroupBy(t=>t.q).Select(g=>g.OrderBy(t=>t.q.Position.DistanceToSquared(t.p.Position)).First())
            .OrderBy(t=>t.q==Caster).ToArray();
        foreach(var (q,p) in targets){
            if(!q.Spawned || q.Map!=map || !p.Spawned || zoneId!="prismWall")continue;
            int layer=Layer(p);
            string effect=LayerSpells[layer];
            var type=layer switch{
                1=>DefDatabase<DamageDef>.GetNamed("Frostbite"),3=>DefDatabase<DamageDef>.GetNamed("AcidBurn"),
                4=>DamageDefOf.Blunt,_=>DamageDefOf.Burn};
            StrikeTrace(p.Position,q,layer==4?DamageFamily.Thunder:StrikeFamily(effect),true);
            SpellHit(q,effect,new DamageInfo(type,SpellSaved("prismWall",q,false,zoneDC)?29:58,.35f,-1,Caster));
        }
    }
}
[StaticConstructorOnStartup]
static class HutClimate
{
    static HutClimate()=>new Harmony("rimrealms.hut").Patch(AccessTools.PropertyGetter(typeof(Thing),"AmbientTemperature"),
        postfix:new HarmonyMethod(typeof(HutClimate),nameof(Temperature)));
    static void Temperature(Thing __instance,ref float __result){
        if(__instance is Pawn p && p.Spawned && p.GetComp<OriginComp>()?.Sheltered==true)__result=21f;
    }
}
