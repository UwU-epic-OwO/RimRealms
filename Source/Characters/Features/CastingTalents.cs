using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    int innateEnd,overEnd,tranceEnd,fleshEnd;
    float arcaneWard,bastion,dragonWard;
    bool invoke,blessing;
    void ExposeTalents(){
        ExposeArcaneFinish();
        ExposeExpansionWizard();
        ExposeExpansionMartial();
        ExposeExpansionDivine();
        ExposeExpansionOccult();
        Scribe_Values.Look(ref tranceEnd,"rrTrance");
        Scribe_Values.Look(ref fleshEnd,"rrFlesh");
        Scribe_Values.Look(ref innateEnd,"rrInnate");
        Scribe_Values.Look(ref overEnd,"rrOver");
        Scribe_Values.Look(ref arcaneWard,"rrArcaneWard");
        Scribe_Values.Look(ref invoke,"rrInvoke");
        Scribe_Values.Look(ref blessing,"rrBlessing");
    }
    bool PathIs(C c,int level,string sub)=>build?.Rank(c)>=level && build.Subclass(c)==sub;
    int CastingDCBonus=>(innateEnd>PowerTick?2:0)+((releasingMeta&Meta.Heightened)!=0?HeightBonus:0);
    int EvocationBonus=>(Evoker?(Wizard>=10?Math.Max(2,SaveMod(Ability.INT)):2):0)
        +(innateEnd>PowerTick?4:0)+(overEnd>PowerTick?12:0);
    int TalentWarmup(string id,int ticks){
        if(ticks<=0 || !Active)return ticks;
        int i=SpellLists.Index(id);
        if(spells?.cast==id && (spells.meta&(int)Meta.Quickened)!=0)ticks=Math.Max(1,ticks/(Sorcerer>=10?3:2));
        if(i>=0 && Wizard>=3 && (SavantSchool==Pages[i].school ||
            Build.Subclass(C.Wizard)=="Divination" && SaveAbility(id)!=null))
            ticks=Math.Max(1,ticks*3/4);
        return ticks;
    }
    // Queries never consume a use. Only a successful release commits the gift.
    const string MasteryCost="Mastery · free";
    string GiftCast(string id,int rank,bool spend)=>GiftCast(id,rank,spend,out _);
    string GiftCast(string id,int rank,bool spend,out int points){
        points=0;
        if(rank<1 || string.IsNullOrEmpty(id) || Ritual(id,rank) || Sustain(id))return null;
        int i=SpellLists.Index(id);
        if(i<0)return null;
        string gift=Active && rank==Pages[i].rank?build?.WizardGift(id,rank):null;
        if(gift=="mastery")return MasteryCost;
        if(rank==1 && Pages[i].rank==1 && Initiated(id)){
            for(int n=build.InitiateIndex(id);n>=0;n=build.InitiateIndex(id,n+1)){
                string pool=Progression.InitiatePool(n);
                if(Charges(pool,1)<1)continue;
                if(spend)SpendCharge(pool,1);
                return "Magic Initiate";
            }
        }
        if(Active && rank==Pages[i].rank){
            if(build?.TouchSource(id) is string feat){
                string pool=Progression.TouchPool(id,feat);
                if(Charges(pool,1)>0){
                    if(spend)SpendCharge(pool,1);
                    return feat;
                }
            }
            if(RitualFeat(id) && Charges("quickRitual",1)>0){
                if(spend)SpendCharge("quickRitual",1);
                return "Quick Ritual";
            }
        }
        if(LineageGift(id,rank,spend) is string inherited)return inherited;
        if(!Active)return null;
        if(WizardSchoolGift(id,rank,spend) is string schoolGift)return schoolGift;
        if(id=="fey" && rank==3 && FeyGift(spend))return "Fey Reinforcements";
        if(PatronFree(id,rank,spend) is string patron)return patron;
        bool From(C c)=>(SpellSources[i]&(1<<(int)c))!=0;
        if(PathIs(C.Wizard,6,"Divination") && id=="hold" && rank==2 && Charges("foreseen",1)>0){
            if(spend)SpendCharge("foreseen",1);
            return "Expert Divination";
        }
        if(gift is "signature" or "signature2"){
            string key=gift;
            if(Charges(key,1)>0){
                if(spend)SpendCharge(key,1);
                return "Signature · free";
            }
        }
        if(blessing && id is "weapon" or "bless" && From(C.Cleric) && rank==Pages[i].rank && Charges("channel",ChannelMax)>0){
            if(spend){SpendCharge("channel",ChannelMax);blessing=false;}
            return "War God's Blessing";
        }
        if(invoke && From(C.Cleric) && rank<=(Build.Rank(C.Cleric)>=20?9:5) && Charges("intervention",1)>0){
            if(spend){SpendCharge("intervention",1);invoke=false;}
            return "Divine Intervention";
        }
        if(rank==Pages[i].rank && id=="guiding" && PathIs(C.Druid,3,"Stars")){
            int uses=Math.Max(1,SaveMod(Ability.WIS));
            if(Charges("starMap",uses)>0){
                if(spend)SpendCharge("starMap",uses);
                return "Star Map";
            }
        }
        if(id=="spirits" && rank==Pages[i].rank && PathIs(C.Bard,6,"College of Spirits") && Charges("spiritGift",1)>0){
            if(spend)SpendCharge("spiritGift",1);
            return "Guiding Whispers";
        }
        if(PathIs(C.Druid,6,"Land") && SpellLists.Always(C.Druid,"Land",build.Rank(C.Druid),id,build) &&
            From(C.Druid) && rank==Pages[i].rank && Charges("landGift",1)>0){
            if(spend)SpendCharge("landGift",1);
            return "Natural Recovery";
        }
        if(PathIs(C.Sorcerer,6,"Aberrant") && SpellLists.Always(C.Sorcerer,"Aberrant",Sorcerer,id,build) && From(C.Sorcerer) &&
            rank==Pages[i].rank && Charges("sorcery",Sorcerer)>=rank && SharedUnavailable(rank)>=Capacity(rank)){
            if(spend)SpendCharge("sorcery",Sorcerer,rank);
            points=rank;
            return rank+" sorcery points";
        }
        return null;
    }
    void WardImpact(ref DamageInfo hit,ref bool absorbed){
        if(!DirectImpact(hit))return;
        WizardReaction(ref hit,ref absorbed);
        if(absorbed)return;
        if(Active && PathIs(C.Wizard,10,"Illusion") && (images==0 || imagesEnd<=PowerTick) && hit.Amount>=15 && !AutoPaused && SpendCharge("double",1)){
            hit.SetAmount(0);
            absorbed=true;
            if(Caster.Spawned)Cue(BattleCue.Block);
            return;
        }
        if(Active && bastion>0)BlockImpact(ref hit,ref absorbed,ref bastion,"Bastion of Law");
        if(!absorbed && Active && dragonWard>0)BlockImpact(ref hit,ref absorbed,ref dragonWard,"Draconic ward");
        if(!absorbed && Active && arcaneWard>0)BlockImpact(ref hit,ref absorbed,ref arcaneWard,"Arcane Ward");
        if(absorbed || !Caster.Spawned || Caster.Faction!=Faction.OfPlayer || !RimDndMod.Included(Caster))return;
        var map=Caster.Map;
        if(!ReactionSources.For(map).HasProjector)return;
        int count=GenRadial.NumCellsInRadius(4);
        for(int i=0;i<count;i++){
            var cell=Caster.Position+GenRadial.RadialPattern[i];
            if(!cell.InBounds(map))continue;
            var p=cell.GetFirstPawn(map);
            if(p==null || p==Caster || p.Faction!=Caster.Faction || p.Downed)continue;
            var ally=p.GetComp<OriginComp>();
            if(ally?.arcaneWard>0 && ally.PathIs(C.Wizard,6,"Abjuration") && ally.Ready && !ally.AutoPaused){
                BlockImpact(ref hit,ref absorbed,ref ally.arcaneWard,"Projected Ward");
                break;
            }
        }
    }
    void TalentRelease(string id,int rank){
        if(!Active || rank<=0 || Ritual(id,rank))return;
        WizardRelease(id,rank);
        int i=SpellLists.Index(id);
        if(i<0)return;
        if(PathIs(C.Wizard,3,"Abjuration") && Pages[i].school=="Abjuration"){
            int ceiling=4*Wizard+2*Math.Max(1,SaveMod(Ability.INT));
            float before=arcaneWard;
            arcaneWard=Math.Min(ceiling,arcaneWard+rank*12);
            if(arcaneWard>before)RaiseProtection(GuardLayer.Ward);
            if(Wizard>=10 && id=="shield")silenceEnd=0;
        }
        if(id=="fey" && PathIs(C.Wizard,6,"Illusion")){
            images=Math.Max(images,2);
            imagesEnd=Math.Max(imagesEnd,PowerTick+1200);
        }
        if(id=="summonDragon" && PathIs(C.Sorcerer,18,"Draconic") && dragonWard<70){
            dragonWard=70;
            RaiseProtection(GuardLayer.Ward);
        }
        if(PathIs(C.Sorcerer,3,"Wild Magic") && Rand.Chance(Sorcerer>=18?.5f:.2f)){
            bool restore=Charges("sorcery",Sorcerer)<Sorcerer && (Sorcerer>=14 || Rand.Bool);
            bool flame=!restore && Rand.Chance(Sorcerer>=14?.15f:.35f);
            if(flame)wildFlame=true;
            else if(restore)RestoreCharge("sorcery",1);
            else {images=Math.Max(images,2);imagesEnd=Math.Max(imagesEnd,PowerTick+720);}
            MoteMaker.ThrowText(Caster.DrawPos,Caster.Map,DisplayText.Get(flame?"Wild Magic · firestorm":restore?"Wild Magic · +1 point":"Wild Magic · doubles"));
            Cue(BattleCue.Kindle);
        }
        WarlockRelease(id,rank);
        OccultRelease(i,id,rank);
        NatureRelease(id,rank);
    }
    int FontRank{
        get{
            if(spells!=null)for(int r=5;r>0;r--)
                if(spells.Used(r)>0 && Charges("sorcery",Sorcerer)>=r+1)return r;
            return 0;
        }
    }
    IEnumerable<CombatAction> TalentActions(){
        CombatAction Talent(string key,string name,int icon,string detail,string pool,int max,Action activate,
            string problem=null,int end=0,bool armed=false,int price=1){
            string Problem()=>!Ready || CastingSpell?"Finish current action":end>PowerTick?"Active · "+Remaining(end):
                problem??(Charges(pool,max)<price?"No uses left":null);
            return new CombatAction{Id=key,Name=name,Icon=icon,Kind=TrayKind.Martial,CanAuto=TalentPolicy(key)!=null,CanReserve=TalentPolicy(key)!=null,Policy=TalentPolicy(key),
                Count=armed?"Ready · cancel":end>PowerTick?Remaining(end):$"{Charges(pool,max)}/{max}",
                Description=detail+"\n"+ChargeForecast(pool),Disabled=Problem(),
                Use=()=>{
                    if(Problem()!=null || price>0 && !SpendCharge(pool,max,price))return;
                    activate();
                    if(key!="bastion")Cue(BattleCue.Focus);
                    else if(ShowMotion){
                        RaiseProtection(GuardLayer.Ward);
                        CombatFeedback.Play(BattleCue.Raise,Caster.DrawPos,Caster.Map,particles:false);
                    }
                }};
        }
        if(PathIs(C.Sorcerer,6,"Clockwork"))
            yield return Talent("bastion","Bastion of Law",FeatureArt.Armor,
                "Spend 2 sorcery points to raise a barrier that absorbs 50 direct damage. Independent of Arcane Ward.",
                "sorcery",Sorcerer,()=>bastion=50,bastion>=50?"Bastion at full strength":null,price:2);
        if(PathIs(C.Sorcerer,14,"Clockwork"))
            yield return Talent("trance","Trance of Order",56,
                "For 30 seconds, treat saving throw rolls below 10 as 10.",
                "trance",1,()=>tranceEnd=PowerTick+1800,end:tranceEnd);
        if(PathIs(C.Sorcerer,18,"Clockwork"))
            yield return Talent("cavalcade","Clockwork Cavalcade",FeatureArt.Recovery,
                "Restore up to 40 injury points to each visible friendly colonist within 5 cells.",
                "cavalcade",1,()=>{foreach(var p in NearbyInjured())HealWounds(p,40);},
                System.Linq.Enumerable.Any(NearbyInjured())?null:"No injured allies in range");
        if(PathIs(C.Sorcerer,14,"Aberrant"))
            yield return Talent("flesh","Revelation in Flesh",FeatureArt.Haste,
                "Spend 1 sorcery point to double movement speed and halve stagger duration for 30 seconds.",
                "sorcery",Sorcerer,()=>{fleshEnd=PowerTick+1800;Invalidate();},end:fleshEnd);
        if(PathIs(C.Sorcerer,18,"Aberrant"))
            yield return Talent("implosion","Warping Implosion",FeatureArt.Ray,
                "Blast visible hostiles within 7 cells for 45 blunt damage. A successful Strength save halves damage.",
                "implosion",1,()=>{
                    foreach(var p in PrayerEnemies(Caster,7)){
                        bool saved=p.GetComp<OriginComp>()?.RollSave(Caster.thingIDNumber,Caster.LabelShort,Ability.STR,
                            8+Proficiency+SaveMod(Ability.CHA),"Warping Implosion")==true;
                        PrayerHit(p,"implosion",DamageDefOf.Blunt,saved?22:45);
                    }
                },PrayerEnemies(Caster,7).Length==0?"No enemies in range":null);
        if(Sorcerer>0)yield return Talent("innate","Innate Sorcery",FeatureArt.Bolt,
            "For 30 seconds, add 2 to spell save DCs and 4 damage to fire bolts and rays.",
            "innate",2,()=>innateEnd=PowerTick+1800,end:innateEnd);
        if(Sorcerer>=2){
            int r=FontRank;
            yield return Talent("font","Font of Magic",FeatureArt.Recovery,
                $"Recover the highest affordable shared slot up to rank 5. Cost is rank + 1 sorcery points."+(r==0?"":$" Restore rank {r} for {r+1}."),
                "sorcery",Sorcerer,()=>{var timers=spells.returns[r];timers.RemoveAt(timers.Count-1);},
                r==0?"No affordable spent slots":null,price:r+1);
        }
        if(Build.Rank(C.Cleric)>=10)yield return Talent("intervention","Divine Intervention",FeatureArt.Recovery,
            $"Your next Cleric spell up to rank {(Build.Rank(C.Cleric)>=20?9:5)} costs no slot. Materials still apply. Press again to cancel.",
            "intervention",1,()=>invoke=!invoke,Charges("intervention",1)==0?"Divine aid spent":null,armed:invoke,price:0);
        if(PathIs(C.Cleric,6,"War"))yield return Talent("blessing","War God's Blessing",FeatureArt.Attack,
            "Spend one Channel Divinity instead of a slot on your next Bless or Spiritual Weapon at base rank. Press again to cancel.",
            "channel",ChannelMax,()=>blessing=!blessing,!blessing && Charges("channel",ChannelMax)==0?"No Channel Divinity":null,armed:blessing,price:0);
        foreach(var action in ArcaneFinishActions())yield return action;
        foreach(var action in ExpansionWizardActions())yield return action;
        foreach(var action in ExpansionMartialActions())yield return action;
        foreach(var action in ExpansionDivineActions())yield return action;
        foreach(var action in ExpansionOccultActions())yield return action;
    }
}
