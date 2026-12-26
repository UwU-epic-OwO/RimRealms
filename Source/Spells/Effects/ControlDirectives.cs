using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    enum Directive { Halt, Disarm, Kneel, Retreat }
    enum Rewrite { Memory, Resistance, Recruit, Will, Suppression, Loyalty }
    Rewrite rewrite;
    Directive directive;
    int retreatUntil;
    // Memories have no stable load IDs. Keep the exact instance while running.
    // On reload, only resume if the original list position and identifying fields agree.
    Thought_Memory chosenMemory;
    string memoryDef;
    int memorySubject,memoryIndex,memoryAge,memoryStage,memoryOther;
    void ExposeDirectives(){
        Scribe_Values.Look(ref directive,"rrDirective");
        Scribe_Values.Look(ref rewrite,"rrRewrite");
        Scribe_Values.Look(ref retreatUntil,"rrRetreatUntil");
        if(Scribe.mode==LoadSaveMode.Saving){
            if(spells?.cast!="modifyMemory" && !Approaching)return;
            if(rewrite!=Rewrite.Memory){
                Scribe_Values.Look(ref memorySubject,"rrRecallSubject");return;
            }
            if(chosenMemory==null)return;
            memoryIndex=chosenMemory.pawn?.needs?.mood?.thoughts.memories.Memories.IndexOf(chosenMemory)??-1;
            memoryAge=chosenMemory.age;
        }
        Scribe_Values.Look(ref memorySubject,"rrRecallSubject");
        Scribe_Values.Look(ref memoryIndex,"rrRecallIndex",-1);
        Scribe_Values.Look(ref memoryAge,"rrRecallAge");
        Scribe_Values.Look(ref memoryStage,"rrRecallStage");
        Scribe_Values.Look(ref memoryOther,"rrRecallOther");
        Scribe_Values.Look(ref memoryDef,"rrRecallDef");
    }
    static bool Rewritable(Thought_Memory m)=>m?.def!=null && !m.permanent && m.DurationTicks>0 &&
        !m.ShouldDiscard && !m.def.IsSocial && m.VisibleInNeedsTab && m.MoodOffset()<0;
    static IEnumerable<Thought_Memory> PainfulMemories(Pawn p)=>
        p.needs?.mood?.thoughts.memories.Memories.Where(Rewritable)??Enumerable.Empty<Thought_Memory>();
    void SelectMemory(Pawn p,Thought_Memory memory){
        rewrite=Rewrite.Memory;
        chosenMemory=memory;
        memorySubject=p.thingIDNumber;
        memoryIndex=p.needs.mood.thoughts.memories.Memories.IndexOf(memory);
        memoryDef=memory.def.defName;
        memoryStage=memory.CurStageIndex;
        memoryAge=memory.age;
        memoryOther=memory.otherPawn?.thingIDNumber??0;
    }
    bool SelectedMemoryValid(Pawn p){
        if(rewrite!=Rewrite.Memory)return memorySubject==p.thingIDNumber && CanCondition(p,rewrite);
        var entries=p.needs?.mood?.thoughts.memories.Memories;
        if(memorySubject!=p.thingIDNumber || entries==null || memoryDef==null)return false;
        if(chosenMemory==null && (uint)memoryIndex<entries.Count){
            var m=entries[memoryIndex];
            if(m.def.defName==memoryDef && m.age==memoryAge && m.CurStageIndex==memoryStage &&
                (m.otherPawn?.thingIDNumber??0)==memoryOther)chosenMemory=m;
        }
        return chosenMemory!=null && entries.Contains(chosenMemory) && Rewritable(chosenMemory);
    }
    bool CanRewrite(Pawn p)=>VisiblePawn(p) && p.GetComp<OriginComp>() is OriginComp target &&
        target.FormHumanlike && !target.ControlPhased && !p.InMentalState && !Unliving(p) &&
        target.CanInfluence(false) && (Friendly(p) || p.IsPrisonerOfColony || p.IsSlaveOfColony || p.HostileTo(Caster)) &&
        !target.DivinationHidden && (PainfulMemories(p).Any() || CanCondition(p,Rewrite.Loyalty) || CanCondition(p,Rewrite.Resistance) ||
            CanCondition(p,Rewrite.Recruit) || CanCondition(p,Rewrite.Will) || CanCondition(p,Rewrite.Suppression));
    bool CanCondition(Pawn p,Rewrite mode){
        if(!Caster.IsFreeColonist || p.guest==null || !p.RaceProps.Humanlike || p.IsMutant ||
            p.IsSubhuman || p.IsWildMan() || p.IsQuestLodger() || p==Caster || p.Dead || !p.Spawned ||
            p.Map!=Caster.Map || p.Downed || p.InMentalState || !p.Awake())return false;
        if(mode==Rewrite.Suppression)return ModsConfig.IdeologyActive && p.IsSlaveOfColony &&
            p.guest.SlaveIsSecure && p.needs?.TryGetNeed<Need_Suppression>() is {CurLevelPercentage:<1f};
        if(!p.IsPrisonerOfColony || !p.guest.PrisonerIsSecure || p.Faction==Faction.OfPlayer)return false;
        return mode switch{
            Rewrite.Loyalty=>!p.guest.Recruitable,
            Rewrite.Resistance=>p.guest.Recruitable && p.guest.resistance>0,
            Rewrite.Recruit=>p.guest.Recruitable && p.guest.resistance==0,
            Rewrite.Will=>ModsConfig.IdeologyActive && p.guest.will>0,
            _=>false
        };
    }
    bool ConditionMind(Pawn p,Rewrite mode){
        if(!CanCondition(p,mode))return false;
        switch(mode){
            case Rewrite.Loyalty:p.guest.Recruitable=true;break;
            case Rewrite.Resistance:p.guest.resistance=Math.Max(0,p.guest.resistance-8);break;
            case Rewrite.Will:p.guest.will=Math.Max(0,p.guest.will-5);break;
            case Rewrite.Suppression:
                var need=p.needs.TryGetNeed<Need_Suppression>();
                need.CurLevelPercentage=Math.Min(1f,need.CurLevelPercentage+.5f);
                break;
            case Rewrite.Recruit:
                InteractionWorker_RecruitAttempt.DoRecruit(Caster,p,true);
                break;
            default:return false;
        }
        return true;
    }
    void ConditioningOptions(Pawn p,int rank,List<FloatMenuOption> menu){
        void Add(Rewrite mode,string label){
            if(!CanCondition(p,mode))return;
            menu.Add(new FloatMenuOption(DisplayText.Get(label),()=>{
                if(CastingSpell || !CanRewrite(p) || !CanCondition(p,mode))return;
                rewrite=mode;memorySubject=p.thingIDNumber;
                chosenMemory=null;memoryDef=null;
                if(!OrderCast("modifyMemory",rank,p))rewrite=Rewrite.Memory;
            }));
        }
        if(p.IsPrisonerOfColony){
            Add(Rewrite.Loyalty,"Break unwavering loyalty · allow recruitment");
            Add(Rewrite.Resistance,$"Weaken resistance · {p.guest.resistance:0.#} → {Math.Max(0,p.guest.resistance-8):0.#}");
            Add(Rewrite.Recruit,"Recruit now · resistance broken");
            Add(Rewrite.Will,$"Weaken will · {p.guest.will:0.#} → {Math.Max(0,p.guest.will-5):0.#}");
        }
        if(ModsConfig.IdeologyActive && p.IsSlaveOfColony && p.needs?.TryGetNeed<Need_Suppression>() is Need_Suppression need)
            Add(Rewrite.Suppression,$"Strengthen suppression · {need.CurLevelPercentage:P0} → {Math.Min(1f,need.CurLevelPercentage+.5f):P0}");
    }
    void Forget(Pawn p){
        if(!SelectedMemoryValid(p))return;
        var memory=chosenMemory;
        chosenMemory=null;memoryDef=null;
        var mode=rewrite;
        rewrite=Rewrite.Memory;
        if((mode!=Rewrite.Memory || !Friendly(p) || p.IsSlaveOfColony || p.IsPrisonerOfColony) && SpellSaved("modifyMemory",p)){
            SpellBursts.MindAt("modifyMemory",p,Caster,saved:true);
            CombatFeedback.Play(BattleCue.Block,p.DrawPos,p.Map,particles:false);
            return;
        }
        if(mode!=Rewrite.Memory){
            if(ConditionMind(p,mode)){
                SpellBursts.MindAt("modifyMemory",p,Caster);
                CombatFeedback.Play(BattleCue.Grace,p.DrawPos,p.Map,particles:false);
                MoteMaker.ThrowText(p.DrawPos,p.Map,DisplayText.Get(mode switch{
                    Rewrite.Loyalty=>"Loyalty broken",Rewrite.Recruit=>"Recruited",Rewrite.Will=>"Will weakened",
                    Rewrite.Suppression=>"Suppression increased",_=>"Resistance weakened"
                }));
            }
            return;
        }
        p.needs.mood.thoughts.memories.RemoveMemory(memory);
        SpellBursts.MindAt("modifyMemory",p,Caster);
        CombatFeedback.Play(BattleCue.Grace,p.DrawPos,p.Map,particles:false);
        MoteMaker.ThrowText(p.DrawPos,p.Map,DisplayText.Get("Memory fades"));
    }
    static bool CanDropWeapon(Pawn p)=>p.equipment?.Primary is ThingWithComps weapon &&
        !weapon.def.destroyOnDrop && !EquipmentUtility.IsBondedTo(weapon,p) && EquipmentUtility.QuestLodgerCanUnequip(weapon,p);
    static bool DropWeapon(Pawn p)=>CanDropWeapon(p) &&
        p.equipment.TryDropEquipment(p.equipment.Primary,out _,p.Position,false);
    void AimDirective(string id,int rank){
        if(CastingSpell)return;
        TargetSpell(id,new TargetingParameters{
            canTargetSelf=id=="modifyMemory",canTargetPawns=true,canTargetBuildings=PracticeSpell(id),
            mapObjectTargetsMustBeAutoAttackable=false,
            validator=t=>t.Thing is TrainingDummy dummy?PracticeTarget(id,dummy):t.Thing is Pawn p && (id=="modifyMemory"?CanRewrite(p):ControlTarget(id,p))
        },t=>{
            if(t.Thing is TrainingDummy dummy && !CastingSpell){OrderCast(id,rank,dummy);return;}
            if(t.Thing is not Pawn p || CastingSpell)return;
            var menu=new List<FloatMenuOption>();
            if(id=="modifyMemory"){
                ConditioningOptions(p,rank,menu);
                foreach(var memory in PainfulMemories(p).OrderBy(m=>m.MoodOffset())){
                    var selected=memory;
                    string who=memory.otherPawn==null?"":" · "+memory.otherPawn.LabelShort;
                    menu.Add(new FloatMenuOption(DisplayText.Get($"{memory.LabelCap}{who} · {memory.MoodOffset():0.#} mood · {(memory.DurationTicks-memory.age)/2500f:0.#}h left"),()=>{
                        if(CastingSpell || !CanRewrite(p))return;
                        SelectMemory(p,selected);
                        if(!OrderCast(id,rank,p)){chosenMemory=null;memoryDef=null;}
                    }));
                }
            }else{
                void Add(string label,Directive order,bool enabled=true){
                    menu.Add(new FloatMenuOption(DisplayText.Get(label),enabled?()=>{
                        if(CastingSpell || !ControlTarget(id,p))return;
                        directive=order;
                        OrderCast(id,rank,p);
                    }:null));
                }
                bool command=id=="command";
                Add(command?"Halt · lose all actions":"Stand down · stop fighting",Directive.Halt);
                Add(command?"Drop · release your weapon":"Disarm · lay down weapons and wait",Directive.Disarm,
                    id=="massSuggestion" || CanDropWeapon(p));
                if(command)Add("Kneel · fall prone",Directive.Kneel);
                else Add("Withdraw · flee from the caster",Directive.Retreat);
            }
            if(menu.Count>0)Find.WindowStack.Add(ChoiceMenu.Create(menu,Pages[DivineIndex(id)].name));
        });
    }
    internal Job OrderedRetreat(CombatMind state){
        if(retreatUntil<=PowerTick || state.Fear || state.until!=retreatUntil || state.causedByPawn is not {Spawned:true} source ||
            source.Map!=Caster.Map || !Caster.Position.InHorDistOf(source.Position,12))return null;
        var flee=FleeUtility.FleeJob(Caster,source,12);
        if(flee!=null)flee.exitMapOnArrival=false;
        return flee;
    }
    void Obey(Pawn victim,OriginComp target,string id,int end){
        target.CancelCast();
        if(directive==Directive.Disarm)DropWeapon(victim);
        if(id=="command"){
            target.ApplyControl(directive==Directive.Kneel?Condition.Prone:Condition.Stunned,end-PowerTick,Caster);
        }else target.retreatUntil=directive==Directive.Retreat?end:0;
    }
}
