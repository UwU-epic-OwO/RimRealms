using System;
using System.Linq;
using HarmonyLib;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void AppearanceChecks(Action<bool,string> check,Action<string> log){
        var pawn=Caster;
        var hands=pawn.AllComps.FirstOrDefault(c=>c.GetType().FullName=="ShowMeYourHands.HandDrawer");
        var face=pawn.AllComps.FirstOrDefault(c=>c.GetType().FullName=="FacialAnimation.DrawFaceGraphicsComp");
        check(hands!=null && face!=null,"Both third-party drawing components present");
        var draw=AccessTools.DeclaredMethod(hands.GetType(),"DrawHandsAfterPawn",Type.EmptyTypes);
        check(Harmony.GetPatchInfo(draw)?.Owners.Contains(AppearanceCompatibility.Id)==true,"Hand renderer hook installed");
        var canDraw=AccessTools.DeclaredMethod(face.GetType(),"CheckEnableDrawing",new[]{typeof(Pawn)});
        check(Harmony.GetPatchInfo(canDraw)?.Owners.Contains(AppearanceCompatibility.Id)==true,"Face renderer hook installed");
        var faceState=AccessTools.PropertyGetter(face.GetType(),"EnableDrawing");
        bool Enabled(bool expected)=>(bool)canDraw.Invoke(null,new object[]{pawn})==expected &&
            (bool)faceState.Invoke(face,null)==expected;
        var renderer=pawn.Drawer.renderer;
        renderer.EnsureGraphicsInitialized();
        check(Enabled(true) && AppearanceCompatibility.HandsVisible(hands),"Ordinary face and hands enabled");
        foreach(var id in new[]{"Bear_Grizzly","Mist"}){
            try{
                check(StartForm(id=="Mist"?"mistForm":"innate",id,pawn,600),"Assume "+id);
                CheckBodyArt(check);
                check(Enabled(false) && !AppearanceCompatibility.HandsVisible(hands),"Face and hands suppressed for "+id);
                draw.Invoke(hands,null);
            }finally{ClearForms();}
            renderer.EnsureGraphicsInitialized();
            check(Enabled(true) && AppearanceCompatibility.HandsVisible(hands) &&
                !renderer.renderTree.rootNode.children.Any(n=>n is BorrowedBodyNode),"Original appearance restored after "+id);
        }
    }
}
