using System;
using System.Linq;
using RimWorld;
using Verse;
using UnityEngine;
using D=RimDND.DamageFamily;

namespace RimDND;
public sealed partial class OriginComp
{
    string zoneId;
    int handMode,houndAlert;
    Command_Action HandCommand()=>new(){
        defaultLabel=DisplayText.Get("Direct hand"),defaultDesc=DisplayText.Get("Move the hand and choose its next action. This does not extend its duration."),
        groupable=false,icon=DivineArt.Icon(53),action=()=>{
            void Aim(int mode)=>AimWithCaster(new TargetingParameters{
                canTargetLocations=true,canTargetPawns=false,canTargetBuildings=false,
                validator=t=>Caster.Spawned && t.Map==Caster.Map && zoneId=="arcaneHand" &&
                    !t.Cell.Fogged(t.Map) && Caster.Position.InHorDistOf(t.Cell,24) && FieldReaches(Caster.Position,t.Cell,t.Map)
            },t=>{if(zoneId=="arcaneHand"){handMode=mode;zoneCenter=t.Cell;}},onUpdateAction:t=>{if(t.IsValid)PreviewZone("arcaneHand",t.Cell);});
            Find.WindowStack.Add(ChoiceMenu.Create(new(){
                new FloatMenuOption(DisplayText.Get("Shove · damage and push"),()=>Aim(0)),
                new FloatMenuOption(DisplayText.Get("Grasp · damage and restrain"),()=>Aim(1)),
                new FloatMenuOption(DisplayText.Get("Block · halt all foes in reach without damage"),()=>Aim(2))
            }));
        }
    };
    int zoneSoundAt;
    int zoneEnd,zoneNext,zoneDC,zoneMap,zoneBlows,zoneDraw,zoneWeaponReady;
    IntVec3 zoneCenter,zoneDrift;
    bool ZoneFocused=>zoneId!=null;
    string ZoneFocusName=>ZoneFocused?Pages[DivineIndex(zoneId)].name:"";
    CombatAction ZoneDismiss()=>new(){
        Id="dismissZone",Name="End "+ZoneFocusName,Kind=TrayKind.Spells,
        Icon=Pages[DivineIndex(zoneId)].icon,CanAuto=false,Count=Remaining(zoneEnd),
        Description="Release your concentration and end this area spell.",Use=EndConcentration
    };
    void ExposeZoneSpells(){
        Scribe_Values.Look(ref handMode,"rrHandMode");
        Scribe_Values.Look(ref houndAlert,"rrHoundAlert");
        Scribe_Values.Look(ref zoneId,"rrZoneId");
        Scribe_Values.Look(ref zoneEnd,"rrZoneEnd");
        Scribe_Values.Look(ref zoneNext,"rrZoneNext");
        Scribe_Values.Look(ref zoneDC,"rrZoneDC");
        Scribe_Values.Look(ref zoneMap,"rrZoneMap");
        Scribe_Values.Look(ref zoneBlows,"rrZoneBlows");
        Scribe_Values.Look(ref zoneWeaponReady,"rrZoneWeaponReady");
        Scribe_Values.Look(ref zoneCenter,"rrZoneCenter");
        Scribe_Values.Look(ref zoneDrift,"rrZoneDrift");
    }
    static int fieldRevision;
    int checkRevision,checkTick=-1,checkMap;
    IntVec3 checkCell;
    bool cachedField;
    void EndZoneFocus(){
        FadePrism();
        if(zoneId=="antimagicField")fieldRevision++;
        zoneId=null;
    }
    void CastZone(string id,IntVec3 cell,int rank){
        EndConcentration();
        zoneId=id;
        if(id=="antimagicField")fieldRevision++;
        zoneCenter=cell;
        handMode=houndAlert=0;
        zoneMap=Caster.Map.uniqueID;
        zoneEnd=PowerTick+ZoneData.Rules[id].seconds*60;
        zoneDC=SpellDC(id);
        zoneNext=zoneDraw=PowerTick;
        zoneSoundAt=PowerTick+120;
        zoneBlows=0;
        zoneWeaponReady=0;
        if(id=="prismWall")BuildPrism();
        var delta=cell-Caster.Position;
        zoneDrift=new IntVec3(Math.Sign(delta.x),0,Math.Sign(delta.z));
        CombatFeedback.Play(id=="prismWall"?BattleCue.Prism:BattleCue.Cast,zoneCenter.ToVector3Shifted(),Caster.Map);
        TickZoneSpells();
    }
    static bool ZoneFriendly(string id)=>id is "conjureCelestial" or "conjureElemental" or "conjureFey" or "arcaneHand" or "arcaneSword" or "faerieFire" or "conjureWoodland" or "conjureMinor" or "conjureAnimals" or "guardianFaith" or "faithfulHound";
    static bool ZoneRim(string id)=>id is "wallFire" or "wallThorns" or "prismWall";
    bool InAntimagic{
        get{
            if(!Caster.Spawned)return false;
            var map=Caster.Map;
            if(checkTick==PowerTick && checkRevision==fieldRevision && checkMap==map.uniqueID && checkCell==Caster.Position)
                return cachedField;
            checkTick=PowerTick;
            checkRevision=fieldRevision;
            checkMap=map.uniqueID;
            checkCell=Caster.Position;
            foreach(var pawn in map.mapPawns.AllPawnsSpawned){
                var source=pawn.GetComp<OriginComp>();
                if(source?.zoneId=="antimagicField" && source.zoneMap==map.uniqueID && source.zoneEnd>PowerTick &&
                    Caster.Position.InHorDistOf(source.zoneCenter,ZoneRadius("antimagicField")) &&
                    FieldReaches(source.zoneCenter,Caster.Position,map))return cachedField=true;
            }
            return cachedField=false;
        }
    }
    void PreviewZone(string id,IntVec3 center){
        var map=Caster.Map;
        var radius=ZoneRadius(id);
        var cells=GenRadial.RadialCellsAround(center,radius,true).Where(c=>c.InBounds(map) &&
            (!ZoneRim(id) || !center.InHorDistOf(c,radius-1)) && (FieldReaches(center,c,map) ||
            id=="earthquake" && c.GetEdifice(map)!=null && GenSight.LineOfSight(center,c,map,true))).ToList();
        bool hazard=!ZoneFriendly(id) && cells.Any(c=>c.GetFirstPawn(map) is Pawn q && !q.HostileTo(Caster));
        GenDraw.DrawFieldEdges(cells,hazard?Color.red:Color.yellow);
    }
    void MinorElementalHit(Pawn victim){
        const string id="conjureMinor";
        if(zoneId!=id || zoneEnd<=PowerTick || zoneWeaponReady>PowerTick || !LineageReady || !Caster.Spawned ||
            zoneMap!=Caster.Map.uniqueID || !Caster.Position.InHorDistOf(victim.Position,ZoneRadius(id)) ||
            !FieldReaches(Caster.Position,victim.Position,Caster.Map))return;
        zoneWeaponReady=PowerTick+60;
        StrikeTrace(Caster.Position,victim,D.Cold,true);
        SpellHit(victim,id,new DamageInfo(DefDatabase<DamageDef>.GetNamed("Frostbite"),ZoneData.Rules[id].damage,.35f,-1,Caster));
    }
    void TickZoneSpells(){
        if(!ZoneFocused)return;
        if(!LineageReady || !Caster.Spawned || Caster.Map.uniqueID!=zoneMap || !ZoneSpell(zoneId) || !zoneCenter.InBounds(Caster.Map)){
            EndZoneFocus();return;
        }
        string id=zoneId;
        if(id=="conjureMinor")zoneCenter=Caster.Position;
        if(PowerTick>=zoneEnd){
            EndZoneFocus();
            if(id=="delayedFireball")ZonePulse(id);
            return;
        }
        if(zoneDraw<=PowerTick){
            DrawZone(id);
            zoneDraw=PowerTick+15;
        }
        if(zoneNext>PowerTick || id=="delayedFireball")return;
        if(zoneNext>zoneEnd-ZoneData.Rules[id].seconds*60 && id is "incCloud" or "flamingSphere"){
            if(id=="incCloud"){
                var delta=zoneCenter-Caster.Position;
                if(delta!=IntVec3.Zero)zoneDrift=new IntVec3(Math.Sign(delta.x),0,Math.Sign(delta.z));
                else if(zoneDrift==IntVec3.Zero)zoneDrift=IntVec3.North;
            }
            var dir=zoneDrift;
            if(id=="flamingSphere"){
                var foe=Caster.Map.mapPawns.AllPawnsSpawned.Where(p=>!p.Downed && p.HostileTo(Caster) &&
                    p.Position.InHorDistOf(zoneCenter,6) && FieldReaches(zoneCenter,p.Position,Caster.Map))
                    .OrderBy(p=>p.Position.DistanceToSquared(zoneCenter)).FirstOrDefault();
                var delta=foe==null?IntVec3.Zero:foe.Position-zoneCenter;
                dir=new IntVec3(Math.Sign(delta.x),0,Math.Sign(delta.z));
            }
            if(FieldReaches(zoneCenter,zoneCenter+dir,Caster.Map))zoneCenter+=dir;
        }
        zoneNext=PowerTick+120;
        ZonePulse(id);
    }
    void DrawZone(string id){
        if(id=="prismWall")return;
        var color=ZoneFamily(id) switch{
            D.Fire=>new Color(1,.29f,.05f,.86f),D.Cold=>new Color(.43f,.85f,1,.85f),
            D.Poison or D.Slashing or D.Piercing=>new Color(.4f,.9f,.22f,.82f),
            D.Radiant=>new Color(1,.85f,.38f,.91f),_=>new Color(.75f,.59f,1,.81f)};
        DrawFieldRing(zoneCenter,ZoneRadius(id),ZoneRim(id),color);
    }
    void DrawFieldRing(IntVec3 zoneCenter,float radius,bool rim,Color color){
        var map=Caster.Map;
        var pos=zoneCenter.ToVector3Shifted();
        int segments=rim?32:16;
        for(int i=0;i<segments;i++){
            float angle=360f*i/segments+(rim?0:PowerTick*.12f);
            var site=i==0&&!rim?pos:pos+Vector3Utility.FromAngleFlat(angle)*(radius-.3f);
            if(!FieldReaches(zoneCenter,site.ToIntVec3(),map) || site.ToIntVec3().Fogged(map))continue;
            var f=FleckMaker.GetDataStatic(site,map,FleckDefOf.LightningGlow,1f);
            f.instanceColor=color;
            f.exactScale=rim?new Vector3(.94f,1,.4f):new Vector3(.55f,1,.29f);
            f.rotation=angle;
            map.flecks.CreateFleck(f);
        }
    }
    void ZonePulse(string id){
        if(id=="prismWall"){PrismPulse();return;}
        var map=Caster.Map;
        var center=zoneCenter;
        var rule=ZoneData.Rules[id];
        var cells=GenRadial.RadialCellsAround(center,rule.radius,true).Where(c=>c.InBounds(map) &&
            (!ZoneRim(id) || !center.InHorDistOf(c,rule.radius-1)) && (FieldReaches(center,c,map) ||
            id=="earthquake" && c.GetEdifice(map)!=null && GenSight.LineOfSight(center,c,map,true))).ToArray();
        bool single=id is "guardianFaith" or "faithfulHound" or "arcaneHand" or "arcaneSword" or "conjureFey" or "conjureElemental";
        if(id=="arcaneHand" && handMode==2)single=false;
        if(id=="faithfulHound"){
            RevealHidden(false,center);
            var intruder=map.mapPawns.AllPawnsSpawned.FirstOrDefault(q=>!q.Downed && q.HostileTo(Caster) &&
                q.Position.InHorDistOf(center,10) && !q.Position.Fogged(map) && FieldReaches(center,q.Position,map));
            if(intruder!=null && houndAlert<=PowerTick && Caster.Faction==Faction.OfPlayer){
                Messages.Message(DisplayText.Get("Faithful Hound warns of "+intruder.LabelShort+"."),intruder,MessageTypeDefOf.ThreatSmall,false);
                houndAlert=zoneEnd;
            }
        }
        bool sculpt=Pages[DivineIndex(id)].school=="Evocation";
        var victims=cells.SelectMany(c=>c.GetThingList(map)).OfType<Pawn>().Distinct()
            .Where(p=>!p.Dead && (!ZoneFriendly(id) || !p.Downed && p.HostileTo(Caster)) && !(sculpt && Sculpted(p)))
            .OrderBy(p=>p==Caster).ThenBy(p=>center.DistanceToSquared(p.Position)).Take(single?1:int.MaxValue).ToArray();
        if(id=="conjureCelestial"){
            var patient=cells.SelectMany(c=>c.GetThingList(map)).OfType<Pawn>()
                .Where(q=>Friendly(q) && WorstWound(q)!=null).OrderBy(q=>q.health.summaryHealth.SummaryHealthPercent).FirstOrDefault();
            if(patient!=null && HealWounds(patient,10))CombatFeedback.Play(BattleCue.Heal,patient.DrawPos,map,false);
        }
        if(id=="earthquake"){
            var structures=cells.Select(c=>c.GetEdifice(map)).Where(b=>b!=null && b.def.useHitPoints).Distinct().ToArray();
            foreach(var b in structures)if(b.Spawned)b.TakeDamage(new DamageInfo(DamageDefOf.Blunt,80,.45f,-1,Caster));
        }
        if(id is "sleetStorm" or "darkness")foreach(var c in cells)GasUtility.AddGas(c,map,GasType.BlindSmoke,180);
        if(id=="darkness")return;
        if(rule.type==D.Fire && id!="flamingSphere")foreach(var tile in cells)
            if(Rand.Chance(.07f))FireUtility.TryStartFireIn(tile,map,.33f,Caster);
        if(id=="delayedFireball")CombatFeedback.Play(BattleCue.Meteor,center.ToVector3Shifted(),map);
        string effect=id;
        D kind=rule.type;
        DamageDef wound=kind switch{
            D.Acid=>DefDatabase<DamageDef>.GetNamed("AcidBurn"),D.Lightning=>DamageDefOf.Burn,
            D.Slashing=>DamageDefOf.Cut,D.Piercing=>DamageDefOf.Stab,D.Fire=>DamageDefOf.Burn,
            D.Cold=>DefDatabase<DamageDef>.GetNamed("Frostbite"),D.Radiant=>RadiantDamage,_=>DamageDefOf.Blunt};
        bool sounded=single || id=="delayedFireball" || zoneSoundAt>PowerTick;
        foreach(var p in victims){
            if(!p.Spawned || p.Map!=map || p.Dead || id=="spikeGrowth" && p.pather?.Moving!=true)continue;
            var other=p.GetComp<OriginComp>();
            if(id=="antimagicField"){
                if(other!=null && other!=this){
                    other.CancelCast();
                    other.EndConcentration();
                }
                continue;
            }
            if(id=="stinkCloud" && (!p.RaceProps.IsFlesh || other?.CloudkillFactor==0 || p.GetStatValue(StatDefOf.ToxicResistance)>=1))continue;
            bool saved=rule.save.HasValue && SpellSaved(id,p,false,zoneDC);
            if(!saved && !p.Downed){
                switch(id){
                    case "faerieFire":
                        if(other!=null){
                            other.guideEnd=Math.Max(other.guideEnd,PowerTick+120);
                            other.cloakEnd=other.disguiseUntil=other.psychicVeilEnd=0;
                            other.Invalidate();
                        }
                        if(p.IsPsychologicallyInvisible())InvisibilityUtility.GetInvisibilityComp(p)?.DisruptInvisibility();
                        break;
                    case "arcaneHand":
                        if(other!=null && handMode==0)ApplyBlow(other,"Push");
                        else other?.ApplyControl(handMode==1?Condition.Restrained:Condition.Halted,120,Caster);
                        break;
                    case "conjureFey":other?.ApplyControl(Condition.Stunned,60,Caster);break;
                    case "conjureElemental":other?.ApplyControl(Condition.Restrained,120,Caster);break;
                    case "reverseGravity":other?.ApplyControl(Condition.Prone,90,Caster);break;
                    case "sleetStorm":case "earthquake":other?.ApplyControl(Condition.Prone,60,Caster);break;
                    case "stinkCloud":other?.ApplyControl(Condition.Stunned,60,Caster);break;
                    case "conjureWoodland":case "wallThorns":other?.ApplyControl(Condition.Halted,60,Caster);break;
                    case "spikeGrowth":case "insectPlague":case "conjureMinor":p.stances?.stagger.StaggerFor(120,.5f);break;
                }
            }
            if(rule.damage<=0 || id=="conjureMinor" || id=="arcaneHand" && handMode==2)continue;
            // Give a wave one impact, never a simultaneous sound per target.
            StrikeTrace(center,p,kind,single || !sounded);
            if(!sounded){zoneSoundAt=PowerTick+240;sounded=true;}
            int dealt=SaveDamage(p,rule.save,rule.damage,saved);
            if(dealt>0)SpellHit(p,effect,new DamageInfo(wound,dealt,id=="arcaneSword"?.9f:.35f,-1,Caster));
            if(id=="guardianFaith" && ++zoneBlows>=3)EndZoneFocus();
        }
    }
}
