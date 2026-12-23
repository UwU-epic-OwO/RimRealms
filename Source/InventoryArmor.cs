using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;
using UnityEngine;

namespace RimDND;

// RPG Style Inventory Revamped computes its own part-by-part apparel totals.
// Only adjust its display locals. Never equip an item or change a combat stat.
[StaticConstructorOnStartup]
internal static class InventoryArmorStartup
{
    static InventoryArmorStartup(){
        if(!ModsConfig.IsActive("sandy.rpgstyleinventory.avilmask.revamped") || ModsConfig.IsActive("CETeam.CombatExtended"))return;
        try{
            var type=AccessTools.TypeByName("Sandy_Detailed_RPG_Inventory.Sandy_Detailed_RPG_GearTab");
            if(type==null)return;
            var h=new Harmony("rimrealms.inventory.plate");
            foreach(string name in new[]{"TryDrawOverallArmor","TryDrawOverallArmor1","TryDrawOverallArmor2"}){
                var method=AccessTools.Method(type,name);
                if(method!=null)h.Patch(method,transpiler:new HarmonyMethod(typeof(InventoryArmor),nameof(InventoryArmor.Display)));
            }
        }catch(Exception e){Log.Warning("[RimRealms] Optional inventory armor readout unavailable. "+e.Message);}
    }

}

internal static class InventoryArmor
{
    static bool Plate(Pawn pawn,BodyPartRecord part,StatDef stat,ref float remaining,out float rating){
        rating=0;
        if(pawn==null || !MageArmor.UsePlate(pawn,part,stat,out rating))return false;
        remaining*=1f-Mathf.Clamp01(rating/2f);
        return true;
    }
    static bool Replace(Pawn pawn,BodyPartRecord part,StatDef stat,ref float remaining,ref float total){
        if(!Plate(pawn,part,stat,ref remaining,out float rating))return false;
        total+=rating;
        return true;
    }
    static bool Compact(Pawn pawn,BodyPartRecord part,StatDef stat,ref float remaining)
        =>Plate(pawn,part,stat,ref remaining,out _);

    internal static IEnumerable<CodeInstruction> Display(IEnumerable<CodeInstruction> instructions,MethodBase original){
        var code=instructions.ToList();
        var locals=original.GetMethodBody().LocalVariables;
        bool compact=original.Name=="TryDrawOverallArmor";
        int stat=Array.FindIndex(original.GetParameters(),p=>p.ParameterType==typeof(StatDef))+1;
        int at=code.FindIndex(i=>i.opcode==OpCodes.Ldloc_3);
        var pawn=code.FirstOrDefault(i=>i.opcode==OpCodes.Ldfld && i.operand is FieldInfo f && f.FieldType==typeof(Pawn));
        if(at<1 || pawn==null || stat==0 || locals.Count<8 || locals[2].LocalType!=typeof(List<BodyPartRecord>) ||
            locals[3].LocalType!=typeof(List<Apparel>) || locals[5].LocalType!=typeof(int) ||
            locals[6].LocalType!=typeof(float) || (!compact && locals[7].LocalType!=typeof(float)) ||
            !(code[at+1].opcode==OpCodes.Brfalse_S || code[at+1].opcode==OpCodes.Brfalse)){
            Log.Warning("[RimRealms] Unrecognized inventory layout. Skipped "+original.Name);
            return code;
        }
        // Jump to the existing no-apparel branch only when plate wins on this part.
        var patch=new List<CodeInstruction>{
            new(OpCodes.Ldarg_0),new(OpCodes.Ldfld,pawn.operand),new(OpCodes.Ldloc_2),CodeInstruction.LoadLocal(5),
            CodeInstruction.Call(typeof(List<BodyPartRecord>),"get_Item"),CodeInstruction.LoadArgument(stat),
            CodeInstruction.LoadLocal(6,true)
        };
        if(!compact)patch.Add(CodeInstruction.LoadLocal(7,true));
        patch.Add(CodeInstruction.Call(typeof(InventoryArmor),compact?nameof(Compact):nameof(Replace)));
        patch.Add(new CodeInstruction(OpCodes.Brtrue,code[at+1].operand));
        code.InsertRange(at,patch);
        return code;
    }
}
