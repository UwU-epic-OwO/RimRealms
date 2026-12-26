using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

[StaticConstructorOnStartup]
internal static class GuildArmorCommands
{
    static GuildArmorCommands(){
        var beauty=StatDef.Named("PawnBeauty");
        beauty.parts=beauty.parts==null?new():new(beauty.parts);
        beauty.parts.Add(new GuildGlamourBeauty{parentStat=beauty});
        var h=new Harmony("rimrealms.guild.armor");
        h.Patch(AccessTools.Method(typeof(Pawn_ApparelTracker),"GetGizmos"),
            postfix:new HarmonyMethod(typeof(GuildArmorCommands),nameof(Commands)));
        h.Patch(AccessTools.Method(typeof(ApparelGraphicRecordGetter),"TryGetGraphicApparel"),
            postfix:new HarmonyMethod(typeof(GuildArmorCommands),nameof(Glamour)));
    }
    internal static IEnumerable<Gizmo> Commands(IEnumerable<Gizmo> __result,Pawn ___pawn){
        foreach(var gizmo in __result)yield return gizmo;
        if(___pawn?.Faction!=Faction.OfPlayer || !___pawn.Spawned || ___pawn.Dead)yield break;
        foreach(var gear in ___pawn.apparel.WornApparel){
            var rune=gear.TryGetComp<GuildEnchantment>();
            if(rune?.effect=="Glamoured"){
                yield return new Command_Action{
                    defaultLabel="RR_ChangeGlamour".Translate(),
                    defaultDesc="RR_ChangeGlamourTip".Translate(gear.LabelCap,rune.glamourModel?.LabelCap??"RR_TrueGear".Translate().ToString()),
                    icon=gear.def.uiIcon,
                    action=()=>Choose(___pawn,gear,rune)
                };
            }else if(rune?.effect=="CastOff"){
                var shed=new Command_Action{
                    defaultLabel="RR_CastOffNow".Translate(),
                    defaultDesc="RR_CastOffNowTip".Translate(gear.LabelCap),
                    icon=gear.def.uiIcon,
                    action=()=>{if(gear.Wearer==___pawn)GuildArmor.Shed(gear);}
                };
                if(!GuildArmor.Removable(gear))shed.Disable("RR_CastOffLocked".Translate());
                yield return shed;
            }
        }
    }

    // Copy the graphic only. The actual armor owns the render node, coverage and stats.
    static void Glamour(Apparel __0,BodyTypeDef __1,bool __2,ref ApparelGraphicRecord __3,bool __result){
        if(!__result || __0?.Wearer==null ||
           __0.TryGetComp<GuildEnchantment>() is not {effect:"Glamoured",glamourModel:{ } model} ||
           model.Destroyed || model.Wearer!=null || model.def.apparel.LastLayer!=__0.def.apparel.LastLayer)return;
        if(ApparelGraphicRecordGetter.TryGetGraphicApparel(model,__1,__2,out var replacement))
            __3=new ApparelGraphicRecord(replacement.graphic,__0);
    }

    internal static bool Suitable(Pawn pawn,Apparel gear,Apparel model)=>model!=null && model!=gear &&
        model.Spawned && model.Map==pawn.Map && !model.IsForbidden(pawn) && !model.Position.Fogged(pawn.Map) &&
        model.def.apparel.LastLayer==gear.def.apparel.LastLayer && !model.WornGraphicPath.NullOrEmpty() &&
        StoreUtility.IsInAnyStorage(model);

    static void Choose(Pawn pawn,Apparel gear,GuildEnchantment rune){
        if(!pawn.Spawned || gear.Wearer!=pawn || rune.effect!="Glamoured")return;
        void Apply(Apparel model){
            if(!pawn.Spawned || gear.Wearer!=pawn || rune.effect!="Glamoured" || model!=null && !Suitable(pawn,gear,model))return;
            rune.glamourModel=model;
            GuildArmor.Refresh(gear);
        }
        var options=new List<FloatMenuOption>();
        if(rune.glamourModel!=null)options.Add(new FloatMenuOption("RR_TrueGear".Translate(),()=>Apply(null)));
        if(pawn.Map.IsPlayerHome){
            foreach(var model in pawn.Map.listerThings.ThingsInGroup(ThingRequestGroup.Apparel).OfType<Apparel>()
                .Where(a=>Suitable(pawn,gear,a)).OrderBy(a=>a.Label))
                options.Add(new FloatMenuOption(model.LabelCap,()=>Apply(model),model.def));
        }
        if(options.Count==0)options.Add(new FloatMenuOption("RR_NoGlamour".Translate(),null));
        Find.WindowStack.Add(new FloatMenu(options));
    }
}

internal sealed class GuildGlamourBeauty : StatPart
{
    static bool Worn(StatRequest req)=>req.Thing is Pawn p && p.apparel?.WornApparel.Any(
        a=>a.TryGetComp<GuildEnchantment>()?.effect=="Glamoured")==true;
    public override void TransformValue(StatRequest req,ref float val){if(Worn(req))val+=1f;}
    public override string ExplanationPart(StatRequest req)=>Worn(req)?"RR_Gear_Glamoured".Translate()+" +1":null;
}
