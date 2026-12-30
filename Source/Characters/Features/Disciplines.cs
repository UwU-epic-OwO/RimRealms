using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    bool steadyStance,attunedHits=true;
    int shadowReady,burstReady,palmArmed,palmEnds,palmReady,elementReady,disguiseUntil,disguiseStart;
    int elementIndex,harmReady,psychicVeilEnd,veilAttack;
    bool harmEnabled=true;
    Pawn harmVictim;
    bool PsychicHidden=>psychicVeilEnd>PowerTick && Caster.LastAttackTargetTick<=veilAttack &&
        !CastingSpell && Ready && PathIs(C.Rogue,13,"Soulknife");
    bool UsePsychicVeil(){
        if(!ValidMartialUser || CastingSpell || !PathIs(C.Rogue,13,"Soulknife") || !SpendCharge("psychicVeil",1))return false;
        veilAttack=Caster.LastAttackTargetTick;
        psychicVeilEnd=PowerTick+1800;
        CancelEnemyAim();
        Cue(BattleCue.Dash);
        return true;
    }
    int shadowAttack=int.MinValue;
    bool ShadowHidden=>shadowReady>PowerTick && PathIs(C.Monk,17,"Warrior of Shadow") &&
        Caster.LastAttackTargetTick<=shadowAttack && !CastingSpell && Ready && DimCell;
    void CloakAfterStep(){
        if(!PathIs(C.Monk,17,"Warrior of Shadow"))return;
        shadowAttack=Caster.LastAttackTargetTick;
        CancelEnemyAim();
    }
    bool ShadowStep(IntVec3 cell){
        if(!PathIs(C.Monk,6,"Warrior of Shadow") || !ShadowCell(cell))return false;
        shadowReady=PowerTick+(build.Rank(C.Monk)>=11?180:360);
        // A master may be hidden on arrival. Always respect the new cloak.
        SpellBursts.Manifest(Caster,"shadowStep",closing:true);
        DragonRiding.Teleport(Caster,cell,!HostileAdventurer);
        CloakAfterStep();
        SpellBursts.Manifest(Caster,"shadowStep",audible:false);
        return true;
    }
    bool UseUltimateMercy(Pawn target){
        if(!ValidMartialUser || CastingSpell || !PathIs(C.Monk,17,"Warrior of Mercy") || handHealReady>PowerTick ||
            Charges("ultimateMercy",1)<1 || Charges("focus",HandCapacity)<5 || !HandPatient(target) ||
            !HealWounds(target,60))return false;
        SpendCharge("focus",HandCapacity,5);
        SpendCharge("ultimateMercy",1);
        handHealReady=PowerTick+360;
        SpellBursts.AccentAt(Signature.Hands,target,Caster);
        return true;
    }
    ThingWithComps bondedBlade;
    Pawn palmVictim,elementVictim;
    static readonly string[] ElementsList={"Fire","Cold","Acid"};
    void ExposeDisciplines(){
        Scribe_Values.Look(ref shadowAttack,"rrShadowAttack",int.MinValue);
        Scribe_Values.Look(ref harmReady,"rrHarmReady");
        Scribe_Values.Look(ref harmEnabled,"rrHarmEnabled",true);
        Scribe_References.Look(ref harmVictim,"rrHarmVictim");
        Scribe_Values.Look(ref psychicVeilEnd,"rrPsychicVeil");
        Scribe_Values.Look(ref veilAttack,"rrVeilAttack");
        Scribe_Values.Look(ref steadyStance,"rrSteadyStance");
        Scribe_Values.Look(ref attunedHits,"rrAttunedHits",true);
        Scribe_Values.Look(ref shadowReady,"rrShadowReady");
        Scribe_Values.Look(ref burstReady,"rrBurstReady");
        Scribe_Values.Look(ref palmArmed,"rrPalmArmed");
        Scribe_Values.Look(ref palmEnds,"rrPalmEnds");
        Scribe_Values.Look(ref palmReady,"rrPalmReady");
        Scribe_Values.Look(ref elementReady,"rrElementReady");
        Scribe_Values.Look(ref elementIndex,"rrElementIndex");
        Scribe_Values.Look(ref disguiseUntil,"rrDisguiseUntil");
        Scribe_Values.Look(ref disguiseStart,"rrDisguiseStart");
        Scribe_References.Look(ref bondedBlade,"rrBondedBlade");
        Scribe_References.Look(ref elementVictim,"rrElementVictim");
        Scribe_References.Look(ref palmVictim,"rrPalmVictim");
    }
    bool MonkAgile=>build?.Rank(C.Monk)>=2 && !TorsoArmor;
    double MobilityBonus(){
        if(!MonkAgile)return 1;
        int rank=build.Rank(C.Monk);
        return (rank>=9?1.22:1.10)*(rank>=11 && build.Subclass(C.Monk)=="Warrior of the Elements"?1.20:1);
    }
    bool SteadyActive=>steadyStance && build?.Rank(C.Rogue)>=3 && Caster.Drafted;
    bool TrainedElement=>PathIs(C.Monk,3,"Warrior of the Elements");
    bool MartialCalm=>!Caster.Drafted && (Caster.LastAttackTargetTick<=0 || PowerTick-Caster.LastAttackTargetTick>360)
        && (recentCombat<0 || PowerTick-recentCombat>360);
    DamageDef ElementWound=>elementIndex switch{
        1=>DefDatabase<DamageDef>.GetNamed("Frostbite"),
        2=>DefDatabase<DamageDef>.GetNamed("AcidBurn"),
        _=>DamageDefOf.Burn
    };
    bool DisciplineSave(Pawn victim,Ability ability,string title)=>victim.GetComp<OriginComp>()?.RollSave(
        Caster.thingIDNumber,Caster.LabelShort,ability,8+Proficiency+SaveMod(Ability.WIS),title)!=false;

    void DisciplineHit(Pawn victim){
        if(Running(C.Monk) && palmArmed<=PowerTick)Contact(Motion.Flurry,victim);
        OpenHandStrike(victim);
        if(MercyHand && harmEnabled && Running(C.Monk) && harmReady<=PowerTick){
            harmReady=PowerTick+360;
            harmVictim=victim;
        }
        if(palmArmed>PowerTick && PathIs(C.Monk,17,"Warrior of the Open Hand") &&
           SpendCharge("focus",HeroCapacity(C.Monk),4)){
            palmVictim=victim;
            palmArmed=0;
            palmEnds=PowerTick+180;
            palmReady=PowerTick+360;
            victim.GetComp<OriginComp>()?.MartialLabel("Quivering Palm");
            Contact(Motion.Palm,victim);
        }
        if(attunedHits && elementReady<=PowerTick && TrainedElement){
            elementReady=PowerTick+60;
            // Resolve after vanilla finishes the original hit and its death checks.
            elementVictim=victim;
        }
    }
    void TickDisciplines(){
        TickMartialFinish();
        if(shadowReady>PowerTick && shadowAttack!=int.MinValue && !ShadowHidden)shadowAttack=int.MinValue;
        if(psychicVeilEnd>0 && !PsychicHidden)psychicVeilEnd=0;
        if(harmVictim!=null){
            Pawn foe=harmVictim;
            harmVictim=null;
            if(foe.Spawned && Caster.Spawned && foe.Map==Caster.Map && foe.HostileTo(Caster) && MercyHand){
                PrayerHit(foe,"mercyHarm",NecroticDamage,HandAmount);
                if(Physician && foe.Spawned && !foe.Dead && foe.GetComp<OriginComp>() is OriginComp weakened &&
                    weakened.Protection().Factor(DamageFamily.Poison)>0)
                    weakened.mockeryEnd=Math.Max(weakened.mockeryEnd,PowerTick+360);
            }
        }
        if(elementVictim!=null){
            Pawn foe=elementVictim;
            elementVictim=null;
            if(foe.Spawned && Caster.Spawned && foe.Map==Caster.Map && foe.HostileTo(Caster) && TrainedElement)
                PrayerHit(foe,"attunement",ElementWound,build.Rank(C.Monk)>=17?12:6);
        }
        if(disguiseUntil!=0 && (PowerTick>=disguiseUntil || Caster.LastAttackTargetTick>disguiseStart || CastingSpell))disguiseUntil=0;
        if(palmEnds==0 || PowerTick<palmEnds)return;
        Pawn victim=palmVictim;
        palmVictim=null;
        palmEnds=0;
        if(victim?.Spawned!=true || !Caster.Spawned || Caster.Map!=victim.Map || victim.Dead || victim.Downed || !victim.HostileTo(Caster))return;
        PrayerHit(victim,"psiStrike",DamageDefOf.Blunt,DisciplineSave(victim,Ability.CON,"Quivering Palm")?28:56);
    }
    bool ShadowCell(IntVec3 cell)=>ValidMartialUser && !CastingSpell && MonkAgile && DimCell &&
        shadowReady<=PowerTick && Caster.Position!=cell && Caster.Position.InHorDistOf(cell,build.Rank(C.Monk)>=11?18:12) &&
        SafeCell(cell) && ShadowDark(cell) && GenSight.LineOfSight(Caster.Position,cell,Caster.Map,true);
    bool BurstTarget(Pawn p)=>ValidMartialUser && !CastingSpell && TrainedElement && build.Rank(C.Monk)>=6 &&
        burstReady<=PowerTick && p!=null && MartialEnemy(p,12) && InSight(Caster,p,12);
    const int ElementBurstRadius=3;
    IEnumerable<Pawn> BurstVictims(IntVec3 center)=>GenRadial.RadialDistinctThingsAround(center,Caster.Map,ElementBurstRadius,true)
        .OfType<Pawn>().Where(x=>x.HostileTo(Caster) && !x.Downed && !x.Dead &&
            (center==x.Position || GenSight.LineOfSight(center,x.Position,Caster.Map,true)));
    bool AutoBurst(){
        if(!TrainedElement || build.Rank(C.Monk)<6 || burstReady>PowerTick || CastingSpell)return false;
        int focus=Charges("focus",HeroCapacity(C.Monk));
        if(focus<2 || !Auto("elementBurst",1,focus<=2))return false;
        int required=4-(int)Mode("elementBurst");
        var enemy=GenRadial.RadialDistinctThingsAround(Caster.Position,Caster.Map,12,true).OfType<Pawn>()
            .Where(x=>BurstTarget(x) && (FightingUs(x) || Caster.LastAttackedTarget.Thing==x && PowerTick-Caster.LastAttackTargetTick<300))
            .Select(x=>(target:x,count:BurstVictims(x.Position).Count())).Where(x=>x.count>=required)
            .OrderByDescending(x=>x.count).FirstOrDefault();
        return enemy.target!=null && BurstAt(enemy.target);
    }
    bool BurstAt(Pawn p){
        if(!BurstTarget(p) || !SpendCharge("focus",HeroCapacity(C.Monk),2))return false;
        burstReady=PowerTick+360;
        var center=p.Position;
        int power=12+build.Rank(C.Monk);
        SpellBursts.TechniqueArea(Caster,"elementBurst",center,ElementBurstRadius,elementIndex);
        foreach(var foe in BurstVictims(center).ToArray()){
            int dealt=SaveDamage(foe,Ability.DEX,power,DisciplineSave(foe,Ability.DEX,"Elemental Burst"));
            if(dealt>0)PrayerHit(foe,"elementBurst",ElementWound,dealt);
        }
        return true;
    }
    bool Recallable=>bondedBlade?.Spawned==true && bondedBlade.Map==Caster.Map && bondedBlade.stackCount==1 &&
        !bondedBlade.IsBurning() && !Caster.Map.reservationManager.IsReserved(bondedBlade);
    bool ReturnBond(){
        if(!ValidMartialUser || CastingSpell || !Recallable || !BondMaster)return false;
        var source=bondedBlade.Position;
        var landing=HandLanding(bondedBlade);
        if(!landing.IsValid)return false;
        bondedBlade.DeSpawn();
        if(!GenPlace.TryPlaceThing(bondedBlade,landing,Caster.Map,ThingPlaceMode.Direct)){
            GenSpawn.Spawn(bondedBlade,source,Caster.Map);
            return false;
        }
        SpellBursts.Cross(Caster.Map,source,bondedBlade.Position,"warBond",true);
        return true;
    }
    internal bool ConcealedAssassin=>disguiseUntil>PowerTick && Caster.LastAttackTargetTick<=disguiseStart &&
        !CastingSpell && Ready && PathIs(C.Rogue,9,"Assassin");
    internal bool FastHandsActive=>Active && !LostTraining && PathIs(C.Rogue,3,"Thief");

    CombatAction RecallAction()=>new(){
        Id="recallWeapon",Name="Recall Weapon",Icon=FeatureArt.Style,Kind=TrayKind.Martial,CanAuto=false,
        Description="RR_RecallWeaponAction".Translate().ToString(),Count=bondedBlade.LabelCap.ToString(),
        Disabled=!ValidMartialUser || CastingSpell?"Unavailable":null,Use=()=>ReturnBond()
    };
    IEnumerable<CombatAction> Disciplines(){
        CombatAction Button(string id,string name,int icon,string text,string count,string disabled,Action use)=>new(){
            Id=id,Name=name,Icon=icon,Description=text,Count=count,Disabled=disabled,Use=use,Kind=TrayKind.Martial,
            CanAuto=id=="elementBurst",CanReserve=id=="elementBurst",Toggle=id is "steadyAim" or "mercyHarm",
            Policy=id=="elementBurst"?"Strike an engaged foe when the burst catches at least 3 / 2 / 1 enemies.":null
        };
        string unavailable=!ValidMartialUser || CastingSpell?"Unavailable":null;
        if(MercyHand){
            yield return Button("mercyHarm","Hand of Harm",FeatureArt.Attack,
                $"During Flurry of Blows, a melee hit deals {HandAmount} additional necrotic damage every 6 seconds."+(Physician?"\n"+PhysicianText:""),
                harmEnabled?"On":"Off",null,()=>harmEnabled=!harmEnabled);
            if(Build.Rank(C.Monk)>=17)yield return Button("ultimateMercy","Hand of Ultimate Mercy",28,
                "Spend 5 Focus to close up to 60 points of fresh injuries on yourself or an adjacent ally. Once every 24 hours.",
                Charges("ultimateMercy",1)>0?"5 Focus":"Spent",unavailable??(Charges("ultimateMercy",1)==0?ChargeForecast("ultimateMercy"):
                Charges("focus",HandCapacity)<5?"Requires 5 Focus":handHealReady>PowerTick?Remaining(handHealReady):null),
                ()=>Find.Targeter.BeginTargeting(new TargetingParameters{canTargetPawns=true,canTargetBuildings=false,
                    canTargetSelf=true,validator=t=>HandPatient(t.Thing as Pawn)},t=>UseUltimateMercy(t.Thing as Pawn)));
        }
        if(PathIs(C.Rogue,13,"Soulknife")){
            int left=Charges("psychicVeil",1);
            yield return Button("psychicVeil","Psychic Veil",62,
                "For 30 seconds, evade hostile target searches. Attacking or casting ends the veil. Once every 24 hours.",
                PsychicHidden?Remaining(psychicVeilEnd):left+"/1",unavailable??(left==0?ChargeForecast("psychicVeil"):null),
                ()=>UsePsychicVeil());
        }
        if(BondMaster && !Recallable){
            var equipped=Caster.equipment?.Primary;
            yield return Button("warBond",PactBlade?"Pact of the Blade":"War Bond",FeatureArt.Style,
                "Bind your equipped weapon. Recall it to the ground beside you if dropped on this map. Held, reserved or burning weapons cannot return.\nBound weapon   ·   "+(bondedBlade?.LabelCap.ToString()??"None"),
                equipped==bondedBlade && equipped!=null?"Bound":"Bind",unavailable??(equipped==null?"Equip a weapon first":equipped==bondedBlade?"Already bound":null),()=>{
                    if(!Recallable && equipped!=null && Caster.equipment?.Primary==equipped){bondedBlade=equipped;Cue(BattleCue.Focus);}
                });
        }
        if(build.Rank(C.Rogue)>=3)yield return Button("steadyAim","Steady Aim",FeatureArt.Ray,
            "While drafted, gain 35% shooting accuracy and spend up to 30% less time aiming depending on weapon type. Move at half speed.",steadyStance?"On":"Off",null,()=>{steadyStance=!steadyStance;Invalidate();});
        if(PathIs(C.Rogue,9,"Assassin")){
            bool hidden=ConcealedAssassin;
            yield return Button("disguise","Infiltration",49,"Hide from hostile target searches for up to 60s. An attack or spell ends the disguise. Existing pursuers retain their orders. Recovers after 24 colony hours.",
                hidden?Remaining(disguiseUntil):Charges("diceDisguise",1)+"/1",unavailable??(hidden?null:Charges("diceDisguise",1)==0?"Recovering":null),()=>{
                    if(hidden){disguiseUntil=0;return;}
                    if(!SpendCharge("diceDisguise",1))return;
                    disguiseStart=PowerTick;disguiseUntil=PowerTick+3600;Cue(BattleCue.Focus);
                });
        }
        if(PathIs(C.Monk,6,"Warrior of Shadow")){
            bool improved=build.Rank(C.Monk)>=11;
            yield return Button("shadowStep","Shadow Step",FeatureArt.Haste,
                $"Step between two dark cells within sight, up to {(improved?18:12)} cells. Requires an unarmored torso. Recovers in {(improved?3:6)}s.",
                shadowReady>PowerTick?Remaining(shadowReady):"Ready",unavailable??(!MonkAgile?"Remove torso armor":!DimCell?"Stand in darkness":shadowReady>PowerTick?"Recovering":null),
                ()=>Find.Targeter.BeginTargeting(new TargetingParameters{canTargetLocations=true,canTargetPawns=false,canTargetBuildings=false,validator=t=>ShadowCell(t.Cell)},t=>ShadowStep(t.Cell)));
        }
        if(TrainedElement){
            yield return Button("attune","Elemental Attunement",FeatureArt.Style,
                "Choose an element while undrafted and out of combat. A melee hit deals 6 extra damage of this type once per second, rising to 12 at rank 17.",
                attunedHits?ElementsList[elementIndex]:"Off",null,()=>{
                    var choices=new List<FloatMenuOption>();
                    for(int i=0;i<ElementsList.Length;i++){
                        int k=i;
                        choices.Add(new FloatMenuOption(DisplayText.Get(ElementsList[k]),MartialCalm || k==elementIndex?()=>{elementIndex=k;attunedHits=true;}:null));
                    }
                    choices.Add(new FloatMenuOption(DisplayText.Get("Disable bonus hits"),()=>attunedHits=false));
                    Find.WindowStack.Add(ChoiceMenu.Create(choices));
                });
            if(build.Rank(C.Monk)>=6)yield return Button("elementBurst","Elemental Burst",FeatureArt.Ray,
                $"Spend 2 Focus. Choose a foe within 12 cells. Enemies within 3 cells take {12+build.Rank(C.Monk)} {ElementsList[elementIndex]} damage. Dexterity halves. Recovers in 6s.",
                burstReady>PowerTick?Remaining(burstReady):Charges("focus",HeroCapacity(C.Monk))+" Focus",
                unavailable??(burstReady>PowerTick?"Recovering":Charges("focus",HeroCapacity(C.Monk))<2?"Requires 2 Focus":null),
                ()=>Find.Targeter.BeginTargeting(new TargetingParameters{canTargetPawns=true,canTargetBuildings=false,validator=t=>BurstTarget(t.Thing as Pawn)},t=>BurstAt(t.Thing as Pawn)));
        }
        if(PathIs(C.Monk,17,"Warrior of the Open Hand"))
            yield return Button("quiveringPalm","Quivering Palm",FeatureArt.Attack,
                "Arm for 6s. Spend 4 Focus on your next melee hit. After 3s the marked foe takes 56 force damage on this map. Constitution halves. Recovers in 6s.",
                palmArmed>PowerTick?"Armed":palmReady>PowerTick?Remaining(palmReady):Charges("focus",HeroCapacity(C.Monk))+" Focus",
                unavailable??(palmReady>PowerTick?"Recovering":palmArmed>PowerTick?"Armed.":Charges("focus",HeroCapacity(C.Monk))<4?"Requires 4 Focus":null),
                ()=>{if(palmArmed<=PowerTick)palmArmed=PowerTick+360;});
    }
}
