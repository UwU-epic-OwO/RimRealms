using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

// Keep vanilla's exposure, victim selection, immunity and delayed wound checks.
// Only the success branch of each known source can ask for a Constitution save.
[StaticConstructorOnStartup]
internal static class IllnessSaves
{
    struct Meal {
        internal Pawn eater;
        internal Thing food;
        internal bool? resisted;
    }
    [ThreadStatic] static Meal meal;
    [ThreadStatic] static List<Pawn> protectedPawns;

    static IllnessSaves(){
        var harmony=new Harmony("rimrealms.illness");
        void Patch(Type type,string name,string before=null,string after=null,string rewrite=null,string cleanup=null){
            HarmonyMethod Hook(string key)=>key==null?null:new HarmonyMethod(typeof(IllnessSaves),key);
            try{
                var original=AccessTools.DeclaredMethod(type,name);
                if(original==null)throw new MissingMethodException(type.Name,name);
                harmony.Patch(original,Hook(before),Hook(after),Hook(rewrite),Hook(cleanup));
            }catch(Exception e){Log.Warning($"[RimRealms] No illness save hook on {name}. {e.Message}");}
        }
        Patch(typeof(Thing),"Ingested",nameof(BeginMeal),cleanup:nameof(EndMeal));
        Patch(typeof(FoodUtility),"AddFoodPoisoningHediff",nameof(AllowPoison));
        Patch(typeof(HediffComp_Infecter),"CheckMakeInfection",rewrite:nameof(WoundBranch));
        if(ModsConfig.IsActive("CETeam.CombatExtended") &&
            AccessTools.TypeByName("CombatExtended.HediffComp_InfecterCE") is Type ce && typeof(HediffComp).IsAssignableFrom(ce))
            Patch(ce,"CheckMakeInfection",rewrite:nameof(WoundBranch));
        Patch(typeof(IncidentWorker_Disease),"ApplyToPawns",nameof(BeginOutbreak),nameof(Summarize),nameof(OutbreakBranch),nameof(EndOutbreak));
    }

    static void BeginMeal(Thing __instance,Pawn __0,out Meal __state){
        __state=meal;
        meal=new Meal{eater=__0,food=__instance};
    }
    static void EndMeal(Meal __state)=>meal=__state;
    static bool AllowPoison(Pawn __0,Thing __1){
        if(meal.eater!=__0 || meal.food!=__1 || !RimDndMod.Settings.foodSaves ||
            __0.health.hediffSet.HasHediff(HediffDefOf.FoodPoisoning))return true;
        meal.resisted??=Resists(__0,HediffDefOf.FoodPoisoning,12);
        return !meal.resisted.Value;
    }

    static bool Resists(Pawn pawn,HediffDef illness,int dc)=>
        SetupControls.HazardsEnabled && pawn is {Dead:false} && pawn.RaceProps.IsFlesh &&
        RimDndMod.Enabled(pawn) && pawn.GetComp<OriginComp>()?.IllnessSave(illness,dc)==true;

    static bool PreventWound(HediffComp wound)=>wound is not HediffComp_Infecter {fromScaria:true} &&
        RimDndMod.Settings.woundSaves && Resists(wound.parent.pawn,HediffDefOf.WoundInfection,14);

    // Enter the same failure path as a clean wound. Vanilla records -3 there.
    // CE already cleared its timer and has yet to mark the infection as applied.
    static IEnumerable<CodeInstruction> WoundBranch(IEnumerable<CodeInstruction> instructions,System.Reflection.MethodBase original){
        var code=instructions.ToList();
        var type=original.DeclaringType;
        bool ce=type!=typeof(HediffComp_Infecter);
        var field=AccessTools.Field(type,ce?"_alreadyCausedInfection":"ticksUntilInfect");
        int at=-1;
        for(int i=2;field!=null && i+3<code.Count;i++){
            if(ce){
                if(!(code[i].opcode==OpCodes.Brfalse_S || code[i].opcode==OpCodes.Brfalse ||
                    code[i].opcode==OpCodes.Bge_Un_S || code[i].opcode==OpCodes.Bge_Un) ||
                    !code.Skip(Math.Max(0,i-10)).Take(Math.Min(10,i)).Any(c=>c.Calls(AccessTools.PropertyGetter(typeof(Rand),"Value"))))continue;
            }else if(!(code[i].opcode==OpCodes.Bge_Un_S || code[i].opcode==OpCodes.Bge_Un) ||
                !code[i-2].Calls(AccessTools.PropertyGetter(typeof(Rand),"Value")))continue;
            int j=i+1;
            while(j<code.Count && code[j].opcode==OpCodes.Nop)j++;
            if(j+2>=code.Count || !code[j].IsLdarg(0) || !code[j+1].LoadsConstant(ce?1:-4) ||
                !code[j+2].StoresField(field))continue;
            if(at>=0){at=-1;break;}
            at=i;
        }
        if(at<0){Log.Warning("[RimRealms] Unrecognized wound check on "+type.Name+". Keeping original infection rules.");return code;}
        code.InsertRange(at+1,new[]{new CodeInstruction(OpCodes.Ldarg_0),
            CodeInstruction.Call(typeof(IllnessSaves),nameof(PreventWound)),new CodeInstruction(OpCodes.Brtrue,code[at].operand)});
        return code;
    }

