using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

internal static class GuildArmorChecks
{
    internal static void Run(Map home,Pawn actor,Action<bool,string> check){
        var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
            tile:home.Tile,forceGenerateNewPawn:true,mustBeCapableOfViolence:true,fixedBiologicalAge:27));
        GenSpawn.Spawn(p,CellFinder.RandomClosewalkCellNear(home.Center,home,12),home);
        p.apparel.DestroyAll();
        var shirt=(Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_BasicShirt"),ThingDefOf.Cloth);
        var coat=(Apparel)ThingMaker.MakeThing(ThingDefOf.Apparel_Parka,ThingDefOf.Cloth);
        p.apparel.Wear(shirt,true);
        p.apparel.Wear(coat,true);
        var under=shirt.TryGetComp<GuildEnchantment>();
        var outer=coat.TryGetComp<GuildEnchantment>();
        var torso=p.RaceProps.body.corePart;
        var brain=p.health.hediffSet.GetBrain();
        under.level=2;
        outer.level=3;
        outer.effect="Adamantine";
        check(Math.Abs(GuildArmor.WoundFactor(p,torso,DamageDefOf.Cut)-.85f)<.001f &&
            GuildArmor.WoundFactor(p,brain,DamageDefOf.Cut)==1f,"Strongest worn enhancement by coverage");
        check(GuildArmor.Find(p,"Adamantine",torso)==outer && GuildArmor.Find(p,"Adamantine",brain)==null,
            "Adamantine uses location when the attack specifies a part");
        outer.effect="FeatherFall";
        check(Math.Abs(GuildArmor.WoundFactor(p,torso,DamageDefOf.Crush)-.2125f)<.001f,
            "Feather Fall and strongest armor affect crushing injury");
        var crush=new DamageInfo(DamageDefOf.Crush,8f);
        crush.SetIgnoreArmor(true);
        crush.SetHitPart(torso);
        crush.SetAllowDamagePropagation(false);
        float injury=p.TakeDamage(crush).totalDamageDealt;
        check(injury>0 && injury<4,"A real crushing wound is softened after armor ("+injury+")");
        p.GetComp<OriginComp>().GuildWardChecks(actor,under,outer,check);
        outer.effect="SelfRepair";
        int old=coat.HitPoints-=3;
        p.mindState.lastCombatantTick=GuildLedger.Now-1200;
        GuildArmor.Pulse(p,true);
        check(coat.HitPoints==old+1,"Worn self-repair");
        var model=(Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_Duster"),ThingDefOf.Cloth);
        GenSpawn.Spawn(model,p.Position,home);
        var beauty=StatDef.Named("PawnBeauty");
        float beforeBeauty=p.GetStatValue(beauty,true,-1);
        outer.effect="Glamoured";
        check(p.GetStatValue(beauty,true,-1)==beforeBeauty+1,"Glamoured grants beauty without a model");
        outer.glamourModel=model;
        check(ApparelGraphicRecordGetter.TryGetGraphicApparel(model,p.story.bodyType,false,out var expected) &&
            ApparelGraphicRecordGetter.TryGetGraphicApparel(coat,p.story.bodyType,false,out var actual) &&
            actual.sourceApparel==coat && actual.graphic==expected.graphic,"Glamour borrows only the graphic");
        model.Destroy();
        GuildArmor.CheckModels(p);
        check(outer.glamourModel==null,"Lost glamour model restores appearance");
        outer.effect="CastOff";
        p.apparel.Lock(coat);
        check(!GuildArmor.Shed(coat) && coat.Wearer==p,"Locked apparel stays on");
        p.apparel.Unlock(coat);
        if(p.equipment.Primary!=null)p.equipment.DestroyEquipment(p.equipment.Primary);
        var mace=(ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("MeleeWeapon_Mace"),ThingDefOf.Steel);
        p.equipment.AddEquipment(mace);
        var brand=mace.TryGetComp<GuildEnchantment>();
        brand.effect="FrostBrand";
        FireUtility.TryAttachFire(p,.5f,null);
        GuildArmor.Pulse(p,false);
        check(!p.IsBurning() && brand.readyAt==GuildLedger.Now+2500 && coat.Wearer==p,
            "Frost Brand extinguishes before Cast-Off");
        FireUtility.TryAttachFire(p,.5f,null);
        GuildArmor.Pulse(p,false);
        check(!p.IsBurning() && coat.Spawned && coat.Wearer==null,"Cast-Off sheds armor during Frost Brand cooldown");
    }
}

public sealed partial class OriginComp
{
    internal void GuildWardChecks(Pawn source,GuildEnchantment under,GuildEnchantment outer,Action<bool,string> check){
        under.effect=outer.effect="Resistance";
        check(Protection().Factor(DamageFamily.Fire)==.5f,"Duplicate fire resistance halves only once");
        under.effect="ResistanceLightning";
        outer.effect="ResistanceCold";
        check(Protection().Factor(DamageFamily.Lightning)==.5f && Protection().Factor(DamageFamily.Cold)==.5f,
            "Distinct elemental resistance families");
        under.effect="Freedom";
        ApplyControl(Condition.Restrained,200,source);
        check(!Controlled(Condition.Restrained),"Freedom blocks restraint");
        outer.effect="DeathWard";
        var wound=HediffMaker.MakeHediff(HediffDefOf.Cut,Caster,Caster.health.hediffSet.GetBrain());
        wound.Severity=100f;
        check(GuardFatal(wound,new DamageWorker.DamageResult()) && outer.readyAt==GuildLedger.Now+60000 &&
            !GuardFatal(wound,new DamageWorker.DamageResult()),"Death Ward stops one fatal injury and recharges in one day");
    }
}
