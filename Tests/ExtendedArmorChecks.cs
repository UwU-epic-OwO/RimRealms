using System;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ExtendedArmorChecks(Action<bool,string> check,Action<string> log){
        check(ExtendedArmor.Enabled,"CE armor hooks installed");
        var type=AccessTools.TypeByName("CombatExtended.ArmorUtilityCE");
        var direct=AccessTools.DeclaredMethod(type,"GetAfterArmorDamage");
        var ambient=AccessTools.DeclaredMethod(type,"GetAmbientPostArmorDamage");
        var p=PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist,Faction.OfPlayer,Caster.Map.Tile);
        GenSpawn.Spawn(p,CellFinder.RandomClosewalkCellNear(Caster.Position,Caster.Map,7),Caster.Map);
        var c=p.GetComp<OriginComp>();
        var torso=p.RaceProps.body.corePart;
        var head=p.RaceProps.body.AllParts.First(b=>b.def==BodyPartDefOf.Head);
        var sharp=StatDefOf.ArmorRating_Sharp;
        var worn=p.apparel;
        DamageInfo Resolve(float ap,BodyPartRecord part,bool spell=true){
            var hit=new DamageInfo(DamageDefOf.Cut,24,ap,-1,Caster,part);
            using var tag=spell?TypedResistance.Spell(p,Caster,hit.Def,"daggers"):null;
            return (DamageInfo)direct.Invoke(null,new object[]{hit,p,part,false,false,false});
        }
        float Heat()=> (float)ambient.Invoke(null,new object[]{36f,0f,StatDefOf.ArmorRating_Heat,p,torso});
        try{
            worn.DestroyAll();
            c.BondClass(PathClass.Wizard,5);
            var naked=Resolve(.15f,torso);
            var nakedHeat=Heat();
            c.armorUntil=PowerTick+900;
            log("Steel "+MageArmor.Rating(sharp)+" / blunt "+MageArmor.Rating(StatDefOf.ArmorRating_Blunt));
            log($"Armored {c.Armored} Kit {ExtendedArmor.Kit(worn.WornApparel,p,torso,sharp,false).Count} shell {ExtendedArmor.Shell.GetStatValue(sharp)} heat {ExtendedArmor.Shell.GetStatValue(StatDefOf.ArmorRating_Heat)}");
            var weak=Resolve(.15f,torso);
            var strong=Resolve(2,torso);
            var bareHead=Resolve(.15f,head);
            float heat=Heat();
            log($"CE Cut 24 · unprotected {naked.Amount} · plate {weak.Amount} {weak.Def} · strong {strong.Amount} · head {bareHead.Amount} · heat {nakedHeat}/{heat}");
            check(weak.Amount<naked.Amount && strong.Amount>weak.Amount && bareHead.Amount==naked.Amount,
                "Tagged physical spells use CE armor, penetration and plate coverage");
            check(Resolve(2*MageArmor.Rating(sharp),torso,false).Amount==strong.Amount,"Unrelated weaponless damage keeps CE rules");
            check((MageArmor.Rating(StatDefOf.ArmorRating_Heat)==0?heat==nakedHeat:heat<=nakedHeat) && !worn.WornApparel.Any(),"Ambient heat recognizes virtual plate on an unclothed pawn");
            var shirt=(Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_BasicShirt"),ThingDefOf.Cloth);
            worn.Wear(shirt);
            c.armorUntil=0;
            var shirtHeat=Heat();
            c.armorUntil=PowerTick+900;
            check(Heat()==shirtHeat && ReferenceEquals(ExtendedArmor.Kit(worn.WornApparel,p,torso,StatDefOf.ArmorRating_Heat,true),worn.WornApparel),
                "Clothing keeps its heat protection when steel has none");
            var hp=shirt.HitPoints;
            var shell=ExtendedArmor.Shell;
            var durability=shell.HitPoints;
            var result=Resolve(.15f,torso);
            log($"Shirt {shirt.HitPoints}/{hp} shell {shell.HitPoints}/{durability} amount {result.Amount}/{weak.Amount} heat {shirtHeat}");
            check(ExtendedArmor.Kit(worn.WornApparel,p,torso,sharp,false).Single()==shell,"Plate takes precedence over a shirt for sharp damage");
            check(worn.WornApparel.Single()==shirt && shirt.HitPoints==hp && shell.HitPoints==durability &&
                result.Amount==weak.Amount && Heat()==(float)Math.Floor(shirtHeat/2) && Heat()==shirtHeat,"No stacking or wear and CE halves heat once after sharp deflection");
            worn.DestroyAll();
            var steel=(Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_PlateArmor"),ThingDefOf.Steel);
            worn.Wear(steel);
            check(ReferenceEquals(ExtendedArmor.Kit(worn.WornApparel,p,torso,sharp,false),worn.WornApparel),
                "Equal steel keeps original armor list");
            c.armorUntil=0;
            check(Heat()==heat && Resolve(.15f,torso).Amount==weak.Amount,
                "CE normal steel and Mage Armor agree");
        }finally{p.Destroy();}
    }
}
