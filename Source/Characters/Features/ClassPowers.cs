using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    int surgeUntil, surgeReady, spellReady, armorUntil, spent;
    bool recovered=>spells?.arcaneDue>0;
    Pawn Caster => (Pawn)parent;
    static int PowerTick => Find.TickManager?.TicksGame ?? 0;
    internal bool PlateProtection => Armored || Active && !LostTraining && build.Selected("Eldritch Armor");
    internal bool Armored => armorUntil > PowerTick && RimDndMod.Included(Caster);
    bool PhysicalShield {
        get {
            if(Caster.apparel!=null)
                foreach(var item in Caster.apparel.WornApparel)
                    if(OptionalShields.IsPhysical(item) || ExtendedArmor.UsableShield(item))return true;
            return false;
        }
    }
    bool HasShield
    {
        get
        {
            if(Caster.apparel!=null)
                foreach(var item in Caster.apparel.WornApparel)
                    if(item.GetComp<CompShield>()!=null || OptionalShields.IsBubble(item)) return true;
            return false;
        }
    }
    bool Ready => !LostTraining && (CanAdvance || FormSuppliesCasting || HostileAdventurer) && Active && Caster.Spawned && !Caster.Dead && !Caster.Downed &&
        !Caster.InMentalState && Caster.Awake() && !Caster.IsPrisoner;
    static string Remaining(int tick) => ((tick - PowerTick + 59) / 60) + "s";
    public string PowerSummary=>string.Join(" · ",PowerLines(false));
    // Keep the end ticks separate for Health. The sheet and inspect text
    // use the same entries inline, without parsing localized durations.
    internal sealed class EffectLines(bool health) : List<string>
    {
        readonly Dictionary<int,int> deadlines=health?new():null;
        internal void Timed(string label,int end,string separator=" "){
            if(!health){Add(label+separator+Remaining(end));return;}
            deadlines[Count]=end;
            Add(label);
        }
        internal string Timer(int index)=>deadlines!=null && deadlines.TryGetValue(index,out var end)
            ?"RR_TempSeconds".Translate(Math.Max(0,(end-PowerTick+59)/60)).ToString():null;
    }

    internal EffectLines PowerLines(bool activeOnly,bool health=false)
    {
        var parts = new EffectLines(health);
        foreach(var (label,end) in BoonSummary())parts.Timed(label,end);
        if(!FocusFree)parts.Add(FocusStatus);
        if(TempHP>0){
            if(!health || temporary.rage)parts.Add(TempSummary);
            else parts.Timed("RR_HealthTemp".Translate(temporary.points.ToString("0.#"),
                temporary.maximum.ToString("0.#"),DisplayText.Get(temporary.source)),temporary.end);
        }
        AlliedSummary(parts);
        if(bastion>0)parts.Add($"Bastion of Law {bastion:0.#}");
        if(dragonWard>0)parts.Add($"Draconic ward {dragonWard:0.#}");
        if(arcaneWard>0)parts.Add($"Arcane Ward {arcaneWard:0.#}");
        if(!activeOnly){
            if(build?.HasFeat("Lucky")==true)parts.Add($"Lucky {Charges("lucky",3)}/3");
            if(PathIs(PathClass.Wizard,3,"Divination"))parts.Add($"Portent {Charges("portent",Wizard>=14?3:2)}");
            if(GraveSummary is string status && status.Length>0)parts.Add(status);
            if (Fighter >= 2)
                parts.Add(surgeUntil > PowerTick ? "Surge active " + Remaining(surgeUntil) :
                    surgeReady > PowerTick ? "Surge in " + Remaining(surgeReady) : $"Surge {Charges("surge",SurgeMax)}/{SurgeMax}");
            if (MaxSlots > 0)
            {
                parts.Add(SlotSummary);
                if (CastingSpell) parts.Add("Casting " + CastName + " " + Remaining(spells.release));
                if (Wizard >= 2) parts.Add(recovered ? "Recovery used" : "Recovery ready");
            }
        }else{
            void Timed(string title,int end){
                if(end>PowerTick)parts.Timed(title,end);
            }
            Timed("Slow",slowEnd);
            Timed("Bane",baneEnd);
            Timed("Bestow Curse",curseEnd);
            Timed("Geas",geasEnd);
            Timed("Blinded",blindEnd);
            Timed("Deafened",deafUntil);
            Timed("Revelation in Flesh",fleshEnd);
            Timed("Mantle of Inspiration",inspiringMoveUntil);
            if(Singing)Timed("Bladesong",songUntil);
            if(steedEnd>PowerTick && !DragonRiding.Available)Timed("Faithful Steed",steedEnd);
            if(surgeUntil>PowerTick)parts.Timed("Action Surge",surgeUntil);
            if(utilityEffects!=null)foreach(var pair in utilityEffects){
                int i=DivineIndex(pair.Key);
                if(i>=0 && pair.Value>PowerTick)parts.Timed(Pages[i].name,pair.Value);
            }
        }
        if (Hasted) parts.Timed("Haste",spells.grantedHasteUntil);
        if (Shielded) parts.Timed($"Shield {spells.shield:0.#}",spells.shieldUntil);
        if (Armored) parts.Timed("Mage Armor",armorUntil," · ");
        if(activeOnly && PlateProtection){
            if(!Armored)parts.Add("Eldritch Armor");
            if(!health){
                parts.Add(MageArmor.Ratings);
                parts.Add("On covered body parts, stronger apparel takes precedence.");
            }
        }
        if(guidanceUntil>PowerTick)parts.Timed("Guidance",guidanceUntil);
        if(freeStepEnd>PowerTick)parts.Timed("Free Misty Step",freeStepEnd);
        if(hexEnd>PowerTick && mindLink!=null)parts.Timed("Awakened Mind · "+mindLink.LabelShort,hexEnd);
        if(PoisonWard)parts.Timed("Protection from Poison",poisonWardEnd);
        if(Silenced)parts.Timed("Silence",silenceEnd);
        if(imagesEnd>PowerTick)parts.Timed($"Mirror Image ×{images}",imagesEnd);
        if(spiritsLeft>0)parts.Timed("Spirit Guardians",PowerTick+spiritsLeft);
        if(bladesLeft>0)parts.Timed("Blade Barrier",PowerTick+bladesLeft);
        if(weaponLeft>0)parts.Timed("Spiritual Weapon",PowerTick+weaponLeft);
        if (blessEnd>PowerTick) parts.Timed("Bless +3",blessEnd);
        if (deathEnd>PowerTick) parts.Timed("Death Ward",deathEnd);
        if (holyEnd>PowerTick) parts.Timed("Holy Aura",holyEnd);
        if (regenerationTicks>0) parts.Timed("Regenerate",PowerTick+regenerationTicks);
        if (inspiredUntil > PowerTick) parts.Timed($"Inspired +{inspiration}%",inspiredUntil," for ");
        if (heroUntil?.Count > 0)
            foreach (var c in HeroClasses)
                if (Running(c)) parts.Timed(HeroName(c),heroUntil[c]);
        return parts;
    }

    public void ExposePowers()
    {
        Scribe_Values.Look(ref surgeUntil, "rimDndSurgeUntil");
        Scribe_Values.Look(ref surgeReady, "rimDndSurgeReady");
        Scribe_Values.Look(ref spellReady, "rimDndSpellReady");
        Scribe_Values.Look(ref armorUntil,"rrPlateUntil");
        if(Scribe.mode==LoadSaveMode.LoadingVars && armorUntil==0){
            // Exhausted legacy barriers retained their expiry timestamp and omitted the empty pool.
            float legacy=0;
            Scribe_Values.Look(ref legacy,"rimDndBarrier");
            if(legacy>0)Scribe_Values.Look(ref armorUntil,"rimDndArmorUntil");
        }
        Scribe_Values.Look(ref spent, "rimDndSpent");
        Scribe_Deep.Look(ref spells, "rimDndSpells");
        if (Scribe.mode == LoadSaveMode.LoadingVars)
        {
            spells ??= new SpellState();
            int refillAt=0,restReady=0,sleep=0;
            bool oldRecovery=false;
            Scribe_Values.Look(ref refillAt,"rimDndRefillAt");
            Scribe_Values.Look(ref restReady,"rimDndSpellRestReady");
            Scribe_Values.Look(ref sleep,"rimDndSleepTicks");
            Scribe_Values.Look(ref oldRecovery,"rimDndRecovered");
            MigrateCharges(Math.Max(restReady,sleep>=10000?1:refillAt),oldRecovery);
        }
    }

    // Only old builds wrote rimDndSpent. Retain the debt, ward and legacy cooldown once.
    void MigrateCharges(int legacyDue=0,bool oldRecovery=false)
    {
        for (int rank=1; rank<=2 && spent>0; rank++)
        {
            int debit = Math.Min(spent, Math.Max(0, Capacity(rank) - spells.Used(rank)));
            for(int j=0;j<debit;j++)spells.Spend(rank,0);
            spent -= debit;
        }
        spent = 0;
        // Older saves tracked a single deadline. Honor that deadline for existing debts only.
        int due=Math.Max(1,legacyDue);
        for(int rank=1;rank<=9;rank++){
            var times=spells.returns[rank];
            if(times==null)continue;
            for(int j=0;j<times.Count;j++)if(times[j]==0)times[j]=due;
        }
        if(oldRecovery)spells.arcaneDue=due;
        if (spellReady > 0)
        {
            spells.boltReady = Math.Max(spells.boltReady,spellReady);
            spells.rayReady = Math.Max(spells.rayReady,spellReady);
            spellReady = 0;
        }
    }

    public void CheckRest()
    {
        ExpireStatEffect(ref fleshEnd);
        ExpireStatEffect(ref surgeUntil);
        int now=PowerTick;
        bool slotsDue=spells!=null && HasDueSlot(now);
        if(!slotsDue && !HasDueCharge(now))return;
        bool eligible=RecoveryBlock==null;
        if(slotsDue)ReturnSlots(now,eligible);
        ReturnCharges(now,eligible);
    }

    internal bool Surging => surgeUntil > PowerTick && Fighter >= 2 && Active && !LostTraining;

    public float PowerFactor(string stat)=>PowerFactor(stat,null);
    internal float PowerFactor(string stat,StatNotes notes)
    {
        float factor=1f;
        // Haste and Surge form a single effect even while both are active.
        if(Surging || Hasted){
            factor=stat switch{
                "AimingDelayFactor" or "RangedCooldownFactor" or "MeleeCooldownFactor"=>.5f,
                "WorkSpeedGlobal" or "MoveSpeed"=>2f,_=>1f
            };
            notes?.Multiply(Hasted?"Haste":"Action Surge",factor);
        }
        if(Wizard>=3){
            float wizard=WizardFactor(stat);
            notes?.Multiply(Singing?"Bladesong":"Transmuter's Stone",wizard);
            factor*=wizard;
        }
        if(fleshEnd>PowerTick){
            float value=stat switch{"MoveSpeed"=>2f,"StaggerDurationFactor"=>.5f,_=>1f};
            notes?.Multiply("Revelation in Flesh",value);
            factor*=value;
        }
        if(steedEnd>PowerTick && !DragonRiding.Available){
            float value=stat switch{"MoveSpeed"=>1.35f,"CarryingCapacity"=>1.5f,_=>1f};
            notes?.Multiply("Faithful Steed",value);
            factor*=value;
        }
        return factor;
    }

    public void Absorb(ref DamageInfo dinfo, out bool absorbed)
    {
        absorbed = false;
        if (!Active || dinfo.Amount <= 0) return;
        if (Shielded && DirectImpact(dinfo))
            BlockImpact(ref dinfo, ref absorbed, ref spells.shield,"Shield");
    }

    static float ReduceImpact(ref DamageInfo hit,ref bool absorbed,float limit){
        float block=Math.Min(limit,hit.Amount);
        absorbed=block>=hit.Amount;
        hit.SetAmount(hit.Amount-block);
        return block;
    }
    void BlockImpact(ref DamageInfo hit,ref bool absorbed,ref float remaining,string label="Ward")
    {
        float block=ReduceImpact(ref hit,ref absorbed,remaining);
        remaining-=block;
        if (block<=0 || !ShowMotion)return;
        bool broken=remaining<=0;
        ImpactProtection(label=="Shield"?GuardLayer.Shield:GuardLayer.Ward,broken,hit.Instigator);
        MartialLabel(broken?$"{label} broken · −{block:0.#}":$"Blocked {block:0.#}",priority:broken);
    }

}

