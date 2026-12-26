using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    int xoVow,xoGhostEnd,xoDreadEnd,xoFrightReady,xoSparks,xoHoundNext,xoPulses;
    Pawn xoQuarry;

    void ExposeExpansionOccult(){
        Scribe_Values.Look(ref xoVow,"xoVow");
        Scribe_Values.Look(ref xoGhostEnd,"xoGhostEnd");
        Scribe_Values.Look(ref xoDreadEnd,"xoDreadEnd");
        Scribe_Values.Look(ref xoFrightReady,"xoFrightReady");
        Scribe_Values.Look(ref xoSparks,"xoSparks");
        Scribe_Values.Look(ref xoHoundNext,"xoHoundNext");
        Scribe_Values.Look(ref xoPulses,"xoPulses");
        Scribe_References.Look(ref xoQuarry,"xoQuarry");
    }

    bool OccultEnemy(Pawn p)=>p!=null && p.Spawned && Caster.Spawned && p.Map==Caster.Map && !p.IsPrisoner &&
        !p.Dead && !p.Downed && p.HostileTo(Caster) && (!HostileAdventurer || AdventurerFoe(p));

    void OccultSneak(Pawn victim,ref int extra){
        if(!OccultEnemy(victim))return;
        int rank=Build.Rank(C.Rogue);
        if(PathIs(C.Rogue,3,"Scion of the Three")){
            int strength=rank>=13?2:1;
            if(rank>=17 || xoVow==0){
                extra+=4*strength;
                SpellBursts.AccentAt(Signature.Wither,victim,Caster,false);
            }
            if((rank>=17 || xoVow==1) && !RogueSave(victim,Ability.WIS,"Threefold Vow")){
                victim.stances?.stunner.StunFor(60*strength,Caster);
                if(victim.stances?.stunner.Stunned==true)SpellBursts.AccentAt(Signature.Stun,victim,Caster,false);
            }
            if((rank>=17 || xoVow==2) && GrantTemp(6*strength,"Threefold Vow",PowerTick+720))
                SpellBursts.AccentAt(Signature.Intercede,Caster,victim,false);
            if(rank>=9 && victim.health.summaryHealth.SummaryHealthPercent<.5f)HealWounds(Caster,4);
        }
        if(!PathIs(C.Rogue,3,"Phantom"))return;
        if(rank>=17)extra+=10;
        var second=GenRadial.RadialDistinctThingsAround(victim.Position,Caster.Map,5f,true).OfType<Pawn>()
            .Where(p=>p!=victim && OccultEnemy(p) && !p.Position.Fogged(p.Map) && VisibleSecondary(p))
            .OrderBy(p=>p.Position.DistanceToSquared(victim.Position)).FirstOrDefault();
        if(second==null)return;
        SpellBursts.AccentAt(Signature.Wither,second,victim,false);
        SpellHit(second,"xoWail",new DamageInfo(NecroticDamage,3+rank/2,0,-1,Caster));
        if(rank>=9)GrantTemp(8,"Tokens of the Departed",PowerTick+720);
    }

    int SparkCap=>Sorcerer>=14?8:5;
    void OccultRelease(int i,string id,int rank){
        if(PathIs(C.Sorcerer,3,"Spellfire") && (SpellSources[i]&(1<<(int)C.Sorcerer))!=0)
            xoSparks=Math.Min(SparkCap,xoSparks+rank);
        if(xoDreadEnd>PowerTick && Patron("Undead",14) && WarlockSpell(id))HealWounds(Caster,10);
    }

    void OccultDefense(ref DamageInfo hit){
        if(LostTraining || !Caster.Spawned)return;
        if(xoGhostEnd>PowerTick && PathIs(C.Rogue,13,"Phantom"))hit.SetAmount(hit.Amount*.5f);
        if(PathIs(C.Sorcerer,14,"Shadow") && DimCell)hit.SetAmount(hit.Amount*.75f);
        if(xoDreadEnd<=PowerTick || !Patron("Undead"))return;
        if(PactLevel>=10)hit.SetAmount(hit.Amount*.7f);
        if(xoFrightReady>PowerTick || hit.Instigator is not Pawn p || !OccultEnemy(p) || !InSight(Caster,p,18))return;
        xoFrightReady=PowerTick+360;
        if(p.GetComp<OriginComp>()?.RollSave(Caster.thingIDNumber,Caster.LabelShort,Ability.WIS,
            8+Proficiency+SaveMod(Ability.CHA),"Form of Dread",fear:true)==false){
            p.stances?.stunner.StunFor(120,Caster);
            if(p.stances?.stunner.Stunned==true)SpellBursts.AccentAt(Signature.Stun,p,Caster);
        }
    }

    void TickExpansionOccult(){
        if(xoPulses<=0 || PowerTick<xoHoundNext)return;
        var target=xoQuarry;
        if(!Ready || !PathIs(C.Sorcerer,6,"Shadow") || !OccultEnemy(target) || Caster.WorkTagIsDisabled(WorkTags.Violent)){
            xoPulses=0;
            xoQuarry=null;
            return;
        }
        if(--xoPulses==0)xoQuarry=null;
        xoHoundNext=PowerTick+180;
        var wolf=Spirit("beast");
        bool close=wolf?.Spawned==true && !wolf.Downed && wolf.Map==target.Map && wolf.Position.InHorDistOf(target.Position,6);
        SpellBursts.SubclassHit(SubclassSign.Fangs,target,close?wolf:Caster,close);
        SpellHit(target,"xoHound",new DamageInfo(NecroticDamage,close?10:5,0,-1,Caster));
        if(Sorcerer>=18)HealWounds(Caster,4);
    }

    int OccultCap(string id)=>id switch{
        "xoGhost"=>1,"xoRelic" when PactLevel>=14=>3,"xoFlare"=>SparkCap,_=>2
    };
    int OccultEnd(string id)=>id switch{
        "xoGhost"=>xoGhostEnd,"xoDread"=>xoDreadEnd,
        "xoHound" when xoPulses>0=>xoHoundNext+180*(xoPulses-1),_=>0
    };
    bool OccultKnown(string id)=>id switch{
        "xoGhost"=>PathIs(C.Rogue,13,"Phantom"),"xoFlare"=>PathIs(C.Sorcerer,3,"Spellfire"),
        "xoHound"=>PathIs(C.Sorcerer,6,"Shadow"),"xoDread"=>Patron("Undead"),"xoRelic"=>Patron("Vestige"),_=>false
    };
    string OccultProblem(string id){
        if(!OccultKnown(id) || CastingSpell || !(id=="xoGhost"?ValidMartialUser:SpellReady))return "Caster unavailable";
        if(id is "xoFlare" or "xoHound" or "xoDread" && Caster.WorkTagIsDisabled(WorkTags.Violent))return "Incapable of violence";
        if(OccultEnd(id)>PowerTick || id=="xoHound" && xoPulses>0)return "Power already active";
        if(id=="xoFlare")return xoSparks>0?null:"Store sparks by casting ranked Sorcerer spells.";
        return Charges(id,OccultCap(id))>0?null:"No uses remaining";
    }
    bool OccultTarget(string id,Pawn p){
        if(id=="xoRelic")return Friendly(p) && !p.IsPrisoner && InSight(Caster,p,18) &&
            p.GetComp<OriginComp>() is OriginComp ally && (ally.TempHP<8+PactLevel || PactLevel>=6 && WorstWound(p)!=null);
        return OccultEnemy(p) && PatronTarget(p) && !p.IsPsychologicallyInvisible();
    }

    bool OccultUse(string id,Pawn p=null){
        if(OccultProblem(id)!=null)return false;
        if(id is "xoHound" or "xoFlare" or "xoRelic" && !OccultTarget(id,p))return false;
        if(id!="xoFlare" && !SpendCharge(id,OccultCap(id)))return false;
        switch(id){
            case "xoGhost":
                xoGhostEnd=PowerTick+1200;
                CancelEnemyAim();
                SpellBursts.AccentAt(Signature.Escape,Caster);
                break;
            case "xoDread":
                xoDreadEnd=PowerTick+1800;
                GrantTemp(10+(PactLevel>=6?PactLevel:0),"Form of Dread",xoDreadEnd);
                SpellBursts.SubclassHit(SubclassSign.Dread,Caster,null);
                break;
            case "xoRelic":
                p.GetComp<OriginComp>().GrantTemp(8+PactLevel,"Relic Bearer",PowerTick+1800);
                if(PactLevel>=6)HealWounds(p,PactLevel>=14?20:8);
                if(p!=Caster && PactLevel>=10)GrantTemp(15,"Shared Sanctuary",PowerTick+1800);
                SpellBursts.AccentAt(Signature.Intercede,p,Caster);
                break;
            case "xoHound":
                xoQuarry=p;
                xoPulses=4;
                xoHoundNext=PowerTick+180;
                SpellBursts.AccentAt(Signature.Mark,p,Caster);
                break;
            case "xoFlare":
                int spent=Math.Min(SparkCap,xoSparks);
                xoSparks=0;
                SpellBursts.AccentAt(spent>=5?Signature.Glory:Signature.Flash,p,Caster);
                SpellHit(p,"radiantStrike",new DamageInfo(RadiantDamage,6*spent,.3f,-1,Caster));
                if(Sorcerer>=6)HealWounds(Caster,2*spent);
                if(Sorcerer>=18)GrantTemp(4*spent,"Crown of Spellfire",PowerTick+1800);
                break;
        }
        return true;
    }

    bool OccultRaid(Pawn foe,bool threatened){
        if(threatened && (OccultUse("xoGhost") || OccultUse("xoDread") || OccultUse("xoRelic",Caster)))return true;
        return xoSparks>=2 && OccultUse("xoFlare",foe) || OccultUse("xoHound",foe);
    }

    IEnumerable<CombatAction> ExpansionOccultActions(){
        string Detail(C c,string name){
            var branch=Build.Subclass(c);
            var entries=ClassCatalog.For(c,branch).Where(f=>f.Subclass==branch && f.Rank<=Build.Rank(c));
            return string.Join("\n",entries.SkipWhile(f=>f.Name!=name)
                .Where(f=>f.Name is not ("Death’s Friend" or "Cloak of Dusk")).Select(f=>f.Description));
        }
        if(PathIs(C.Rogue,3,"Scion of the Three") && Build.Rank(C.Rogue)<17)
            yield return new CombatAction{
                Id="xoVow",Name="Threefold Vow",Kind=TrayKind.Martial,CanAuto=false,Icon=FeatureArt.Attack,
                Description=Detail(C.Rogue,"Threefold Vow"),Count=DisplayText.Get(xoVow switch{1=>"Bane",2=>"Myrkul",_=>"Bhaal"}),
                Use=()=>{xoVow=(xoVow+1)%3;Invalidate();}
            };

        CombatAction Power(string id,string name,C c,int icon){
            int cap=OccultCap(id),end=OccultEnd(id);
            int left=id=="xoFlare"?Math.Min(cap,xoSparks):Charges(id,cap);
            return new CombatAction{
                Id=id,Name=name,Kind=c==C.Rogue?TrayKind.Martial:TrayKind.Spells,CanAuto=id=="xoDread",CanReserve=id=="xoDread",
                Policy=TalentPolicy(id),Icon=icon,
                Description=Detail(c,name)+(id=="xoFlare"?"":"\n"+ChargeForecast(id)),
                Count=end>PowerTick?Remaining(end):$"{left}/{cap}",Disabled=OccultProblem(id),
                Use=()=>{
                    if(id is "xoGhost" or "xoDread")OccultUse(id);
                    else Find.Targeter.BeginTargeting(new TargetingParameters{
                        canTargetPawns=true,canTargetSelf=id=="xoRelic",canTargetBuildings=false,
                        validator=t=>OccultTarget(id,t.Thing as Pawn)
                    },t=>OccultUse(id,t.Thing as Pawn));
                }
            };
        }
        if(OccultKnown("xoGhost"))yield return Power("xoGhost","Ghost Walk",C.Rogue,FeatureArt.Haste);
        if(OccultKnown("xoFlare"))yield return Power("xoFlare","Spellfire Flare",C.Sorcerer,FeatureArt.Fireball);
        if(OccultKnown("xoHound"))yield return Power("xoHound","Hound of Ill Omen",C.Sorcerer,FeatureArt.Ray);
        if(OccultKnown("xoDread"))yield return Power("xoDread","Form of Dread",C.Warlock,FeatureArt.Armor);
        if(OccultKnown("xoRelic"))yield return Power("xoRelic","Relic Bearer",C.Warlock,FeatureArt.Recovery);
    }
}
