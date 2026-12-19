using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    bool rootsOn=true,furyOn=true,fanaticOn=true,divineGuard=true,focusSpent,treeOn=true;
    int branchesReady,travelReady,pathStrikeReady,godsReady;
    float treePool;
    bool Tree(int rank)=>PathIs(C.Barbarian,rank,"World Tree");
    bool Zeal(int rank)=>PathIs(C.Barbarian,rank,"Zealot");
    int GodsCapacity=>HeroCapacity(C.Barbarian)+1;
    void ExposePaths(){
        Scribe_Values.Look(ref treeOn,"rrTreeOn",true);
        Scribe_Values.Look(ref rootsOn,"rrRootsOn",true);
        Scribe_Values.Look(ref furyOn,"rrFuryOn",true);
        Scribe_Values.Look(ref fanaticOn,"rrFanaticOn",true);
        Scribe_Values.Look(ref divineGuard,"rrDivineGuard",true);
        Scribe_Values.Look(ref focusSpent,"rrFocusSpent");
        Scribe_Values.Look(ref branchesReady,"rrBranchesReady");
        Scribe_Values.Look(ref travelReady,"rrTreeReady");
        Scribe_Values.Look(ref pathStrikeReady,"rrPathStrikeReady");
        Scribe_Values.Look(ref godsReady,"rrGodsReady");
        Scribe_Values.Look(ref treePool,"rrTreePool");
    }
    void StartPathRage(){
        focusSpent=false;
        treePool=Tree(3)?12+2*Build.Rank(C.Barbarian):0;
    }
    bool TryFanaticalFocus(){
        if(!Raging || !Zeal(6) || !fanaticOn || focusSpent || AutoPaused)return false;
        focusSpent=true;
        Cue(BattleCue.Fury);
        return true;
    }
    bool TreeGuard=>treePool>0 && treeOn && Raging && Ready && Tree(3);
    void AbsorbTreeHit(ref float amount){
        OriginComp guard=TreeGuard?this:null;
        if(guard==null && Caster.Faction==Faction.OfPlayer)
            foreach(var dir in GenAdj.AdjacentCells){
                var pos=Caster.Position+dir;
                if(!pos.InBounds(Caster.Map) || pos.GetFirstPawn(Caster.Map) is not Pawn p || p.Faction!=Caster.Faction ||
                    p.GetComp<OriginComp>() is not OriginComp ally || !ally.TreeGuard || !InSight(Caster,p,1.5f))continue;
                guard=ally;
                break;
            }
        if(guard==null)return;
        float blocked=Math.Min(amount,guard.treePool);
        guard.treePool-=blocked;
        amount-=blocked;
        Cue(BattleCue.Block);
        MoteMaker.ThrowText(Caster.DrawPos,Caster.Map,$"Vitality −{blocked:0.#}");
    }
    bool ResistRoots(Pawn p,string name)=>p.GetComp<OriginComp>()?.RollSave(Caster.thingIDNumber,Caster.LabelShort,
        Ability.STR,8+Proficiency+SaveMod(Ability.STR),name)!=false;
    void PathStrike(Pawn target){
        if(!Raging || target.Downed || pathStrikeReady>PowerTick)return;
        if(rootsOn && Tree(10)){
            pathStrikeReady=PowerTick+360;
            if(ResistRoots(target,"Battering Roots"))return;
            target.GetComp<OriginComp>()?.ApplyControl(Condition.Prone,120,Caster);
            Cue(BattleCue.Impact);
        }else if(furyOn && Zeal(3)){
            pathStrikeReady=PowerTick+360;
            Cue(BattleCue.Grace);
            SpellHit(target,"radiantStrike",new DamageInfo(RadiantDamage,8+Build.Rank(C.Barbarian)/2,.5f,-1,Caster));
        }
    }

    bool PathReady=>Ready && !CastingSpell && Caster.stances?.stunner?.Stunned!=true;
    bool PullTarget(Pawn p)=>PathReady && Raging && Tree(6) && branchesReady<=PowerTick && p is {Spawned:true,Downed:false} &&
        p.Map==Caster.Map && p.HostileTo(Caster) && !Caster.Position.AdjacentTo8WayOrInside(p.Position) &&
        !p.Position.Fogged(Caster.Map) && InSight(Caster,p,10);
    bool PullBranches(Pawn p){
        if(!PullTarget(p))return false;
        var cells=Arrivals(Caster.Position,1.5f,false).Take(1).ToArray();
        if(cells.Length==0){Messages.Message("No clear space beside you.",Caster,MessageTypeDefOf.RejectInput,false);return false;}
        branchesReady=PowerTick+360;
        if(!ResistRoots(p,"Branches of the Tree")){
            Transport(p,cells[0]);
            p.GetComp<OriginComp>()?.ApplyControl(Condition.Restrained,90,Caster);
        }
        return true;
    }
    bool TravelTree(IntVec3 cell){
        if(!PathReady || !Raging || !Tree(14) || travelReady>PowerTick || !GroundTarget("misty",cell) ||
            !Caster.Position.InHorDistOf(cell,12f))return false;
        travelReady=PowerTick+360;
        Transport(Caster,cell);
        return true;
    }
    bool GodsHeal(){
        if(!PathReady || !Zeal(3) || godsReady>PowerTick || Charges("godsHeal",GodsCapacity)==0 || !HealWounds(Caster,12))return false;
        SpendCharge("godsHeal",GodsCapacity);
        godsReady=PowerTick+360;
        Cue(BattleCue.Heal);
        return true;
    }
    IEnumerable<OriginComp> ZealAllies(){
        foreach(var p in Caster.Map.mapPawns.FreeColonistsSpawned)
            if(InSight(Caster,p,8) && p.GetComp<OriginComp>() is OriginComp ally && ally.Ready && ally.inspiredUntil<=PowerTick)
                yield return ally;
    }
    bool ZealPresence(){
        if(!PathReady || !Zeal(10))return false;
        var allies=ZealAllies().ToArray();
        if(allies.Length==0 || !SpendCharge("zealPresence",1))return false;
        foreach(var ally in allies){
            ally.valorDie=0;
            ally.inspiration=30;
            ally.inspiredUntil=PowerTick+720;
            ally.Invalidate();
            ally.Cue(BattleCue.Grace,ally==this);
        }
        return true;
    }
    bool AutoPath(){
        if(Zeal(3)){
            if(Auto("godsHeal",1,Charges("godsHeal",GodsCapacity)==1) &&
                Caster.health.summaryHealth.SummaryHealthPercent<=.25f+.2f*(int)Mode("godsHeal") && GodsHeal())return true;
            if(Zeal(10) && Auto("zealPresence") && Charges("zealPresence",1)>0 && EngagedTarget()!=null &&
                ZealAllies().Count(a=>a.Caster.Drafted)>=4-(int)Mode("zealPresence"))return ZealPresence();
        }
        return Tree(6) && Raging && branchesReady<=PowerTick && Auto("branches") && EngagedTarget() is Pawn foe &&
            InSight(Caster,foe,1+3*(int)Mode("branches")) && Arrivals(Caster.Position,1.5f,false).Any() && PullBranches(foe);
    }
    IEnumerable<CombatAction> PathActions(){
        CombatAction Toggle(string id,string name,int icon,bool on,Action flip,string detail,string state="On")=>new(){
            Id=id,Name=name,Icon=icon,Description=detail,Toggle=true,CanAuto=false,Use=flip,Count=on?state:"Off",
            Kind=id is "divineGuard" or "fanatic"?TrayKind.Reactions:TrayKind.Martial
        };
        string Lock(int due,bool rage=true)=>!PathReady?"Unavailable":rage && !Raging?"Requires Rage":
            due>PowerTick?"Ready in "+Remaining(due):null;
        string Time(int due)=>due>PowerTick?Remaining(due):"Ready";
        if(Tree(3))yield return Toggle("treeWard","Vitality of the Tree",FeatureArt.Armor,treeOn,()=>treeOn=!treeOn,
            $"Share a {12+2*Build.Rank(C.Barbarian)}-point ward with adjacent allies for the duration of each Rage.",Raging?$"{treePool:0.#} left":"On");
        if(Tree(6))yield return new CombatAction{
            Id="branches",Name="Branches of the Tree",Icon=153,Kind=TrayKind.Martial,
            Description="Pull a visible foe within 10 cells to your side and restrain it for 1.5s. A Strength save negates both effects. Requires Rage. Recharges in 6s.",
            Disabled=Lock(branchesReady),Count=Time(branchesReady),Policy="Pull your current foe within 4 / 7 / 10 cells.",
            Use=()=>Find.Targeter.BeginTargeting(new TargetingParameters{canTargetPawns=true,canTargetBuildings=false,
                validator=t=>PullTarget(t.Thing as Pawn)},t=>PullBranches(t.Thing as Pawn))
        };
        if(Tree(10))yield return Toggle("roots","Battering Roots",FeatureArt.Attack,rootsOn,()=>rootsOn=!rootsOn,
            "While raging, knock a foe prone on a melee hit for 2s every 6s. Strength negates.",Time(pathStrikeReady));
        if(Tree(14))yield return new CombatAction{
            Id="treeStep",Name="Travel Along the Tree",Icon=FeatureArt.Haste,Kind=TrayKind.Martial,CanAuto=false,
            Description="While raging, teleport to an open visible cell up to 12 cells away. Recharges in 6s.",
            Disabled=Lock(travelReady),Count=Time(travelReady),
            Use=()=>Find.Targeter.BeginTargeting(new TargetingParameters{canTargetLocations=true,canTargetPawns=false,canTargetBuildings=false,
                validator=t=>Caster.Spawned && t.Cell.InBounds(Caster.Map) && Caster.Position.InHorDistOf(t.Cell,12f) && GroundTarget("misty",t.Cell)},
                t=>TravelTree(t.Cell),t=>{if(Caster.Spawned)GenDraw.DrawRadiusRing(Caster.Position,12);})
        };
        if(!Zeal(3))yield break;
        yield return Toggle("divineFury","Divine Fury",FeatureArt.Evocation,furyOn,()=>furyOn=!furyOn,
            $"While raging, deal {8+Build.Rank(C.Barbarian)/2} radiant damage on a melee hit every 6s.",Time(pathStrikeReady));
        yield return new CombatAction{
            Id="godsHeal",Name="Warrior of the Gods",Icon=46,Kind=TrayKind.Martial,CanReserve=true,
            Description="Heal yourself for up to 12 injury points every 6s.\n"+ChargeForecast("godsHeal"),
            Count=$"{Charges("godsHeal",GodsCapacity)}/{GodsCapacity}",Disabled=Lock(godsReady,false)??
                (Charges("godsHeal",GodsCapacity)==0?"No charges":WorstWound(Caster)==null?"No fresh injuries":null),
            Policy="Heal below 45 / 65 / 85% health.",Use=()=>GodsHeal()
        };
        if(Zeal(6))yield return Toggle("fanatic","Fanatical Focus",47,fanaticOn,()=>fanaticOn=!fanaticOn,
            "Automatically reroll a failed save once per Rage.",Raging && focusSpent?"Spent":"On");
        if(Zeal(10))yield return new CombatAction{
            Id="zealPresence",Name="Zealous Presence",Icon=FeatureArt.Champion,Kind=TrayKind.Martial,
            Description="Grant +30% accuracy and work speed to yourself and visible classed colonists within 8 cells for 12s. Skips inspired allies.\n"+ChargeForecast("zealPresence"),
            Count=$"{Charges("zealPresence",1)}/1",Disabled=Lock(0,false)??(Charges("zealPresence",1)==0?"No charges":!ZealAllies().Any()?"Already inspired":null),
            Policy="When engaged with 3 / 2 / 1 eligible drafted colonists nearby, including yourself.",Use=()=>ZealPresence()
        };
        if(Zeal(14))yield return Toggle("divineGuard","Rage of the Gods",FeatureArt.Armor,divineGuard,()=>divineGuard=!divineGuard,
            "While raging, automatically negate a hit of at least 20 damage every 24 colony hours.",zealReady==0?"Ready":"Spent");
    }
}
