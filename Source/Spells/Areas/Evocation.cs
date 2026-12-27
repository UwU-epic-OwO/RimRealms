using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    static bool Blast(string id)=>id is "thunderwave" or "shatter" or "fireball" or "lightningBolt" or "iceStorm";
    static int BlastDamage(string id,int rank)=>id switch{
        "thunderwave"=>12+rank*4,
        "shatter"=>14+rank*4,
        "fireball"=>22+rank*4,
        "lightningBolt"=>26+rank*4,
        "iceStorm"=>16+rank*4,
        _=>0
    };
    void ChooseBlast(string id){
        var options=new List<FloatMenuOption>();
        for(int n=Pages[DivineIndex(id)].rank;n<=9;n++){
            int rank=n;
            bool pact=PactAvailable(id,rank);
            if(!OfferRank(id,rank))continue;
            string problem=CastProblem(id,rank);
            string label=$"Rank {rank}   ·   {"RR_SpellDamage".Translate(SpellBalance.Damage(id,BlastDamage(id,pact?PactTier:rank)))}   ·   "+(problem??CastCost(id,rank));
            options.Add(new FloatMenuOption(DisplayText.Get(label),problem==null?()=>AimGround(id,rank):null));
        }
        Find.WindowStack.Add(ChoiceMenu.Create(options,Pages[DivineIndex(id)].name));
    }
    // Preview, raider safety and release use the same ordered footprint.
    // Snapshot cover before damaging walls. Blasts can hit the walls themselves.
    List<IntVec3> BlastCells(string id,IntVec3 aim,List<IntVec3> buffer=null)=>id switch{
        "lightningBolt"=>SpellGeometry.Line(Caster.Map,Caster.Position,aim,buffer),
        "thunderwave"=>SpellGeometry.Cone(Caster.Map,Caster.Position,aim,FieldRadius(id),buffer),
        _=>SpellGeometry.Disc(Caster.Map,aim,FieldRadius(id),buffer:buffer)
    };
    void PreviewBlast(string id,IntVec3 aim){
        using var preview=SpellGeometry.Preview();
        var cells=BlastCells(id,aim,preview.Cells);
        bool risk=PreviewRisk(cells,sculpt:true);
        GenDraw.DrawFieldEdges(cells,risk?Color.red:Color.yellow);
    }
    bool Sculpted(Pawn p)=>SculptsFire && Caster.Faction!=null && p.Faction==Caster.Faction;
    void DrawBlastWarmup(){
        if(spells?.cast is not ("fireball" or "lightningBolt") || !VisibleStatus)return;
        int left=spells.release-PowerTick;
        if(left<0 || left>48 || !spells.destination.InBounds(Caster.Map) || spells.destination.Fogged(Caster.Map))return;
        SpellBursts.Charge(spells.cast,Caster.DrawPos,spells.destination.ToVector3Shifted(),left,spells.rank);
    }
    void BlastVisual(string id,IntVec3 aim,List<IntVec3> cells,Map map){
        if(id=="thunderwave"){
            map.GetComponent<SpellBursts>().Spread(id,Caster,aim,cells);
            return;
        }
        var center=aim;
        CombatFeedback.Play(id switch {
            "fireball"=>BattleCue.Impact, "iceStorm"=>BattleCue.Break,
            "lightningBolt"=>BattleCue.Thunder, _=>BattleCue.Strike
        },center.ToVector3Shifted(),map);
        if(id is "fireball" or "lightningBolt"){
            map.GetComponent<SpellBursts>().Blast(id,Caster.Position,aim,cells);
            return;
        }
        Color tint=id switch{
            "iceStorm"=>new(.5f,.9f,1,.9f),_=>new(.95f,.8f,1,.82f)};
        foreach(var c in cells){
            if(c.Fogged(map))continue;
            var pos=c.ToVector3Shifted();
            var dir=pos-center.ToVector3Shifted();
            var f=FleckMaker.GetDataStatic(pos,map,FleckDefOf.LightningGlow,1f);
            f.instanceColor=tint;
            f.rotation=dir.AngleFlat();
            f.exactScale=id=="iceStorm"?new Vector3(.26f,1,.85f):new Vector3(1.1f,1,.23f);
            map.flecks.CreateFleck(f);
        }
    }
    void ReleaseBlast(string id,int rank,IntVec3 aim,bool scroll=false){
        var map=Caster.Map;
        var cells=BlastCells(id,aim);
        BlastVisual(id,aim,cells,map);
        // Ignite while plants and other flammable objects still exist. RimWorld burns
        // them over time; fire is not an instant extra damage roll bolted onto this loop.
        SpellIgnition.IgniteArea(id,cells,map,Caster);
        int bonus=scroll?0:CraftBonus(id);
        int power=BlastDamage(id,rank),dc=scroll?13:SpellDC(id);
        var victims=cells.SelectMany(c=>c.GetThingList(map)).OfType<Pawn>()
            .Where(p=>!p.Dead && (scroll || !Sculpted(p))).Distinct().OrderBy(p=>p==Caster).ToArray();
        var structures=cells.Select(c=>c.GetEdifice(map)).Where(b=>b!=null && b.def.useHitPoints).Distinct().ToArray();
        foreach(var p in victims){
            if(!p.Spawned || p.Map!=map || p.Dead)continue;
            bool saved=scroll?p.GetComp<OriginComp>()?.RollSave(Caster.thingIDNumber,Caster.LabelShort,
                Ability.DEX,dc,Pages[DivineIndex(id)].name,spell:true)==true:SpellSaved(id,p,false,dc);
            int damage=SaveDamage(p,SaveAbility(id),power+bonus,saved);
            if(damage>0)bonus=0;
            if(damage==0)continue;
            var wound=id switch{
                "fireball" or "lightningBolt"=>DamageDefOf.Burn,
                "iceStorm"=>DefDatabase<DamageDef>.GetNamed("Frostbite"),_=>DamageDefOf.Blunt};
            SpellHit(p,id,new DamageInfo(wound,damage,.45f,-1,Caster));
            if(saved || !p.Spawned || p.Dead || p.Downed || p.Map!=map)continue;
            if(id=="iceStorm")p.stances?.stagger.StaggerFor(180,.5f);
            if(id=="thunderwave" && p.GetComp<OriginComp>() is OriginComp target)ApplyBlow(target,"Push");
        }
        var structureWound=id switch{"fireball" or "lightningBolt"=>DamageDefOf.Burn,"iceStorm"=>DefDatabase<DamageDef>.GetNamed("Frostbite"),_=>DamageDefOf.Blunt};
        foreach(var b in structures){
            if(!b.Spawned)continue;
            if(b is TrainingDummy d && d.Simulates(Caster)){
                bool saved=PracticeSave(d,id,dc);
                PracticeHit(d,id,structureWound,SaveDamage(null,SaveAbility(id),power,saved),.45f);
            }else b.TakeDamage(new DamageInfo(structureWound,id=="shatter"?2*power:power,.45f,-1,Caster));
        }
    }
}
