using System;
using HarmonyLib;
using Verse;

namespace RimDND;

// CE may request smoke or cover during the same tick that a pawn leaves
// the map. Decline only the invalid request. Suppression still accumulates.
[StaticConstructorOnStartup]
internal static class ExtendedSuppressionGuards
{
    static readonly Type suppressable;
    static ExtendedSuppressionGuards(){
        if(!ModsConfig.IsActive("CETeam.CombatExtended"))return;
        var utility=AccessTools.TypeByName("CombatExtended.SuppressionUtility");
        suppressable=AccessTools.TypeByName("CombatExtended.CompSuppressable");
        if(utility==null || suppressable==null)return;
        var h=new Harmony("rimrealms.ce.suppression");
        void Guard(string name,string prefix,params Type[] args){
            var method=AccessTools.DeclaredMethod(utility,name,args);
            if(method?.ReturnType!=typeof(bool) || !method.IsStatic)return;
            h.Patch(method,prefix:new HarmonyMethod(typeof(ExtendedSuppressionGuards),prefix));
        }
        Guard("TryRequestHelp",nameof(Help),typeof(Pawn));
        Guard("GetCoverPositionFrom",nameof(Cover),typeof(Pawn),typeof(IntVec3),typeof(float),typeof(IntVec3).MakeByRefType());
    }

    static bool OnMap(Pawn p)=>p is {Spawned:true,Dead:false} && p.Map is Map map && p.Position.InBounds(map);

    static bool Help(Pawn __0,ref bool __result){
        if(OnMap(__0) && __0.AllComps is { } comps)
            foreach(var c in comps)
                if(suppressable.IsInstanceOfType(c))return true;
        __result=false;
        return false;
    }

    internal static bool HasRegion(Map map,IntVec3 cell)=>map!=null && cell.InBounds(map) &&
        cell.GetRegion(map,RegionType.Set_Passable)!=null;

    static bool Cover(Pawn __0,ref IntVec3 __3,ref bool __result){
        if(OnMap(__0) && HasRegion(__0.Map,__0.Position))return true;
        __3=IntVec3.Invalid;
        __result=false;
        return false;
    }
}
