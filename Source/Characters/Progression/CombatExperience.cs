using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    const int CreditWindow=2500;
    // Only allocate on an opponent who actually exchanges blows with a classed colonist.
    Dictionary<int,int> contacts;
    bool paidDefeat,blessingPaid;
    int lastStriker, lastStrikeTick;
    int combatToday,creditTick=-1000;
    // Combat effects (rage, reactions) still trigger against summons. XP
    // requires a live opponent that can still yield its first defeat reward.
    static bool CreditTarget(Pawn foe)=>foe.Spawned && !foe.Dead && !foe.Downed &&
        foe is not SummonedPawn && foe.Faction!=Faction.OfPlayer && !foe.IsPrisoner &&
        foe.GetComp<OriginComp>()?.paidDefeat!=true;
    string lastReward;
    internal string XpSummary =>
        (Capped?"Maximum level\n":
         $"Work today   {Today} / {Experience.WorkCap(Build.Level)} XP   ·   +{Experience.WorkRate(Build.Level)} per work check\n"+
         "Work XP and its daily limit rise with total character level.\n")+
        $"Combat today   {(xpDay==GenTicks.TicksGame/60000?combatToday:0)} XP   ·   No daily limit\n"+
        $"+{Experience.Combat} per combat check. Defeat XP is shared by recent opponents.\n"+
        $"Character XP   {(long)Experience.Total(Build.Level)+Build.XP:N0} / 355,000"+
        (lastReward==null?"":"\nLast defeat   "+lastReward);

    void ExposeDefeat()
    {
        Scribe_Values.Look(ref lastStriker,"rdStriker");
        Scribe_Values.Look(ref lastStrikeTick,"rdStrikeTime");
        Scribe_Values.Look(ref blessingPaid,"rrBlessingPaid");
        Scribe_Values.Look(ref paidDefeat,"rimDndDefeated");
        if(Scribe.mode!=LoadSaveMode.Saving || contacts?.Count>0)
            Scribe_Collections.Look(ref contacts,"rimDndContacts",LookMode.Value,LookMode.Value);
    }
    void Remember(OriginComp participant)
    {
        if(!CreditTarget(Caster) ||
            participant==null || !participant.Active || participant.Capped || !participant.CanAdvance) return;
        (contacts??=new())[participant.Caster.thingIDNumber]=GenTicks.TicksGame;
    }
    void Contact(Pawn attacker)
    {
        if(attacker==null || !attacker.HostileTo(Caster))return;
        if(!Caster.Downed && !Caster.Dead)blessingPaid=false;
        var other=attacker.GetComp<OriginComp>();
        if(other?.Active==true && other.CanAdvance && CreditTarget(Caster)){
            lastStriker=attacker.thingIDNumber;lastStrikeTick=PowerTick;
        }
        if(other?.CompanionOwner is OriginComp ranger && ranger.Caster.Map==Caster.Map){Remember(ranger);ranger.MarkCombat(Caster);}
        Remember(other);
        other?.Remember(this);
        if(Active)MarkCombat(attacker);
        if(other?.Active==true)other.MarkCombat(Caster);
    }
    public override void Notify_Downed()
    {
        if(orcEndurance && !AutoPaused && !HasForm && HasHeritage("Orc") && Charges("orcEndurance",1)>0)
            orcPending=true;
        if(Active && standEnabled && !AutoPaused && !LostTraining && Build.HasFeat("Boon of Recovery") && Charges("lastStand",1)>0)standPending=true;
        if(Raging && BarbarianRank>=11 && relentlessOn && !AutoPaused && !LostTraining)relentlessPending=true;
        ClearForms();
        if(build?.Level>0){CancelCast();EndConcentration();EndRage();}
        PayDefeat(Caster.MapHeld);
    }
    public override void Notify_Killed(Map map,DamageInfo? dinfo){boons?.RemoveAll(b=>b?.id=="contingency");SoulDied(map);HandlerLost();ClearForms();PayDefeat(map);}
    void PayDefeat(Map map)
    {
        if(Caster is SummonedPawn)return;
        if(!blessingPaid && map!=null && !Caster.IsPrisoner && Caster.Faction!=Faction.OfPlayer){
            blessingPaid=true;
            foreach(var pawn in map.mapPawns.FreeColonistsSpawned)
                if(pawn.GetComp<OriginComp>() is OriginComp w && w.Active && w.Patron("Fiend") && !w.LostTraining &&
                    Caster.HostileTo(pawn) && (pawn.Position.InHorDistOf(Caster.PositionHeld,12) ||
                    pawn.thingIDNumber==lastStriker && GenTicks.TicksGame-lastStrikeTick<=60))
                    w.GrantTemp(w.PactLevel+Math.Max(1,w.SaveMod(Ability.CHA)),"Dark One's Blessing",PowerTick+1800);
        }
        if(paidDefeat || (contacts==null && lastStriker==0) || map==null || !Creature.CanReward)return;
        int tick=GenTicks.TicksGame;
        if(lastStriker!=0 && tick-lastStrikeTick<=60){
            foreach(var pawn in map.mapPawns.FreeColonistsSpawned)
                if(pawn.thingIDNumber==lastStriker){pawn.GetComp<OriginComp>()?.EnemyDefeated(Caster);break;}
        }
        lastStriker=0;
        if(contacts==null)return;
        var party=new List<OriginComp>();
        foreach(var pawn in map.mapPawns.FreeColonists)
            if(contacts.TryGetValue(pawn.thingIDNumber,out int last) && tick-last<=CreditWindow &&
                pawn.GetComp<OriginComp>() is OriginComp hero && hero.Active && hero.CanAdvance && !hero.Capped)
                party.Add(hero);
        contacts=null;
        if(party.Count==0)return;
        paidDefeat=true;
        int level=Active?build.Level:0;
        float power=Creature.CombatPower;
        int pool=Experience.Defeat(power,level);
        string info=Caster.kindDef.label+"   ·   CR "+Experience.Rating(power,level)+"   ·   "+pool+" XP / "+party.Count;
        for(int i=0;i<party.Count;i++)
        {
            int share=pool/party.Count+(i<pool%party.Count?1:0);
            party[i].Award(tick,share,true);
            party[i].lastReward=info+"   (+"+share+")";
        }
    }
}
