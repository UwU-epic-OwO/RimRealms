using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class SummonedPawn
{
    const string SpiritWolf="RimRealms_SpiritWolf";
    internal string SpiritId=>def.defName switch {
        Skywyrm or "RimRealms_Dragon"=>"dragon","RimRealms_Simulacrum"=>"simulacrum",
        "RimRealms_Steed"=>"steed", "RimRealms_Phantom"=>"phantom", "RimRealms_Insect"=>"insect",
        SpiritWolf or "RimRealms_Beast"=>"beast", BrassBody or "RimRealms_Construct"=>"construct",
        Seraph or "RimRealms_Celestial"=>"celestial", Hound or "RimRealms_Fiend"=>"fiend",
        "RimRealms_Aberration"=>"aberration", _=>null
    };

    internal static SummonedPawn BindSpirit(Pawn caster,string id,IntVec3 cell,bool primal=false){
        var pawn=Create(caster,id=="dragon"?Skywyrm:id=="beast"?SpiritWolf:id=="celestial"?Seraph:id=="fiend"?Hound:id=="construct"?BrassBody:"RimRealms_"+id.CapitalizeFirst());
        string title=id switch{"dragon"=>"Drake","simulacrum"=>"Echo","steed"=>"Steed","phantom"=>"Phantom","insect"=>"Scarab","beast"=>"Wolf","construct"=>"Guardian","fiend"=>"Fiend","aberration"=>"Watcher",_=>"Seraph"};
        pawn.Name=new NameSingle(title+" "+(pawn.thingIDNumber%1000));
        pawn.primal=primal;
        pawn.expires=GenTicks.TicksGame+60000;
        void Train(SkillDef skill,int value)=>pawn.skills.GetSkill(skill).Level=value;
        switch(id){
            case "simulacrum":
                if(caster.skills!=null)foreach(var skill in caster.skills.skills)Train(skill.def,skill.Level);
                break;
            case "aberration": Train(SkillDefOf.Intellectual,16);Train(SkillDefOf.Shooting,12);break;
        }
        GenSpawn.Spawn(pawn,cell,caster.Map);
        if(id=="simulacrum")pawn.GetComp<OriginComp>().Imprint(caster.GetComp<OriginComp>());
        CombatFeedback.Play(id=="simulacrum"?BattleCue.IceDouble:BattleCue.Grace,pawn.DrawPos,pawn.Map,true);
        return pawn;
    }
}

public sealed partial class OriginComp
{
    List<SummonedPawn> spiritsBound;
    static bool IsSpirit(string id)=>id is "beast" or "construct" or "celestial" or "fiend" or "aberration";
    internal SummonedPawn Spirit(string id)=>spiritsBound?.FirstOrDefault(p=>p is {Destroyed:false,Dead:false} && p.SpiritId==id);
    internal void ForgetSpirit(SummonedPawn pawn)=>spiritsBound?.Remove(pawn);
    bool CallSpirit(string id){
        if(Spirit(id)!=null || !Caster.Spawned || Caster.Dead || Caster.Faction!=Faction.OfPlayer)return false;
        var map=Caster.Map;
        var cell=GenAdj.CellsAdjacent8Way(Caster).Where(c=>c.InBounds(map) && c.Standable(map) &&
            c.GetFirstPawn(map)==null && !c.Fogged(map) && GenSight.LineOfSight(Caster.Position,c,map,true))
            .DefaultIfEmpty(Caster.Position).First();
        var first=SummonedPawn.BindSpirit(Caster,id,cell);
        (spiritsBound??=new()).Add(first);
        ReinforceSpirit(first);
        return true;
    }
}