// Snapshot damage at launch. Let Bullet handle interception, impact, ignition and combat logs.
public sealed class ArcaneBolt : Bullet
{
    internal string SpellId = "bolt";
    internal int CastDamage;
    internal bool Secondary;
    internal bool HideTrail;
    protected override void TickInterval(int delta)
    {
        var from=ExactPosition;
        base.TickInterval(delta);
        if(Spawned && !HideTrail && (GenTicks.TicksGame%2==0 || delta>1))
            CombatFeedback.Trail(from,ExactPosition,Map,SpellId=="ray");
    }
    protected override void Impact(Thing hitThing,bool blockedByShield=false)
    {
        var pos=ExactPosition;
        var map=Map;
        if(hitThing is Pawn p && Launcher is Pawn source && p.Faction!=null && p.Faction==source.Faction &&
            source.GetComp<OriginComp>()?.SculptsFire==true)blockedByShield=true;
        using (TypedResistance.Spell(hitThing,Launcher,def.projectile.damageDef,SpellId))
            base.Impact(hitThing,blockedByShield);
        if(!blockedByShield && map!=null)
            SpellIgnition.IgniteArea(SpellId,new[]{pos.ToIntVec3()},map,Launcher);
        if(!Secondary && !blockedByShield)CombatFeedback.Play(BattleCue.Impact,pos,map);
    }
    public override int DamageAmount => CastDamage > 0 ? SpellBalance.Damage(SpellId,CastDamage) : base.DamageAmount;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref SpellId,"rdSpellId","bolt");
        Scribe_Values.Look(ref Secondary,"rdSecondary");
        Scribe_Values.Look(ref HideTrail,"rdHideTrail");
        Scribe_Values.Look(ref CastDamage, "rimDndCastDamage");
    }
}
