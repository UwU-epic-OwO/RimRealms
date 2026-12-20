using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;
public sealed partial class OriginComp
{
    internal void ProbeControlSpells(Action<bool,string> check){
        foreach(var page in ControlPages){
            int index=DivineIndex(page.id);
            check(index>=0 && ControlSpell(page.id) && SaveAbility(page.id)==ControlSave(page.id) &&
                Concentration(page.id)==ControlConcentration(page.id) && ControlRange(page.id)==ManualRange(page.id) &&
                ControlClasses(page.id).Split(' ').All(name=>SpellLists.Required((PathClass)Enum.Parse(typeof(PathClass),name),"",index)>0),
                "Control spell catalog "+page.name);
        }
        var old=(entranced,controlId,controlEnd,controlDC,controlPulse,sliverEnd,mockeryEnd,staticEnd);
        Pawn victim=null;
        try{
            sliverEnd=mockeryEnd=staticEnd=PowerTick+360;
            int penalty=ConsumeSliver();
            check(penalty<=-1 && penalty>=-4 && ConsumeSliver()==0,"Mind Sliver expires after one save");
            var hit=new DamageInfo(DamageDefOf.Blunt,40);
            ControlAttack(ref hit);
            check(Math.Abs(hit.Amount-13)<.01f && mockeryEnd==0 && staticEnd>PowerTick,"Mockery consumed, Synaptic Static persists");
            var map=Caster.Map;
            var cell=GenRadial.RadialCellsAround(Caster.Position,5,false).First(c=>c.Standable(map) &&
                c.GetFirstPawn(map)==null && !c.Fogged(map) && GenSight.LineOfSight(Caster.Position,c,map,true));
            victim=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Pirate,Faction.OfPirates,
                tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,
                validatorPostGear:p=>p.GetStatValue(StatDefOf.PsychicSensitivity)>0));
            GenSpawn.Spawn(victim,cell,map);
            var target=victim.GetComp<OriginComp>();
            check(target!=null && !ControlTarget("command",Caster),"Command refuses self");
            if(!Ready)return;
            controlId="sleep";
            controlEnd=PowerTick+720;
            controlPulse=PowerTick;
            entranced=new List<Entranced>{new(){pawn=victim,damageAtStart=target.controlWounds}};
            TickControlSpells();
            check(ControlFocused && victim.stances.stunner.Stunned,"Sleep holds a living target");
            target.WakeFromControl();
            TickControlSpells();
            check(!ControlFocused,"Damage releases sleeping target");
            controlId="holdMonster";
            controlEnd=PowerTick+720;
            controlDC=-5000;
            entranced=new List<Entranced>{new(){pawn=victim,retry=PowerTick}};
            TickControlSpells();
            check(!ControlFocused,"Hold Monster successful saving throw ends concentration");
            var clock=map.GetComponent<StillTime>();
            clock.Start(Caster);
            check(clock.Frozen(victim) && !clock.Frozen(Caster),"Time Stop exempts only the caster");
            clock.Interrupt(victim);
            check(clock.Frozen(victim),"Another actor cannot end Time Stop");
            clock.Interrupt(Caster);
            check(!clock.Frozen(victim),"Caster resumes time");
            clock.Seal(victim,PowerTick+12);
            check(clock.Frozen(victim) && !clock.Frozen(Caster),"Seals suspend only their subject");
            clock.Free(victim);
            check(!clock.Frozen(victim),"Releasing the seal restores ticking");
            var faction=victim.Faction;
            check(target.AffectMind(Caster,false,1200,5000,"Dominate Person"),"Domination starts a native mind state");
            controlId="dominatePerson";controlEnd=PowerTick+1200;
            entranced=new List<Entranced>{new(){pawn=victim,retry=PowerTick+360}};
            var dest=GenAdj.CellsAdjacent8Way(victim).First(q=>q.Standable(map) && q.GetFirstPawn(map)==null);
            GiveOrder(victim,MindOrder.Move,null,dest);
            check(DirectedJob(victim,(CombatMind)victim.MentalState)?.targetA.Cell==dest &&
                victim.Faction==faction,"Domination orders movement without recruitment");
            EndControlSpell();
            check(!victim.InMentalState && victim.Faction==faction,"Breaking the bond releases the host");
        }finally{
            if(victim?.Spawned==true)victim.Destroy();
            (entranced,controlId,controlEnd,controlDC,controlPulse,sliverEnd,mockeryEnd,staticEnd)=old;
        }
    }
}