    static void BeginOutbreak(out List<Pawn> __state){
        __state=protectedPawns;
        protectedPawns=null;
    }
    static void EndOutbreak(List<Pawn> __state)=>protectedPawns=__state;
    static void Summarize(IncidentWorker_Disease __instance,ref string __1){
        if(protectedPawns==null)return;
        if(!string.IsNullOrEmpty(__1))__1+="\n\n";
        __1+="RR_ResistedOutbreak".Translate(__instance.def.diseaseIncident.LabelCap).Resolve()+"\n"+
            string.Join("\n",protectedPawns.Select(p=>"  - "+p.LabelShort));
    }
    static bool PreventDisease(Pawn p,IncidentWorker_Disease worker){
        if(!RimDndMod.Settings.outbreakSaves || worker.def.letterSingularForm ||
            worker.def.defName is not ("Disease_Flu" or "Disease_Plague" or "Disease_Malaria" or
            "Disease_SleepingSickness" or "Disease_FibrousMechanites" or "Disease_SensoryMechanites" or
            "Disease_GutWorms" or "Disease_MuscleParasites" or "Disease_AnimalFlu" or "Disease_AnimalPlague" or
            "Disease_Abasia" or "Disease_BloodRot") || !Resists(p,worker.def.diseaseIncident,16))return false;
        (protectedPawns??=new()).Add(p);
        return true;
    }

    // Jump past immunity reporting too. Partial immunity can leave a source
    // even on a successful exposure roll, which would otherwise credit both.
    static IEnumerable<CodeInstruction> OutbreakBranch(IEnumerable<CodeInstruction> instructions){
        var code=instructions.ToList();
        int at=-1;
        for(int i=2;i+12<code.Count;i++){
            if(!(code[i].opcode==OpCodes.Brfalse_S || code[i].opcode==OpCodes.Brfalse) ||
                !code[i-1].Calls(AccessTools.Method(typeof(Rand),"Chance",new[]{typeof(float)})) ||
                code[i-2].operand is not System.Reflection.MethodInfo {Name:"DiseaseContractChanceFactor"} ||
                !code[i+1].IsLdloc() || !code[i+2].IsLdarg(0) ||
                code[i+12].operand is not System.Reflection.MethodInfo {Name:"TryApply"})continue;
            if(at>=0){at=-1;break;}
            at=i;
        }
        int blocked=at>=0 && code[at].operand is Label label ? code.FindIndex(c=>c.labels.Contains(label)) : -1;
        if(blocked<=at+12 || (code[blocked-1].opcode!=OpCodes.Br && code[blocked-1].opcode!=OpCodes.Br_S) ||
            code[blocked-2].operand is not System.Reflection.MethodInfo {Name:"Add",DeclaringType:var list} ||
            list!=typeof(List<Pawn>)){
            Log.Warning("[RimRealms] Unrecognized outbreak check. Keeping vanilla disease rules.");return code;
        }
        code.InsertRange(at+1,new[]{code[at+1].Clone(),new CodeInstruction(OpCodes.Ldarg_0),
            CodeInstruction.Call(typeof(IllnessSaves),nameof(PreventDisease)),new CodeInstruction(OpCodes.Brtrue,code[blocked-1].operand)});
        return code;
    }
}

public sealed partial class OriginComp
{
    internal bool IllnessSave(HediffDef illness,int dc){
        string effect=illness.LabelCap;
        bool saved=RollSave(Caster.thingIDNumber,Caster.LabelShort,Ability.CON,dc,effect,showResult:false);
        ShowHazard(effect,saved,saved?"Resisted":"Failed save");
        return saved;
    }
}
