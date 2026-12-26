using System;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

internal sealed class SpellField : IExposable
{
    internal System.Collections.Generic.Dictionary<int,int> saves;
    internal ArcanePortal entrance,exit;
    internal int dc;
    internal string id;
    internal IntVec3 center, drift, gateOrigin;
    internal int end,nextHit,nextMove,nextVisual,rank=2;
    public void ExposeData(){
        Scribe_Collections.Look(ref saves,"saves",LookMode.Value,LookMode.Value);
        Scribe_Values.Look(ref dc,"dc");
        Scribe_Values.Look(ref id,"spell");
        Scribe_Values.Look(ref center,"center");
        if(id=="gate"){
            Scribe_Values.Look(ref gateOrigin,"gateOrigin");
            Scribe_References.Look(ref entrance,"entrance");
            Scribe_References.Look(ref exit,"exit");
        }
        Scribe_Values.Look(ref drift,"drift");
        Scribe_Values.Look(ref end,"end");
        Scribe_Values.Look(ref rank,"rank",2);
        Scribe_Values.Look(ref nextHit,"nextHit");
        Scribe_Values.Look(ref nextMove,"nextMove");
    }
}

public sealed partial class OriginComp
{
    SpellField greaseField,focusField;
    void ExposeFields(){
        if(Scribe.mode==LoadSaveMode.Saving && greaseField==null && focusField==null)return;
        Scribe_Deep.Look(ref greaseField,"rrGrease");
        Scribe_Deep.Look(ref focusField,"rrConcentration");
    }
    static bool GroundSpell(string id)=>CallSpell(id) || CraftSpell(id) || DivinationSpell(id) || WaySpell(id) || StructureSpell(id) || ZoneSpell(id) || UtilityGround(id) || Blast(id) || ConjuredFieldRadius(id)>0 || id is "circle" or "teleport" or "gate" or "steel" or "misty" or "door";
    static bool Blink(string id)=>id is "teleport" or "steel" or "misty" or "door";
    static float FieldRadius(string id)=>id switch{
        "controlWater"=>9,"waterBreathing"=>6,"moveEarth" or "purifyFood"=>3,
        _ when ZoneSpell(id)=>ZoneRadius(id),
        _ when UtilityGround(id)=>UtilityData.Book[id].radius,
        "thunderwave" or "fireball"=>4f,"iceStorm"=>5f,"shatter"=>2.5f,_=>ConjuredFieldRadius(id)
    };
    static float ConjuredFieldRadius(string id)=>id switch{
        "fog"=>3.5f,"grease"=>2.5f,"web" or "tentacles"=>3.5f,"daggers"=>1.5f,"cloudkill"=>4.5f,_=>0
    };
    static int GroundRange(string id)=>CallSpell(id)?12:CraftSpell(id)?18:DivinationSpell(id)?DivinationRange(id):WaySpell(id)?WayRange(id):StructureSpell(id)?StructureRange(id):ZoneSpell(id)?ZoneRange(id):id switch{"silence" or "flare"=>18,"thunderwave"=>4,"circle"=>6,"gate" or "door"=>36,"misty" or "steel"=>12,_=>24};
    static int DaggerDamage(int rank)=>14+7*(rank-2);
    void ChooseDaggers(){
        var options=new System.Collections.Generic.List<FloatMenuOption>();
        for(int n=2;n<=9;n++){
            int rank=n;
            if(!OfferRank("daggers",rank))continue;
            string reason=CastProblem("daggers",rank);
            string label=$"Rank {rank}   ·   {"RR_SpellDamage".Translate(SpellBalance.Damage("daggers",DaggerDamage(PactAvailable("daggers",rank)?PactTier:rank)))}   ·   "+(reason??$"{CastSlots("daggers",rank)} slots left");
            options.Add(new FloatMenuOption(DisplayText.Get(label),reason==null?()=>AimGround("daggers",rank):null));
        }
        Find.WindowStack.Add(ChoiceMenu.Create(options,"Cloud of Daggers"));
    }
    bool CanMoveDaggers(SpellField field,IntVec3 cell)=>field!=null && field==focusField && field.id=="daggers" &&
        Ready && !CastingSpell && PowerTick>=field.nextMove && PowerTick<field.end && field.center!=cell &&
        field.center.InHorDistOf(cell,12f) && GroundTarget("daggers",cell);
    bool MoveDaggers(SpellField field,IntVec3 cell){
        if(!CanMoveDaggers(field,cell))return false;
        field.center=cell;
        field.nextMove=PowerTick+120;
        // Preserve the pulse schedule, remaining duration and slot expenditure.
        CombatFeedback.Play(BattleCue.Parry,cell.ToVector3Shifted(),Caster.Map);
        return true;
    }
    CombatAction MoveDaggersCommand(SpellField field)=>new CombatAction{
        Name="Move Daggers",Id="moveDaggers",Icon=144,Rank=field.rank,Kind=TrayKind.Spells,CanAuto=false,
        Count="Free   ·   "+Remaining(field.end),
        Disabled=PowerTick<field.nextMove?"Ready in "+Remaining(field.nextMove):CastingSpell?"Already casting":null,
        Description="Move the blades up to 12 cells to a point you can see within spell range. The duration stays the same.",
        Use=()=>AimWithCaster(new TargetingParameters{
            canTargetLocations=true,canTargetBuildings=false,canTargetPawns=false,
            validator=t=>t.Map==Caster.Map && CanMoveDaggers(field,t.Cell)
        },t=>MoveDaggers(field,t.Cell),onUpdateAction:t=>{
            if(t.IsValid && Caster.Spawned && Find.CurrentMap==Caster.Map && CanMoveDaggers(field,t.Cell))
                PreviewField(field.id,t.Cell);
        })
    };
    void PreviewField(string id,IntVec3 center){
        using var preview=SpellGeometry.Preview();
        var cells=SpellGeometry.Disc(Caster.Map,center,FieldRadius(id),policy:CellPolicy.VisibleField,buffer:preview.Cells);
        bool hazard=id!="fog" && PreviewRisk(cells);
        GenDraw.DrawFieldEdges(cells,hazard?Color.red:Color.yellow);
    }
    bool GroundTarget(string id,IntVec3 cell){
        if(!Caster.Spawned)return false;
        var map=Caster.Map;
        if((Blink(id) || id=="gate") && cell.InBounds(map) && (SealedArrival(map,cell) || id=="gate" && SealedArrival(map,Caster.Position)))return false;
        if(id=="prismWall")return StructureAim("wallStone",cell);
        if(CallSpell(id))return CallAim(id,cell);
        if(CraftSpell(id))return CraftAim(id,cell);
        if(DivinationSpell(id))return DivinationAim(id,cell);
        if(WaySpell(id))return WayAim(id,cell);
        if(StructureSpell(id))return StructureAim(id,cell);
        if(UtilityGround(id))return UtilityAim(id,cell);
        if(id is "door" or "teleport"){
            if(!cell.InBounds(map) || cell.Fogged(map) ||
                id=="door" && !Caster.Position.InHorDistOf(cell,GroundRange(id)))return false;
        }else if(!VisibleAim(cell,GroundRange(id),id is not ("thunderwave" or "lightningBolt")))return false;
        if(id=="steel" && !SteelTargets(cell).Any() || id=="gate" && Caster.Position.InHorDistOf(cell,3f))return false;
        if(AreaGroundSpell(id))return true;
        if(Blink(id) || id=="gate")return cell.Standable(map) && cell.GetFirstPawn(map)==null && !cell.ContainsStaticFire(map);
        return cell.Walkable(map) || ManualBuildingSpell(id) && cell.GetEdifice(map) is Building;
    }
    // The first strike anchors the landing. The remaining strikes favor nearby foes.
    System.Collections.Generic.IEnumerable<Pawn> SteelTargets(IntVec3 landing){
        var foes=Caster.Map.mapPawns.AllPawnsSpawned.Where(p=>!p.Downed && p.HostileTo(Caster) &&
            !p.Position.Fogged(Caster.Map) && InSight(Caster,p,12)).OrderBy(p=>p.Position.DistanceToSquared(landing)).Take(5);
        bool first=true;
        foreach(var foe in foes){
            if(first && !foe.Position.InHorDistOf(landing,1.5f))yield break;
            first=false;
            yield return foe;
        }
    }
    bool DoorPassenger(Pawn p)=>Caster.Spawned && p!=Caster && Friendly(p) && !DragonRiding.Occupied(p) && InSight(Caster,p,1.5f);
    bool DoorLanding(IntVec3 cell,IntVec3 landing){
        var map=Caster.Map;
        return landing.InBounds(map) && !SealedArrival(map,landing) && (cell-landing).LengthHorizontalSquared==1 && landing.Standable(map) &&
            !landing.Fogged(map) && landing.GetFirstPawn(map)==null && !landing.ContainsStaticFire(map);
    }
    IntVec3 PassengerLanding(IntVec3 cell){
        foreach(var offset in GenAdj.CardinalDirections)
            if(DoorLanding(cell,cell+offset))return cell+offset;
        return IntVec3.Invalid;
    }
    void AimGround(string id,int rank){
        if(id=="weather"){WeatherChoices();return;}
        if(id=="shadowCreation"){ChooseMaterial(rank);return;}
        if(id=="circle"){PlanJourney(true);return;}
        if(id=="teleport"){
            Find.WindowStack.Add(ChoiceMenu.Create(new(){
                new FloatMenuOption(DisplayText.Get("Local teleport"),()=>{if(!ChooseParty(rank))AimLanding(id,rank,null);}),
                new FloatMenuOption(DisplayText.Get("World teleport · assemble a party"),()=>PlanJourney(false))
            }));
            return;
        }
        if(CanCarryPassenger(id) && Caster.Spawned){
            var choices=Caster.Map.mapPawns.AllPawnsSpawned.Where(DoorPassenger)
                .Select(p=>new FloatMenuOption(DisplayText.Get("Take "+p.LabelShortCap+(p.Downed?" (downed)":"")),()=>AimLanding(id,rank,p))).ToList();
            if(choices.Count>0){
                choices.Insert(0,new FloatMenuOption(DisplayText.Get("Travel alone"),()=>AimLanding(id,rank,null)));
                Find.WindowStack.Add(ChoiceMenu.Create(choices,Pages[DivineIndex(id)].name));
                return;
            }
        }
        AimLanding(id,rank,null);
    }
    void AimLanding(string id,int rank,Pawn passenger,Pawn[] party=null){
        bool PartyReady()=>Caster.Spawned && (passenger==null || DoorPassenger(passenger)) &&
            (party==null || party.All(Traveller));
        var targ=PointTargets();
        targ.validator=t=>t.Map==Caster.Map && PartyReady() && GroundTarget(id,t.Cell) && (party==null || PartyLandings(party,t.Cell)!=null) && (passenger==null || PassengerLanding(t.Cell).IsValid);
        AimWithCaster(targ,t=>{
            if(!BeginGround(id,rank,t.Cell,passenger,party))
                Messages.Message(DisplayText.Get(CastProblem(id,rank)??"The destination is no longer available."),MessageTypeDefOf.RejectInput,false);
        },onGuiAction:t=>{
            string warning=FriendlyBuildingWarning(id,t.Thing);
            if(warning!=null){GenUI.DrawMouseAttachment(null,warning);return;}
            if(id=="fabricate")FabricationHint(t);
            else if(id is "mansion" or "planarBinding" or "secretChest")GenUI.DrawMouseAttachment(null,("RR_Aim_"+id).Translate());
        },onUpdateAction:t=>{
            if(!PartyReady() || Find.CurrentMap!=Caster.Map){
                Find.Targeter.StopTargeting();
                if(passenger!=null || party!=null)
                    Messages.Message(DisplayText.Get("A passenger is no longer in reach. Select your travellers again."),MessageTypeDefOf.RejectInput,false);
                return;
            }
            if(id!="teleport" && GroundRange(id)<55)GenDraw.DrawRadiusRing(Caster.Position,GroundRange(id));
            var hover=t.IsValid?t.Cell:UI.MouseCell();
            if((id=="prismWall" || StructureSpell(id)) && hover.InBounds(Caster.Map))
                StructurePreview(id=="prismWall"?"wallStone":id,hover);
            else if(ZoneSpell(id) && t.IsValid && GroundTarget(id,t.Cell))PreviewZone(id,t.Cell);
            else if(Blast(id) && t.IsValid && GroundTarget(id,t.Cell))PreviewBlast(id,t.Cell);
            else if(ConjuredFieldRadius(id)>0 && t.IsValid && GroundTarget(id,t.Cell))PreviewField(id,t.Cell);
            else if(FieldRadius(id)>0 && t.IsValid && GroundTarget(id,t.Cell))
                GenDraw.DrawRadiusRing(t.Cell,FieldRadius(id),Color.yellow,c=>FieldReaches(t.Cell,c,Caster.Map));
        });
    }
    bool BeginGround(string id,int rank,IntVec3 cell,Pawn passenger=null,Pawn[] party=null,bool adventurer=false){
        if(!(GroundSpell(id) || AreaPrayer(id) && !adventurer) || CastProblem(id,rank,automatic:adventurer)!=null || !GroundTarget(id,cell))return false;
        var landing=IntVec3.Invalid;
        if(passenger!=null){
            if(!CanCarryPassenger(id) || !DoorPassenger(passenger))return false;
            landing=PassengerLanding(cell);
            if(!landing.IsValid)return false;
        }
        if(party!=null && (id!="teleport" || PartyLandings(party,cell)==null))return false;
        var s=Ledger;
        s.party=party?.ToList();
        s.target=id=="greatGate"?cell.GetFirstPawn(Caster.Map):passenger;s.passengerLanding=landing;
        s.destination=cell;
        StartWarmup(id,rank,cell,adventurer:adventurer,weave:adventurer && WeaponRecovery);
        return true;
    }
    bool ReleaseGround(string id,int rank){
        var cell=spells.destination;
        if(id=="circle")return ReleaseCircle(cell);
        var passenger=spells.target;
        var landing=spells.passengerLanding;
        var party=spells.party;
        var arrivals=party==null?null:PartyLandings(party,cell);
        bool valid=(party==null || id=="teleport" && arrivals!=null) && CastProblem(id,rank,true)==null && GroundTarget(id,cell) &&
            (id=="greatGate"?passenger!=null && passenger==cell.GetFirstPawn(Caster.Map):landing.IsValid?CanCarryPassenger(id) && DoorPassenger(passenger) && DoorLanding(cell,landing):passenger==null);
        CancelCast(valid);
        if(!valid || Inscription(id) && !CanStore(runePayload) || !ValidIndustry(id,rank,cell))return false;
        rank=CommitSpell(id,rank);
        if(AreaPrayer(id))return ResolvePrayerArea(id,cell);
        if(CallSpell(id)){CastCall(id,cell,rank);return true;}
        if(id=="fabricate")return true;
        if(CraftSpell(id)){CastCraft(id,cell,rank);return true;}
        if(DivinationSpell(id)){CastDivination(id,cell,rank);return true;}
        if(WaySpell(id)){CastWay(id,cell,rank);return true;}
        if(StructureSpell(id)){CastStructure(id,cell,rank);return true;}
        if(ZoneSpell(id)){CastZone(id,cell,rank);return true;}
        if(UtilityGround(id)){UtilityRelease(id,cell);return true;}
        if(Blast(id)){ReleaseBlast(id,rank,cell);return true;}
        if(id=="fog"){
            foreach(var c in SpellGeometry.Disc(Caster.Map,cell,FieldRadius(id),policy:CellPolicy.Field))
                GasUtility.AddGas(c,Caster.Map,GasType.BlindSmoke,230);
            CombatFeedback.Play(BattleCue.Dash,cell.ToVector3Shifted(),Caster.Map);
            return true;
        }
        if(Blink(id)){
            if(id=="steel"){
                foreach(var foe in SteelTargets(cell).ToArray()){
                    if(!foe.Spawned || foe.Dead)continue;
                    CombatFeedback.Play(BattleCue.Parry,foe.DrawPos,foe.Map,false);
                    SpellHit(foe,id,new DamageInfo(DamageDefOf.Blunt,32,.55f,-1,Caster));
                }
                if(!Caster.Spawned || Caster.Downed || !cell.Standable(Caster.Map) || cell.GetFirstPawn(Caster.Map)!=null)return true;
            }
            Cue(BattleCue.Haste);
            DragonRiding.Teleport(Caster,cell);
            if(party!=null)for(int i=0;i<party.Count;i++)Transport(party[i],arrivals[i]);
            if(passenger!=null){
                DragonRiding.Teleport(passenger,landing);
            }
            Cue(BattleCue.Dash);
            return true;
        }
        int seconds=id switch{"gate"=>60,"daggers"=>8,"tentacles"=>10,"cloudkill"=>12,_=>15};
        var dir=cell-Caster.Position;
        var field=new SpellField{id=id,gateOrigin=Caster.Position,dc=SpellDC(id),rank=rank,center=cell,end=PowerTick+60*seconds,nextMove=PowerTick+120,
            drift=Math.Abs(dir.x)>Math.Abs(dir.z)?new IntVec3(Math.Sign(dir.x),0,0):new IntVec3(0,0,Math.Sign(dir.z))};
        if(id=="grease")greaseField=field;
        else{EndConcentration();focusField=field;}
        CombatFeedback.Play(id=="daggers"?BattleCue.Parry:BattleCue.Raise,cell.ToVector3Shifted(),Caster.Map);
        Pulse(field);
        return true;
    }
    void TickFields(){
        if(focusField!=null){
            if(!Ready || !Active || PowerTick>=focusField.end)ClearFocusField();
            else Pulse(focusField);
        }
        if(greaseField!=null){
            if(!Caster.Spawned || PowerTick>=greaseField.end)greaseField=null;
            else Pulse(greaseField);
        }
    }
    void Pulse(SpellField f){
        var map=Caster.Map;
        if(f.id=="gate"){EnsurePortals(f,map);return;}
        if(f.id=="cloudkill" && PowerTick>=f.nextMove){
            f.nextMove=PowerTick+120;
            var delta=f.center-Caster.Position;
            if(delta!=IntVec3.Zero)f.drift=Math.Abs(delta.x)>Math.Abs(delta.z)?
                new IntVec3(Math.Sign(delta.x),0,0):new IntVec3(0,0,Math.Sign(delta.z));
            else if(f.drift==IntVec3.Zero)f.drift=IntVec3.North;
            if(FieldReaches(f.center,f.center+f.drift,map))f.center+=f.drift;
        }
        float radius=FieldRadius(f.id);
        if(PowerTick>=f.nextVisual){
            f.nextVisual=PowerTick+12;
            if(map==Find.CurrentMap && Find.CameraDriver.CurrentViewRect.ExpandedBy(5).Contains(f.center))
                DrawField(f,radius,map);
        }
        if(PowerTick<f.nextHit)return;
        f.nextHit=PowerTick+(f.id is "grease" or "web"?15:60);
        // Preserve spawn order and check only pawn positions on frequent pulses.
        foreach(var p in map.mapPawns.AllPawnsSpawned.Where(p=>
            SpellGeometry.Contains(map,f.center,p.Position,radius,CellPolicy.Field)).ToArray()){
            if(!p.Spawned || p.Dead)continue;
            if(f.id=="cloudkill" && (!p.RaceProps.IsFlesh || p.GetStatValue(StatDefOf.ToxicResistance)>=1f))continue;
            bool saved=SaveAbility(f.id)!=null && AreaSaved(f.id,p,ref f.saves,f.dc);
            switch(f.id){
                case "grease":if(!saved)p.stances?.stagger.StaggerFor(35,.5f);break;
                case "web":if(!saved)p.stances?.stagger.StaggerFor(22,.1f);break;
                case "tentacles":
                    if(!saved)p.stances?.stagger.StaggerFor(62,.2f);
                    int dealt=SaveDamage(p,Ability.DEX,12,saved);
                    if(dealt>0)SpellHit(p,f.id,new DamageInfo(DamageDefOf.Blunt,dealt,.3f,-1,Caster));
                    break;
                case "daggers":SpellHit(p,f.id,new DamageInfo(DamageDefOf.Cut,DaggerDamage(f.rank),.4f,-1,Caster));break;
                case "cloudkill":
                    if(p.RaceProps.IsFlesh){
                        float exposure=(saved?.06f:.12f)*Mathf.Clamp01(1-p.GetStatValue(StatDefOf.ToxicResistance));
                        exposure*=p.GetComp<OriginComp>()?.CloudkillFactor ?? 1f;
                        if(exposure>0)HealthUtility.AdjustSeverity(p,HediffDefOf.ToxicBuildup,exposure);
                    }
                    break;
            }
        }
    }
    static void DrawField(SpellField f,float radius,Map map){
        Color tint=f.id switch{
            "grease"=>new(.97f,.64f,.19f,.65f),"web"=>new(.7f,.93f,1f,.85f),
            "daggers"=>new(1f,.64f,.55f,.95f),"tentacles"=>new(.68f,.27f,1f,.87f),_=>new(.51f,.91f,.17f,.8f)
        };
        var origin=f.center.ToVector3Shifted();
        for(int i=0;i<24;i++){
            float angle=i*15+(f.id=="web"?0:PowerTick*(f.id=="daggers"?1.2f:.12f));
            float r=i%3==0?radius*(.5f+.32f*Mathf.Sin(i+PowerTick*.04f)):radius*.92f;
            var pos=origin+Vector3Utility.FromAngleFlat(angle)*r;
            if(!SpellGeometry.Reaches(map,f.center,pos.ToIntVec3(),CellPolicy.VisibleField))continue;
            bool spoke=f.id=="web" && i%3==0;
            var data=FleckMaker.GetDataStatic(spoke?(origin+pos)*.5f:pos,map,FleckDefOf.LightningGlow,1f);
            data.instanceColor=tint;
            data.exactScale=f.id=="cloudkill"?new Vector3(2.7f,1f,3f):
                new Vector3(f.id=="tentacles"?.5f:.19f,1f,spoke?r*2:1.8f);
            data.rotation=angle+(spoke?0:f.id=="tentacles"?30:90);
            map.flecks.CreateFleck(data);
        }
    }
}
