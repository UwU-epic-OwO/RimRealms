using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class SpellStructure:Building
{
    internal int expires;
    internal string ward;
    internal Pawn author;
    internal int pulse,alert,trigger,writer,dc;
    internal string payload,writerName;
    public override void ExposeData(){
        base.ExposeData();
        ExposeIllusion();
        Scribe_Values.Look(ref expires,"rrMagicDeadline");
        Scribe_Values.Look(ref ward,"rrWard");
        Scribe_References.Look(ref author,"rrWardCaster");
        Scribe_Values.Look(ref pulse,"rrWardPulse");
        Scribe_Values.Look(ref trigger,"rrInscriptionTrigger");
        Scribe_Values.Look(ref writer,"rrInscriptionWriter");
        Scribe_Values.Look(ref writerName,"rrInscriptionName");
        Scribe_Values.Look(ref dc,"rrInscriptionDC");
        Scribe_Values.Look(ref payload,"rrInscriptionPayload");
        Scribe_Values.Look(ref alert,"rrWardAlert");
    }
    public override void SpawnSetup(Map map,bool respawningAfterLoad){
        base.SpawnSetup(map,respawningAfterLoad);
        if(ward=="guardsWards")map.GetComponent<DoorSeals>().Track(this);
    }
    public override void DeSpawn(DestroyMode mode=DestroyMode.Vanish){
        if(ward=="guardsWards")Map.GetComponent<DoorSeals>().Forget(this);
        if(Spawned && Map==Find.CurrentMap)Map.GetComponent<SpellBursts>().CloseSeal(this);
        base.DeSpawn(mode);
    }
    protected override void Tick(){
        base.Tick();
        ExpireMagic();
        if(Spawned && ward!=null && GenTicks.TicksGame>=pulse){
            pulse=GenTicks.TicksGame+(ward is "glyph" or "symbol"?(trigger==2?6:15):60);
            OriginComp.WardPulse(this);
        }
    }
    internal void ExpireMagic(){
        if(Spawned && GenTicks.TicksGame>=expires)Destroy(DestroyMode.Vanish);
    }
    public override string GetInspectString(){
        int left=Math.Max(0,expires-GenTicks.TicksGame);
        string rune=ward is "symbol" or "glyph"?((trigger switch{1=>"Group",2=>"Casting foe",_=>"First foe"})+" · "+
            (payload switch{"magicMissile"=>"Magic Missile","thunderwave"=>"Thunderwave",_=>ward=="symbol"?"Pain":"Radiance"})+"\n"):"";
        return ((ward==null?"":OriginComp.WardLabel(ward)+"\n")+rune+base.GetInspectString()+"\nFades in "+(left>=2500?(left/2500f).ToString("0.#")+" colony hours":(left+59)/60+"s")).Trim();
    }
}

