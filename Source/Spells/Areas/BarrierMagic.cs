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
    const float BladeRadius=3f;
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
    bool BladeSite(IntVec3 site)=>bladesLeft>0 && Caster.Spawned &&
        SpellGeometry.Contains(Caster.Map,Caster.Position,site,18,CellPolicy.VisibleField);
    IEnumerable<Gizmo> BladeControl(){
        if(bladesLeft<=0 || !Caster.Spawned || Caster.Faction!=Faction.OfPlayer)yield break;
        var move=new Command_Action{defaultLabel=DisplayText.Get("Place blades"),defaultDesc=DisplayText.Get("Move the barrier to a visible point within 18 cells. The stationary blades cut allies too."),
            icon=FeatureArt.Texture(Pages[DivineIndex("blade")].icon,out var uv),iconTexCoords=uv,
            groupable=false,action=()=>Find.Targeter.BeginTargeting(
                new TargetingParameters{canTargetLocations=true,canTargetBuildings=false,canTargetPawns=false,
                    validator=t=>Caster.Map==t.Map && BladeSite(t.Cell)},t=>{
                    if(!BladeSite(t.Cell) || bladeMove>PowerTick)return;
                    bladeMap=Caster.Map.uniqueID;bladeAnchor=t.Cell;bladeMove=PowerTick+120;
                },highlightAction:null,targetValidator:null,onUpdateAction:t=>{
                    if(t.IsValid && BladeSite(t.Cell)){
                        using var preview=SpellGeometry.Preview();
                        GenDraw.DrawFieldEdges(SpellGeometry.Disc(Caster.Map,t.Cell,BladeRadius,policy:CellPolicy.VisibleField,buffer:preview.Cells),Color.red);
                    }
                })};
        if(bladeMove>PowerTick)move.Disable(DisplayText.Get(Remaining(bladeMove)));
        yield return move;
        if(BladesPlaced)yield return new Command_Action{defaultLabel=DisplayText.Get("Recall blades"),defaultDesc=DisplayText.Get("The barrier follows you and spares allies."),
            icon=FeatureArt.Atlas,iconTexCoords=FeatureArt.UV(FeatureArt.Recovery),groupable=false,
            action=()=>{if(BladesPlaced)bladeAnchor=IntVec3.Invalid;}};
    }
    Pawn[] BladeVictims()=>Caster.Map.mapPawns.AllPawnsSpawned.Where(p=>!p.Dead &&
        SpellGeometry.Contains(Caster.Map,bladeAnchor,p.Position,BladeRadius,CellPolicy.VisibleField) && !Sculpted(p))
        .OrderBy(p=>p==Caster).ToArray();

    static readonly string[] LayerSpells={"produceFlame","frostRay","shockGrasp","acidArrow","shatter"};
    internal static int Layer(SpellStructure p)=>Math.Clamp(5-(p.HitPoints+59)/60,0,4);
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
    void PrismPulse(){
        if(prismPanels==null || !prismPanels.Any(p=>p?.Spawned==true)){EndZoneFocus();return;}
        var map=Caster.Map;
        var targets=prismPanels.Where(p=>p?.Spawned==true)
            .SelectMany(p=>GenRadial.RadialDistinctThingsAround(p.Position,map,1.5f,false).OfType<Pawn>()
                .Where(q=>q.Spawned && !q.Dead && SpellGeometry.Reaches(map,p.Position,q.Position,CellPolicy.Exposed))
                .Select(q=>(q,p))).GroupBy(t=>t.q).Select(g=>g.OrderBy(t=>t.q.Position.DistanceToSquared(t.p.Position)).First())
            .OrderBy(t=>t.q==Caster).ToArray();
        bool audible=zoneSoundAt<=PowerTick;
        foreach(var (q,p) in targets){
            if(!q.Spawned || q.Map!=map || !p.Spawned || zoneId!="prismWall")continue;
            int layer=Layer(p);
            string effect=LayerSpells[layer];
            var type=layer switch{
                1=>DefDatabase<DamageDef>.GetNamed("Frostbite"),3=>DefDatabase<DamageDef>.GetNamed("AcidBurn"),
                4=>DamageDefOf.Blunt,_=>DamageDefOf.Burn};
            if(q.GetComp<OriginComp>()?.ShowMotion==true){
                StrikeTrace(p.Position,q,layer==4?DamageFamily.Thunder:StrikeFamily(effect),audible);
                audible=false;
            }
            int dealt=SaveDamage(q,Ability.DEX,58,SpellSaved("prismWall",q,false,zoneDC));
            if(dealt>0)SpellHit(q,effect,new DamageInfo(type,dealt,.35f,-1,Caster),"prismWall");
        }
    }
}
[StaticConstructorOnStartup]
static class HutClimate
{
    static HutClimate(){
        var harmony=new Harmony("rimrealms.hut");
        harmony.Patch(AccessTools.PropertyGetter(typeof(Thing),"AmbientTemperature"),
            postfix:new HarmonyMethod(typeof(HutClimate),nameof(Temperature)));
        // Vanilla treats a bed without material costs as sleeping on the ground.
        // Only suppress those two memories when the actual bed was the hut.
        if(AccessTools.Method(typeof(Toils_LayDown),"ApplyBedThoughts") is {} thoughts)
            harmony.Patch(thoughts,postfix:new HarmonyMethod(typeof(HutClimate),nameof(RestThoughts)));
    }
    static void RestThoughts(Pawn __0,Building_Bed __1){
        if(__1 is not TinyHut || __0.needs?.mood?.thoughts?.memories is not {} memories)return;
        memories.RemoveMemoriesOfDef(ThoughtDefOf.SleptOnGround);
        memories.RemoveMemoriesOfDef(ThoughtDefOf.SleptOutside);
    }
    static void Temperature(Thing __instance,ref float __result){
        if(__instance is Pawn p && p.Spawned && p.GetComp<OriginComp>()?.Sheltered==true)__result=21f;
    }
}
