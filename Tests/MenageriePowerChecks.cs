using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeMenageriePowers(Action<bool,string> check){
        if(!ModsConfig.IsActive("mooloh.dndmenagerie"))return;
        var p=Caster;
        int old=wyrmReady;
        var map=p.Map;
        var spot=GenAdj.CellsAdjacent8Way(p).First(c=>c.Standable(map) && c.GetFirstPawn(map)==null &&
            !c.Fogged(map) && GenSight.LineOfSight(p.Position,c,map,true));
        var foe=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,TestFormEnemy(),map.Tile);
        try{
            wyrmReady=0;
            foreach(var species in new[]{"RustMonster","Basilisk","Medusa","Beholder","Spectator",
                "GibberingMouther","Flumph","Annihilator","Owlbear"}){
                string id="DND_"+species;
                check(ResolveTransformation("truePoly",p,id) && MenagerieCommand()!=null &&
                    !UseMenageriePower(p) && wyrmReady==0,"Menagerie command rejects self "+id);
                EndForm();
            }
            foreach(var species in new[]{"Basilisk","Medusa","Beholder","Spectator","GibberingMouther","Flumph","Annihilator","Owlbear"}){
                var target=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDef.Named("Muffalo"),TestFormEnemy(),
                    tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,fixedBiologicalAge:5f));
                try{
                    var site=GenAdj.CellsAdjacent8Way(p).First(c=>c.Standable(map) && c.GetFirstPawn(map)==null &&
                        !c.Fogged(map) && GenSight.LineOfSight(p.Position,c,map,true));
                    GenSpawn.Spawn(target,site,map);
                    wyrmReady=0;
                    var ce=ModsConfig.IsActive("CETeam.CombatExtended")?
                        HarmonyLib.AccessTools.PropertyGetter(HarmonyLib.AccessTools.TypeByName("CombatExtended.Verb_MeleeAttackCE"),"LastAttackVerb"):null;
                    var before=ce?.Invoke(null,null);
                    check(ResolveTransformation("truePoly",p,"DND_"+species) && UseMenageriePower(target) &&
                        wyrmReady==PowerTick+360,"Menagerie action against hostile "+species);
                    if(ce!=null && species=="Owlbear")check(ReferenceEquals(before,ce.Invoke(null,null)),"CE attack context restored");
                }finally{
                    if(target.Spawned)target.DeSpawn();
                    p.stances.SetStance(new Stance_Mobile());
                    EndForm();
                    wyrmReady=0;
                }
            }
            check(ResolveTransformation("shapechange",p,"DND_DisplacerBeast") && Blurred &&
                MagicAvoidance>=25 && MenagerieCommand()==null,"Displacement uses Blur evasion");
            EndForm();
            check(!DisplacingForm && MenageriePowerName==null,"Displacement ends on reversion");
            // Spawn after the area stun so this target starts unaffected.
            GenSpawn.Spawn(foe,spot,map);
            if(foe.equipment.Primary is ThingWithComps previous){foe.equipment.Remove(previous);previous.Destroy();}
            var blade=(ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("MeleeWeapon_LongSword"),ThingDefOf.Steel);
            foe.equipment.AddEquipment(blade);
            int hp=blade.HitPoints;
            var entered=ResolveTransformation("shapechange",p,"DND_RustMonster");
            check(entered && GiftReady(CurrentGift) && GiftTarget(CurrentGift,foe),"Fresh metal-equipped hostile is a legal rust target");
            check(entered && UseMenageriePower(foe) &&
                wyrmReady==PowerTick+360 && !blade.Destroyed && blade.HitPoints==hp,"Rust touch spares enemy weapon");
            EndForm();
            p.stances.SetStance(new Stance_Mobile());
            check(ResolveTransformation("truePoly",p,"DND_Owlbear") && !UseMenageriePower(foe) &&
                MenagerieCommand()?.Disabled==true,"Cooldown survives form change");
        }finally{
            EndForm();
            wyrmReady=old;
            if(foe.Spawned)foe.DeSpawn();
        }
    }
}
