using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

[StaticConstructorOnStartup]
internal static class WorkshopRunes
{
    static WorkshopRunes(){
        var harmony=new Harmony("rimrealms.industry.workshop");
        harmony.Patch(AccessTools.Method(typeof(CompRefuelable),"ConsumeFuel"),
            prefix:new HarmonyMethod(typeof(WorkshopRunes),nameof(Fuel)));
        harmony.Patch(AccessTools.Method(typeof(Plant),"PlantCollected"),
            postfix:new HarmonyMethod(typeof(WorkshopRunes),nameof(Harvest)));
        harmony.Patch(AccessTools.Method(typeof(StaggerHandler),"StaggerFor"),
            prefix:new HarmonyMethod(typeof(WorkshopRunes),nameof(Guard)));
        harmony.Patch(AccessTools.Method(typeof(Mineable),"DestroyMined"),
            prefix:new HarmonyMethod(typeof(WorkshopRunes),nameof(Dig)));
        foreach(var stat in new[]{StatDefOf.MiningSpeed,StatDefOf.MoveSpeed}){
            stat.parts=stat.parts==null?new():new(stat.parts);
            stat.parts.Add(new FieldRuneStat{parentStat=stat});
        }
        var value=StatDefOf.MarketValue;
        value.parts.Add(new InscriptionValue{parentStat=value});
    }
    internal static bool IsOrdinary(string def)=>def is "RR_RuneRime" or "RR_RuneLamplight" or "RR_RuneLifeline"
        or "RR_RuneQuarry" or "RR_RuneSureGrip" or "RR_RuneSnaring";
    static void Fuel(CompRefuelable __instance,ref float __0){
        if(__instance.parent.def.defName=="PassiveCooler" && __instance.parent.GetComp<GuildEnchantment>()?.effect=="Rime")
            __0*=.8f;
        else if(__instance.parent.GetComp<WorkTune>() is {left:>0} tune)
        {
            if(tune.mode==Adjustment.Barrel && __0>0 && tune.InstalledGun){
                float wear=System.Math.Min(__0,tune.left-tune.fraction);
                tune.FractionalUse(wear);
                __0-=wear*.2f;
            }else __0*=tune.mode switch{Adjustment.Lean=>.8f,Adjustment.Draft=>1.4f,_=>1};
        }
    }
    static bool Guard(Pawn ___parent,int __0,float __1){
        if(__0<=0 || __1!=.17f || ___parent.equipment?.Primary?.GetComp<GuildEnchantment>() is not {effect:"SureGrip"} gear ||
            gear.readyAt>GuildLedger.Now)return true;
        gear.readyAt=GuildLedger.Now+3600;
        return false;
    }
    static void Dig(Mineable __instance,Pawn __0){
        if(__instance.Spawned && __instance.def.building.isNaturalRock &&
            __0?.equipment?.Primary?.GetComp<GuildEnchantment>()?.effect=="Quarry")
            __instance.Map.GetComponent<QuarryLight>().Illuminate(__instance.Position);
    }
    static void Harvest(Plant __instance)=>Current.Game?.GetComponent<GrowthRecord>()?.plants.Remove(__instance);
    internal static IEnumerable<Gizmo> Erase(GuildEnchantment gear){
        var item=gear.parent;
        if(!item.Spawned || !IsOrdinary(gear.Recover(false)?.defName) || item is Building && item.Faction!=Faction.OfPlayer)yield break;
        string expected=gear.effect;
        yield return new Command_Action{groupable=false,defaultLabel="RR_RuneErase".Translate(),
            defaultDesc="RR_RuneEraseHelp".Translate(item.LabelCap),icon=gear.Recover(false).uiIcon,
            action=()=>Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("RR_RuneEraseHelp".Translate(item.LabelCap),()=>{
                if(item.Spawned && !item.Map.reservationManager.IsReserved(item) && gear.effect==expected){
                    gear.effect=null;
                    gear.readyAt=0;
                }
            }))};
    }
}

public sealed class InscriptionValue : StatPart
{
    static ThingDef Rune(StatRequest req){
        var rune=req.Thing?.TryGetComp<GuildEnchantment>()?.Recover(false);
        return WorkshopRunes.IsOrdinary(rune?.defName)?rune:null;
    }
    public override void TransformValue(StatRequest req,ref float val){
        if(Rune(req) is ThingDef def)val+=def.BaseMarketValue;
    }
    public override string ExplanationPart(StatRequest req)=>Rune(req) is ThingDef def?def.LabelCap+" +"+def.BaseMarketValue:null;
}

// Keep only the individual plants affected by an inscription. Regular spells never enter this set.
public sealed class GrowthRecord : GameComponent
{
    public GrowthRecord(Game game){}
    internal HashSet<Plant> plants=new();
    public override void ExposeData(){
        if(Scribe.mode==LoadSaveMode.Saving)Prune();
        Scribe_Collections.Look(ref plants,"rrGrowthScrolls",LookMode.Reference);
        if(Scribe.mode==LoadSaveMode.PostLoadInit){plants??=new();Prune();}
    }
    void Prune()=>plants.RemoveWhere(p=>p==null || p.Destroyed);
    public override void GameComponentTick(){
        if(plants.Count>0 && GenTicks.TicksGame%2500==0)Prune();
    }
}
