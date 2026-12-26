using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // The caller supplies a paused, disposable player pawn. Compare command
    // builders only. Unity drawing, tooltips and other game work are excluded.
    internal void ProbeTrayGeometry(Action<bool,string> check,Action<string> report){
        var saved=(build,spells,toLearn,unprepared,usedCharges,policies,reserves,heroUntil,heroReady,divineReady,targetHints);
        bool draft=Caster.Drafted;
        var stance=Caster.stances.curStance;
        try{
            foreach(var path in new[]{PathClass.Cleric,PathClass.Wizard,PathClass.Sorcerer}){
                build=AdventurerDraft(path,20,false,GeneratedScores().Scores);
                check(build?.Level==20 && CanCommandHero && !LostTraining,$"Tray fixture {path}");
                spells=new SpellState();toLearn=new();unprepared=new();usedCharges=null;
                policies=new();reserves=new();heroUntil=heroReady=null;divineReady=null;targetHints=null;
                Caster.drafter.Drafted=true;
                ResetPreparation();Invalidate();
                _=Preparation;
                CheckRows("idle");
                long legacy=Measure(false),prepared=Measure(true);
                report($"Tray {path} level 20, managed bytes per spell list, full book then filter {legacy}, prepared only {prepared}");
                check(prepared<legacy,$"Prepared list reduces allocations for {path}");

                // Simulate a busy caster without consuming a slot or advancing
                // the map. One cancel command must stay outside all trays.
                spells.cast=path==PathClass.Cleric?"fireStorm":"armor";
                spells.rank=path==PathClass.Cleric?7:1;
                spells.release=PowerTick+60;
                CheckRows("casting");
                if(path==PathClass.Wizard){
                    spells=new SpellState();
                    var mastered=build.WizardPick(Progression.Master1);
                    for(int n=0;n<Capacity(1);n++)PaySlot(1);
                    check(SlotsLeft(1)==0 && GiftCast(mastered,1,false)==MasteryCost &&
                        !LastCastUse(mastered,1),"Reserve-last allows free Spell Mastery with no ordinary slots");
                }

                void CheckRows(string state){
                    var full=SpellActions().ToArray();
                    var expected=full.Where(a=>Prepared(a.Id)).ToArray();
                    check(expected.Length>0 && expected.Length<full.Length,
                        $"{path} {state} filters {full.Length} spell commands to {expected.Length}");
                    // These single-class fixtures have no Monk deflection after
                    // the spell list. Keep their class actions in their original
                    // order and reconstruct the spell tail via the full book.
                    var combined=Actions().ToArray();
                    int prefix=combined.Length-expected.Length;
                    check(prefix>=0 && combined.Skip(prefix).Select(Row).SequenceEqual(expected.Select(Row)),
                        $"{path} {state} prepared commands retain text and order");
                    var reference=combined.Take(prefix).Concat(expected).ToArray();
                    foreach(var a in reference)MarkFocusAction(a);
                    foreach(var kind in Enum.GetValues<TrayKind>()){
                        bool Visible(CombatAction a)=>a.Kind==kind;
                        var actual=Actions(kind).Where(Visible).ToArray();
                        foreach(var a in actual)MarkFocusAction(a);
                        check(actual.Select(Row).SequenceEqual(reference.Where(Visible).Select(Row)) &&
                            actual.All(a=>a.Id!="cancelCast"),
                            $"{path} {state} {kind} row order, labels, costs, disabled state and descriptions");
                    }
                    bool casting=state=="casting";
                    check(TrayGizmos().OfType<FollowUpCommand>().Count(g=>g.id=="cancelCast")==(casting?1:0)
                        && CastingSpell==casting,$"{path} {state} has one direct cancel command only during warmup");
                }
            }
        }finally{
            (build,spells,toLearn,unprepared,usedCharges,policies,reserves,heroUntil,heroReady,divineReady,targetHints)=saved;
            Caster.drafter.Drafted=draft;
            Caster.stances.curStance=stance;
            ResetPreparation();Invalidate();
        }

        static (string,TrayKind,int,string,string,string,string,bool,bool) Row(CombatAction a)=>
            (a.Id,a.Kind,a.Rank,a.Name,a.Count,a.Disabled,a.Description,a.ChooseRank!=null,a.RitualCast!=null);
        long Measure(bool preparedOnly){
            // Both paths emit identical ordered lists and eagerly produce the
            // same details. Keep the outer preparation check used by Actions.
            CombatAction[] BuildList()=>SpellActions(preparedOnly).Where(a=>Prepared(a.Id)).ToArray();
            _=BuildList();
            const int passes=5;
            long start=GC.GetAllocatedBytesForCurrentThread();
            for(int n=0;n<passes;n++)_=BuildList();
            return (GC.GetAllocatedBytesForCurrentThread()-start)/passes;
        }
    }

    // -rrpilot -rrfollowups, optionally -rrchinese with Chinese preferences.
    // This is a fresh pawn in a paused disposable colony. Start from a real
    // prepared cast, then advance just the timers needed for each UI state.
    internal void ProbeFollowUps(int frame,IntVec3 site,Action<bool,string> check,Action<string> report,Action<string> shot){
        bool chinese=GenCommandLine.CommandLineArgPassed("rrchinese");
        FollowUpCommand Direct(string id,string en,string zh){
            var button=CompGetGizmosExtra().OfType<FollowUpCommand>().Single(g=>g.id==id);
            check(!button.groupable && button.icon!=null && button.defaultLabel==(chinese?zh:en) &&
                !string.IsNullOrEmpty(button.defaultDesc) && !Actions().Any(a=>a.Id==id),
                $"Direct only {id}, {button.defaultLabel}");
            return button;
        }
        switch(frame){
            case 15:
                PilotStart("daggers",site,check,report);
                Direct("cancelCast","Cancel cast","取消施法");
                check(CastingSpell,"Enumerating the gizmos leaves the cast in progress");
                break;
            case 20:shot("FollowUpCast");break;
            case 23:
                check(ReleaseSpell() && focusField?.id=="daggers","Release real Cloud of Daggers");
                var cooling=Direct("moveDaggers","Move Daggers","移动匕首");
                check(cooling.Disabled,"Move respects cooldown");
                check(Direct("endField","End focus","结束专注").icon!=cooling.icon,
                    "Release uses a visibly different icon from the non-destructive action");
                check(focusField!=null,"Enumerating the gizmos leaves concentration intact");
                break;
            case 29:shot("FollowUpCooldown");break;
            case 31:
                focusField.nextMove=PowerTick;
                ShowTray(TrayKind.Spells);
                break;
            case 39:shot("FollowUpDaggers");break;
            case 42:
                var move=Direct("moveDaggers","Move Daggers","移动匕首");
                check(!move.Disabled,"Move becomes available without rebuilding the tray");
                move.action();
                check(Find.Targeter.IsTargeting,"Move Daggers starts targeting");
                Find.Targeter.StopTargeting();
                var stale=Direct("endField","End focus","结束专注");
                focusField.end++;
                stale.action();
                check(focusField!=null,"Stale click cannot release a replacement of the same spell");
                var left=SlotsLeft(2);
                Direct("endField","End focus","结束专注").action();
                check(FocusFree && left==SlotsLeft(2) && !FollowUps().Any(),"Dismiss removes both controls without refund");
                move.action();
                check(!Find.Targeter.IsTargeting,"Expired field cannot open targeting");
                CastBoon("ethereal",Caster,7);
                ShowTray(TrayKind.Spells,true);
                break;
            case 51:shot("FollowUpEthereal");break;
            case 53:
                var step=Direct("phaseStep","Ethereal Step","以太步");
                step.action();
                check(Find.Targeter.IsTargeting,"Ethereal Step starts targeting with expanded tray");
                Find.Targeter.StopTargeting();
                boons.RemoveAll(b=>b.id=="ethereal");
                step.action();
                check(!Find.Targeter.IsTargeting && !FollowUps().Any(a=>a.Id=="phaseStep"),"Expired Etherealness removes the command");
                break;
            case 55:
                build=AdventurerDraft(PathClass.Ranger,20,false,GeneratedScores().Scores);
                Invalidate();ResetPreparation();
                var prey=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,Caster.Map.Tile);
                GenSpawn.Spawn(prey,site,Caster.Map);
                Caster.mindState.lastAttackedTarget=prey;
                Caster.mindState.lastAttackTargetTick=Math.Max(PowerTick,1);
                SetMode("huntersMark",AutoMode.Eager);
                CastBoon("bladeWard",Caster,0);
                check(!MarkPrey(prey,true) && BoonFocused,"Auto mark preserves unrelated concentration");
                EndConcentration();
                check(MarkPrey(prey,true),"Automatic first mark");
                int expires=markUntil,uses=FavoredLeft;
                markedPrey=null;
                markReady=PowerTick;
                Direct("transferMark","Transfer Mark","转移印记");
                check(MarkPrey(prey,true) && markUntil==expires && FavoredLeft==uses &&
                    FollowUps().All(a=>a.Id!="transferMark"),"Automatic transfer costs nothing and keeps the original expiry");
                Direct("endMark","End focus","结束专注").action();
                check(FocusFree && markedPrey==null,"Ranger can dismiss the mark directly");
                break;
            case 60:report("Follow-ups complete");UnityEngine.Application.Quit();break;
        }
    }
}
