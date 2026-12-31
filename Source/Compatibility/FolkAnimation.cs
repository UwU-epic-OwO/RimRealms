using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace RimDND;

// Borrow the matching face only while NL builds its graphics. Keep the user's
// saved selections, expression, gaze and dyes intact, even if a load fails.
internal static class FolkAnimation
{
    internal static bool Active {get;private set;}
    sealed class Layer
    {
        internal string part;
        internal PropertyInfo choice,color,second;
        internal readonly Dictionary<string,Def> faces=new();
    }
    static readonly Dictionary<Type,Layer> layers=new();
    internal static void Install(Harmony h){
        if(!ModsConfig.IsActive(AppearanceCompatibility.Face))return;
        try{
            foreach(var part in new[]{"Head","Lid","Brow","Mouth","Eyeball"}){
                var type=AccessTools.TypeByName("FacialAnimation."+part+"ControllerComp");
                if(type==null)throw new TypeLoadException(part);
                var layer=new Layer{part=part,choice=AccessTools.Property(type,"FaceType")};
                if(layer.choice?.CanWrite!=true)throw new MissingMemberException(type.Name,"FaceType");
                if(part=="Eyeball"){
                    layer.color=AccessTools.Property(type,"FaceColor");
                    layer.second=AccessTools.Property(type,"FaceSecondColor");
                }
                foreach(var kind in new[]{"Orc","Goliath","Dwarf","Goblin","Kobold","Dragonborn","Gnome","Halfling","Elf"}){
                    if(part!="Head" && kind is "Elf" or "Gnome" or "Halfling")continue;
                    var name=kind switch{"Elf"=>"RR_ElfEarless","Dragonborn"=>"RR_Dragon"+part,_=>"RR_"+kind+part};
                    Def def=null;
                    if(kind=="Elf" && ModsConfig.IsActive("UNAGI.FacialAnimation"))
                        def=GenDefDatabase.GetDefSilentFail(layer.choice.PropertyType,"HeadNormal_NoEar");
                    layer.faces.Add(kind,def ?? GenDefDatabase.GetDefSilentFail(layer.choice.PropertyType,name) ??
                        throw new MissingMemberException(name));
                }
                layers.Add(type,layer);
                // Brow inherits its loader. Harmony needs the declaring type,
                // even when reflection finds the method via the concrete class.
                var owner=AccessTools.Method(type,"LoadTextures").DeclaringType;
                h.Patch(AccessTools.DeclaredMethod(owner,"LoadTextures"),prefix:new HarmonyMethod(typeof(FolkAnimation),nameof(Select)),
                    finalizer:new HarmonyMethod(typeof(FolkAnimation),nameof(Restore)));
            }
            Active=true;
        }catch(Exception e){
            Log.Warning("[RimRealms] Facial Animation adapter unavailable. "+e.Message);
        }
    }
    struct Selection
    {
        internal Layer layer;
        internal Def prior;
        internal object color,second;
    }
    static void Select(ThingComp __instance,out Selection __state){
        __state=default;
        if(!Active || !layers.TryGetValue(__instance.GetType(),out var layer) || __instance.parent is not Pawn p)return;
        var kind=FolkAppearance.Head(p) switch{
            "OrcF"=>"Orc","GoliathF"=>"Goliath",null=>FolkAppearance.Race(p) switch{
                "RR_Elf" when layer.part=="Head" && p.genes.HasActiveGene(DefDatabase<GeneDef>.GetNamed("Ears_Pointed"))=>"Elf",
                "RR_Aasimar" when layer.part=="Eyeball"=>"Aasimar",_=>null
            },var head=>head
        };
        if(kind==null)return;
        if(layer.faces.TryGetValue(kind,out var face)){
            __state.prior=layer.choice.GetValue(__instance) as Def;
            if(__state.prior==null)return;
            __state.layer=layer;
            layer.choice.SetValue(__instance,face);
        }else if(kind!="Aasimar")return;
        if(layer.color?.CanWrite==true){
            __state.layer=layer;
            __state.color=layer.color.GetValue(__instance);
            layer.color.SetValue(__instance,kind=="Aasimar"?new Color(.78f,.87f,.94f):Color.white);
            if(layer.second?.CanWrite==true){
                __state.second=layer.second.GetValue(__instance);
                layer.second.SetValue(__instance,Color.white);
            }
        }
    }
    static void Restore(ThingComp __instance,Selection __state){
        if(__state.layer is not {} layer)return;
        if(__state.prior!=null)layer.choice.SetValue(__instance,__state.prior);
        if(__state.color!=null)layer.color.SetValue(__instance,__state.color);
        if(__state.second!=null)layer.second.SetValue(__instance,__state.second);
    }
}
