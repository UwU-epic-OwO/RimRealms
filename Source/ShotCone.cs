using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Verse;
using Verse.AI;

namespace RimDND;

// Spell and weapon stance changes frequently trigger vanilla target searches.
// Retain the game's candidate rays and scoring. Reuse only the scratch space
// for flattening rays and dropping duplicate cells, never a previous result.
[StaticConstructorOnStartup]
internal static partial class ShotCone
{
    [ThreadStatic] static Buffer spare;
    static partial void Compare(IEnumerable<ShootLine> rays,Func<ShootLine,IEnumerable<IntVec3>> points,Map map);
    static ShotCone(){
        try{
            var target=AccessTools.Method(typeof(AttackTargetFinder),"FriendlyFireConeTargetScoreOffset");
            if(target==null || !target.GetParameters().Select(p=>p.ParameterType)
                .SequenceEqual(new[]{typeof(IAttackTarget),typeof(IAttackTargetSearcher),typeof(Verb)}) ||
                Harmony.GetPatchInfo(target)?.Transpilers.Count>0 ||
                Harmony.GetPatchInfo(AccessTools.Method(typeof(ShootLine),"Points"))!=null ||
                typeof(GenSight).GetMethods().Any(m=>m.Name=="PointsOnLineOfSight" && Harmony.GetPatchInfo(m)!=null))return;
            new Harmony("rimrealms.shotcone").Patch(target,transpiler:new HarmonyMethod(typeof(ShotCone),nameof(Reuse)));
        }catch(Exception e){Log.Warning("[RimRealms] Using original friendly fire scan. "+e.Message);}
    }
    static IEnumerable<CodeInstruction> Reuse(IEnumerable<CodeInstruction> instructions){
        var code=instructions.ToList();
        bool Linq(int i,string name)=>code[i].opcode==OpCodes.Call && code[i].operand is MethodInfo m &&
            m.DeclaringType==typeof(Enumerable) && m.Name==name;
        for(int i=0;i+1<code.Count;i++){
            if(!Linq(i,"SelectMany") || !Linq(i+1,"Distinct") || code[i+1].labels.Count!=0 ||
                !((MethodInfo)code[i].operand).GetParameters().Select(p=>p.ParameterType)
                    .SequenceEqual(new[]{typeof(IEnumerable<ShootLine>),typeof(Func<ShootLine,IEnumerable<IntVec3>>)}) ||
                ((MethodInfo)code[i+1].operand).GetParameters().Length!=1)continue;
            code[i].opcode=OpCodes.Ldarg_0;
            code[i].operand=null;
            code[i+1].opcode=OpCodes.Ldarg_1;
            code[i+1].operand=null;
            code.Insert(i+2,CodeInstruction.Call(typeof(ShotCone),nameof(Scan)));
            break;
        }
        return code;
    }
    static bool Classed(Thing thing)=>thing is Pawn pawn && pawn.GetComp<OriginComp>()?.Active==true;
    static IEnumerable<IntVec3> Scan(IEnumerable<ShootLine> rays,Func<ShootLine,IEnumerable<IntVec3>> points,
        IAttackTarget target,IAttackTargetSearcher shooter){
        var pawn=shooter.Thing;
        if(pawn.Map==null || !(Classed(pawn) || Classed(target.Thing)))
            return rays.SelectMany(points).Distinct();
        Compare(rays,points,pawn.Map);
        return Cells(rays,pawn.Map);
    }
    static IEnumerable<IntVec3> Cells(IEnumerable<ShootLine> rays,Map map){
        var b=spare??new Buffer();
        spare=null;
        b.map=map;
        try{
            foreach(var ray in rays){
                b.blocked=false;
                GenSight.PointsOnLineOfSight(ray.Source,ray.Dest,b.collect);
                b.Add(ray.Dest);
            }
            foreach(var cell in b.ordered)yield return cell;
        }finally{
            b.map=null;
            if(b.ordered.Capacity<=2048){
                b.seen.Clear();
                b.ordered.Clear();
                spare=b;
            }
        }
    }
    sealed class Buffer
    {
        internal Map map;
        internal bool blocked;
        internal readonly HashSet<IntVec3> seen=new();
        internal readonly List<IntVec3> ordered=new();
        internal readonly Action<IntVec3> collect;
        internal Buffer()=>collect=Add;
        internal void Add(IntVec3 cell){
            if(blocked)return;
            if(!cell.CanBeSeenOverFast(map)){blocked=true;return;}
            if(seen.Add(cell))ordered.Add(cell);
        }
    }
}
