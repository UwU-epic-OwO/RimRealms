using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RimWorld;
using Verse;

namespace RimDND;

// Development probe only. VEF is optional in both builds.
internal static class FrameworkChecks
{
    internal static void Providers(bool reload,Action<bool,string> check,Action<string> report){
        bool ufli=ModsConfig.IsActive("KindSeal.UFLI"),growth=ModsConfig.IsActive("Reeve.RPG.Growth");
        bool medieval=ModsConfig.IsActive("al9000.highmedieval"),isekai=ModsConfig.IsActive("JellyCreative.IsekaiLeveling");
        check(ufli || growth || medieval || isekai,"Optional provider enabled");
        if(isekai)Isekai(reload,check,report);
        if(medieval){
            bool ce=ModsConfig.IsActive("CETeam.CombatExtended");
            var scarf=ThingDef.Named("TA_Headscarf");
            var helmet=ThingDef.Named("Apparel_SimpleHelmet");
            var layer=scarf.apparel.layers.Single().defName;
            bool together=ApparelUtility.CanWearTogether(scarf,helmet,ThingDefOf.Human.race.body);
            report($"High Medieval CE={ce} headscarf={layer} compatible with simple helmet={together}");
            check(layer==(ce?"OnHead":"Overhead") && together==ce,"Headscarf layer and helmet compatibility");
        }
        if(ufli){
            // A failed cross-reference can leave an empty list that looks correct.
            check(!Log.Messages.Any(m=>m.type==LogMessageType.Error &&
                (m.text.Contains("UFLI_SchoolDesk") || m.text.Contains("UF_MachineSpiritRitualAltar") ||
                 m.text.Contains("MoteSoftScannerGlow"))),"No unresolved furniture links or shaders");
            foreach(string side in new[]{"North","South","East","West"}){
                var shader=ThingDef.Named("UFLI_Brainwasher_ScannerGlow_"+side).graphicData.shaderType;
                check(shader?.defName==(ModsConfig.BiotechActive?"MoteSoftScannerGlow":"MoteGlow"),side+" scanner shader "+shader);
            }
            var links=ThingDef.Named("UFLI_Decoration_Big_Holographic").descriptionHyperlinks;
            check((links?.Any(link=>link.def?.defName=="UFLI_SchoolDesk")==true)==ModsConfig.BiotechActive,
                "School desk link follows Biotech");
            var facilities=ThingDef.Named("UFLlA0Tome").GetCompProperties<CompProperties_AffectedByFacilities>().linkableFacilities;
            check(facilities.All(d=>d!=null) && facilities.Any(d=>d.defName=="UFLI_Robotarm") &&
                facilities.Any(d=>d.defName=="UF_MachineSpiritRitualAltar")==ModsConfig.IdeologyActive,
                "Auto-forge keeps ordinary facilities and follows Ideology for the altar");
        }
        if(!growth)return;

        // Fresh settings. Compare the same pawn with each bonus separately and together.
        var speed=StatDefOf.MoveSpeed;
        var part=speed.parts.OfType<AttributePart>().Single();
        var pawn=Find.CurrentMap.mapPawns.FreeColonistsSpawned.OrderBy(p=>p.thingIDNumber)
            .First(p=>part.ExplanationPart(StatRequest.For(p))!=null);
        var comp=pawn.AllComps.Single(c=>c.GetType().FullName=="Reeve_RPG_Growth.CompRPG");
        var levels=(Dictionary<string,int>)comp.GetType().GetField("statLevels").GetValue(comp);
        check(levels.GetValueOrDefault(speed.defName)==(reload?3:0),"Move speed purchase count on load");
        var mode=RimDndMod.Settings.mode;
        float Measure(bool rr,int rank){
            RimDndMod.Settings.mode=rr?mode:WorldMode.Neutral;
            levels[speed.defName]=rank;
            return speed.Worker.GetValue(StatRequest.For(pawn),true);
        }
        try{
            float baseline=Measure(false,0),reeve=Measure(false,3),core=Measure(true,0),both=Measure(true,3);
            report($"MoveSpeed base={baseline} Reeve={reeve} Core={core} both={both}");
            check(Math.Abs(core-baseline)>.001f && Math.Abs(reeve-baseline-.06f)<.0001f &&
                Math.Abs(both-core-.06f)<.0001f,"Three Reeve ranks add 0.06 once with or without Core attribute bonuses");
        }finally{RimDndMod.Settings.mode=mode;}
    }

