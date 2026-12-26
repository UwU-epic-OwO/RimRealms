using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

// This file also compiles against the preceding build. It creates a real
// two-pawn grant there, so a reload can exercise the old save representation.
public sealed partial class OriginComp
{
    internal static void CheckFocusTransfer(bool reload,Action<bool,string> check){
        var map=Find.CurrentMap;
        var pawns=map.mapPawns.FreeColonistsSpawned;
        OriginComp giver,ally;
        if(!reload){
            var start=GenRadial.RadialCellsAround(map.Center,65,true).First(p=>
                GenRadial.RadialCellsAround(p,3,true).All(c=>c.InBounds(map) && c.Standable(map) &&
                    !c.Fogged(map) && c.GetEdifice(map)==null && c.GetFirstPawn(map)==null));
            OriginComp Spawn(IntVec3 cell,PathClass path){
                var pawn=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                    tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,
                    allowPregnant:false,mustBeCapableOfViolence:true,fixedBiologicalAge:25));
                GenSpawn.Spawn(pawn,cell,map);
                pawn.health.Reset();
                pawn.drafter.Drafted=true;
                var comp=pawn.GetComp<OriginComp>();
                comp.build=AdventurerDraft(path,9,false,comp.GeneratedScores().Scores);
                comp.pausedAutomation=true;
                comp.Invalidate();
                return comp;
            }
            giver=Spawn(start,PathClass.Wizard);
            ally=Spawn(start+IntVec3.East*2,PathClass.Fighter);
            giver.spells=new SpellState();
            giver.unprepared=new(Pages.Select(p=>p.id));
            giver.ResetPreparation();
            var idx=SpellLists.Index("haste");
            check(giver.AlwaysReady(idx) || giver.PlanFor(idx).Fit(idx,true),"Prepared shared Haste");
            giver.unprepared.Remove("haste");
            check(giver.BeginSpell("haste",3,ally.Caster) && giver.ReleaseSpell(),"Grant released");
            ally.GrantTemp(16,"False Life",PowerTick+1800);
            ally.armorUntil=PowerTick+14000;
            giver.arcaneWard=12;
        }else{
            ally=pawns.Select(p=>p.GetComp<OriginComp>()).Single(c=>c?.spells?.hasteSource!=null && c.spells.hasteSource!=c.Caster);
            giver=ally.spells.hasteSource.GetComp<OriginComp>();
        }
        check(giver.HasteConcentrationActive && !giver.Hasted && !giver.FocusFree,"Only the caster maintains focus");
        check(ally.Hasted && ally.FocusFree && ally.spells.hasteSource==giver.Caster,"Only the ally moves faster");
        check(giver.spells.Used(3)==1 && ally.Armored && ally.TempHP==16 && giver.arcaneWard==12,
            "Payment, armor, temporary HP and ward stay independent");
        if(reload){
            giver.EndConcentration();
            check(!ally.Hasted && giver.FocusFree && ally.TempHP==16 && ally.Armored && giver.arcaneWard==12,
                "Ending focus removes only the speed grant");
        }else GameDataSaveLoader.SaveGame("FocusPair");
    }
}
