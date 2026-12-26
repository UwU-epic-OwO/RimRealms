using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeSpellInterface(Action<bool,string> check){
        var pawn=Caster;
        Find.Selector.ClearSelection();
        Find.Selector.Select(pawn);
        bool clicked=false;
        void Start()=>TargetSpell("bolt",new TargetingParameters{canTargetPawns=true},_=>clicked=true);
        Start();
        check(Find.Targeter.IsPawnTargeting(pawn),"Map targeter is owned by its caster");
        Find.Selector.ClearSelection();
        Find.Targeter.TargeterUpdate();
        check(!Find.Targeter.IsTargeting && !clicked,"Deselection cancels without casting");
        Find.Selector.Select(pawn);
        Start();
        pawn.drafter.Drafted=!pawn.Drafted;
        Find.Targeter.TargeterUpdate();
        check(!Find.Targeter.IsTargeting && !clicked,"Draft change cancels without casting");
        pawn.drafter.Drafted=false;
        foreach(var page in Pages)
            if(page.icon>=300 && page.icon<710 && DivineArt.Icon(page.icon-225)==null)
                throw new Exception("Missing icon: "+page.name);
        check(Pages.Select(p=>p.icon).Distinct().Count()==Pages.Length,"Distinct spellbook icon IDs");
        check(SpellRange("ethereal")=="Self" && SpellRange("disguiseSelf")=="Self" &&
            SpellRange("trueSeeing")=="Touch" && SpellRange("tongues")=="Touch","Range facts match self and touch targets");
        check(FieldRadius("waterBreathing")==6 && FieldRadius("controlWater")==9 &&
            FieldRadius("purifyFood")==3 && FieldRadius("moveEarth")==3,"Craft area previews match effect radii");
        check(StationaryStrike("callLightning") && StationaryStrike("stormVengeance") &&
            StationaryStrike("tsunami") && !StationaryStrike("heatMetal"),"Persistent areas and creature locks are distinct");
        CastBoon("nondetection",pawn,3);
        check(HasBoon("nondetection") && NondetectionBonus(pawn.thingIDNumber)==0 &&
            NondetectionBonus(0)==0,"Nondetection excludes self and environmental checks");
        ProbeRepeatTimers(check);
    }

    void ProbeRepeatTimers(Action<bool,string> check){
        var state=(spells,divineReady);
        try{
            spells=new SpellState();divineReady=null;
            check(Pages.All(p=>RepeatTicks(p.id,p.rank)==(p.id switch{
                "hand"=>120,"shield"=>720,"magicalSilence" or "rebuke"=>360,
                _=>p.rank<4?180:360
            })),"Base spell timers include special utility and reaction recoveries");
            int now=PowerTick;
            StartSpellCooldown("hand",0);
            StartSpellCooldown("shield",1);
            StartSpellCooldown("bolt",0);
            StartSpellCooldown("armor",1);
            StartSpellCooldown("haste",3);
            StartSpellCooldown("ray",3);
            check(divineReady["hand"]==now+120 && spells.shieldReady==now+720 &&
                spells.boltReady==now+180 && spells.armorReady==now+180 &&
                spells.hasteReady==now+180 && spells.rayReady==now+180,"Legacy saved spell timers retain their individual clocks");
            StartSpellCooldown("ray",4);
            check(spells.rayReady==now+360,"A fourth-rank upcast locks all ranks of the same spell for six seconds");
        }finally{(spells,divineReady)=state;}
    }
}