    static void Isekai(bool reload,Action<bool,string> check,Action<string> report){
        var speed=StatDefOf.MoveSpeed;
        var rr=speed.parts.OfType<AttributePart>().Single();
        var other=speed.parts.Single(p=>p.GetType().FullName=="IsekaiLeveling.Stats.StatPart_IsekaiMoveSpeed");
        var pawn=Find.CurrentMap.mapPawns.FreeColonistsSpawned.OrderBy(p=>p.thingIDNumber)
            .First(p=>rr.ExplanationPart(StatRequest.For(p))!=null);
        var comp=pawn.AllComps.Single(c=>c.GetType().FullName=="IsekaiLeveling.IsekaiComponent");
        var stats=comp.GetType().GetField("stats").GetValue(comp);
        int Dex()=>(int)stats.GetType().GetField("dexterity").GetValue(stats);
        int Level()=>(int)comp.GetType().GetField("currentLevel").GetValue(comp);
        var req=StatRequest.For(pawn);
        float Speed()=>speed.Worker.GetValue(req,true);
        if(!reload){
            float before=Speed();
            int level=Level(),dex=Dex();
            comp.GetType().GetMethod("DevAddLevel").Invoke(comp,new object[]{3});
            var allocate=stats.GetType().GetMethod("AllocatePoints");
            var attribute=Enum.Parse(allocate.GetParameters()[0].ParameterType,"Dexterity");
            allocate.Invoke(stats,new object[]{attribute,3});
            check(Level()==level+3 && Dex()==dex+3 && Speed()>before,"ISEKAI levels and DEX increase move speed");
        }
        report($"Pawn {pawn.thingIDNumber} ISEKAI level={Level()} DEX={Dex()}");
        // Isolate the two live stat parts on this disposable map. Restore before saving.
        float Measure(bool core,bool provider){
            var parts=speed.parts;
            try{
                speed.parts=parts.Where(p=>(core || p!=rr) && (provider || p!=other)).ToList();
                return Speed();
            }finally{speed.parts=parts;}
        }
        float baseline=Measure(false,false),onlyCore=Measure(true,false),onlyIsekai=Measure(false,true),both=Speed();
        report($"MoveSpeed base={baseline} Core={onlyCore} ISEKAI={onlyIsekai} both={both}");
        check(Math.Abs(onlyCore-baseline)>.001f && Math.Abs(onlyIsekai-baseline)>.001f &&
            Math.Abs(both-onlyIsekai*onlyCore/baseline)<.0001f,"Core multiplies the ISEKAI speed result exactly once");
    }

    // Observe one pawn only. Run in the isolated process that exits after ConditionTest.
    static Pawn walker;
    static int steps,invalid;
    internal static void ObserveSteps(Pawn pawn){
        var assembly=AppDomain.CurrentDomain.GetAssemblies().Single(a=>a.GetName().Name=="0Harmony");
        var api=assembly.GetType("HarmonyLib.Harmony",true);
        var descriptor=assembly.GetType("HarmonyLib.HarmonyMethod",true);
        var harmony=Activator.CreateInstance(api,"rimrealms.tests.movement");
        var target=pawn.pather.GetType().GetMethod("TryEnterNextPathCell",BindingFlags.NonPublic|BindingFlags.Instance);
        object Hook(string name)=>Activator.CreateInstance(descriptor,
            typeof(FrameworkChecks).GetMethod(name,BindingFlags.NonPublic|BindingFlags.Static));
        walker=pawn;
        api.GetMethod("Patch",new[]{typeof(MethodBase),descriptor,descriptor,descriptor,descriptor})
            .Invoke(harmony,new[]{target,Hook(nameof(Before)),Hook(nameof(After)),null,null});
    }
    static void Before(Pawn ___pawn,out IntVec3 __state)=>__state=___pawn.Position;
    static void After(Pawn ___pawn,IntVec3 __state){
        if(___pawn!=walker || __state==walker.Position)return;
        if(!__state.AdjacentTo8WayOrInside(walker.Position) || walker.GetComp<OriginComp>().Controlled(Condition.Restrained))invalid++;
        steps++;
    }
    internal static void VerifySteps(Action<bool,string> check){
        if(walker!=null)check(steps>0 && invalid==0,$"Observed {steps} ordinary steps, {invalid} unexpected transitions");
    }
    internal static void Verify(Action<bool,string> check,Action<string> report){
        var order=LoadedModManager.RunningModsListForReading.Select(m=>m.PackageId.ToLowerInvariant()).ToList();
        report("Load order "+string.Join(" > ",order));
        int harmony=order.IndexOf("brrainz.harmony"),core=order.IndexOf("ludeon.rimworld"),
            vef=order.IndexOf("oskarpotocki.vanillafactionsexpanded.core");
        int rr=order.IndexOf("rimdnd.attributes");
        check(harmony>=0 && harmony<core && core<rr && (vef<0 || core<vef && vef<rr),"Framework load order");
        check((OptionalShields.Physical!=null)==(vef>=0) && (OptionalShields.Bubble!=null)==(vef>=0),"Optional VEF shield types");
        var assemblies=AppDomain.CurrentDomain.GetAssemblies();
        foreach(string name in new[]{"0Harmony","HarmonyMod"}){
            var asm=assemblies.Single(a=>a.GetName().Name==name);
            report("Loaded "+asm.GetName().FullName);
        }
        var api=assemblies.Single(a=>a.GetName().Name=="0Harmony").GetType("HarmonyLib.Harmony",true);
        var methods=((IEnumerable<MethodBase>)api.GetMethod("GetAllPatchedMethods",Type.EmptyTypes).Invoke(null,null)).ToArray();
        check(methods.Length>0,"Harmony patches active");
        report("Patched methods "+methods.Length);
        foreach(var m in methods.Where(m=>m.DeclaringType?.Name is "Pawn_PathFollower" or "Pawn_HealthTracker" or
            "Verb_MeleeAttack" or "Projectile" or "Verb_LaunchProjectile" or "Pawn" or "Verb" or "Ability" or
            "Pawn_JobTracker" or "MentalStateHandler" or "Page_ConfigureStartingPawns" or "Thing" or "StunHandler")){
            var patches=api.GetMethod("GetPatchInfo",new[]{typeof(MethodBase)}).Invoke(null,new object[]{m});
            var owners=patches?.GetType().GetProperty("Owners")?.GetValue(patches) as IEnumerable<string>;
            report($"Patched {m.DeclaringType.Name}.{m.Name}  {string.Join(", ",owners??Array.Empty<string>())}");
        }
    }
}
