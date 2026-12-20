using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;
public sealed partial class OriginComp
{
    internal void ProbeMindChanges(Action<bool,string> check){
        var map=Caster.Map;
        var cell=Arrivals(Caster.Position,6,false).First();
        Pawn pawn;
        Rand.PushState(392019);
        try{pawn=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
            tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,forceNoGear:true,mustBeCapableOfViolence:true));}finally{Rand.PopState();}
        GenSpawn.Spawn(pawn,cell,map);
        var saved=(chosenMemory,memoryDef,memoryIndex,memoryAge,memorySubject,memoryStage,memoryOther,directive,rewrite);
        var blade=(ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("MeleeWeapon_LongSword"),ThingDefOf.Steel);
        try{
            var thoughts=pawn.needs.mood.thoughts.memories;
            Thought_Memory Add(int age,bool permanent=false){
                var m=(Thought_Memory)ThoughtMaker.MakeThought(ThoughtDefOf.AteWithoutTable);
                m.pawn=pawn;m.age=age;m.permanent=permanent;m.moodOffset=-10;
                thoughts.Memories.Add(m);
                return m;
            }
            var first=Add(20);var second=Add(90);var fixedMemory=Add(60,true);
            check(Rewritable(second) && !Rewritable(fixedMemory),"Only temporary painful mood memories may be erased");
            SelectMemory(pawn,second);
            check(SelectedMemoryValid(pawn) && !SelectedMemoryValid(Caster),"Modify Memory binds the intended person");
            chosenMemory=null;
            check(SelectedMemoryValid(pawn) && chosenMemory==second,"Modify Memory restores an exact remembered occurrence");
            CastControl("modifyMemory",pawn,5);
            check(!thoughts.Memories.Contains(second) && thoughts.Memories.Contains(first) &&
                thoughts.Memories.Contains(fixedMemory),"Modify Memory removes only one selected mood entry");
            SelectMemory(pawn,first);
            thoughts.RemoveMemory(first);
            check(!SelectedMemoryValid(pawn),"Vanished memory cancels the pending choice");
            pawn.equipment.AddEquipment(blade);
            var subject=pawn.GetComp<OriginComp>();
            directive=Directive.Disarm;
            Obey(pawn,subject,"suggestion",PowerTick+180);
            check(pawn.equipment.Primary==null && blade.Spawned && blade.Map==map,"Disarm lays the original weapon on the map");
            subject.geasEnd=PowerTick+3600;
            var hit=new DamageInfo(DamageDefOf.Bullet,24);
            subject.ControlAttack(ref hit);
            check(hit.Amount==0 && subject.geasBacklash && subject.Cursable,"Geas thwarts a strike and retains its prohibition");
            subject.geasBacklash=false;
            hit=new DamageInfo(DamageDefOf.Bullet,24);
            subject.ControlAttack(ref hit);
            check(hit.Amount==24 && !subject.geasBacklash,"Geas cannot trigger again on the same burst");
            subject.geasReady=PowerTick;
            subject.ControlAttack(ref hit);
            check(hit.Amount==0 && subject.geasBacklash,"Geas can punish repeated disobedience");
            subject.BreakCurses();
            check(!subject.Cursable && !subject.geasBacklash,"Curse removal cancels further Geas retaliation");
            directive=Directive.Kneel;
            Obey(pawn,subject,"command",PowerTick+180);
            check(subject.Controlled(Condition.Prone),"Command can force a foe prone");
            directive=Directive.Retreat;
            Obey(pawn,subject,"massSuggestion",PowerTick+180);
            check(subject.retreatUntil==PowerTick+180,"Mass Suggestion carries the withdrawal order");
        }finally{
            (chosenMemory,memoryDef,memoryIndex,memoryAge,memorySubject,memoryStage,memoryOther,directive,rewrite)=saved;
            if(blade.Spawned)blade.Destroy();
            if(pawn.Spawned)pawn.Destroy();
        }
        if(ModsConfig.IdeologyActive){
            var slave=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
            try{
                GenSpawn.Spawn(slave,cell,map);
                slave.guest.SetGuestStatus(Faction.OfPlayer,GuestStatus.Slave);
                var need=slave.needs.TryGetNeed<Need_Suppression>();
                check(need!=null && slave.IsSlaveOfColony,"Native slave has a suppression need");
                need.CurLevelPercentage=.3f;
                check(!CanCondition(slave,Rewrite.Recruit) && ConditionMind(slave,Rewrite.Suppression) &&
                    Math.Abs(need.CurLevelPercentage-.8f)<.001f,"Modify Memory gains 50 percentage points of suppression");
                check(ConditionMind(slave,Rewrite.Suppression) && need.CurLevelPercentage==1f &&
                    !CanCondition(slave,Rewrite.Suppression),"Suppression caps at 100% and hides the option");
            }finally{if(slave.Spawned)slave.Destroy();}
        }
        var prisoner=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
        try{
            GenSpawn.Spawn(prisoner,cell,map);
            check(!CanCondition(prisoner,Rewrite.Recruit),"Modify Memory cannot recruit a free raider");
            prisoner.guest.SetGuestStatus(Faction.OfPlayer,GuestStatus.Prisoner);
            prisoner.guest.Recruitable=true;
            prisoner.guest.resistance=11;
            check(!CanCondition(prisoner,Rewrite.Recruit) && ConditionMind(prisoner,Rewrite.Resistance) &&
                prisoner.guest.resistance==3,"Modify Memory weakens resistance before recruitment");
            check(ConditionMind(prisoner,Rewrite.Resistance) && prisoner.guest.resistance==0 &&
                CanCondition(prisoner,Rewrite.Recruit),"Breaking resistance enables a separate recruitment cast");
            var difficulty=Find.Storyteller.difficulty;
            bool oldLoyalty=difficulty.unwaveringPrisoners;
            try{
                difficulty.unwaveringPrisoners=true;
                prisoner.guest.Recruitable=false;
                prisoner.guest.resistance=7;
                check(!prisoner.guest.Recruitable && !CanCondition(prisoner,Rewrite.Resistance) &&
                    ConditionMind(prisoner,Rewrite.Loyalty) && prisoner.guest.Recruitable &&
                    !CanCondition(prisoner,Rewrite.Loyalty) && prisoner.guest.resistance==7 &&
                    !CanCondition(prisoner,Rewrite.Recruit),"Breaking unwavering loyalty preserves resistance and requires another cast");
                prisoner.guest.resistance=0;
            }finally{difficulty.unwaveringPrisoners=oldLoyalty;}
            if(ModsConfig.IdeologyActive){
                prisoner.guest.will=3;
                check(ConditionMind(prisoner,Rewrite.Will) && prisoner.guest.will==0 &&
                    !CanCondition(prisoner,Rewrite.Suppression),"Will floors at zero and prisoners cannot be suppressed");
            }
            check(ConditionMind(prisoner,Rewrite.Recruit) && prisoner.IsFreeNonSlaveColonist,
                "Modify Memory uses vanilla prisoner recruitment");
        }finally{
            if(prisoner.Spawned)prisoner.Destroy();
        }
    }
}
