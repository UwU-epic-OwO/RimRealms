using System;
using System.Linq;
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
                // the map. The cancel command must appear on every tray.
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
                        bool Visible(CombatAction a)=>a.Kind==kind || a.Id is "cancelCast" or "endFormFocus" or "endHaste";
                        var actual=Actions(kind).Where(Visible).ToArray();
                        foreach(var a in actual)MarkFocusAction(a);
                        check(actual.Select(Row).SequenceEqual(reference.Where(Visible).Select(Row)) &&
                            actual.Count(a=>a.Id=="cancelCast")==(CastingSpell?1:0),
                            $"{path} {state} {kind} row order, labels, costs, disabled state and descriptions");
                    }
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
}
