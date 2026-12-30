using System;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void CheckPsi(Action<bool,string> check,Action<string> log){
        void Take(C path,string sub,int levels){
            build??=new Progression();
            build.XP=355000;
            for(int i=1;i<=levels;i++)
                if(!Advance(path,build.NeedsTraining(path)?build.AvailableTrainings(path)[0]:"",
                    path==C.Fighter && i==1?Progression.Styles[0]:"",i==3?sub:"",null))
                    throw new Exception("Failed "+path+" "+i);
        }
        void Arm(string id){
            var action=Actions().Single(x=>x.Id==id);
            check(action.Disabled==null,id+" available "+action.Disabled);
            action.Use();
        }
        var pawn=Caster;
        var map=pawn.Map;
        var ally=map.mapPawns.FreeColonistsSpawned.First(x=>x!=pawn && InSight(pawn,x,10));
        var peer=ally.GetComp<OriginComp>();
        if(ModsConfig.RoyaltyActive)ally.ChangePsylinkLevel(2,false);
        int level=ModsConfig.RoyaltyActive?ally.GetPsylinkLevel():0;
        peer.build=new Progression{XP=355000};
        for(int i=1;i<=3;i++)check(peer.Advance(C.Rogue,peer.Build.NeedsTraining(C.Rogue)?peer.Build.AvailableTrainings(C.Rogue)[0]:"","",i==3?"Soulknife":"",null),"Soulknife "+i);
        if(ModsConfig.RoyaltyActive)check(level>0 && ally.GetPsylinkLevel()==level,"Existing psylink unchanged");
        Take(C.Fighter,"Psi Warrior",3);
        Take(C.Rogue,"Soulknife",17);
        log($"Royalty {ModsConfig.RoyaltyActive} sensitivity {pawn.GetStatValue(StatDefOf.PsychicSensitivity)} heat {Heat?.MaxEntropy} cooling {Heat?.RecoveryRate}");
        check(ModsConfig.RoyaltyActive?Heat!=null && pawn.GetPsylinkLevel()==1:Heat==null,"Shared pool and one link across both paths");
        var foe=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
        GenSpawn.Spawn(foe,GenRadial.RadialCellsAround(pawn.Position,1.5f,false).First(SafeCell),map);
        var hit=new DamageInfo(DamageDefOf.Cut,30,0,-1,foe);
        Arm("psiField");
        peer.ProtectWithPsi(ref hit);
        check(hit.Amount<15 && reactionUntil>PowerTick,"Protect a nearby ally");
        float before=Heat?.EntropyValue??0;
        check(Heat!=null?Math.Abs(before-HeatCost(8))<.01f:Charges("psionic",DiceLimit)==DiceLimit-1,"One field cost");
        peer.ProtectWithPsi(ref hit);
        check(Heat!=null?Heat.EntropyValue==before:Charges("psionic",DiceLimit)==DiceLimit-1,"No second reaction");
        pawn.equipment.DropAllEquipment(pawn.Position,false);
        var gun=(ThingWithComps)ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("Gun_AssaultRifle"));
        pawn.equipment.AddEquipment(gun);
        Arm("psiStrike");
        WeaponMagic(foe,true);
        check(strikeDue>PowerTick && bladeDue==0,"Psionic Strike works armed and blades stay dormant");
        pawn.equipment.DropAllEquipment(pawn.Position,false);
        var beast=PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed("Muffalo"),null,map.Tile);
        GenSpawn.Spawn(beast,pawn.Position,map);
        Arm("rendMind");
        beast.SetFactionDirect(Faction.OfPirates);
        // Control hit location and independent damage riders in the disposable colony.
        sneakAttack=false;
        Rand.PushState(80321);
        try{
            var result=beast.TakeDamage(new DamageInfo(DamageDefOf.Blunt,2,5,-1,pawn,beast.RaceProps.body.corePart,pawn.def));
            log($"Blade probe: physical {result.totalDamageDealt}, hostile {beast.HostileTo(pawn)}, blade {bladeDue>PowerTick}, downed {beast.Downed}, dead {beast.Dead}, stunned {beast.stances?.stunner?.Stunned}, rend {rendDue>PowerTick}");
        }finally{Rand.PopState();}

        check(bladeDue>PowerTick && rendDue>PowerTick,"Empty-hand blade and Rend Mind");
        if(Heat is { } h){
            log($"Entropy {h.EntropyValue} expected {HeatCost(26)}");
            check(Math.Abs(h.EntropyValue-HeatCost(26))<.01f,"Native heat scale applied once");
            float start=h.EntropyValue;
            h.PsychicEntropyTrackerTickInterval(60);
            check(h.EntropyValue<start,"Natural cooling");
            check(!SpendPsi(500),"No overload");
        }else{
            check(Charges("psionic",DiceLimit)==DiceLimit-3 && ChargeDelay("psionic")==15000,"Shared Core dice and 6-hour recovery");
            for(int i=0;i<DiceLimit;i++)SpendPsi(8);
            check(!SpendPsi(6),"Empty dice pool blocks all spending");
            RestoreCharge("psionic");
        }
        pawn.drafter.Drafted=true;
        SetMode("psiField",AutoMode.Balanced);
        reactionUntil=0;
        var low=new DamageInfo(DamageDefOf.Cut,8,0,-1,foe);
        check(!TryField(pawn,ref low),"Balanced ignores trivial hits");
        var high=new DamageInfo(DamageDefOf.Cut,24,0,-1,foe);
        Heat?.RemoveAllEntropy();
        PersonalPaused=true;
        check(!TryField(pawn,ref high),"Pause preserves field without spending");
        PersonalPaused=false;
        check(TryField(pawn,ref high),"Resumed field protects against a heavy hit");
        build=new Progression();
        Take(C.Fighter,"Psi Warrior",10);
        check(Protection().Factor(DamageFamily.Psychic)==.5f && Protection().Factor(DamageFamily.Force)==1,
            "Guarded Mind halves psychic but not force");
        var traits=pawn.story.traits;
        var td=DefDatabase<TraitDef>.GetNamed("PsychicSensitivity");
        if(traits.GetTrait(td) is Trait old)traits.RemoveTrait(old);
        traits.GainTrait(new Trait(td,-2));
        StatDefOf.PsychicSensitivity.Worker.ClearCacheForThing(pawn);
        check(!Sensitive && !SpendPsi(6),"Psychically deaf pawn cannot spend");
    }
}
