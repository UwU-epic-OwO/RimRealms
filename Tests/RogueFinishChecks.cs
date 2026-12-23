using System;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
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
