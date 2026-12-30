using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    bool folkLuck=true,orcEndurance=true,resourceful=true,orcPending;
    int stoneUntil,rushUntil,nextFolkScan;
    const string StoneId="stonecunning",RushId="adrenalineRush";
    int FolkUses=>Math.Max(2,Proficiency);
    void ExposeFolk(){
        Scribe_Values.Look(ref folkLuck,"rrFolkLuck",true);
        Scribe_Values.Look(ref orcEndurance,"rrOrcEndurance",true);
        Scribe_Values.Look(ref resourceful,"rrResourceful",true);
        Scribe_Values.Look(ref orcPending,"rrOrcPending");
        Scribe_Values.Look(ref stoneUntil,"rrStoneUntil");
        Scribe_Values.Look(ref rushUntil,"rrRushUntil");
    }
    internal static string FolkDescription(string name,string lineage)=>name switch{
        "Human"=>(lineage switch{
            "Scholar"=>"Research speed +20% and tend quality +10%.",
            "Scout"=>"Move speed +8% and taming chance +20%.",
            _=>"General labor speed +10% and construction speed +20%."
        })+" Resourceful lets you reroll a failed save once per 24 hours.",
        "Dwarf"=>"Dwarven Toughness reduces incoming damage by 10%. Stonecunning doubles mining speed and reveals nearby hidden enemies for 30 seconds.",
        "Halfling"=>"Brave grants advantage on saving throws against fear. Halfling Luck lets you reroll a natural 1 once per saving throw. Nimbleness halves trap spring chance.",
        "Goblin"=>"RR_GoblinTrick".Translate().ToString(),
        "Kobold"=>"RR_KoboldTrick".Translate().ToString(),
        "Orc"=>"Adrenaline Rush doubles movement speed and grants temporary hit points. Relentless Endurance mends fresh injuries when downed once per 24 hours.",
        _=>null
    };
    internal double FolkFactor(string stat){
        if(!HasForm && VanillaLineages.For(Caster.genes?.Xenotype?.defName) is {} gift && HasHeritage(gift.family))
            return (gift.statName==stat?1+gift.bonus/100d:1)*XenotypeFactor(stat);
        if(stat=="RestRateMultiplier" && HasHeritage("Elf"))return 2;
        if(stat=="TameAnimalChance" && HasHeritage("Gnome") && Lineage("Gnome")=="Forest")return 1.25;
        if(stat=="ConstructionSpeed" && HasHeritage("Gnome") && Lineage("Gnome")=="Rock")return 1.25;
        if(stat=="IncomingDamageFactor" && HasHeritage("Dwarf"))return .9;
        if(stat=="MiningSpeed" && stoneUntil>PowerTick && HasHeritage("Dwarf"))return 2;
        if(stat=="PawnTrapSpringChance" && HasHeritage("Halfling"))return .5;
        if(stat=="MoveSpeed" && rushUntil>PowerTick && HasHeritage("Orc"))return 2;
        if(stat is not ("ResearchSpeed" or "MedicalTendQuality" or "MoveSpeed" or "TameAnimalChance" or
           "GeneralLaborSpeed" or "ConstructionSpeed") || !HasHeritage("Human"))return 1;
        return (Lineage("Human"),stat) switch{
            ("Scholar","ResearchSpeed") or ("Scout","TameAnimalChance") or ("Artisan","ConstructionSpeed")=>1.2,
            ("Scholar","MedicalTendQuality") or ("Artisan","GeneralLaborSpeed")=>1.1,
            ("Scout","MoveSpeed")=>1.08,
            _=>1
        };
    }
    IEnumerable<CombatAction> FolkActions(){
        CombatAction Toggle(string id,string label,int art,string desc,bool enabled,Action flip,bool daily=true)=>new(){
            Id=id,Name=label,Icon=art,Description=desc+(daily?"\n"+ChargeForecast(id):""),
            Count=!enabled?"Off":daily?$"{Charges(id,1)}/1":"On",Use=flip,
            Kind=daily?TrayKind.Reactions:TrayKind.Martial,Toggle=true,CanAuto=false
        };
        if(AlliedFolk.ForPawn(Caster) is string ally){yield return AlliedAction(ally);yield break;}
        if(VanillaLineages.For(HeritageName) is {} gift){yield return XenotypeAction(gift);yield break;}
        if(HasHalo)yield return Toggle("haloLight","RR_HaloLight".Translate(),FeatureArt.Boon,
            "RR_HaloEffect".Translate(),haloEnabled,()=>{haloEnabled=!haloEnabled;UpdateHalo();},false);
        if(HasHeritage("Human"))yield return Toggle("resourceful","Resourceful",FeatureArt.Feat,
            "On a failed save, spend one use to roll again before spending a feat or class reroll.",
            resourceful,()=>resourceful=!resourceful);
        if(HasHeritage("Halfling"))yield return Toggle("halflingLuck","Halfling Luck",48,
            "Reroll a natural 1 on a saving throw. Keep the new result even if it is another 1.",
            folkLuck,()=>folkLuck=!folkLuck,false);
        if(HasHeritage("Orc")){
            yield return Toggle("orcEndurance","Relentless Endurance",FeatureArt.Recovery,
                $"When downed, mend up to {12+4*FolkUses} points of fresh injury. Cannot prevent instant death, replace lost parts or cure other causes of collapse.",
                orcEndurance,()=>orcEndurance=!orcEndurance);
            yield return FolkPower(false);
        }
        if(HasHeritage("Dwarf"))yield return FolkPower(true);
    }
    CombatAction FolkPower(bool stone){
        string id=stone?StoneId:RushId;
        int until=stone?stoneUntil:rushUntil;
        return new CombatAction{
            Id=id,Name=stone?"Stonecunning":"Adrenaline Rush",Kind=TrayKind.Martial,Icon=stone?43:FeatureArt.Haste,
            Description=(stone?"For 30 seconds, mine twice as fast and sense hidden hostiles within 12 cells, even through walls. Disrupts invisibility and veils.":
                $"For 6 seconds, double your movement speed and gain {4*FolkUses} temporary hit points. A stronger pool takes precedence.")+"\n"+ChargeForecast(id),
            Count=ChargeCount(id,FolkUses,until),CanReserve=true,
            Policy=stone?"Trigger when a hidden hostile is within 6 / 9 / 12 cells.":"While moving, trigger near a hostile within 6 / 9 / 12 cells.",
            Disabled=!HeritageReady?"Unavailable.":until>PowerTick?"Already active.":Charges(id,FolkUses)==0?"No uses left.":null,
            Use=()=>UseFolkPower(stone)
        };
    }
    void UseFolkPower(bool stone){
        if(!HeritageReady || !HasHeritage(stone?"Dwarf":"Orc"))return;
        if(stone){
            if(!StartTimedCharge(StoneId,FolkUses,1800,ref stoneUntil))return;
            SpellBursts.FolkSense(Caster,StoneId,12);
            SenseFoes(12,true,true);
        }else{
            if(!StartTimedCharge(RushId,FolkUses,360,ref rushUntil))return;
            GrantTemp(4*FolkUses,"Adrenaline Rush",rushUntil);
            SpellBursts.AccentAt(Signature.Surge,Caster);
        }
        Invalidate();
    }
    bool SenseFoes(int radius,bool hidden,bool reveal=false){
        foreach(var p in Caster.Map.mapPawns.AllPawnsSpawned.ToArray()){
            if(!p.Spawned || p.Downed || p.Position.Fogged(Caster.Map) ||
                !p.Position.InHorDistOf(Caster.Position,radius) || !p.HostileTo(Caster))continue;
            if(!hidden)return true;
            var target=p.GetComp<OriginComp>();
            bool veil=target?.Controlled(Condition.Veiled)==true,invisible=p.IsPsychologicallyInvisible();
            if(!veil && !invisible)continue;
            if(!reveal)return true;
            if(veil){target.cloakEnd=0;target.Invalidate();}
            if(invisible)InvisibilityUtility.GetInvisibilityComp(p)?.DisruptInvisibility();
            if(target?.ShowMotion==true)SpellBursts.FolkSense(p,"revealed",0);
            MoteMaker.ThrowText(p.DrawPos,p.Map,DisplayText.Get("Revealed"));
        }
        return false;
    }
    void TickFolk(){
        if(orcPending && !relentlessPending){
            orcPending=false;
            if(orcEndurance && !AutoPaused && Caster.Spawned && Caster.Downed && !Caster.Dead && HasHeritage("Orc") &&
               Charges("orcEndurance",1)>0 && HealWounds(Caster,12+4*FolkUses)){
                SpendCharge("orcEndurance",1);
                SpellBursts.RestoreAt(Caster,"orcEndurance");
                if(!Caster.Downed)standPending=rescuePending=false;
            }
        }
        ExpireStatEffect(ref rushUntil);
        ExpireStatEffect(ref stoneUntil);
        if(nextFolkScan>PowerTick || !Caster.Spawned || stoneUntil==0 && !Delegated && policies?.Count is not >0)return;
        nextFolkScan=PowerTick+30;
        if(!HeritageReady)return;
        if(stoneUntil>PowerTick && HasHeritage("Dwarf"))SenseFoes(12,true,true);
        if(!CanAutomate)return;
        if(AlliedFolk.ForPawn(Caster) is string ally){AutoAllied(ally);return;}
        if(VanillaLineages.For(HeritageName) is {} gift){TryXenotype(gift,false);return;}
        for(int i=0;i<2;i++){
            bool stone=i==0;
            string id=stone?StoneId:RushId;
            if(Mode(id)==AutoMode.Off || (stone?stoneUntil:rushUntil)>PowerTick || !HasHeritage(stone?"Dwarf":"Orc") ||
               !stone && !Caster.pather.Moving)continue;
            int charges=Charges(id,FolkUses);
            if(charges>0 && Auto(id,last:charges==1) && SenseFoes(3+3*(int)Mode(id),stone))UseFolkPower(stone);
        }
    }
}
