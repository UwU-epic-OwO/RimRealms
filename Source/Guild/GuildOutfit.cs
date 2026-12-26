using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

internal static class GuildOutfit
{
    // Keep CE's generated weapons and ammunition. Only replace generic tribal attire.
    // Optional armor must be ordinary, adult, wearable medieval military gear.
    static List<ThingDef> armor;
    static IEnumerable<ThingDef> Armor=>armor??=DefDatabase<ThingDef>.AllDefsListForReading.Where(d=>
        d.IsApparel && d.thingClass==typeof(Apparel) && d.techLevel==TechLevel.Medieval &&
        d.defName!="Apparel_PlateArmor" && !d.apparel.slaveApparel && !d.apparel.mechanitorApparel &&
        d.apparel.layers?.Count>0 && !string.IsNullOrEmpty(d.apparel.wornGraphicPath) &&
        (d.apparel.tags?.Contains("MedievalMilitary")==true || d.tradeTags?.Contains("Armor")==true)).ToList();

    internal static void Dress(Pawn pawn,PathClass path){
        var leather=ThingDef.Named("Leather_Plain");
        pawn.apparel.DestroyAll();
        Wear(ThingDef.Named("Apparel_Pants"),ThingDefOf.Cloth);
        Wear(ThingDef.Named("Apparel_BasicShirt"),ThingDefOf.Cloth);
        switch(path){
            case PathClass.Paladin:
            case PathClass.Fighter:
                if(!TryArmor(false))Wear(ThingDef.Named("Apparel_PlateArmor"),ThingDefOf.Steel);
                if(!TryArmor(true))Wear(ThingDef.Named("Apparel_SimpleHelmet"),ThingDefOf.Steel);
                break;
            case PathClass.Cleric:
                Wear(ThingDef.Named("Apparel_FlakVest"),null);
                Wear(ThingDef.Named("Apparel_Robe"),ThingDefOf.Cloth);
                break;
            case PathClass.Wizard:
                Wear(ThingDef.Named("Apparel_Robe"),ThingDefOf.Cloth);
                break;
            case PathClass.Ranger:
                Wear(ThingDef.Named("Apparel_CowboyHat"),leather);
                Wear(ThingDef.Named("Apparel_Duster"),leather);
                break;
            default:
                Wear(ThingDef.Named("Apparel_Jacket"),leather);
                break;
        }

        bool TryArmor(bool helmet){
            if(!Rand.Chance(.65f))return false;
            var options=Armor.Where(d=>helmet?d.apparel.layers.Contains(ApparelLayerDefOf.Overhead):
                d.apparel.CoversBodyPartGroup(BodyPartGroupDefOf.Torso) &&
                (d.apparel.layers.Contains(ApparelLayerDefOf.Middle) || d.apparel.layers.Contains(ApparelLayerDefOf.Shell)));
            foreach(var def in options.OrderBy(_=>Rand.Value))
                if(Wear(def,ThingDefOf.Steel))return true;
            return false;
        }

        bool Wear(ThingDef def,ThingDef stuff){
            if(!def.apparel.PawnCanWear(pawn) || !ApparelUtility.HasPartsToWear(pawn,def) ||
                pawn.apparel.WornApparel.Any(a=>!ApparelUtility.CanWearTogether(a.def,def,pawn.RaceProps.body)))return false;
            if(!def.MadeFromStuff)stuff=null;
            else if(stuff?.stuffProps?.CanMake(def)!=true){
                if(leather.stuffProps.CanMake(def))stuff=leather;
                else if(ThingDefOf.Cloth.stuffProps.CanMake(def))stuff=ThingDefOf.Cloth;
                else return false;
            }
            pawn.apparel.Wear((Apparel)ThingMaker.MakeThing(def,stuff));
            return true;
        }
    }
}
