using System;
using System.Collections.Generic;
using System.Linq;
using Verse;
using RimWorld;

namespace RimDND;

[Flags]
internal enum Meta { None=0, Quickened=1, Heightened=2, Twinned=4 }

public sealed partial class OriginComp
{
    // One-shot requests belong to the next manual cast. Standing orders apply to both casting paths.
    Dictionary<string,int> nextMeta,alwaysMeta;
    static readonly Meta[] MetaPriority={Meta.Twinned,Meta.Heightened,Meta.Quickened};
    internal static string MetaId(string id)=>id.StartsWith("ray",StringComparison.Ordinal)?"ray":id;
    internal int SorceryLeft=>Charges("sorcery",Sorcerer);
    internal int SorceryCapacity=>Sorcerer;
    internal int MetaLimit=>Sorcerer>=7?2:1;
    internal int MetaPrice=>Sorcerer>=20 && innateEnd>PowerTick?0:2;
    internal int HeightBonus=>Sorcerer>=17?4:2;
    internal Meta OptionsFor(string id){
        if(Sorcerer<2 || id==null)return Meta.None;
        id=MetaId(id);
        int i=SpellLists.Index(id);
        if(i<0 || id is "shield" or "teleport" or "circle" || Ritual(id,Pages[i].rank))return Meta.None;
        Meta options=Meta.Quickened;
        if(SaveAbility(id)!=null)options|=Meta.Heightened;
        if(StrikeSpell(id) && StrikeSingle(id) || id is "hold" or "enfeeble" or "blight" or "sacred" or "guiding" or "inflict")options|=Meta.Twinned;
        if(Sorcerer<10){
            if(Build.Selected("Quickened + Heightened"))options&=~Meta.Twinned;
            if(Build.Selected("Quickened + Twinned"))options&=~Meta.Heightened;
            if(Build.Selected("Heightened + Twinned"))options&=~Meta.Quickened;
        }
        return options;
    }
    internal Meta Requested(string id,bool once){
        var rules=once?nextMeta:alwaysMeta;
        return rules!=null && rules.TryGetValue(MetaId(id),out int value)?(Meta)value:Meta.None;
    }
    internal void SetMeta(string id,Meta option,int mode){
        id=MetaId(id);
        if(!MetaPriority.Contains(option) || (OptionsFor(id)&option)==0 || mode<0 || mode>2)return;
        var one=Requested(id,true)&~option;
        var all=Requested(id,false)&~option;
        if(mode>0 && CountMeta(one|all)>=MetaLimit){
            // Replace a one-shot request before displacing a standing order.
            var drop=MetaPriority.Last(m=>((one!=0?one:all)&m)!=0);
            one&=~drop;
            all&=~drop;
        }
        if(mode==1)one|=option;
        if(mode==2)all|=option;
        (nextMeta??=new())[id]=(int)one;
        (alwaysMeta??=new())[id]=(int)all;
    }
    static int CountMeta(Meta m)=>((int)m&1)+(((int)m>>1)&1)+(((int)m>>2)&1);
    void ExposeMetamagic(){
        Scribe_Collections.Look(ref nextMeta,"rrNextMeta",LookMode.Value,LookMode.Value);
        Scribe_Collections.Look(ref alwaysMeta,"rrAlwaysMeta",LookMode.Value,LookMode.Value);
    }
    bool TwinValid(string id,Pawn first,Pawn p)=>p!=null && p!=first && p!=Caster && p.Spawned &&
        !p.Dead && !p.Downed && p.Map==Caster.Map && p.HostileTo(Caster) && !p.IsPrisoner &&
        p.GetComp<OriginComp>()!=null && (id!="hold" || !p.stances.stunner.Stunned) && DivineTarget(id,p,false);
    Pawn SplitHold(Pawn primary)=>primary!=null && School("Enchanter",6) && primary.HostileTo(Caster)
        ?PrayerEnemies(primary,4).FirstOrDefault(p=>VisibleSecondary(p) && TwinValid("hold",primary,p)):null;
    void PlanMeta(string id,int rank,Pawn primary=null,bool automatic=false){
        var s=Ledger;
        s.meta=0;s.metaPrice=0;s.twin=null;
        if(Sorcerer<2 || Ritual(id,rank))return;
        Meta plan=Requested(id,false);
        if(!automatic)plan|=Requested(id,true);
        plan&=OptionsFor(id);
        if(plan==0)return;
        int points=SorceryLeft;
        GiftCast(id,rank,false,out int reserved);
        points-=reserved;
        s.metaPrice=MetaPrice;
        foreach(var option in MetaPriority){
            if((plan&option)==0 || points<s.metaPrice || CountMeta((Meta)s.meta)>=MetaLimit)continue;
            if(option==Meta.Twinned){
                // A nearby second target is already covered by Split Enchantment.
                if(primary==null || id=="hold" && SplitHold(primary)!=null)continue;
                s.twin=Caster.Map.mapPawns.AllPawnsSpawned.Where(p=>TwinValid(id,primary,p))
                    .OrderBy(p=>p.Position.DistanceToSquared(primary.Position)).ThenBy(p=>p.thingIDNumber).FirstOrDefault();
                if(s.twin==null)continue;
            }
            s.meta|=(int)option;
            points-=s.metaPrice;
        }
    }

    // CancelCast clears the warmup before the spell resolves. Keep its modifiers scoped to this release.
    Meta releasingMeta;
    Pawn releasingTwin;
    bool ReleaseSpell(){
        var s=spells;
        if(s?.cast==null)return false;
        string id=s.cast;
        bool raid=s.adventurerCast;
        bool manual=!s.automatic && !raid;
        releasingMeta=(Meta)s.meta;
        if((releasingMeta&Meta.Twinned)!=0){
            if(TwinValid(id,s.target,s.twin))releasingTwin=s.twin;
            else releasingMeta&=~Meta.Twinned;
        }
        int price=s.metaPrice;
        try{
            int reserved=0;
            if(Sorcerer>0 && releasingMeta!=0)GiftCast(id,s.rank,false,out reserved);
            if(price*CountMeta(releasingMeta)+reserved>SorceryLeft){CancelCast();return false;}
            if(!ResolveSpell())return false;
            // Real spell costs and warmups still apply. The hostile-only pause follows
            // the world activity setting, independently of player automation policies.
            if(raid && id=="misty")lastRaidEscape=PowerTick;
            if(raid && id is not ("magicalSilence" or "rebuke"))
                s.nextRaidCast=PowerTick+RaidCastDelay(Blast(id) || id is "meteorSwarm" or "fireStorm" or "sun" or "strike");
            if(releasingMeta!=0){
                if(price>0)SpendCharge("sorcery",Sorcerer,price*CountMeta(releasingMeta));
                if(manual && nextMeta!=null)nextMeta[id]=(int)(Requested(id,true)&~releasingMeta);
                if(Caster.Spawned)MartialLabel(releasingMeta.ToString());
            }
            return true;
        }finally{releasingMeta=0;releasingTwin=null;}
    }
}
