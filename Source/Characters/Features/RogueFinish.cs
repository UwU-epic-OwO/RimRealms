using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    int feralOpening,thiefHiddenUntil,soulBlinkDue;
    bool spareLance=true,thiefConceal=true;
    const string DeviceCharge="useMagicDevice";

    void ExposeRogueFinish(){
        Scribe_Values.Look(ref feralOpening,"rrFeralOpening");
        Scribe_Values.Look(ref thiefHiddenUntil,"rrThiefHidden");
        Scribe_Values.Look(ref soulBlinkDue,"rrSoulBlinkDue");
        Scribe_Values.Look(ref spareLance,"rrSpareLance",true);
        Scribe_Values.Look(ref thiefConceal,"rrThiefConceal",true);
    }

    void OpeningInstincts(){
        if(BarbarianRank>=7){
            feralOpening=PowerTick+360;
            Invalidate();
        }
        if(PathIs(C.Rogue,17,"Thief") && heroReady?.Remove(C.Rogue)==true && Caster.Spawned)
            MoteMaker.ThrowText(Caster.DrawPos,Caster.Map,DisplayText.Get("Thief's Reflexes"));
    }

    bool ThiefHidden=>thiefHiddenUntil>PowerTick && thiefConceal && !CastingSpell &&
        Running(C.Rogue) && PathIs(C.Rogue,9,"Thief") && Ready;
    void ThiefAction(int end){
        if(!thiefConceal || !PathIs(C.Rogue,9,"Thief"))return;
        thiefHiddenUntil=end;
        CancelEnemyAim();
    }

    internal bool UseMagicDevice(){
        if(!spareLance || AutoPaused || !Ready || !PathIs(C.Rogue,13,"Thief") ||
           !SpendCharge(DeviceCharge,1))return false;
        MoteMaker.ThrowText(Caster.DrawPos,Caster.Map,DisplayText.Get("Use Magic Device"));
        return true;
    }

    string SoulBlinkProblem()=>!PathIs(C.Rogue,9,"Soulknife") || !ValidMartialUser || CastingSpell || HasForm?
        "Unavailable":soulBlinkDue>PowerTick?"Recovering "+Remaining(soulBlinkDue):PsiProblem(8);
    bool SoulLanding(IntVec3 cell)=>SoulBlinkProblem()==null && cell!=Caster.Position &&
        Caster.Position.InHorDistOf(cell,12) && SafeCell(cell) && GenSight.LineOfSight(Caster.Position,cell,Caster.Map,true);
    bool SoulBlink(IntVec3 cell){
        if(!SoulLanding(cell) || !SpendPsi(8))return false;
        soulBlinkDue=PowerTick+360;
        TravelBySpell("soulBlink",Caster,cell);
        return true;
    }

    bool AnimalListener(Pawn p)=>p is {Spawned:true,Dead:false} && p.RaceProps.Animal && Ready &&
        PathIs(C.Barbarian,3,"Wild Heart") && Caster.Map==p.Map && !p.Position.Fogged(p.Map) && InSight(Caster,p,16);
    string AnimalReport(Pawn p){
        var lines=new List<string>{p.LabelShortCap};
        if(p.needs!=null)foreach(var n in p.needs.AllNeeds)
            if(n.ShowOnNeedList)lines.Add(n.LabelCap+"  "+n.CurLevelPercentage.ToString("P0"));
        lines.Add(DisplayText.Get("Health    "+p.health.summaryHealth.SummaryHealthPercent.ToString("P0")));
        if(p.jobs?.curDriver!=null)lines.Add(p.jobs.curDriver.GetReport().ToString());
        return string.Join("\n",lines);
    }
    void SpeakAnimal(Pawn p){
        if(AnimalListener(p))Find.WindowStack.Add(new Dialog_MessageBox(AnimalReport(p)));
    }

    IEnumerable<CombatAction> RogueFinishActions(){
        if(PathIs(C.Barbarian,3,"Wild Heart"))
            yield return new CombatAction{
                Id="animalSpeaker",Name="Animal Speaker",Icon=46,Kind=TrayKind.Martial,CanAuto=false,
                Count="16",Disabled=Ready?null:"Unavailable",Description="Read the needs, health and current activity of a visible animal within 16 cells.",
                Use=()=>Find.Targeter.BeginTargeting(new TargetingParameters{canTargetPawns=true,canTargetAnimals=true,
                    canTargetBuildings=false,validator=t=>AnimalListener(t.Thing as Pawn)},t=>SpeakAnimal(t.Pawn))};
        if(PathIs(C.Rogue,9,"Thief"))
            yield return new CombatAction{
                Id="supremeSneak",Name="Supreme Sneak",Icon=51,Kind=TrayKind.Martial,CanAuto=false,
                Toggle=true,Count=thiefConceal?"On":"Off",Description="Cunning Action hides you from ordinary targeting until you attack or its effect ends.",
                Use=()=>{thiefConceal=!thiefConceal;if(!thiefConceal)thiefHiddenUntil=0;}};
        if(PathIs(C.Rogue,13,"Thief"))
            yield return new CombatAction{
                Id=DeviceCharge,Name="Use Magic Device",Icon=55,Kind=TrayKind.Reactions,CanAuto=false,
                Toggle=true,Count=spareLance?$"{Charges(DeviceCharge,1)}/1":"Off",
                Description="Once per day, fire a worn shock or insanity lance without consuming an item charge. A resisted shot still spends this daily use. You can also borrow biocoded and persona weapons without changing their bonds. Your own existing persona bond still restricts you. You also meet guild relic class requirements. Breaking a seal still consumes it."+"\n"+ChargeForecast(DeviceCharge),
                Use=()=>spareLance=!spareLance};
        if(PathIs(C.Rogue,9,"Soulknife"))
            yield return new CombatAction{
                Id="soulBlink",Name="Soul Blades",Icon=FeatureArt.Haste,Kind=TrayKind.Martial,CanAuto=false,
                Count=soulBlinkDue>PowerTick?Remaining(soulBlinkDue):Heat!=null?$"{HeatCost(8):0.#}":$"{Charges("psionic",DiceLimit)}/{DiceLimit}",
                Description="Teleport to a safe cell in sight within 12 cells. Costs 8 neural heat or one psionic die. Recovers in 6 seconds.",
                Disabled=SoulBlinkProblem(),Use=()=>Find.Targeter.BeginTargeting(
                    new TargetingParameters{canTargetLocations=true,canTargetPawns=false,canTargetBuildings=false,
                        validator=t=>SoulLanding(t.Cell)},t=>SoulBlink(t.Cell))};
    }
}
