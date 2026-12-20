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
            victim=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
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
        }finally{
            if(victim?.Spawned==true)victim.Destroy();
            (entranced,controlId,controlEnd,controlDC,controlPulse,sliverEnd,mockeryEnd,staticEnd)=old;
        }
    }
}