public sealed partial class OriginComp
{
    int windCover,sanctumCover,hallowCover;
    void ExposeWardCover(){
        ExposeInscription();
        Scribe_Values.Look(ref windCover,"rrWindCover");
        Scribe_Values.Look(ref sanctumCover,"rrSanctumCover");
        Scribe_Values.Look(ref hallowCover,"rrHallowCover");
    }
    internal static int WardRadius(string id)=>id switch{
        "minorIllusion"=>4,"silentImage"=>6,"majorImage"=>10,"mislead"=>8,"programmedIllusion"=>8,"projectImage"=>12,"hallucinatoryTerrain"=>5,"mirageArcane"=>8,
        "alarm"=>10,"sanctum"=>8,"hallow"=>8,"tinyHut"=>4,"glyph"=>2,"symbol"=>6,"forbiddance"=>8,
        "guardsWards"=>5,"magicMouth"=>6,"windWall"=>4,_=>0
    };
    internal static string WardLabel(string id)=>Pages[DivineIndex(id)].name+" · "+WardRadius(id)+" cells";
    internal static void WardPulse(SpellStructure anchor){
        string id=anchor.ward;
        // Existing saves retain the single-cell rune until its original deadline.
        if(id=="tinyHut"){
            if(anchor.author?.Faction==Faction.OfPlayer)HutPulse(anchor,ref anchor.alert);
            return;
        }
        if(ImageSpell(id) || id=="magicMouth"){PulseImage(anchor);return;}
        var caster=anchor.author;
        var map=anchor.Map;
        int now=PowerTick;
        var group=GenRadial.RadialDistinctThingsAround(anchor.Position,map,WardRadius(id),true).OfType<Pawn>()
            .Where(p=>p.Spawned && !p.Dead && SpellGeometry.Reaches(map,anchor.Position,p.Position,CellPolicy.Exposed))
            .ToArray();
        if(id is "symbol" or "glyph"){FireRune(anchor,group);return;}
        if(caster==null || caster.Destroyed || caster.Faction!=Faction.OfPlayer)return;
        if(id is "alarm" or "magicMouth"){
            if(anchor.alert>now)return;
            var found=group.FirstOrDefault(p=>id=="alarm"?p.HostileTo(caster):p.Faction!=Faction.OfPlayer && !p.HostileTo(caster) && p.RaceProps.Humanlike);
            if(found==null)return;
            Messages.Message(DisplayText.Get((id=="alarm"?"Alarm · ":"Magic Mouth · ")+found.LabelShortCap+" approaches."),found,
                id=="alarm"?MessageTypeDefOf.ThreatSmall:MessageTypeDefOf.NeutralEvent,false);
            anchor.alert=now+1800;
            map.GetComponent<SpellBursts>().TriggerSeal(anchor);
            return;
        }
        foreach(var p in group){
            var target=p.GetComp<OriginComp>();
            if(target==null)continue;
            if(p.HostileTo(caster) && !p.Downed){
                if(id=="guardsWards"){
                    if(anchor.trigger==0)p.stances?.stagger.StaggerFor(75,.4f);
                    else if(anchor.alert<=now && !target.RollSave(caster.thingIDNumber,caster.LabelShort,Ability.WIS,anchor.dc>0?anchor.dc:15,"Guards and Wards")){
                        int before=target.haltEnd;
                        target.ApplyControl(Condition.Halted,180,caster);
                        if(target.haltEnd>before)map.GetComponent<SpellBursts>().RuneContact(anchor.Position,p,id);
                    }
                }
                if(id=="forbiddance" && WardedFoe(p,true)){
                    if(id=="forbiddance" && anchor.alert>now)continue;
                    bool saved=target.RollSave(caster.thingIDNumber,caster.LabelShort,Ability.DEX,15,Pages[DivineIndex(id)].name,spell:true);
                    int damage=SaveDamage(p,Ability.DEX,18,saved);
                    if(damage==0)continue;
                    map.GetComponent<SpellBursts>().RuneContact(anchor.Position,p,id);
                    using(TypedResistance.Spell(p,caster,RadiantDamage,"sacred"))
                        p.TakeDamage(new DamageInfo(RadiantDamage,damage,.3f,-1,caster));
                }
                continue;
            }
            if(p.Faction!=caster.Faction || p.HostileTo(caster))continue;
            switch(id){
                case "windWall":target.windCover=now+75;break;
                case "sanctum":target.sanctumCover=now+75;break;
                case "hallow":
                    target.hallowCover=now+75;
                    if(p.MentalState is CombatMind mind)mind.CheckEnd();
                    break;
            }
        }
        if(id=="forbiddance" && anchor.alert<=now)anchor.alert=now+180;
        else if(id=="guardsWards" && anchor.trigger==1 && anchor.alert<=now)anchor.alert=now+360;
    }

