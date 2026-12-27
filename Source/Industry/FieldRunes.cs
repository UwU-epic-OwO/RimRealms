using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    bool lampEnabled;
    internal bool WearingRune(string id){
        if(Caster.apparel!=null)foreach(var gear in Caster.apparel.WornApparel)
            if(gear.GetComp<GuildEnchantment>()?.effect==id)return true;
        return false;
    }
    bool LampActive=>lampEnabled && WearingRune("Lamplight");
    Gizmo LampCommand(){
        var def=ThingDef.Named("RR_RuneLamplight");
        return new Command_Toggle{
            defaultLabel=def.LabelCap,defaultDesc=def.description,icon=def.uiIcon,isActive=()=>LampActive,
            toggleAction=()=>{lampEnabled=!lampEnabled;UpdateHalo();}
        };
    }
}

public sealed class FieldRuneStat : StatPart
{
    float Factor(StatRequest req){
        if(req.Thing is not Pawn p)return 1;
        if(parentStat==StatDefOf.MiningSpeed)
            return p.CurJobDef==JobDefOf.Mine && p.CurJob.targetA.Thing?.def.building?.isNaturalRock==true &&
                p.equipment?.Primary?.GetComp<GuildEnchantment>()?.effect=="Quarry"?1.2f:1;
        return p.CurJobDef==JobDefOf.Rescue && p.carryTracker?.CarriedThing is Pawn {Downed:true} patient &&
            !patient.HostileTo(p) && p.GetComp<OriginComp>()?.WearingRune("Lifeline")==true?1.15f:1;
    }
    public override void TransformValue(StatRequest req,ref float val)=>val*=Factor(req);
    public override string ExplanationPart(StatRequest req){
        float f=Factor(req);
        if(f==1)return null;
        return (parentStat==StatDefOf.MiningSpeed?"RR_Gear_Quarry":"RR_Gear_Lifeline").Translate()+" ×"+f.ToString("0.##");
    }
}

public sealed class QuarryLight : MapComponent
{
    public QuarryLight(Map map):base(map){}
    readonly Queue<(int end,int handle)> lights=new();
    internal void Illuminate(IntVec3 cell)=>lights.Enqueue((GuildLedger.Now+180,
        map.glowGrid.RegisterCustomGlower(cell,3f,new ColorInt(212,190,140))));
    public override void MapComponentTick(){
        while(lights.Count>0 && lights.Peek().end<=GuildLedger.Now)
            map.glowGrid.DeregisterCustomGlower(lights.Dequeue().handle);
    }
}
