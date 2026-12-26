using System;
using System.IO;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    // Run in three separate processes on the synthetic colony, RRIntegrityA,
    // then RRIntegrityB. The external snapshot must never be filled from a reload.
    internal static void PersistenceChecks(int frame,Action<bool,string> check,Action<string> log){
        bool final=GenCommandLine.CommandLineArgPassed("rrfinal");
        bool reload=final || GenCommandLine.CommandLineArgPassed("rimdndreload");
        bool upgrade=GenCommandLine.CommandLineArgPassed("rrupgrade");
        if(frame==1)Find.TickManager.Pause();
        if(frame==12){
            Find.TickManager.Pause();
            var map=Find.CurrentMap;
            var path=Path.Combine(GenFilePaths.SaveDataFolderPath,"rrIntegrity.txt");
            // With -rrupgrade run the writer on the old tag, then both readers on
            // the candidate. -rrbodyhp expects a seed opted into body scaling.
            bool body=GenCommandLine.CommandLineArgPassed("rrbodyhp");
            void Wound(OriginComp wizard,bool create){
                var pawn=wizard.Caster;
                var arm=pawn.health.hediffSet.GetNotMissingParts().First(b=>b.def.defName=="Arm");
                float max=arm.def.GetMaxHealth(pawn);
                if(create){
                    var injury=(Hediff_Injury)HediffMaker.MakeHediff(HediffDefOf.Cut,pawn,arm);
                    injury.Severity=.25f*max;
                    pawn.health.AddHediff(injury,arm);
                }
                float severity=pawn.health.hediffSet.hediffs.OfType<Hediff_Injury>().Where(h=>h.Part==arm).Sum(h=>h.Severity);
                check(SetupControls.BodyHealth==body && (body
                        ? wizard.recordedBodyPool==wizard.InternalVitality && wizard.UnifiedIncomingDamageFactor==1
                        : BodyMultiplierFor(pawn)==1 && wizard.UnifiedIncomingDamageFactor<1),
                    $"Vitality mode verified, body HP {body}, vitality {wizard.InternalVitality}");
                check(!pawn.Dead && Math.Abs(severity/max-.25f)<.001f,$"Arm wound {severity} / {max} stays at 25%");
            }
            if(!reload){
                var group=map.mapPawns.FreeColonistsSpawned.Where(p=>p.Awake() && !p.Downed).ToList();
                var fighter=group.First(p=>!p.WorkTagIsDisabled(WorkTags.Violent));
                var mage=group.First(p=>p!=fighter);
                var ally=group.FirstOrDefault(p=>p!=mage && p!=fighter);
                if(ally==null){
                    ally=PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist,Faction.OfPlayer,map.Tile);
                    GenSpawn.Spawn(ally,CellFinder.RandomClosewalkCellNear(fighter.Position,map,6),map);
                }
                var wizard=mage.GetComp<OriginComp>();
                mage.stances.SetStance(new Stance_Mobile());
                wizard.BondClass(PathClass.Wizard,7);
                wizard.build.XP=1234;
                wizard.unprepared=new(Pages.Select(p=>p.id));
                wizard.ResetPreparation();
                int feyIndex=SpellLists.Index("fey");
                check(wizard.PlanFor(feyIndex).Fit(feyIndex,true),"Prepare Summon Fey within the Wizard limit");
                wizard.unprepared.Remove("fey");
                if(wizard.MaterialProblem("fey")!=null)wizard.FundTestMagic();
                wizard.ToggleBond("fey");
                check(wizard.CastProblem("fey",3)==null,"Summon Fey ready "+wizard.CastProblem("fey",3));
                check(wizard.BeginSpell("fey",3,mage) && wizard.ReleaseSpell() && wizard.fey.Sustained,
                    "Summon a persistent fey with one held slot");
                wizard.PaySlot(2);
                if(upgrade)Wound(wizard,true);
                fighter.drafter.Drafted=true;
                var druid=fighter.GetComp<OriginComp>();
                druid.ShapeDemo();
                if(fighter.equipment.Primary==null)
                    fighter.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("Gun_AssaultRifle")));
                var item=fighter.equipment.Primary;
                var scores=string.Join(",",druid.Read().Scores);
                check(druid.TryHero(PathClass.Druid,wild:"Bear_Grizzly") && druid.foldedWeapon==item &&
                    druid.ResolveTransformation("mistForm",ally,"Mist") && druid.MaintainsForm(ally),
                    "Wild Shape stows the original weapon alongside a linked mist ally");
                File.WriteAllLines(path,new[]{mage.ThingID,fighter.ThingID,ally.ThingID,wizard.fey.ThingID,
                    item.ThingID,item.HitPoints.ToString(),scores,wizard.spells.returns[2].Single().ToString(),
                    druid.formDeadline.ToString()});
            }else{
                var saved=File.ReadAllLines(path);
                var pawns=map.mapPawns.AllPawnsSpawned;
                Pawn One(int index)=>pawns.Single(p=>p.ThingID==saved[index]);
                var wizard=One(0).GetComp<OriginComp>();
                var fighter=One(1);
                var druid=fighter.GetComp<OriginComp>();
                var mist=One(2).GetComp<OriginComp>();
                check(wizard.Build.Rank(PathClass.Wizard)==(upgrade && final?8:7) && wizard.Build.XP==1234 &&
                    druid.Build.Rank(PathClass.Druid)==6,"Class ranks and banked XP follow the original pawns");
                check(wizard.spells.returns[2].Single()==int.Parse(saved[7]) &&
                    wizard.SlotsLeft(2)==wizard.Capacity(2)-1,"Unrelated rolling recovery keeps its original deadline");
                if(upgrade){
                    Wound(wizard,false);
                    if(!final){
                        int before=wizard.InternalVitality,points=wizard.Build.Points;
                        wizard.Build.XP+=Experience.Cost(7);
                        check(wizard.Advance(PathClass.Wizard,"","") && wizard.Wizard==8 &&
                            wizard.Build.XP==1234 && wizard.Build.Points==points+2 && wizard.InternalVitality>before,
                            "Migrated wizard advances one level and receives the ability points once");
                        Wound(wizard,false);
                    }
                }
                if(!final){
                    check(wizard.fey==One(3) && wizard.fey.Sustained && wizard.HeldSlots(3)==1 &&
                        wizard.spells.Used(3)==0 && wizard.SlotsLeft(3)==wizard.Capacity(3)-1,
                        "Exactly one sustained pawn is linked to the caster with no recovery timer");
                    check(druid.FormRace==ThingDef.Named("Bear_Grizzly") && druid.foldedWeapon?.ThingID==saved[4] &&
                        druid.formDeadline==int.Parse(saved[8]) && druid.formFocus==One(2) && mist.IsMist,
                        "Bear, stowed weapon, mist target and concentration deadline survive reload");
                    druid.CheckSavedForm(check);
                    wizard.ReloadBonds(check);
                    File.AppendAllText(path,wizard.spells.returns[3].Single()+Environment.NewLine);
                }
                check(!druid.HasForm && !mist.HasForm && druid.formFocus==null &&
                    string.Join(",",druid.Read().Scores)==saved[6],"Original scores restored and both transformations cleared");
                var weapon=fighter.equipment.Primary;
                check(weapon?.ThingID==saved[4] && weapon.HitPoints==int.Parse(saved[5]) &&
                    druid.foldedWeapon==null && !fighter.inventory.innerContainer.Any(t=>t.ThingID==saved[4]),
                    "Same weapon and durability restored without inventory duplication");
                check(!pawns.Any(p=>p.ThingID==saved[3]) && !wizard.HasFey && wizard.HeldSlots(3)==0 &&
                    wizard.spells.Used(3)==1 && wizard.SlotsLeft(3)==wizard.Capacity(3)-1 &&
                    (!final || wizard.spells.returns[3].Single()==int.Parse(saved[9])),
                    "Dismissed fey remains absent with a single replacement timer");
                if(final){
                    wizard.ReturnSlots(Math.Max(int.Parse(saved[7]),int.Parse(saved[9])),true);
                    check(wizard.SlotsLeft(2)==wizard.Capacity(2) && wizard.SlotsLeft(3)==wizard.Capacity(3),
                        "Both restored ledgers refund exactly to capacity when due");
                }
            }
            if(!final)GameDataSaveLoader.SaveGame(reload?"RRIntegrityB":"RRIntegrityA");
        }
        if(frame==28){
            log(final?"Persistence complete":reload?"Saved RRIntegrityB":"Saved RRIntegrityA");
            UnityEngine.Application.Quit();
        }
    }
}
