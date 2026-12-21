using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;
using C=RimDND.PathClass;

namespace RimDND;

public sealed class IllusoryBarricade : Building
{
    int remaining=1800;
    public override void ExposeData(){
        base.ExposeData();
        Scribe_Values.Look(ref remaining,"rrRemaining",1800);
    }
    protected override void Tick(){
        base.Tick();
        if(--remaining<=0 && Spawned)Destroy();
    }
    public override string GetInspectString()=>base.GetInspectString()+"\nFades in "+Math.Ceiling(remaining/60f)+"s";
}

public sealed partial class OriginComp
{
    bool wildFlame,safeOver=true;
    float feyRebuke;
    Pawn feyAttacker;
    int overUses,thoughtReady;
    void ExposeArcaneFinish(){
        Scribe_Values.Look(ref wildFlame,"rrWildFlame");
        Scribe_Values.Look(ref safeOver,"rrSafeOver",true);
        Scribe_Values.Look(ref overUses,"rrOverUses");
        Scribe_Values.Look(ref thoughtReady,"rrThoughtReady");
        Scribe_Values.Look(ref feyRebuke,"rrFeyRebuke");
        Scribe_References.Look(ref feyAttacker,"rrFeyAttacker");
    }
    // Never move a pawn or start another damage event in the middle of resolving a hit.
    void TickArcaneFinish(){
        if(!Caster.Spawned || Caster.Dead)return;
        if(feyRebuke>0){
            var foe=feyAttacker;
            float damage=feyRebuke;
            feyAttacker=null;
            feyRebuke=0;
            if(foe?.Spawned==true && foe.Map==Caster.Map && !foe.Dead){
                var origin=foe.Position;
                SpellHit(foe,"pactPsychic",new DamageInfo(RadiantDamage,damage,.3f,-1,Caster));
                if(Ready && !CastingSpell){
                    var start=Caster.Position;
                    var cell=GenRadial.RadialCellsAround(start,8,false)
                        .Where(c=>c.DistanceToSquared(origin)>start.DistanceToSquared(origin) &&
                            SafeCell(c) && GenSight.LineOfSight(start,c,Caster.Map,true))
                        .OrderByDescending(c=>c.DistanceToSquared(origin)).DefaultIfEmpty(IntVec3.Invalid).First();
                    if(cell.IsValid)Transport(Caster,cell);
                }
            }
        }
        if(wildFlame && Caster.Spawned){
            wildFlame=false;
            GenExplosion.DoExplosion(Caster.Position,Caster.Map,2.9f,DamageDefOf.Flame,Caster,16,chanceToStartFire:.5f);
        }
    }
    IEnumerable<Thing> RepairableObjects(){
        if(!Caster.Spawned)return Enumerable.Empty<Thing>();
        bool Damaged(Thing t)=>t.def.useHitPoints && t.HitPoints<t.MaxHitPoints;
        IEnumerable<Thing> From(Thing thing){
            if(thing is Pawn p && p.Faction==Caster.Faction && !p.Dead){
                if(p.equipment!=null)foreach(var tool in p.equipment.AllEquipmentListForReading)yield return tool;
                if(p.apparel!=null)foreach(var gear in p.apparel.WornApparel)yield return gear;
            }else if(thing is Building && thing.Faction==Caster.Faction && thing is not IllusoryBarricade ||
                (thing.def.IsWeapon || thing is Apparel) && !thing.IsForbidden(Caster))yield return thing;
        }
        return GenRadial.RadialDistinctThingsAround(Caster.Position,Caster.Map,5,true)
            .Where(t=>t==Caster || GenSight.LineOfSight(Caster.Position,t.Position,Caster.Map,true))
            .SelectMany(From).Where(Damaged);
    }
    bool MayShare(Pawn ally)=>Ready && !CastingSpell && thoughtReady<=PowerTick &&
        PathIs(C.Sorcerer,3,"Aberrant") && Caster.needs?.mood!=null && ally?.needs?.mood!=null &&
        ally!=Caster && ally.Spawned && !ally.Dead && ally.Map==Caster.Map &&
        ally.Faction==Caster.Faction && InSight(Caster,ally,12);
    void ShareThought(Pawn ally){
        if(!MayShare(ally))return;
        var thought=DefDatabase<ThoughtDef>.GetNamed("RimRealms_SharedJoy");
        Pawn receiver=Caster.needs.mood.CurLevel>=ally.needs.mood.CurLevel?ally:Caster;
        receiver.needs.mood.thoughts.memories.TryGainMemory(thought);
        MoteMaker.ThrowText(receiver.DrawPos,receiver.Map,DisplayText.Get("Shared joy"));
        thoughtReady=PowerTick+1800;
        Cue(BattleCue.Grace);
    }
    bool BarrierCell(IntVec3 cell)=>Ready && !CastingSpell && PathIs(C.Wizard,14,"Illusion") &&
        cell.IsValid && cell.InBounds(Caster.Map) && Caster.Position.InHorDistOf(cell,12) && SafeCell(cell) && cell.GetThingList(Caster.Map)
            .All(t=>t is Filth || t is Mote) && GenSight.LineOfSight(Caster.Position,cell,Caster.Map,true);
    void PlaceBarricade(IntVec3 cell){
        if(!BarrierCell(cell) || !SpendCharge("illusionWall",1))return;
        GenSpawn.Spawn(ThingDef.Named("RimRealms_IllusoryBarricade"),cell,Caster.Map);
        Cue(BattleCue.Guard);
    }
    int OverCost=>Charges("over",1)>0?0:8*Math.Max(1,overUses);
    void Overchannel(){
        if(!Ready || CastingSpell || overEnd>PowerTick || !PathIs(C.Wizard,14,"Evocation"))return;
        int harm=OverCost;
        if(harm==0){
            if(!SpendCharge("over",1))return;
            overUses=1;
        }else{
            if(safeOver)return;
            overUses++;
            var burn=HediffMaker.MakeHediff(HediffDef.Named("Burn"),Caster,Caster.RaceProps.body.corePart);
            burn.Severity=harm;
            Caster.health.AddHediff(burn);
            if(!Ready)return;
        }
        overEnd=PowerTick+720;
        Cue(BattleCue.Kindle);
    }
    IEnumerable<CombatAction> ArcaneFinishActions(){
        string unavailable=!Ready || CastingSpell?"Finish current action":null;
        if(PathIs(C.Sorcerer,3,"Aberrant"))
            yield return new CombatAction{
                Id="shareJoy",Name="Telepathic Speech",Kind=TrayKind.Martial,Icon=FeatureArt.Book,CanAuto=false,
                Count=thoughtReady>PowerTick?Remaining(thoughtReady):"Ready",
                Description="Share a moment of joy with a visible ally within 12 cells. Whoever has lower mood gains +6 mood for 30 seconds. Does not stack.",
                Disabled=unavailable??(thoughtReady>PowerTick?"Recovering":null),
                Use=()=>Find.Targeter.BeginTargeting(new TargetingParameters{
                    canTargetPawns=true,canTargetBuildings=false,validator=t=>MayShare(t.Thing as Pawn)
                },t=>ShareThought(t.Thing as Pawn))
            };
        if(PathIs(C.Sorcerer,18,"Clockwork"))
            yield return new CombatAction{
                Id="cavalcadeRepair",Name="Clockwork Cavalcade · Repair",Kind=TrayKind.Martial,Icon=FeatureArt.Armor,CanAuto=false,
                Count=$"{Charges("cavalcade",1)}/1",
                Description="Restore up to 100 durability to each visible allied structure, weapon and garment within 5 cells, including worn gear. Shares a use with Clockwork Cavalcade. "+ChargeForecast("cavalcade"),
                Disabled=unavailable??(Charges("cavalcade",1)==0?"Cavalcade spent":null),
                Use=()=>{
                    if(!Ready || CastingSpell || !PathIs(C.Sorcerer,18,"Clockwork"))return;
                    var things=RepairableObjects().Distinct().ToArray();
                    if(things.Length==0){MoteMaker.ThrowText(Caster.DrawPos,Caster.Map,DisplayText.Get("Nothing to repair"));return;}
                    if(!SpendCharge("cavalcade",1))return;
                    foreach(var t in things)t.HitPoints=Math.Min(t.MaxHitPoints,t.HitPoints+100);
                    MoteMaker.ThrowText(Caster.DrawPos,Caster.Map,DisplayText.Get($"Repaired ×{things.Length}"));
                    Cue(BattleCue.Grace);
                }
            };
        if(PathIs(C.Wizard,14,"Illusion"))
            yield return new CombatAction{
                Id="illusionWall",Name="Illusory Reality",Kind=TrayKind.Martial,Icon=FeatureArt.Armor,CanAuto=false,
                Count=$"{Charges("illusionWall",1)}/1",
                Description="Give substance to an illusory barricade in an empty visible cell within 12 cells. It offers 55% cover and fades after 30 seconds or 120 damage. "+ChargeForecast("illusionWall"),
                Disabled=unavailable??(Charges("illusionWall",1)==0?"Already used":null),
                Use=()=>Find.Targeter.BeginTargeting(new TargetingParameters{
                    canTargetLocations=true,canTargetPawns=false,canTargetBuildings=false,validator=t=>BarrierCell(t.Cell)
                },t=>PlaceBarricade(t.Cell))
            };
        if(!PathIs(C.Wizard,14,"Evocation"))yield break;
        int injury=OverCost;
        yield return new CombatAction{
            Id="over",Name="Overchannel",Kind=TrayKind.Martial,Icon=FeatureArt.Ray,CanReserve=true,Policy=TalentPolicy("over"),
            Count=overEnd>PowerTick?Remaining(overEnd):injury==0?"Free":$"Burn {injury}",
            Description="Add 12 damage to each Fire Bolt and Scorching Ray projectile for 12 seconds. Automatic use never risks injury. "+
                (injury==0?"":$"WARNING — the next use inflicts a {injury}-point burn to your core and can kill you. ")+ChargeForecast("over"),
            Disabled=unavailable??(overEnd>PowerTick?"Already active":injury>0 && safeOver?"One use per day enabled":null),
            Use=Overchannel
        };
        yield return new CombatAction{
            Id="overSafe",Name="Overchannel limit",Kind=TrayKind.Martial,Icon=FeatureArt.Armor,Toggle=true,CanAuto=false,
            Count=safeOver?"Once daily":"Unrestricted",
            Description="Limit Overchannel to one safe use each day. With this off, each extra use burns you for 8 more damage than the last until the safe use returns.",
            Use=()=>safeOver=!safeOver
        };
    }
}