    static (string id,string name,int rank,int icon,string school,string detail)[] StructurePages=>new (string,string,int,int,string,string)[]{
        ("light","Light",0,600,"Evocation","A mote of blue light hovers where you point. It sheds light within 8 cells without fuel or electricity."),
        ("dancingLights","Dancing Lights",0,601,"Illusion","Four blue lights appear 2 cells north, east, south and west of the chosen point. Each sheds light within 6 cells."),
        ("daylight","Daylight",3,602,"Evocation","Conjure a miniature sun that sheds bright light within 17 cells. Walls block its rays."),
        ("continualFlame","Continual Flame",2,603,"Evocation","A floating flame lights the surrounding 12 cells for a colony year. It burns without heat, smoke or fuel."),
        ("wallStone","Wall of Stone",5,604,"Evocation","Raise a line of five solid stone panels with 360 durability each. The wall stands across your line of sight. Leave room to walk around it."),
        ("wallIce","Wall of Ice",6,605,"Evocation","Seven solid ice panels rise across your line of sight. Each has 180 durability. The wall must leave a route around it."),
        ("wallForce","Wall of Force",5,606,"Evocation","A barrier of force rises across your line of sight. Each of its five solid panels has 2,400 durability. Leave room to walk around it."),
        ("alarm","Alarm",1,640,"Abjuration","A watch rune warns you when a hostile creature is visible within 10 cells. It sounds at most once every 30 seconds."),
        ("sanctum","Private Sanctum",4,641,"Abjuration","A rune conceals allies within 8 visible cells from magical scans and thought reading."),
        ("hallow","Hallow",5,642,"Abjuration","Consecrate an area. Allies within 8 visible cells shake off magical fear and charm and cannot be frightened or charmed."),
        ("tinyHut","Tiny Hut",3,643,"Evocation","Conjure an indestructible bedroll on two clear cells. Select an undrafted pawn and right-click the hut to rest without giving up their usual bed. It shields one sleeper from attacks, including explosions. Psychic damage still reaches them.\n\nAllies within 4 visible cells stay at 21°C, take half ranged damage and gain 15 temporary HP every 6 seconds. Each grant lasts 12 seconds."),
        ("glyph","Glyph of Warding",3,644,"Abjuration","Inscribe a trap within 2 cells of its intended victims. Choose a trigger and a burst of 72 radiant damage, halved on a Dexterity save, or store a prepared attack for one additional rank 1 slot. The first activation consumes the rune."),
        ("forbiddance","Forbiddance",6,645,"Abjuration","Block local teleport arrivals and Arcane Gates within 8 cells. Every 3 seconds, hostile summons, Aberrations, Celestials, Elementals, Fey, Fiends and Undead within 8 visible cells take 18 radiant damage. A DC 15 Dexterity save halves the damage."),
        ("guardsWards","Guards and Wards",6,646,"Abjuration","Seal doors within 5 cells against outsiders. Select the rune to slow intruders or test their Wisdom every 6 seconds, halting them for 3 seconds on a failure."),
        ("magicMouth","Magic Mouth",2,647,"Illusion","Set a message on the rune. Choose whose arrival within 6 visible cells makes it speak, and whether to address the colony or a chosen listener. It speaks at most once every 30 seconds."),
        ("windWall","Wind Wall",3,648,"Evocation","A ring of wind shields allies within 4 visible cells, halving damage from hostile ranged attacks.")
    };
    static bool StructureSpell(string id)=>WardRadius(id)>0 || id is "light" or "dancingLights" or "daylight" or "continualFlame" or "wallStone" or "wallIce" or "wallForce";
    static string StructureClasses(string id)=>id switch{
        _ when ImageSpell(id)=>ControlClasses(id),
        "light"=>"Bard Cleric Sorcerer Wizard",
        "dancingLights"=>"Bard Sorcerer Wizard",
        "daylight"=>"Cleric Druid Paladin Ranger Sorcerer",
        "continualFlame"=>"Cleric Druid Wizard",
        "wallStone"=>"Druid Sorcerer Wizard",
        "wallIce" or "wallForce"=>"Wizard",
        "alarm"=>"Ranger Wizard",
        "sanctum"=>"Wizard",
        "hallow"=>"Cleric",
        "tinyHut"=>"Bard Wizard",
        "glyph"=>"Bard Cleric Wizard",
        "symbol"=>"Bard Cleric Druid Wizard",
        "forbiddance"=>"Cleric",
        "guardsWards"=>"Bard Wizard",
        "magicMouth"=>"Bard Wizard",
        "windWall"=>"Druid Ranger",
        _=>""
    };
    static bool SolidPanel(string id)=>id is "wallStone" or "wallIce" or "wallForce";
    static int StructureRange(string id)=>ImageSpell(id)?ControlRange(id):SolidPanel(id) || id=="daylight"?24:12;
    static int StructureTicks(string id)=>id switch{
        "programmedIllusion"=>60000,_ when ImageSpell(id)=>ControlSeconds(id)*60,
        "alarm" or "tinyHut"=>20000,"windWall"=>1800,_ when WardRadius(id)>0=>60000,
        "light"=>2500,"dancingLights"=>1800,"daylight"=>15000,"continualFlame"=>3600000,
        "wallStone"=>2500,"wallIce"=>1800,_=>1200
    };
    static string StructureDuration(string id)=>ImageSpell(id)?ControlDuration(id):StructureTicks(id) switch{
        20000=>"8 colony hours",60000=>"24 colony hours",2500=>"1 colony hour",15000=>"6 colony hours",3600000=>"1 colony year",1800=>"30 seconds",_=>"20 seconds"
    };
    static ThingDef StructureDef(string id)=>ThingDef.Named("RimRealms_Structure_"+(id!="tinyHut" && WardRadius(id)>0?"rune":id));
    List<IntVec3> SpellFootprint(string id,IntVec3 aim){
        if(id=="tinyHut")return GenAdj.OccupiedRect(aim,Rot4.South,StructureDef(id).size).Cells.ToList();
        if(id=="dancingLights")return GenAdj.CardinalDirections.Select(d=>aim+d*2).ToList();
        if(!SolidPanel(id))return new List<IntVec3>{aim};
        var dir=aim-Caster.Position;
        var step=Math.Abs(dir.x)>Math.Abs(dir.z)?IntVec3.North:IntVec3.East;
        int r=id=="wallIce"?3:2;
        return Enumerable.Range(-r,2*r+1).Select(i=>aim+step*i).ToList();
    }
    // A local walkable bypass is required for every neighboring floor tile.
    // A door, diagonal squeeze or a route across the entire map is not a bypass.
    static bool WallBypass(List<IntVec3> cells,IntVec3 center,Map map){
        var border=new HashSet<IntVec3>();
        bool floor(IntVec3 c)=>c.InBounds(map) && !cells.Contains(c) && c.Walkable(map) && c.GetEdifice(map) is not Building_Door;
        foreach(var c in cells)foreach(var dir in GenAdj.CardinalDirections){
            var next=c+dir;
            if(!next.InBounds(map) || next.GetEdifice(map) is Building_Door)return false;
            if(floor(next))border.Add(next);
        }
        if(border.Count<2)return false;
        var start=border.First();
        var checkedCells=new HashSet<IntVec3>{start};
        var queue=new Queue<IntVec3>();
        queue.Enqueue(start);
        while(queue.Count>0){
            var c=queue.Dequeue();
            border.Remove(c);
            if(border.Count==0)return true;
            foreach(var dir in GenAdj.CardinalDirections){
                var next=c+dir;
                if(next.InHorDistOf(center,7) && checkedCells.Add(next) && floor(next))queue.Enqueue(next);
            }
        }
        return false;
    }
    bool StructureAim(string id,IntVec3 cell){
        if(!StructureSpell(id) || !Caster.Spawned || !cell.IsValid || !cell.InBounds(Caster.Map) ||
            !Caster.Position.InHorDistOf(cell,StructureRange(id)))return false;
        var map=Caster.Map;
        var cells=SpellFootprint(id,cell);
        foreach(var c in cells){
            if(!c.InBounds(map) || c.Fogged(map) || !c.Standable(map) || c.GetEdifice(map)!=null ||
                !GenSight.LineOfSight(Caster.Position,c,map,true) || c.GetThingList(map).Any(t=>t is not Mote &&
                    (SolidPanel(id) || t is not Filth && !(t is Plant plant && !plant.def.plant.IsTree && plant.def.passability==Traversability.Standable))))return false;
        }
        if(id=="tinyHut")return !GenSpawn.WouldWipeAnythingWith(cell,Rot4.South,StructureDef(id),map,_=>true);
        return !SolidPanel(id) || WallBypass(cells,cell,map);
    }
    void StructurePreview(string id,IntVec3 cell){
        if(!Caster.Spawned || !cell.IsValid || !cell.InBounds(Caster.Map))return;
        var cells=SpellFootprint(id,cell).Where(c=>c.InBounds(Caster.Map)).ToList();
        if(WardRadius(id)>0){
            using var preview=SpellGeometry.Preview();
            GenDraw.DrawFieldEdges(SpellGeometry.Disc(Caster.Map,cell,WardRadius(id),buffer:preview.Cells),Color.cyan);
        }
        if(cells.Count>0)GenDraw.DrawFieldEdges(cells,StructureAim(id,cell)?Color.cyan:Color.red);
    }
    void CastStructure(string id,IntVec3 cell,int rank){
        if(!StructureAim(id,cell))return;
        var def=StructureDef(id);
        var signs=Caster.Map.GetComponent<SpellBursts>();
        if(id=="tinyHut"){
            var hut=(TinyHut)ThingMaker.MakeThing(def);
            hut.expires=PowerTick+StructureTicks(id);
            hut.SetFaction(Caster.Faction);
            GenSpawn.Spawn(hut,cell,Caster.Map,Rot4.South);
            signs.PlaceSeal(hut,id,cell);
            signs.SealSound(id,cell);
            return;
        }
        foreach(var c in SpellFootprint(id,cell)){
            var piece=(SpellStructure)ThingMaker.MakeThing(def);
            piece.expires=PowerTick+StructureTicks(id);
            if(WardRadius(id)>0){piece.ward=id;piece.author=Caster;}
            if(id=="guardsWards")piece.dc=SpellDC(id);
            if(id is "glyph" or "symbol"){
                piece.trigger=runeTrigger;piece.payload=runePayload;
                piece.writer=Caster.thingIDNumber;piece.writerName=Caster.LabelShort;piece.dc=SpellDC(id);
                if(runePayload!=null)PaySlot(1);
                piece.author=null;
            }
            GenSpawn.Spawn(piece,c,Caster.Map);
            if(ImageSpell(id))CreateImage(piece);
            if(id=="magicMouth")piece.when=1;
            if(SolidPanel(id))signs.WorkAt(id,c,cell);
            else signs.PlaceSeal(piece,id,cell);
        }
        if(SolidPanel(id))signs.WorkSound(id,cell);
        else signs.SealSound(id,cell);
    }
}
