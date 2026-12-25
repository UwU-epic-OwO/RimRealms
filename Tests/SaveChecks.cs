using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

internal sealed partial class CharacterSheet
{
    internal static void ShowHold(Pawn p)=>BookFor(p).ShowSchool("Enchantment","hold");
}

public sealed partial class OriginComp
{
    // Search a private seeded sequence for a specific d20 face. The release build has no test hooks.
    static void WithDie(int face,Action action){
        for(int i=1;i<=2000;i++){
            Rand.PushState(i);
            int test=Rand.RangeInclusive(1,20);
            Rand.PopState();
            if(test!=face)continue;
            Rand.PushState(i);
            try{action();}finally{Rand.PopState();}
            return;
        }
        throw new Exception("No d20 seed");
    }
    internal void ProbeTrainedSave(Action<bool,string> check){
        var history=SaveHistory.Current.Rows;
        check(SaveTrained(Ability.CON) && !SaveTrained(Ability.WIS) && Proficiency==4,"Multiclass uses starting save proficiencies");
        RollSave(Caster.thingIDNumber,Caster.LabelShort,Ability.CON,10,"Concentration · Haste");
        check(history.Last().proficiency==4,"History includes trained bonus");
    }
    internal void ProbeSaves(Action<bool,string> check){
        check(Interval(0,0)==360 && Interval(4,0)==300 && Interval(0,4)==300 && Interval(8,8)==180 &&
            Interval(-1,-1)==360,"Constitution and Wisdom shorten repeat saves");
        check(SaveTrained(Ability.INT) && SaveTrained(Ability.WIS) && !SaveTrained(Ability.CON) &&
            SaveBonus(Ability.INT)==SaveMod(Ability.INT)+4,"Wizard 9 saves");
        check(SpellDC("hold")==12+SaveMod(Ability.INT),"Wizard spell DC");
        var settings=RimDndMod.Settings;
        var rows=SaveHistory.Current.Rows;
        int before=rows.Count;
        bool text=settings.showSaveText,history=settings.showSaveHistory;
        var old=spells;
        var victim=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,Caster.Map.Tile);
        try{
            var cell=GenAdj.CellsAdjacent8Way(Caster).First(c=>c.Standable(Caster.Map) && c.GetFirstPawn(Caster.Map)==null &&
                !c.Fogged(Caster.Map) && GenSight.LineOfSight(Caster.Position,c,Caster.Map,true));
            GenSpawn.Spawn(victim,cell,Caster.Map);
            settings.showSaveText=false;settings.showSaveHistory=false;
            WithDie(10,()=>check(RollSave(Caster.thingIDNumber,Caster.LabelShort,Ability.INT,10+SaveBonus(Ability.INT),"Check"),"Meeting DC saves"));
            check(rows.Count==before,"Hidden rolls still resolve without recording");
            settings.showSaveHistory=true;
            var foe=victim.GetComp<OriginComp>();
            var cache=new System.Collections.Generic.Dictionary<int,int>();
            check(!AreaSaved("web",victim,ref cache,80) && !AreaSaved("web",victim,ref cache,80) &&
                rows.Count==before+1 && cache[victim.thingIDNumber]==PowerTick+foe.RetryTicks,"One Web save until retry");
            cache[victim.thingIDNumber]=PowerTick;
            check(AreaSaved("web",victim,ref cache,-20) && AreaSaved("web",victim,ref cache,80) &&
                rows.Count==before+2 && rows.Last().retry,"Successful Web retry sticks");
            spells=new SpellState();
            int slots=SlotsLeft(2);
            check(BeginSpell("hold",2,victim),"Hold Person target");
            WithDie(1,()=>check(ReleaseSpell(),"Hold Person release"));
            check(held==victim && victim.stances.stunner.Stunned && SlotsLeft(2)==slots-1 &&
                holdNext==PowerTick+foe.RetryTicks,"Failed Wisdom save holds and spends slot");
            int count=rows.Count;
            TickHold();
            check(rows.Count==count,"No premature Hold Person retry");
            holdNext=PowerTick;
            WithDie(1,TickHold);
            check(held==victim && rows.Last().retry && !rows.Last().Passed && holdNext>PowerTick,"Failed retry schedules next");
            holdNext=PowerTick;
            WithDie(20,TickHold);
            check(held==null && rows.Last().Passed && rows.Last().retry && rows.Last().dc==SpellDC("hold"),"Successful retry ends Hold Person");
            divineReady.Remove("hold");
            check(BeginSpell("hold",2,victim),"Cast again");
            WithDie(20,()=>check(ReleaseSpell() && held==null && SlotsLeft(2)==slots-2,"Resisted spell still costs slot"));
            spells.hasteUntil=PowerTick+600;spells.grantedHasteUntil=PowerTick+600;spells.hasteSource=Caster;
            var hit=new DamageInfo(DamageDefOf.Blunt,12);
            WithDie(1,()=>PostPostApplyDamage(hit,12));
            check(!Hasted && rows.Last().ability==Ability.CON && rows.Last().dc==10,$"Concentration uses save history {rows.Last().effect} {rows.Last().die} {rows.Last().dc} {Hasted}");
        }finally{
            EndConcentration();
            settings.showSaveText=text;settings.showSaveHistory=history;
            spells=old;divineReady=null;
            if(victim.Spawned)victim.Destroy();
        }
    }
}
