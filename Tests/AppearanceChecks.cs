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
        check((hands!=null)==ModsConfig.IsActive(AppearanceCompatibility.Hands) &&
            (face!=null)==ModsConfig.IsActive(AppearanceCompatibility.Face),"Expected third-party drawing components present");
        var draw=hands==null?null:AccessTools.DeclaredMethod(hands.GetType(),"DrawHandsAfterPawn",Type.EmptyTypes);
        var canDraw=face==null?null:AccessTools.DeclaredMethod(face.GetType(),"CheckEnableDrawing",new[]{typeof(Pawn)});
        var faceState=face==null?null:AccessTools.PropertyGetter(face.GetType(),"EnableDrawing");
        if(hands!=null)check(draw!=null && Harmony.GetPatchInfo(draw)?.Owners.Contains(AppearanceCompatibility.Id)==true,"Hand renderer hook installed");
        if(face!=null)check(canDraw!=null && Harmony.GetPatchInfo(canDraw)?.Owners.Contains(AppearanceCompatibility.Id)==true,"Face renderer hook installed");
        var init=AccessTools.DeclaredMethod(typeof(PawnRenderTree),"InitializeAncestors",Type.EmptyTypes);
        check(init!=null && Harmony.GetPatchInfo(init)?.Owners.Contains(AppearanceCompatibility.Id)==true,"Late overlay hook installed");
        var renderer=pawn.Drawer.renderer;
        renderer.EnsureGraphicsInitialized();
        bool baseline=face!=null && (bool)canDraw.Invoke(null,new object[]{pawn});
        bool Face(bool expected)=>face==null || (bool)canDraw.Invoke(null,new object[]{pawn})==expected &&
            (bool)faceState.Invoke(face,null)==expected;
        bool Hands(bool expected)=>hands==null || AppearanceCompatibility.HandsVisible(hands)==expected;
        check(Face(baseline) && Hands(true),"Ordinary appearance follows mod settings");
        foreach(var id in new[]{"Bear_Grizzly","Mist","AA_Behemoth","DND_FaerieDragon","DND_DisplacerBeast"}){
            if(id!="Mist" && !Forms.Legal("innate",id))continue;
            try{
                check(StartForm(id=="Mist"?"mistForm":"innate",id,pawn,600),"Assume "+id);
                CheckBodyArt(check);
                check(Face(false) && Hands(false),"Face and hands suppressed for "+id);
                draw?.Invoke(hands,null);
                var tree=renderer.renderTree;
                var root=tree.rootNode;
                var hidden=root.children.Last();
                check(hidden.Props.workerClass==typeof(HiddenBodyWorker) &&
                    root.children.Take(root.children.Length-1).All(n=>n is BorrowedBodyNode),"No stray root cosmetics for "+id);
                if(id=="Bear_Grizzly"){
                    var late=new PawnRenderNode_Parent(pawn,new PawnRenderNodeProperties_Parent(),tree){parent=root};
                    root.AddChildren(new PawnRenderNode[]{late});
                    AppearanceCompatibility.GroupLateOverlays(tree);
                    check(late.parent==hidden && hidden.children.Contains(late) && !root.children.Contains(late),"Late root attachment follows original body");
                }
            }finally{ClearForms();}
            renderer.EnsureGraphicsInitialized();
            check(Face(baseline) && Hands(true) &&
                !renderer.renderTree.rootNode.children.Any(n=>n is BorrowedBodyNode),"Original appearance restored after "+id);
        }
        var old=boons;
        var focus=boonFocus;
        int deadline=boonDeadline;
        try{
            foreach(var id in new[]{"blur","greaterInvis","disguiseSelf"}){
                boonFocus=id;
                boonDeadline=PowerTick+600;
                boons=new(){new Benefit{id=id,end=boonDeadline,author=pawn,attack=pawn.LastAttackTargetTick}};
                RefreshFormVisual();
                renderer.EnsureGraphicsInitialized();
                bool disguised=id=="disguiseSelf";
                check(Face(!disguised && baseline) && Hands(false) && CompositePortrait!=disguised &&
                    ReplacesPawnArt==disguised,"No loose hands and correct face source for "+id);
            }
        }finally{
            boons=old;
            boonFocus=focus;
            boonDeadline=deadline;
            RefreshFormVisual();
            renderer.EnsureGraphicsInitialized();
        }
        check(Face(baseline) && Hands(true),"Normal overlay settings restored after illusions");
    }
}
