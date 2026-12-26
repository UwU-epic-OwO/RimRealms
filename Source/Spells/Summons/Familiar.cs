using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    SpiritCat familiar;
    bool HasFamiliar=>familiar is {Destroyed:false};
    void ExposeFamiliar()=>Scribe_References.Look(ref familiar,"rrFamiliar");
    internal bool OwnsFamiliar(SpiritCat cat)=>familiar==cat;
    internal bool SharesSight=>HasFamiliar && familiar.Spawned && Caster.Spawned &&
        familiar.Map==Caster.Map && familiar.Position.InHorDistOf(Caster.Position,5f);
    internal void ForgetFamiliar(SpiritCat cat){
        if(!OwnsFamiliar(cat))return;
        familiar=null;
        var effect=Caster.health.hediffSet.GetFirstHediffOfDef(SpiritCat.Sight);
        if(effect!=null)Caster.health.RemoveHediff(effect);
    }
    bool SummonFamiliar(){
        if(HasFamiliar || !Caster.Spawned || Caster.Dead || Caster.Faction!=Faction.OfPlayer)return false;
        familiar=(SpiritCat)ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("RimRealms_Familiar"));
        familiar.Bind(Caster);
        return familiar.Spawned;
    }
}

public sealed class FamiliarSight : Hediff
{
    public override bool ShouldRemove=>pawn.GetComp<OriginComp>()?.SharesSight!=true;
}

// A spirit has no animal needs, training, meat, or colony membership.
public sealed class SpiritCat : ThingWithComps
{
    Pawn wizard;
    int elapsed;
    internal static HediffDef Sight=>DefDatabase<HediffDef>.GetNamed("RimRealms_FamiliarSight");
    IntVec3 BesideWizard()=>GenAdj.CellsAdjacent8Way(wizard)
        .Where(c=>c.InBounds(wizard.Map) && c.Standable(wizard.Map) && !c.Fogged(wizard.Map) &&
            c.GetFirstPawn(wizard.Map)==null && GenSight.LineOfSight(wizard.Position,c,wizard.Map,true))
        .DefaultIfEmpty(wizard.Position).First();
    internal void Bind(Pawn caster){
        wizard=caster;
        GenSpawn.Spawn(this,BesideWizard(),wizard.Map);
        ShareSight();
        SpellBursts.Manifest(this,"familiar");
    }
    void ShareSight(){
        if(!wizard.health.hediffSet.HasHediff(Sight))wizard.health.AddHediff(Sight);
    }
    public override void ExposeData(){
        base.ExposeData();
        Scribe_References.Look(ref wizard,"rrWizard");
    }
    protected override void TickInterval(int delta){
        base.TickInterval(delta);
        elapsed+=delta;
        if(!Spawned || elapsed<30)return;
        elapsed=0;
        if(wizard==null || wizard.Destroyed || wizard.Dead || wizard.Faction!=Faction.OfPlayer ||
           wizard.GetComp<OriginComp>()?.OwnsFamiliar(this)!=true){
            Destroy();
            return;
        }
        if(!wizard.Spawned)return;
        if(Map!=wizard.Map){
            DeSpawn();
            GenSpawn.Spawn(this,BesideWizard(),wizard.Map);
        }else if(!Position.InHorDistOf(wizard.Position,3f) || !Position.Standable(Map)){
            Position=BesideWizard();
        }
        ShareSight();
    }
    public override void Destroy(DestroyMode mode=DestroyMode.Vanish){
        SpellBursts.Manifest(this,"familiar",closing:true);
        wizard?.GetComp<OriginComp>()?.ForgetFamiliar(this);
        base.Destroy(mode);
    }
    public override string GetInspectString()=>$"Find Familiar · {wizard?.LabelShort} · +10% Sight within 5 tiles";
    public override IEnumerable<Gizmo> GetGizmos(){
        yield return new Command_Action{
            defaultLabel=DisplayText.Get("Dismiss"),defaultDesc=DisplayText.Get("Release the familiar and end shared sight."),
            icon=FeatureArt.Atlas,iconTexCoords=FeatureArt.UV(FeatureArt.Recovery),action=()=>Destroy()
        };
    }
}
