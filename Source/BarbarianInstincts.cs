using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    string rageSpirit,deepSpirit;
    bool retaliate=true,terrify=true,natureCall=true;
    int retaliateReady,ramReady;
    [ThreadStatic] static bool countering;

    void ExposeInstincts(){
        ExposeRogueFinish();
        Scribe_Values.Look(ref rageSpirit,"rrRageSpirit");
        Scribe_Values.Look(ref deepSpirit,"rrDeepSpirit");
        Scribe_Values.Look(ref retaliate,"rrRetaliate",true);
        Scribe_Values.Look(ref terrify,"rrTerrify",true);
        Scribe_Values.Look(ref natureCall,"rrNatureCall",true);
        Scribe_Values.Look(ref retaliateReady,"rrRetaliationReady");
        Scribe_Values.Look(ref ramReady,"rrRamReady");
    }

    string WildAspect(int rank){
        if(!PathIs(C.Barbarian,rank,"Wild Heart"))return null;
        var choice=rank==3?rageSpirit:deepSpirit;
        if(choice!=null)return choice;
        int n=0;
        for(int i=1;i<=build.Level;i++)
            if(build.ClassAt(i)==C.Barbarian && ++n==rank)return build.Pick(i);
        return null;
    }

    void SetSpirit(int rank,string choice){
        if(Raging || !PathIs(C.Barbarian,rank,"Wild Heart") ||
           !ClassCatalog.PickAt(C.Barbarian,rank,"Wild Heart").Options.Contains(choice))return;
        if(rank==3)rageSpirit=choice;
        else deepSpirit=choice;
        Invalidate();
    }

    IEnumerable<CombatAction> InstinctActions(){
        foreach(var action in RogueFinishActions())yield return action;
        CombatAction Toggle(string id,string title,string description,int icon,bool active,Action flip)=>new(){
            Id=id,Name=title,Kind=TrayKind.Martial,Icon=icon,Toggle=true,CanAuto=false,
            Count=active?"On":"Off",Description=description,Use=flip
        };
        if(PathIs(C.Barbarian,10,"Berserker"))
            yield return Toggle("retaliation","Retaliation","Counter an adjacent attacker for 18 blunt damage every 6s."+
                (retaliateReady>PowerTick?" Ready in "+Remaining(retaliateReady)+".":""),FeatureArt.Attack,retaliate,()=>retaliate=!retaliate);
        if(PathIs(C.Barbarian,14,"Berserker"))
            yield return Toggle("intimidatingPresence","Intimidating Presence","On entering Rage, frighten visible foes within 6 cells for 3s. Wisdom negates.",45,terrify,()=>terrify=!terrify);
        if(PathIs(C.Barbarian,10,"Wild Heart"))
            yield return Toggle("natureSpeaker","Nature Speaker","On entering Rage, heal up to 15 injury damage on each allied animal within 12 cells.",46,natureCall,()=>natureCall=!natureCall);
        foreach(int rank in new[]{3,14}){
            var spirit=WildAspect(rank);
            if(spirit==null)continue;
            var pick=ClassCatalog.PickAt(C.Barbarian,rank,"Wild Heart");
            yield return new CombatAction{
                Id="wildAspect"+rank,Name=pick.Title,Kind=TrayKind.Martial,Icon=rank==3?41:53,
                CanAuto=false,Count=spirit,Disabled=Raging?"Choose between rages.":null,
                Description=spirit+" · "+ClassCatalog.Choice(spirit).Description+" Choose a different spirit between rages.",
                Use=()=>Find.WindowStack.Add(ChoiceMenu.Create(pick.Options.Select(option=>new FloatMenuOption(
                    DisplayText.Get(option+" · "+ClassCatalog.Choice(option).Description),()=>SetSpirit(rank,option))).ToList()))
            };
        }
    }

    int InstinctSave(Ability ability)=>ability==Ability.WIS && Raging && PathIs(C.Barbarian,6,"Berserker")?5:0;
    double InstinctFactor(string stat){
        if(feralOpening>PowerTick && BarbarianRank>=7 && stat=="MeleeHitChance")return 1.25;
        if(!Raging)return 1;
        if(stat=="StaggerDurationFactor" && (PathIs(C.Barbarian,6,"Berserker") || WildAspect(3)=="Eagle"))return .2;
        if(stat=="MoveSpeed")return (WildAspect(3)=="Eagle"?1.6:1)*(WildAspect(14)=="Falcon"?1.45:1);
        if(stat is "MeleeCooldownFactor" or "RangedCooldownFactor" && WildAspect(14)=="Falcon")return .75;
        return 1;
    }

    void InstinctStun(Pawn foe,Ability ability,int ticks,string name){
        if(foe.GetComp<OriginComp>()?.RollSave(Caster.thingIDNumber,Caster.LabelShort,ability,
            8+Proficiency+SaveMod(Ability.STR),name)==false)foe.GetComp<OriginComp>().ApplyControl(Condition.Stunned,ticks,Caster);
    }

    void StartInstincts(){
        bool fright=terrify && PathIs(C.Barbarian,14,"Berserker");
        if(!fright && !(natureCall && PathIs(C.Barbarian,10,"Wild Heart")))return;
        foreach(var thing in GenRadial.RadialDistinctThingsAround(Caster.Position,Caster.Map,fright?6:12,false).ToArray()){
            if(thing is not Pawn p || p.Dead || !p.Spawned)continue;
            if(fright){
                if(!p.Downed && p.HostileTo(Caster) && GenSight.LineOfSight(Caster.Position,p.Position,Caster.Map,true))
                    p.GetComp<OriginComp>()?.AffectMind(Caster,true,180,8+Proficiency+SaveMod(Ability.STR),"Intimidating Presence");
            }else if(p.RaceProps.Animal && p.Faction==Caster.Faction && HealWounds(p,15))
                CombatFeedback.Play(BattleCue.Heal,p.DrawPos,p.Map,false);
        }
    }

    // Each adjacent pack contributes at most one offensive and one defensive modifier.
    void PackImpact(ref DamageInfo hit){
        if(!Caster.Spawned || hit.Def.isRanged || hit.Def.isExplosive || hit.Instigator is not Pawn foe ||
           !foe.Spawned || foe.Map!=Caster.Map || !foe.Position.AdjacentTo8WayOrInside(Caster.Position) ||
           !foe.HostileTo(Caster))return;
        bool Pack(Pawn ally,Pawn enemy,int rank,string aspect){
            if(ally.Faction==null)return false;
            foreach(var cell in GenAdj.CellsAdjacent8Way(enemy)){
                if(!cell.InBounds(enemy.Map))continue;
                var p=cell.GetFirstPawn(enemy.Map);
                if(p==null || p==ally || p.Faction!=ally.Faction)continue;
                var leader=p.GetComp<OriginComp>();
                if(leader?.Raging==true && leader.WildAspect(rank)==aspect && leader.Ready)return true;
            }
            return false;
        }
        if(Pack(foe,Caster,3,"Wolf"))hit.SetAmount(hit.Amount*1.35f);
        if(Pack(Caster,foe,14,"Lion"))hit.SetAmount(hit.Amount*.65f);
    }

    void InstinctImpact(DamageInfo hit){
        if(countering || !Caster.Spawned || Caster.Dead || Caster.Downed || hit.Instigator is not Pawn foe ||
           !foe.Spawned || foe.Dead || foe.Downed || foe.Map!=Caster.Map || !foe.Position.AdjacentTo8WayOrInside(Caster.Position) ||
           !foe.HostileTo(Caster) || TypedResistance.IsSpellImpact(Caster,hit))return;
        var source=foe.GetComp<OriginComp>();
        if(!hit.Def.isRanged && !hit.Def.isExplosive && hit.Def.armorCategory!=null && source?.Raging==true &&
           source.ramReady<=PowerTick && source.WildAspect(14)=="Ram" && source.Ready){
            source.ramReady=PowerTick+360;
            source.InstinctStun(Caster,Ability.STR,120,"Ram");
        }
        if(!retaliate || retaliateReady>PowerTick || !PathIs(C.Barbarian,10,"Berserker") || !Ready ||
           Caster.stances.stunner.Stunned || Caster.WorkTagIsDisabled(WorkTags.Violent))return;
        retaliateReady=PowerTick+360;
        countering=true;
        try{
            Cue(BattleCue.Strike);
            MoteMaker.ThrowText(Caster.DrawPos,Caster.Map,DisplayText.Get("Retaliation"));
            foe.TakeDamage(new DamageInfo(DamageDefOf.Blunt,18,.35f,-1,Caster));
        }finally{countering=false;}
    }
}
