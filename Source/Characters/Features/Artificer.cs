using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    const string Ingenuity="rrIngenuity";
    internal int Ideas=>ArtificerRank<3?0:2+(ArtificerRank-3)/4;
    int Insight=>Math.Clamp(SaveMod(Ability.INT),1,5);
    // Use the learned spell source. Scrolls, stored spells and later pulses do not call this path.
    internal int CraftBonus(string id,bool healing=false){
        if(ArtificerRank<5 || LostTraining)return 0;
        int i=SpellLists.Index(id);
        if(i<0 || (SpellSources[i] & (1<<(int)PathClass.Artificer))==0)return 0;
        if(!healing && Discipline=="Artillerist")return 2+Insight;
        return Discipline=="Alchemist" && (healing || id is "acidSplash" or "acidArrow" or "bolt" or
            "vitriolicSphere" or "heatMetal")?Insight:0;
    }
    int inventionDue,joltUntil;
    Pawn joltAlly,joltStriker;
    ThingWithComps joltWeapon;
    bool CanRelay(Pawn mech)=>ArtificerRank>=9 && mech?.Spawned==true && !mech.DeadOrDowned &&
        mech.Map==Caster.Map && mech.equipment?.Primary!=null && WorkTune.Controlled(mech) && !mech.RaceProps.IsWorkMech &&
        mech.GetComp<WorkTune>()!=null && InSight(Caster,mech,8);
    internal static OriginComp JoltSource(Pawn p){
        var smith=p?.GetComp<WorkTune>()?.relayOwner?.GetComp<OriginComp>()??p?.GetComp<OriginComp>();
        return smith?.JoltArmed==true && smith.joltStriker==p?smith:null;
    }
    internal int JoltStamp(ThingWithComps weapon)=>joltWeapon==weapon?joltUntil:0;
    internal bool ArmJolt(Pawn striker,Pawn ally){
        if(!CanInvent(ally==null?"Jolt":"JoltShield",ally??Caster))return false;
        if(striker?.equipment?.Primary==null || striker!=Caster && (!CanRelay(striker) || JoltSource(striker)!=null))return false;
        joltUntil=PowerTick+720;
        joltStriker=striker;
        joltWeapon=striker.equipment?.Primary;
        joltAlly=ally;
        if(striker!=Caster)striker.GetComp<WorkTune>().relayOwner=Caster;
        return true;
    }
    bool flashEnabled;
    void ExposeArtificer(){
        Scribe_References.Look(ref fieldGun,"rrFieldGun");
        Scribe_Values.Look(ref inventionDue,"rrInventionDue");
        Scribe_Values.Look(ref joltUntil,"rrJoltUntil");
        Scribe_References.Look(ref joltStriker,"rrJoltStriker");
        Scribe_References.Look(ref joltWeapon,"rrJoltWeapon");
        Scribe_References.Look(ref joltAlly,"rrJoltAlly");
        Scribe_Values.Look(ref hospitalLab,"rrHospitalLab");
        Scribe_Values.Look(ref masterworkGear,"rrMasterworkGear");
        Scribe_Values.Look(ref reserveGear,"rrReserveGear");
        Scribe_Values.Look(ref flashEnabled,"rrFlashEnabled");
    }
    bool FieldReady=>Ideas>0 && Ready && Caster.Drafted && !CastingSpell && Caster.stances?.stunner?.Stunned!=true &&
        Caster.stances?.curStance is not Stance_Busy && inventionDue<=PowerTick && Charges(Ingenuity,Ideas)>0;

    string InventionBlock(string id){
        if(!FieldReady)return "RR_InventionBusy".Translate();
        if(id is "Deploy" or "DeployPower"){
            if(!fieldGun.DestroyedOrNull())return "RR_FieldBusy".Translate();
            if(SlotsLeft(2)<1)return "RR_FieldSlot".Translate();
        }
        if(id is "Jolt" or "JoltShield" && Caster.equipment?.Primary==null)return "RR_JoltWeapon".Translate();
        if(JoltArmed && id is "Jolt" or "JoltShield" or "Relay" or "RelayShield")return "RR_InventionBusy".Translate();
        return null;
    }
    internal IEnumerable<CombatAction> ArtificerActions(){
        if(Ideas==0)yield break;
        CombatAction Action(string id,int icon)=>new(){
            Id="rr"+id,Name=("RR_"+id).Translate(),Icon=icon,CanAuto=false,Kind=TrayKind.Martial,
            Description=("RR_"+id+"Help").Translate()+
                (ArtificerRank>=15 && !ExtendedCombat.Enabled && id is "Discharge" or "FocusedBlast"?"\n"+"RR_CoverHelp".Translate().ToString():"")+
                "\n"+ChargeForecast(Ingenuity),
            Count=ChargeCount(Ingenuity,Ideas,inventionDue),
            Disabled=InventionBlock(id),Use=()=>AimInvention(id)
        };
        if(ArtificerRank>=7)yield return new CombatAction{
            Id="rrFlash",Name="RR_Flash".Translate(),Kind=TrayKind.Reactions,Icon=FeatureArt.Slot,Toggle=true,CanAuto=false,
            Use=()=>flashEnabled=!flashEnabled,Count=flashEnabled?ChargeCount(Ingenuity,Ideas):"Off",
            Description="RR_FlashHelp".Translate(Insight)+"\n"+ChargeForecast(Ingenuity)
        };
        switch(Discipline){
            case "Alchemist":yield return Action("Mist",FeatureArt.Recovery);break;
            case "Armorer":yield return Action("Brace",FeatureArt.Armor);break;
            case "Artillerist":
                if(DeploymentKnown){
                    yield return Action("Deploy",FeatureArt.Armor);
                    yield return Action("DeployPower",FeatureArt.Ray);
                }
                yield return Action("Discharge",FeatureArt.Ray);
                if(ArtificerRank>=9)yield return Action("FocusedBlast",FeatureArt.Ray);
                break;
            case "Battle Smith" when ModsConfig.BiotechActive:
                yield return Action("Jolt",FeatureArt.Attack);
                yield return Action("JoltShield",FeatureArt.Armor);
                if(ArtificerRank>=9){
                    yield return Action("Relay",FeatureArt.Attack);
                    yield return Action("RelayShield",FeatureArt.Armor);
                }
                break;
        }
    }
    internal bool CanInvent(string id,LocalTargetInfo t){
        if(!FieldReady || !t.IsValid)return false;
        if(id is "Deploy" or "DeployPower")return CanDeploy(t.Cell);
        if(id=="Discharge")return Discipline=="Artillerist" && !Caster.WorkTagIsDisabled(WorkTags.Violent) &&
            t.Cell!=Caster.Position && VisibleAim(t.Cell,5,false);
        var q=t.Pawn;
        if(q==null || !q.Spawned || q.Dead || q.Map!=Caster.Map || q.Position.Fogged(q.Map))return false;
        if(id=="FocusedBlast")return Discipline=="Artillerist" && ArtificerRank>=9 && q.HostileTo(Caster) &&
            !Caster.WorkTagIsDisabled(WorkTags.Violent) && InSight(Caster,q,12);
        if(q.Faction!=Caster.Faction || q.GetComp<OriginComp>() is not OriginComp ally)return false;
        return id switch{
            "Mist"=>Discipline=="Alchemist" && InSight(Caster,q,8) && WorstWound(q)!=null,
            "Brace"=>Discipline=="Armorer" && InSight(Caster,q,4) && ally.TempHP<8+2*Insight &&
                q.apparel?.WornApparel.Any(a=>a.def.apparel.CoversBodyPartGroup(BodyPartGroupDefOf.Torso))==true,
            "Jolt" or "JoltShield"=>Discipline=="Battle Smith" && ModsConfig.BiotechActive && joltUntil<=PowerTick &&
                !Caster.WorkTagIsDisabled(WorkTags.Violent) && (id=="Jolt"?q==Caster:InSight(Caster,q,8) && ally.TempHP<JoltAmount),
            _=>false
        };
    }
    void AimInvention(string id){
        if(!FieldReady)return;
        if(id is "Relay" or "RelayShield"){
            Find.Targeter.BeginTargeting(new TargetingParameters{canTargetMechs=true,canTargetPawns=true,
                canTargetBuildings=false,validator=t=>t.Thing is Pawn m && CanRelay(m) && JoltSource(m)==null},
                selected=>{
                    if(id=="Relay")ArmJolt(selected.Pawn,null);
                    else Find.Targeter.BeginTargeting(new TargetingParameters{canTargetPawns=true,canTargetBuildings=false,
                        validator=t=>t.Thing is Pawn q && CanInvent("JoltShield",q)},t=>ArmJolt(selected.Pawn,t.Pawn));
                },t=>GenDraw.DrawRadiusRing(Caster.Position,8));
            return;
        }
        void Start(LocalTargetInfo target){
            if(!CanInvent(id,target))return;
            if(id is "Jolt" or "JoltShield"){
                ArmJolt(Caster,id=="JoltShield"?target.Pawn:null);

                return;
            }
            var job=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RR_FieldAction"),target);
            job.dutyTag=id;
            Caster.jobs.TryTakeOrderedJob(job);
        }
        if(id=="Jolt"){Start(Caster);return;}
        bool deploy=id is "Deploy" or "DeployPower";
        bool cone=id=="Discharge";
        Find.Targeter.BeginTargeting(new TargetingParameters{
            canTargetLocations=cone || deploy,canTargetPawns=!cone && !deploy,canTargetBuildings=false,canTargetItems=false,
            mapObjectTargetsMustBeAutoAttackable=false,
            validator=t=>t.Map==Caster.Map && CanInvent(id,cone || deploy?new LocalTargetInfo(t.Cell):new LocalTargetInfo(t.Thing))
        },Start,t=>{
            if(!Caster.Spawned || !t.IsValid)return;
            if(deploy){
                GenDraw.DrawRadiusRing(Caster.Position,12);
                if(CanDeploy(t.Cell))GenDraw.DrawRadiusRing(t.Cell,FieldGun.building.turretGunDef.Verbs[0].range);
                return;
            }
            if(id is "Discharge" or "FocusedBlast" && CoverGun() is WorkTune gun)GenDraw.DrawTargetHighlight(gun.parent);
            if(cone){
                var cells=SpellGeometry.Cone(Caster.Map,Caster.Position,t.Cell,5);
                GenDraw.DrawFieldEdges(cells,PreviewRisk(cells)?Color.red:Color.yellow);
            }else GenDraw.DrawRadiusRing(Caster.Position,id switch{"Brace"=>4,"FocusedBlast"=>12,_=>8});
        });
    }
    bool PayInvention(){
        if(!SpendCharge(Ingenuity,Ideas))return false;
        inventionDue=PowerTick+360;
        return true;
    }
    internal bool Invent(string id,LocalTargetInfo t){
        if(!CanInvent(id,t))return false;
        if(id is "Deploy" or "DeployPower")return DeployGun(t.Cell,id=="DeployPower");
        if(!PayInvention())return false;
        var target=t.Pawn;
        if(id is "Mist" or "Brace"){
            bool mist=id=="Mist";
            int amount=mist?4+Insight:8+2*Insight;
            if(mist){
                HealWounds(target,amount);
                if(ArtificerRank>=15)target.health.hediffSet.hediffs.Where(CanStabilize)
                    .OrderByDescending(h=>h.BleedRate).FirstOrDefault()?.Tended(1f,1f,0);
            }
            else target.GetComp<OriginComp>().GrantTemp(amount,"Brace",PowerTick+600);
            if(ArtificerRank>=9){
                var nearby=Caster.Map.mapPawns.SpawnedPawnsInFaction(Caster.Faction)
                    .Where(p=>p!=target && !p.Dead && p.GetComp<OriginComp>()!=null && InSight(target,p,3))
                    .OrderBy(p=>p.health.summaryHealth.SummaryHealthPercent).ThenBy(p=>p.Position.DistanceToSquared(target.Position)).ThenBy(p=>p.thingIDNumber);
                if(mist){
                    var other=nearby.FirstOrDefault(p=>WorstWound(p)!=null);
                    if(other!=null)HealWounds(other,amount/2);
                }else{
                    if(Caster!=target)GrantTemp(amount/2,"Brace",PowerTick+600);
                    if(ArtificerRank>=15)foreach(var q in nearby.Where(p=>p!=Caster && p.apparel?.WornApparel.Any(a=>a.def.apparel.CoversBodyPartGroup(BodyPartGroupDefOf.Torso))==true && p.GetComp<OriginComp>().TempHP<amount/2).Take(Caster==target?2:1))
                        q.GetComp<OriginComp>().GrantTemp(amount/2,"Brace",PowerTick+600);
                }
            }
            return true;
        }
        bool cone=id=="Discharge";
        var cells=cone?SpellGeometry.Cone(Caster.Map,Caster.Position,t.Cell,5):new List<IntVec3>{target.Position};
        var victims=cone?cells.SelectMany(pos=>pos.GetThingList(Caster.Map)).OfType<Pawn>().Distinct().ToArray():new[]{target};
        if(CoverGun() is WorkTune gun)gun.coverUntil=GuildLedger.Now+600;
        Caster.Map.GetComponent<SpellBursts>().Spread("thunderwave",Caster,t.Cell,cells);
        boons?.RemoveAll(b=>b.id is "invisibility" or "sanctuary" or "disguiseSelf" or "seeming");
        foreach(var q in victims){
            if(!q.Spawned || q==Caster || q.Dead)continue;
            var other=q.GetComp<OriginComp>();
            bool save=other?.RollSave(Caster.thingIDNumber,Caster.LabelShort,Ability.CON,8+Proficiency+SaveMod(Ability.INT),
                ("RR_"+id).Translate())==true;
            int damage=(cone?6:12)+Insight;
            ApplySpellDamage(Caster,q,"thunderwave",new DamageInfo(DamageDefOf.Blunt,save?damage/2:damage,.2f,-1,Caster),"rrDischarge");
            if(!save && other!=null && q.Spawned && !q.DeadOrDowned)ApplyBlow(other,cone?"Push":"Forceful");
        }
        return true;
    }
    int JoltAmount=>(ArtificerRank>=15?10:6)+Insight;
    internal bool JoltArmed=>joltUntil>PowerTick;
    internal void JoltHit(Pawn victim,int stamp){
        if(stamp!=joltUntil || joltStriker==null || joltStriker.equipment?.Primary!=joltWeapon ||
            joltStriker!=Caster && !CanRelay(joltStriker))return;
        if(!JoltArmed || !Ready || !Caster.Drafted || Discipline!="Battle Smith" || !ModsConfig.BiotechActive ||
            !victim.Spawned || victim.Map!=Caster.Map || !victim.HostileTo(Caster) || inventionDue>PowerTick)return;
        var ally=joltAlly;
        bool shield=ally?.Spawned==true && ally.Map==Caster.Map && ally.Faction==Caster.Faction &&
            InSight(Caster,ally,8) && ally.GetComp<OriginComp>()?.TempHP<JoltAmount;
        bool attack=ally==null || ArtificerRank>=15;
        if(!attack && !shield || !PayInvention())return;
        if(joltStriker!=Caster)joltStriker.GetComp<WorkTune>().relayOwner=null;
        joltStriker=null;
        joltWeapon=null;
        joltUntil=0;
        joltAlly=null;
        if(shield)ally.GetComp<OriginComp>().GrantTemp(JoltAmount,"Arc Jolt",PowerTick+600);
        if(attack)ApplySpellDamage(Caster,victim,"lightningBolt",new DamageInfo(DamageDefOf.Burn,JoltAmount,.2f,-1,Caster),"rrArcJolt");
    }

    void RescueWithGenius(SaveRoll roll){
        int gap=roll.dc-roll.die-roll.modifier-roll.proficiency;
        if(gap is <1 or >5 || Caster.Faction!=Faction.OfPlayer || !Caster.Spawned)return;
        var attacker=Caster.Map.mapPawns.AllPawnsSpawned.FirstOrDefault(p=>p.thingIDNumber==roll.actorId);
        if(attacker==null || !attacker.HostileTo(Caster))return;
        foreach(var helper in Caster.Map.mapPawns.FreeColonistsSpawned){
            if(helper.GetComp<OriginComp>() is not OriginComp c || !c.flashEnabled || c.ArtificerRank<7 ||
                !helper.Drafted || !c.ArcaneReaction || !InSight(helper,Caster,6) || c.Insight<gap || !c.SpendCharge(Ingenuity,c.Ideas))continue;
            c.reactionUntil=PowerTick+360;
            roll.modifier+=c.Insight;
            roll.effect+=" · "+"RR_Flash".Translate();
            break;
        }
    }
}

public sealed class FieldActionDriver : JobDriver
{
    public override bool TryMakePreToilReservations(bool errorOnFailed)=>true;
    protected override IEnumerable<Toil> MakeNewToils(){
        var actor=pawn.GetComp<OriginComp>();
        this.FailOn(()=>!actor.CanInvent(job.dutyTag,job.targetA));
        yield return Toils_General.Wait(job.dutyTag is "Deploy" or "DeployPower"?60:30).WithProgressBarToilDelay(TargetIndex.A);
        yield return Toils_General.Do(()=>{
            if(!actor.Invent(job.dutyTag,job.targetA))EndJobWith(JobCondition.Incompletable);
        });
    }
}
