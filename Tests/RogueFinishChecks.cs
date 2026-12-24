using System;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeWeaponOwnership(Action<bool,string> check){
        var pawns=new System.Collections.Generic.List<Pawn>();
        var items=new System.Collections.Generic.List<ThingWithComps>();
        Pawn Create(){
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                tile:Caster.Map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,
                mustBeCapableOfViolence:true,fixedBiologicalAge:25));
            GenSpawn.Spawn(p,CellFinder.RandomClosewalkCellNear(Caster.Position,Caster.Map,10),Caster.Map);
            if(p.equipment?.Primary!=null)p.equipment.Remove(p.equipment.Primary);
            pawns.Add(p);
            return p;
        }
        void Train(Pawn p,string sub,int rank){
            var c=p.GetComp<OriginComp>();
            c.build=new Progression{XP=355000};
            for(int i=1;i<=rank;i++)
                if(!c.build.Take(C.Rogue,i==1?"Athletics":"","",i==3?sub:""))
                    throw new Exception($"Weapon ownership {sub} {i}");
            c.Invalidate();
        }
        ThingWithComps Make(string id){
            var def=DefDatabase<ThingDef>.GetNamed(id);
            var item=(ThingWithComps)ThingMaker.MakeThing(def,def.MadeFromStuff?ThingDefOf.Steel:null);
            items.Add(item);
            return item;
        }
        void SpeedBoost(CompBladelinkWeapon persona){
            persona.TraitsListForReading.Clear();
            persona.TraitsListForReading.Add(DefDatabase<WeaponTraitDef>.GetNamed("SpeedBoost"));
        }
        try{
            var owner=Create();
            var other=Create();
            var below=Create();
            var assassin=Create();
            var thief=Create();
            Train(below,"Thief",12);
            Train(assassin,"Assassin",13);
            Train(thief,"Thief",13);
            var u=thief.GetComp<OriginComp>();

            var gun=Make("Gun_AssaultRifle");
            var code=gun.GetComp<CompBiocodable>();
            check(code!=null,"Biocoded test weapon has CompBiocodable");
            code.CodeFor(owner);
            var equip=HarmonyLib.AccessTools.Method(typeof(EquipmentUtility),nameof(EquipmentUtility.CanEquip),new[]
                {typeof(Thing),typeof(Pawn),typeof(string).MakeByRefType(),typeof(bool)});
            var patches=HarmonyLib.Harmony.GetPatchInfo(equip);
            check(patches?.Postfixes.Any(p=>p.owner=="rimrealms.usemagicdeviceweapons")==true,
                "Weapon ownership Harmony hooks are installed");
            check(u.UseMagicDeviceOwnership,"Rank 13 Thief has the passive weapon ownership rule");
            check(EquipmentUtility.CanEquip(gun,owner),"A weapon's coded owner can still equip it");
            check(!EquipmentUtility.CanEquip(gun,other),"A non-Thief cannot equip another owner's biocoded weapon");
            check(!EquipmentUtility.CanEquip(gun,below),"A Thief below rank 13 cannot bypass a biocode");
            check(!EquipmentUtility.CanEquip(gun,assassin),"An Assassin cannot bypass a biocode");
            check(EquipmentUtility.CanEquip(gun,thief,out var reason,false) && reason==null,"An eligible Thief can bypass a biocode");
            int daily=u.Charges(DeviceCharge,1);
            thief.equipment.AddEquipment(gun);
            check(thief.equipment.Primary==gun && gun.GetComp<CompEquippable>()?.PrimaryVerb!=null,
                "Eligible Thief equips an assault rifle biocoded to somebody else");
            check(code.Biocoded && code.CodedPawn==owner && u.Charges(DeviceCharge,1)==daily,
                "Biocode bypass preserves the owner, biocoding and daily power");
            check(thief.equipment.TryDropEquipment(gun,out var droppedGun,thief.Position,false) &&
                code.Biocoded && code.CodedPawn==owner && !EquipmentUtility.CanEquip(gun,other),
                "Dropping from the Thief leaves the biocode intact");

            var persona=Make("MeleeWeapon_MonoSwordBladelink");
            var bond=persona.GetComp<CompBladelinkWeapon>();
            check(bond!=null && bond.CodedPawn==null,"Persona test weapon starts unbound");
            SpeedBoost(bond);
            owner.equipment.AddEquipment(persona);
            check(bond.CodedPawn==owner && bond.Biocoded && owner.equipment.bondedWeapon==persona &&
                owner.health.hediffSet.HasHediff(HediffDef.Named("SpeedBoost")),
                "Ordinary wielder still bonds and receives equipped persona traits");
            check(!EquipmentUtility.CanEquip(persona,other) && EquipmentUtility.CanEquip(persona,thief),
                "Only an eligible Thief may borrow a bonded persona weapon");
            check(owner.equipment.TryDropEquipment(persona,out var droppedPersona,owner.Position,false) &&
                bond.CodedPawn==owner && bond.Biocoded && owner.equipment.bondedWeapon==persona &&
                !owner.health.hediffSet.HasHediff(HediffDef.Named("SpeedBoost")),
                "Ordinary owner still drops the weapon, keeps the bond and loses equipped traits");
            bond.UnCode();
            check(bond.CodedPawn==null && owner.equipment.bondedWeapon==null,
                "Test cleanup clears the first drop's bond");
            var borrowed=Make("MeleeWeapon_PlasmaSwordBladelink");
            var borrowedBond=borrowed.GetComp<CompBladelinkWeapon>();
            SpeedBoost(borrowedBond);
            borrowedBond.CodeFor(owner);
            check(!EquipmentUtility.CanEquip(borrowed,other) && EquipmentUtility.CanEquip(borrowed,thief),
                "A bonded persona weapon in another pawn's bond slot is available only to the Thief");
            thief.equipment.AddEquipment(borrowed);
            check(thief.equipment.Primary==borrowed,"Thief actually has the borrowed persona weapon equipped");
            check(borrowedBond.CodedPawn==owner && borrowedBond.Biocoded,
                "Thief keeps the borrowed persona weapon coded to its owner");
            check(owner.equipment.bondedWeapon==borrowed,
                "Borrowed persona weapon stays in the original owner's bonded slot");
            check(thief.equipment.bondedWeapon==null,"Borrowing a persona weapon does not fill the Thief's bonded slot");
            check(thief.health.hediffSet.HasHediff(HediffDef.Named("SpeedBoost")),
                "Borrowed persona weapon still grants its equipped trait effects");
            check(thief.equipment.TryDropEquipment(borrowed,out var droppedBorrowed,thief.Position,false) &&
                borrowedBond.CodedPawn==owner && borrowedBond.Biocoded && owner.equipment.bondedWeapon==borrowed &&
                thief.equipment.bondedWeapon==null && !thief.health.hediffSet.HasHediff(HediffDef.Named("SpeedBoost")),
                "Borrowed bond survives a real drop and the Thief loses equipped traits");

            var free=Make("MeleeWeapon_ZeusHammerBladelink");
            var freeBond=free.GetComp<CompBladelinkWeapon>();
            SpeedBoost(freeBond);
            thief.equipment.AddEquipment(free);
            check(thief.equipment.Primary==free && freeBond.CodedPawn==null && !freeBond.Biocoded &&
                thief.equipment.bondedWeapon==null && thief.health.hediffSet.HasHediff(HediffDef.Named("SpeedBoost")),
                "Thief uses an unbound persona weapon and its equipped traits without bonding");
            check(thief.equipment.TryDropEquipment(free,out var droppedFree,thief.Position,false) &&
                freeBond.CodedPawn==null && !freeBond.Biocoded && thief.equipment.bondedWeapon==null &&
                !thief.health.hediffSet.HasHediff(HediffDef.Named("SpeedBoost")),
                "Unbound persona weapon remains unbound after the Thief drops it");
            free.DeSpawn();
            other.equipment.AddEquipment(free);
            check(freeBond.CodedPawn==other && other.equipment.bondedWeapon==free,
                "A different wielder still bonds normally to that same persona weapon");
            check(other.equipment.TryDropEquipment(free,out var droppedOther,other.Position,false) &&
                freeBond.CodedPawn==other && other.equipment.bondedWeapon==free &&
                !other.health.hediffSet.HasHediff(HediffDef.Named("SpeedBoost")),
                "Ordinary wielder receives vanilla drop behavior on that same weapon");

            check(below.equipment.Primary==null,"Rank 12 Thief has no weapon before the persona test");
            var low=Make("MeleeWeapon_PlasmaSwordBladelink");
            var lowBond=low.GetComp<CompBladelinkWeapon>();
            SpeedBoost(lowBond);
            check(lowBond.CodedPawn==null && !lowBond.Biocoded,"Second unbound persona starts unbound");
            below.equipment.AddEquipment(low);
            check(below.equipment.Primary==low && lowBond.CodedPawn==below && below.equipment.bondedWeapon==low,
                "Thief below rank 13 still bonds to a persona weapon normally");
            check(below.equipment.TryDropEquipment(low,out var droppedLow,below.Position,false) &&
                lowBond.CodedPawn==below && below.equipment.bondedWeapon==low,
                "Thief below rank 13 receives vanilla drop behavior");

            var own=Make("MeleeWeapon_PlasmaSwordBladelink");
            var ownBond=own.GetComp<CompBladelinkWeapon>();
            SpeedBoost(ownBond);
            ownBond.CodeFor(thief);
            check(EquipmentUtility.AlreadyBondedToWeapon(borrowed,thief) && !EquipmentUtility.CanEquip(borrowed,thief),
                "UMD does not bypass the one-bonded-persona-weapon limit");
            ownBond.UnCode();
            check(thief.equipment.bondedWeapon==null,"Test cleanup restores the Thief to no bonded weapon");
        }finally{
            foreach(var p in pawns)if(p.Spawned)p.Destroy();
            foreach(var item in items)if(!item.Destroyed)item.Destroy();
        }
    }

    internal void ProbeRogueFinish(Action<bool,string> check){
        var state=(build,heroReady,heroUntil,usedCharges,feralOpening,thiefHiddenUntil,soulBlinkDue,
            spareLance,thiefConceal,lastRageContact,creditTick,recentCombat,pausedAutomation,retreat);
        Pawn animal=null;
        void Train(C path,string sub,int rank){
            build=new Progression{XP=355000};
            for(int i=1;i<=rank;i++)
                if(!build.Take(path,i==1?"Athletics":"","",i==3?sub:""))
                    throw new Exception($"RogueFinish {sub} {i}");
            Invalidate();
        }
        try{
            heroReady=heroUntil=null;
            usedCharges=null;
            feralOpening=thiefHiddenUntil=soulBlinkDue=0;
            spareLance=thiefConceal=true;
            pausedAutomation=false;
            Train(C.Rogue,"Thief",6);
            check(build.Multiplier(C.Rogue)==4,"Reliable Talent absent below 7");
            Train(C.Rogue,"Thief",7);
            check(build.Multiplier(C.Rogue)==6 && Math.Abs(build.Factor("CarryingCapacity")-1.30)<.001 &&
                Math.Abs(build.Factor("MedicalTendQuality")-1)<.001,"Reliable Talent improves expertise and skips untrained stats");
            Train(C.Rogue,"Thief",9);
            check(TryHero(C.Rogue) && ThiefHidden && HiddenFromSearch,"Cunning Action hides a Thief");
            RogueFinishActions().Single(a=>a.Id=="supremeSneak").Use();
            check(!ThiefHidden && Running(C.Rogue),"Can end concealment while keeping movement");
            check(!UseMagicDevice(),"Use Magic Device requires rank 13");
            Train(C.Rogue,"Thief",13);
            var device=RogueFinishActions().Single(a=>a.Id==DeviceCharge);
            device.Use();
            check(!UseMagicDevice() && Charges(DeviceCharge,1)==1,"Disabled device preserves the daily use");
            device.Use();
            check(UseMagicDevice() && !UseMagicDevice() && Charges(DeviceCharge,1)==0,"Only one free device use per day");
            RestoreCharge(DeviceCharge);
            var target=Caster.Map.mapPawns.FreeColonistsSpawned.FirstOrDefault(p=>p!=Caster && p.GetStatValue(StatDefOf.PsychicSensitivity)>0);
            if(target!=null){
                var item=(Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_PsychicShockLance"));
                try{
                    Caster.apparel.Wear(item,false);
                    var charge=item.GetComp<CompApparelReloadable>();
                    var verb=charge.AllVerbs.OfType<Verse.AI.Verb_CastTargetEffectLances>().Single();
                    verb.caster=Caster;
                    HarmonyLib.AccessTools.Field(typeof(Verb),"currentTarget").SetValue(verb,new LocalTargetInfo(target));
                    PsychicLanceSaves.probeItem=item;
                    var shot=HarmonyLib.AccessTools.Method(typeof(Verse.AI.Verb_CastTargetEffect),"TryCastShot");
                    int n=charge.RemainingCharges;
                    check((bool)shot.Invoke(verb,null) && charge.RemainingCharges==n && Charges(DeviceCharge,1)==0,
                        "Worn lance spends Thief daily power on first resisted shot");
                    check((bool)shot.Invoke(verb,null) && charge.RemainingCharges==n-1,"Second shot spends an item charge");
                }finally{
                    PsychicLanceSaves.probeItem=null;
                    if(!item.Destroyed)item.Destroy();
                }
            }
            Train(C.Rogue,"Thief",17);
            lastRageContact=-1;
            MarkCombat();
            check(!heroReady.ContainsKey(C.Rogue) && Running(C.Rogue),"Entering combat clears only Cunning Action recovery");
            heroReady[C.Rogue]=PowerTick+15000;
            MarkCombat();
            check(heroReady.ContainsKey(C.Rogue),"Repeated hits cannot refresh Cunning Action");
            Train(C.Rogue,"Soulknife",8);
            check(!RogueFinishActions().Any(),"No early Soul Blades");
            Train(C.Rogue,"Soulknife",9);
            check(RogueFinishActions().Any(a=>a.Id=="soulBlink") && !SoulBlink(Caster.Position) &&
                !SoulBlink(IntVec3.Invalid) && soulBlinkDue==0,"Soul Blades rejects invalid landings without recovery");
            Train(C.Barbarian,"Wild Heart",7);
            lastRageContact=-1;
            MarkCombat();
            check(feralOpening==PowerTick+360 && InstinctFactor("MeleeHitChance")==1.25,"Feral Instinct opening accuracy");
            animal=PawnGenerator.GeneratePawn(PawnKindDef.Named("Muffalo"),null,Caster.Map.Tile);
            GenSpawn.Spawn(animal,Caster.Position,Caster.Map);
            check(AnimalListener(animal) && !AnimalListener(Caster) && AnimalReport(animal).Contains(animal.LabelShortCap.ToString()),"Animal Speaker inspects nearby animals");
        }finally{
            if(animal?.Spawned==true)animal.Destroy();
            (build,heroReady,heroUntil,usedCharges,feralOpening,thiefHiddenUntil,soulBlinkDue,
             spareLance,thiefConceal,lastRageContact,creditTick,recentCombat,pausedAutomation,retreat)=state;
            Invalidate();
        }
    }
}
