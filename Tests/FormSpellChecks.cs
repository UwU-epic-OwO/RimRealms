using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeTransformationSpells(Action<bool,string> check){
        var restore=PreviewSorcerer();
        var old=divineReady;
        Pawn foe=null;
        try{
            Caster.stances.SetStance(new Stance_Mobile());
            divineReady=null;
            check(!BeginSpell("poly",4,Caster,form:"Human"),"Polymorph rejects non-beasts");
            check(BeginSpell("poly",4,Caster,form:"Bear_Grizzly") && spells.chosenForm=="Bear_Grizzly","Form choice enters warmup");
            CancelCast();
            check(spells.chosenForm==null && spells.Used(4)==0 && !HasForm,"Cancel leaves body and slot untouched");
            check(BeginSpell("poly",4,Caster,form:"Bear_Grizzly") && ReleaseSpell() && MaintainsForm(Caster) &&
                FormBlocksCasting && !FormHumanlike && CastProblem("bolt",0)!=null,"Bear form replaces humanoid casting");
            EndConcentration();
            check(!HasForm && formFocus==null && !FormBlocksCasting && spells.Used(4)==1,"Dropping concentration restores self");
            check(BeginSpell("mistForm",3,Caster,form:"Mist") && ReleaseSpell() && IsMist && FormBlocksCasting,"Gaseous Form blocks casting");
            EndConcentration();
            check(BeginSpell("alterSelf",2,Caster,form:"Human") && ReleaseSpell() && FormHumanlike && !FormBlocksCasting,"Human form permits casting");
            check(BeginSpell("haste",3) && ReleaseSpell() && Hasted && !HasForm,"Haste replaces Alter Self");
            EndConcentration();

            var map=Caster.Map;
            var cell=GenAdj.CellsAdjacent8Way(Caster).First(c=>c.Standable(map) && c.GetFirstPawn(map)==null &&
                !c.Fogged(map) && GenSight.LineOfSight(Caster.Position,c,map,true));
            foe=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
            GenSpawn.Spawn(foe,cell,map);
            var subject=foe.GetComp<OriginComp>();
            check(subject.AssumeInnateForm("Thrumbo",2500) && subject.CurrentVitality>100,"Large form starts above PWK threshold");
            int life=subject.CurrentVitality;
            check(BeginSpell("pwk",9,foe) && ReleaseSpell() && !foe.Dead && subject.HasForm &&
                  subject.CurrentVitality<life,"Power Word Kill deals damage over threshold");
            subject.EndForm();
            // Replay isolated turns to exercise the actual save rather than forcing a result.
            for(int n=0;n<32 && !subject.HasForm;n++){
                spells=new SpellState();
                divineReady=null;
                check(BeginSpell("poly",4,foe,form:"Hare") && ReleaseSpell() && spells.Used(4)==1,"Hostile Polymorph pays on release");
            }
            check(subject.HasForm && MaintainsForm(foe) && subject.CurrentVitality<=100,"Failed Wisdom save leaves foe in hare form");
            subject.deathEnd=PowerTick+360;
            check(BeginSpell("pwk",9,foe) && ReleaseSpell() && !foe.Dead && subject.HasForm && subject.deathEnd==0,"Death Ward negates instant death once");
            spells=new SpellState();
            divineReady=null;
            var court=foe.Map.GetComponent<StillTime>();
            check(BeginSpell("pwk",9,foe) && ReleaseSpell() && !foe.Dead && court.Frozen(foe),"The killing word holds the transformed target");
            court.FinishSentences(PowerTick+StillTime.ExecutionTicks);
            check(foe.Dead && !subject.HasForm && formFocus==null &&
                foe.Corpse?.InnerPawn==foe,"Power Word Kill kills the original pawn through Polymorph");
        }finally{
            CancelCast();
            EndConcentration();
            if(foe?.Spawned==true)foe.DeSpawn();
            if(foe?.Corpse?.Spawned==true)foe.Corpse.Destroy();
            divineReady=old;
            restore();
        }
    }
}
