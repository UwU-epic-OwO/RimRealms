using System.Linq;
using RimWorld;
using Verse;
using UnityEngine;

namespace RimDND;

// Issue only to the new contract roster, before spawning. Leave ordinary
// visitors, raids, pawn ideoligions and CE's weapon/ammunition pairing alone.
internal static class ContractKit
{
    internal static void Issue(Pawn p,CompanyKind company,PathClass role,bool captain){
        p.GetComp<OriginComp>()?.CloseFirstFit();
        bool guns=company==CompanyKind.Gunners, tide=company==CompanyKind.Tide;
        bool ranged=role==PathClass.Ranger;
        Color dye=guns?new Color(.24f,.41f,.53f):tide?new Color(.48f,.22f,.12f):new Color(.32f,.29f,.41f);
        ThingWithComps Make(string name,ThingDef stuff,bool fine=false){
            var def=ThingDef.Named(name);
            var t=(ThingWithComps)ThingMaker.MakeThing(def,def.MadeFromStuff?stuff:null);
            t.TryGetComp<CompQuality>()?.SetQuality(fine?QualityCategory.Good:QualityCategory.Normal,ArtGenerationContext.Outsider);
            if(t is Apparel && stuff==ThingDefOf.Cloth)t.TryGetComp<CompColorable>()?.SetColor(dye);
            return t;
        }
        void Wear(string name,ThingDef stuff=null){
            var a=(Apparel)Make("Apparel_"+name,stuff??ThingDefOf.Cloth);
            if(ApparelUtility.HasPartsToWear(p,a.def))p.apparel.Wear(a,false);
            else a.Destroy();
        }
        foreach(var a in p.apparel.WornApparel.ToList())a.Destroy();
        if(tide)Wear("TribalA");
        else{
            Wear("Pants");
            Wear(guns?"CollarShirt":"BasicShirt");
        }
        if(guns){
            if(role==PathClass.Fighter)Wear("FlakVest");
            Wear("Jacket");
            Wear("SimpleHelmet",ThingDefOf.Steel);
        }else{
            if(captain || !tide)Wear(captain?"Duster":"Jacket");
            if(captain || role==PathClass.Fighter)Wear("SimpleHelmet",ThingDefOf.Steel);
        }
        if(ExtendedCombat.Enabled)return;
        string id=guns?(role==PathClass.Artificer?"Gun_HeavySMG":"Gun_BoltActionRifle"):
            ranged?"Bow_Short":tide?(captain?"MeleeWeapon_Gladius":"MeleeWeapon_Ikwa"):
            role==PathClass.Fighter?"MeleeWeapon_Spear":"MeleeWeapon_Knife";
        var weapon=Make(id,ranged?ThingDefOf.WoodLog:ThingDefOf.Steel,captain);
        if(p.equipment.Primary!=null)p.equipment.DestroyEquipment(p.equipment.Primary);
        p.equipment.AddEquipment(weapon);
    }
}
