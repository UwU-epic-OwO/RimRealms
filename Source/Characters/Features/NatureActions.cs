using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    int beguileUntil,majestyUntil,commandReady,battleMagicUntil,cuttingUntil;
    Dictionary<string,int> natureReady;
    int inspiringMoveUntil;
    void ExposeNature(){
        Scribe_Values.Look(ref sanctuaryCenter,"rrSanctuaryCenter");
        Scribe_Values.Look(ref sanctuaryMap,"rrSanctuaryMap",-1);
        Scribe_Values.Look(ref beguileUntil,"rrBeguile");
        Scribe_Values.Look(ref majestyUntil,"rrMajesty");
        Scribe_Values.Look(ref commandReady,"rrCommandReady");
        Scribe_Values.Look(ref battleMagicUntil,"rrBattleMagic");
        Scribe_Values.Look(ref cuttingUntil,"rrCutting");
        Scribe_Collections.Look(ref natureReady,"rrNatureReady",LookMode.Value,LookMode.Value);
        Scribe_Values.Look(ref inspiringMoveUntil,"rrInspiringMove");
    }
    bool BardFeature(string sub,int rank)=>Build.Rank(C.Bard)>=rank && Build.Subclass(C.Bard)==sub;
    void NatureRelease(string id,int rank){
        if(build==null || !Caster.Spawned)return;
        if(valorFollow && BardFeature("Valor",14))battleMagicUntil=PowerTick+360;
        if(glamourFollow && BardFeature("Glamour",3) && id is "hold" or "mirror")beguileUntil=PowerTick+360;
    }
    int ShapeLeft=>Charges("shape",HeroCapacity(C.Druid));
    int SongLeft=>Charges("inspire",HeroCapacity(C.Bard));
    bool SpendShape()=>SpendCharge("shape",HeroCapacity(C.Druid));
    bool SpendSong()=>SpendCharge("inspire",HeroCapacity(C.Bard));
    int RecoverNatureRank(int max){
        if(spells!=null)
            for(int n=max;n>0;n--)if(spells.Used(n)>0 && Capacity(n)>0)return n;
        return 0;
    }
    bool NatureKnown(string id)=>id switch{
        "cutting"=>BardFeature("Lore",3),
        "beguile" or "mantle"=>BardFeature("Glamour",3),
        "commandFoe"=>BardFeature("Glamour",6),
        "creation"=>Build.Rank(C.Bard)>=20,
        "wildCompanion"=>Build.Rank(C.Druid)>=2,
        "restoreShape" or "restoreNature"=>Build.Rank(C.Druid)>=5,
        "natureSanctuary"=>PathIs(C.Druid,14,"Land"),
        "landAid"=>PathIs(C.Druid,3,"Land"),
        "naturalRecovery"=>PathIs(C.Druid,6,"Land"),
        _=>false
    };
    string NatureProblem(string id){
        if(!Ready || !NatureKnown(id) || Caster.stances?.stunner?.Stunned==true || Raging)return "Unavailable.";
        if(Silenced && id is "beguile" or "mantle" or "commandFoe" or "creation" or "cutting")return "Silenced.";
        if(CastingSpell && id!="cutting")return "Already casting.";
        if(id=="cutting"){
            if(reactionUntil>PowerTick)return "Recovering "+Remaining(reactionUntil);
            if(cuttingUntil>PowerTick)return "Armed.";
            return SongLeft==0?"No Inspiration left.":null;
        }
        if(id is "beguile" or "commandFoe"){
            if(Caster.WorkTagIsDisabled(WorkTags.Violent))return "Incapable of violence.";
            if(id=="beguile")return beguileUntil>PowerTick?null:"Cast Hold Person or Mirror Image first.";
            if(majestyUntil<=PowerTick && Charges("majesty",1)==0)return "No uses left.";
            return commandReady>PowerTick?"Ready in "+Remaining(commandReady):null;
        }
        if(natureReady!=null && natureReady.TryGetValue(id,out int until) && until>PowerTick)return "Ready in "+Remaining(until);
        if(id=="creation")return Charges(id,1)==0?"No uses left.":!NearbyInjured().Any()?"No injured allies nearby.":null;
        if(id=="mantle")return SongLeft==0?"No Inspiration left.":null;
        if(id=="naturalRecovery")return Charges(id,1)==0?"No uses left.":RecoverNatureRank(RecoveryLimit)==0?"No eligible spent slot.":null;
        if(id=="restoreShape")return ShapeLeft!=0?"Use all Wild Shape charges first.":SlotsLeft(1)==0?"Requires a rank 1 slot.":null;
        if(ShapeLeft==0)return "No Wild Shape uses left.";
        if(id=="wildCompanion" && HasFamiliar)return "A familiar is already bound.";
        if(id=="restoreNature" && (Charges(id,1)==0 || RecoverNatureRank(1)==0))return "Requires a spent rank 1 slot and an unused conversion.";
        if(id=="landAid" && !NearbyInjured().Any())return "No injured allies nearby.";
        return null;
    }
    int RecoveryLimit=>Math.Min(5,(Build.Rank(C.Druid)+1)/2);
    IEnumerable<Pawn> NearbyInjured()=>Caster.Map.mapPawns.FreeColonistsSpawned.Where(p=>HeroTarget(C.Cleric,p));
    void InspireMovement(Pawn ally){
        if(ally.GetComp<OriginComp>() is not OriginComp c || !c.Active)return;
        c.inspiringMoveUntil=PowerTick+360;
        if(BardFeature("Glamour",3))
            c.GrantTemp(2*BardDie,"Mantle of Inspiration",PowerTick+360);
        c.Invalidate();
    }
    bool DazeTarget(Pawn p)=>MartialEnemy(p,12) && p.RaceProps.Humanlike && !p.stances.stunner.Stunned &&
        p.GetComp<OriginComp>()?.CanInfluence(false)==true;
    bool DazeFoe(string id,Pawn p){
        if(NatureProblem(id)!=null || !DazeTarget(p))return false;
        if(id=="beguile")beguileUntil=0;
        else{
            if(majestyUntil<=PowerTick){
                if(!SpendCharge("majesty",1))return false;
                majestyUntil=PowerTick+1200;
            }
            commandReady=PowerTick+360;
        }
        p.GetComp<OriginComp>().AffectMind(Caster,false,120,8+Proficiency+SaveMod(Ability.CHA),
            id=="beguile"?"Beguiling Magic":"Mantle of Majesty");
        Cue(BattleCue.Grace);
        return true;
    }
    void BardFollowUp(){
        if(!Caster.Drafted || !Ready || CastingSpell || Caster.jobs.jobQueue.Count>0 ||
            !(glamourFollow && beguileUntil>PowerTick || valorFollow && battleMagicUntil>PowerTick))return;
        var foe=EngagedTarget();
        if(foe==null || !foe.HostileTo(Caster))return;
        if(glamourFollow && beguileUntil>PowerTick && foe.GetComp<OriginComp>()?.Controlled(Condition.Charmed)!=true)DazeFoe("beguile",foe);
        if(valorFollow && battleMagicUntil>PowerTick && !ArmedPrecision)ExtraSwing("battleMagic",foe);
    }
    void NatureUse(string id){
        if(NatureProblem(id)!=null)return;
        switch(id){
            case "natureSanctuary":AimSanctuary();return;
            case "cutting":cuttingUntil=PowerTick+180;return;
            case "beguile":case "commandFoe":
                Find.Targeter.BeginTargeting(new TargetingParameters{
                    canTargetBuildings=false,canTargetPawns=true,validator=t=>DazeTarget(t.Thing as Pawn)
                },t=>DazeFoe(id,t.Thing as Pawn));
                return;
            case "mantle":
                if(!SpendSong())return;
                foreach(var p in Caster.Map.mapPawns.FreeColonistsSpawned)
                    if(p.Position.InHorDistOf(Caster.Position,5) && GenSight.LineOfSight(Caster.Position,p.Position,Caster.Map,true))InspireMovement(p);
                break;
            case "wildCompanion":
                if(!SummonFamiliar())return;
                SpendShape();
                break;
            case "restoreShape":
                PaySlot(1);
                RestoreCharge("shape",1);
                break;
            case "restoreNature":case "naturalRecovery":
                int rank=RecoverNatureRank(id=="restoreNature"?1:RecoveryLimit);
                if(rank==0 || !SpendCharge(id,1))return;
                if(id=="restoreNature")SpendShape();
                var timers=spells.returns[rank];
                timers.RemoveAt(timers.Count-1);
                break;
            case "landAid":case "creation":
                if(id=="creation"?!SpendCharge(id,1):!SpendShape())return;
                foreach(var ally in NearbyInjured().ToArray()){
                    HealWounds(ally,id=="creation"?40:4+Build.Rank(C.Druid)/2);
                }
                break;
            default:return;
        }
        (natureReady??=new())[id]=PowerTick+360;
        Cue(BattleCue.Grace);
    }
    CombatAction NatureCommand(string id,string name,string detail,string pool,int icon){
        int max=pool=="shape"?HeroCapacity(C.Druid):pool=="inspire"?HeroCapacity(C.Bard):1;
        return new CombatAction{
            Id=id,Name=name,Description=detail+(pool==null?"":"\n"+ChargeForecast(pool)),Icon=icon,
            Kind=id=="cutting"?TrayKind.Reactions:TrayKind.Martial,
            Count=id=="beguile"?(beguileUntil>PowerTick?Remaining(beguileUntil):"—"):
                id=="commandFoe" && majestyUntil>PowerTick?Remaining(majestyUntil):
                id=="cutting" && cuttingUntil>PowerTick?Remaining(cuttingUntil):
                pool==null?$"R1 · {SlotsLeft(1)}":$"{Charges(pool,max)}/{max}",
            CanAuto=TalentPolicy(id)!=null,CanReserve=TalentPolicy(id)!=null,
            Policy=TalentPolicy(id),
            Disabled=NatureProblem(id),Use=()=>NatureUse(id)
        };
    }
    IEnumerable<CombatAction> NatureActions(){
        int druid=Build.Rank(C.Druid);
        if(druid>=2)yield return NatureCommand("wildCompanion","Wild Companion","Spend 1 Wild Shape to summon a spirit cat. Gain 10% Sight within 5 cells.","shape",FeatureArt.Book);
        if(druid>=5){
            yield return NatureCommand("restoreShape","Wild Resurgence · Shape","When out of Wild Shape, spend 1 rank 1 slot to restore one use.",null,FeatureArt.Recovery);
            yield return NatureCommand("restoreNature","Wild Resurgence · Slot","Spend 1 Wild Shape to restore a spent rank 1 slot. Once per 24h.","restoreNature",FeatureArt.Slot);
        }
        if(Build.Subclass(C.Druid)=="Land"){
            yield return NatureCommand("landAid","Land’s Aid",$"Spend 1 Wild Shape to heal each visible friendly colonist within 5 cells for up to {4+druid/2} injury points.","shape",28);
            if(druid>=14)yield return NatureCommand("natureSanctuary","Nature's Sanctuary","Spend 1 Wild Shape to shelter a visible area within 12 cells for 30s. Allies within 4 cells of its center take half piercing damage and share Nature's Ward biome resistance. Autocast centers on you.","shape",FeatureArt.Armor);
            if(druid>=6)yield return NatureCommand("naturalRecovery","Natural Recovery",$"Recover the highest spent slot up to rank {RecoveryLimit}.","naturalRecovery",FeatureArt.Recovery);
        }
        if(Build.Rank(C.Bard)>=20)yield return NatureCommand("creation","Words of Creation","Heal each visible friendly colonist within 5 cells for up to 40 injury points.","creation",28);
        if(BardFeature("Lore",3))yield return NatureCommand("cutting","Cutting Words","Arm for 3s. Spend 1 Bardic Inspiration to reduce a direct hostile hit against you or a visible ally within 12 cells by up to 12. Uses your reaction for 6s.","inspire",FeatureArt.Armor);
        if(BardFeature("Glamour",3)){
            yield return NatureCommand("mantle","Mantle of Inspiration",$"Spend 1 Bardic Inspiration. Classed friendly colonists in sight within 5 cells gain {2*BardDie} temporary HP and move 40% faster for 6s.","inspire",FeatureArt.Haste);
            if(BardFeature("Glamour",6))yield return NatureCommand("commandFoe","Mantle of Majesty","For 20s, issue a command every 6s. Charm one visible hostile humanlike within 12 cells for 2s. Wisdom negates.","majesty",FeatureArt.Book);
        }
    }

    void ProtectWithWords(ref DamageInfo hit,ref bool absorbed){
        if(!Caster.IsFreeColonist || !DirectImpact(hit) || hit.Instigator is not Pawn foe || !foe.HostileTo(Caster))return;
        float before=hit.Amount;
        if(Active && !LostTraining)CuttingWords(this,ref hit,ref absorbed);
        if(absorbed || hit.Amount<before)return;
        foreach(var bard in ReactionSources.For(Caster.Map).Words){
            var ally=bard.Caster;
            if(ally==Caster || ally.Map!=Caster.Map || !ally.IsFreeColonist ||
                !bard.Active || bard.LostTraining || !bard.BardFeature("Lore",3) || !InSight(ally,Caster,12))continue;
            bard.CuttingWords(this,ref hit,ref absorbed);
            if(absorbed || hit.Amount<before)return;
        }
    }
    void CuttingWords(OriginComp protectedPawn,ref DamageInfo hit,ref bool absorbed){
        if(!Ready || Raging || Silenced || Caster.stances?.stunner?.Stunned==true || !BardFeature("Lore",3) || reactionUntil>PowerTick || !DirectImpact(hit) ||
            hit.Instigator is not Pawn p || !MartialEnemy(p,12))return;
        if(cuttingUntil<=PowerTick && (hit.Amount<8 || !Auto("cutting",hit.Amount>=20?1:hit.Amount>=12?2:3,SongLeft==1)))return;
        if(!SpendSong())return;
        reactionUntil=PowerTick+360;
        cuttingUntil=0;
        // This use of Inspiration reduces one attack. It creates no ward pool.
        ReduceImpact(ref hit,ref absorbed,12);
        SpellBursts.AccentAt(Signature.Words,protectedPawn.Caster,Caster);
        protectedPawn.MartialLabel("Cutting Words");
    }
}
