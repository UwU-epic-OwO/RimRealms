using System;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class GameProbe
{
    void HealthLayoutFrame(Pawn pawn,Action<bool,string> check,Action<string> report,Action<string> shot){
        bool nice=GenCommandLine.CommandLineArgPassed("rrnice");
        var options=nice?AccessTools.TypeByName("NiceHealthTab.NiceHediffTabSettings"):null;
        var marker=AccessTools.Field(typeof(HealthEffects),"lastPawn");
        void ResetMarker()=>marker.SetValue(null,-1);
        void CheckPanel(string view)=>check((int)marker.GetValue(null)==pawn.thingIDNumber,"Active effects drawn for selected pawn in "+view);
        if(frames==41){
            CheckPanel("default overview");
            if(nice)check(options!=null,"Nice Health Tab loaded");
            foreach(var part in pawn.health.hediffSet.GetNotMissingParts()
                .Where(p=>p.depth==BodyPartDepth.Outside && !p.def.IsSolid(p,pawn.health.hediffSet.hediffs) && p.def.GetMaxHealth(pawn)>4).Take(14).ToArray()){
                var injury=HediffMaker.MakeHediff(HediffDefOf.Cut,pawn,part);
                injury.Severity=1;
                pawn.health.AddHediff(injury);
            }
        }
        if(frames==49){
            check(pawn.health.hediffSet.hediffs.Count(h=>h.def==HediffDefOf.Cut)>=12,"Long injury list and bleeding warning");
            shot("LongList");
        }
        if(frames==50)AccessTools.Field(typeof(HealthEffects),"collapsed").SetValue(null,true);
        if(frames==57)shot("Collapsed");
        if(frames==58){
            ResetMarker();
            AccessTools.Field(typeof(HealthEffects),"collapsed").SetValue(null,false);
            if(nice){
                var view=AccessTools.Field(options,"TabView");
                view.SetValue(null,Enum.Parse(view.FieldType,"Legacy"));
                report("Legacy view selected");
            }
        }
        if(frames==67){CheckPanel("legacy layout");shot("Legacy");}
        if(frames==68){
            ResetMarker();
            if(nice)AccessTools.Field(options,"ShowVanilla").SetValue(null,true);
        }
        if(frames==78){CheckPanel("vanilla layout");shot("Original");}
        if(frames==79){
            if(nice){
                AccessTools.Field(options,"ShowVanilla").SetValue(null,false);
                var view=AccessTools.Field(options,"TabView");
                view.SetValue(null,Enum.Parse(view.FieldType,"New"));
            }
            AccessTools.Field(typeof(HealthEffects),"scroll").SetValue(null,new UnityEngine.Vector2(0,500));
        }
        if(frames==87)shot("Scrolled");
        if(frames==88){
            ResetMarker();
            var next=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p!=pawn && !p.Downed);
            Find.Selector.ClearSelection();
            Find.Selector.Select(next);
            InspectPaneUtility.OpenTab(typeof(ITab_Pawn_Health));
        }
        if(frames==97){
            check((int)marker.GetValue(null)==-1,"Switching to an unaffected pawn leaves the medical list untouched");
            shot("NoEffects");
        }
        if(frames==103){report("Health layout checks complete");UnityEngine.Application.Quit();}
    }
}
