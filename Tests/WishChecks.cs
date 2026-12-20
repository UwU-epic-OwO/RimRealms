using System;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace RimDND;
public sealed partial class OriginComp
{
    internal void ProbeWishes(Action<bool,string> check){
        var map=Caster.Map;
        var blade=ThingDef.Named("MeleeWeapon_LongSword");
        var metal=ThingDefOf.Steel;
        const QualityCategory master=QualityCategory.Masterwork,legend=QualityCategory.Legendary;
        var stock=map.listerThings.ThingsOfDef(metal).ToDictionary(t=>t,t=>t.stackCount);
        var weapons=map.listerThings.ThingsOfDef(blade).ToArray();
        var original=map.mapPawns.AllPawnsSpawned.ToArray();
        var saved=(wishChoice,wishItem,wishStuff,wishCount,wishQuality,wishPatient,wishProject);
        Pawn[] Owners()=>map.mapPawns.AllPawnsSpawned.Where(p=>p.Faction==Faction.OfAncientsHostile && !original.Contains(p)).ToArray();
        try{
            check(Wishable(blade,true) && Wishable(metal,false) && !Wishable(metal,true) &&
                !Wishable(Caster.def,false) && !Wishable(null,false),"Wish excludes pawns and restricts artifacts to weapons");
            check(!ManifestWish(metal,null,0,master,false) && !ManifestWish(metal,null,metal.stackLimit+1,master,false),
                "Wish rejects invalid quantities");
            check(!ManifestWish(blade,null,1,master,false) && !ManifestWish(blade,ThingDefOf.Cloth,1,master,false) &&
                !ManifestWish(metal,metal,1,master,false),"Wish rejects absent and incompatible materials");
            check(!ManifestWish(blade,metal,1,legend,false) && !ManifestWish(blade,metal,1,master,true) &&
                !ManifestWish(blade,metal,2,legend,true),"Legendary weapons require a single armed owner");
            wishChoice=3;wishItem="RR_TestMissingItemDef";wishStuff=null;wishQuality=master;wishCount=1;
            check(!TrySpecialWish() && Owners().Length==0,"Missing item definition cancels pending wish");
            wishItem=blade.defName;wishStuff=metal.defName;
            check(TrySpecialWish(),"Resolve wish from saved item and material names");
            var sword=map.listerThings.ThingsOfDef(blade).Single(t=>!weapons.Contains(t));
            check(sword.Stuff==metal && sword.TryGetQuality(out var quality) && quality==master,"Wish grants masterwork steel longsword");
            var restore=PreviewSorcerer();
            var oldReady=divineReady;
            divineReady=null;
            try{
                check(RequestWish(3,metal,null,13),"Start Wish from a prepared rank nine spell");
                wishItem="RR_TestMissingItemDef";
                check(!ReleaseSpell() && SlotsLeft(9)==Capacity(9),"Invalid wish refunds rank nine slot");
                check(RequestWish(3,metal,null,13) && ReleaseSpell() && SlotsLeft(9)==Capacity(9)-1,"Valid Wish consumes exactly one slot");
            }finally{restore();divineReady=oldReady;}
            check(
                map.listerThings.ThingsOfDef(metal).Sum(t=>t.stackCount)==stock.Values.Sum()+13,"Wish grants exactly thirteen steel including merged stacks");
            check(ManifestWish(blade,metal,1,legend,true),"Summon legendary artifact with owner");
            var owner=Owners().Single();
            var weapon=owner.equipment?.Primary;
            int distance=owner.Position.DistanceToSquared(Caster.Position);
            check(owner.HostileTo(Caster) && !owner.Downed && owner.GetLord()!=null && distance>=16 && distance<=64,
                "Artifact owner arrives hostile, standing and within the promised radius");
            check(weapon?.def==blade && weapon.Stuff==metal && weapon.TryGetQuality(out var rarity) && rarity==legend &&
                map.listerThings.ThingsOfDef(blade).Count==weapons.Length+1,"Owner wields the one legendary weapon with no loose duplicate");
            check(owner.apparel.WornApparelCount>=2 && owner.equipment.TryDropEquipment(weapon,out var dropped,owner.Position,false) &&
                dropped==weapon && dropped.Spawned && !dropped.Destroyed,"Owner arrives clothed and artifact survives disarming");
        }finally{
            (wishChoice,wishItem,wishStuff,wishCount,wishQuality,wishPatient,wishProject)=saved;
            // No simulation ticks during this probe. Remove the assault before it can issue orders.
            foreach(var pawn in Owners()){
                var lord=pawn.GetLord();
                if(lord!=null)map.lordManager.RemoveLord(lord);
                pawn.Destroy();
            }
            foreach(var t in map.listerThings.ThingsOfDef(blade).ToArray())if(!weapons.Contains(t))t.Destroy();
            foreach(var t in map.listerThings.ThingsOfDef(metal).ToArray()){
                if(stock.TryGetValue(t,out int before))t.stackCount=before;
                else t.Destroy();
            }
        }
    }
}
