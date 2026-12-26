using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
namespace RimDND;

public sealed partial class OriginComp
{
    internal static (string id,string name,int rank,int icon,string school,string detail)[] DivinationPages=>new (string,string,int,int,string,string)[]{
        ("arcaneEye","Arcane Eye",4,620,"Divination","Send an invisible eye up to 36 cells away. It reveals unexplored ground, creatures, traps and fires within 12 cells, even across walls. Select a sighting to visit it. The eye reveals the class details of adventurers it sees."),
        ("augury","Augury",2,621,"Divination","Read the coming day for scheduled dangers and trade, then inspect the chosen area for fires, traps and foes within 8 cells."),
        ("clairvoyance","Clairvoyance",3,622,"Divination","Listen through walls for nearby creatures. The sensor identifies creatures within 16 cells of the chosen point, their weapons, class details and current activities."),
        ("commune","Commune",5,623,"Divination","Ask three questions about the coming week. Consult your deity about threats, commerce, illness and other scheduled events. You may also seek the most wounded colonist, nearest foe or lowest spirits."),
        ("communeNature","Commune with Nature",5,624,"Divination","Learn the biome, temperature and weather. Seek exposed ore deposits and geothermal vents. Discover the nearest wild animal, the closest mature plant and the most numerous wild species."),
        ("contactPlane","Contact Other Plane",5,625,"Divination","An otherworldly mind reveals seven days of scheduled events, including factions, points and arrival methods where known. You may also inspect the ten most powerful foes on this map."),
        ("divination","Divination",4,626,"Divination","Survey seven days of scheduled events and possible threat and trade windows for this map. You can also compare the forces within 12 cells of the chosen point."),
        ("identify","Identify",1,627,"Divination","Read the workmanship of a nearby item or structure. Read its value and condition, remaining charges, fuel or food contamination. Uncover the creator, bonds and persona traits where present."),
        ("legendLore","Legend Lore",5,628,"Divination","Uncover the childhood, calling, skills and deeds of a living or dead creature. A living adventurer reveals their class details. You can also trace a work of art or relic to its maker and read the traits of a persona weapon."),
        ("locateLife","Locate Animals or Plants",2,629,"Divination","Name a species found on this map. Sense the nearest living example to the chosen point and learn how many remain."),
        ("locateCreature","Locate Creature",4,630,"Divination","Seek any known creature on this map. Choose a species, then an individual. Results are ordered by distance from the chosen point."),
        ("locateObject","Locate Object",2,631,"Divination","Seek an item lying on this map. Choose its kind to find the nearest stack and learn how many units are present. Held items are beyond your sight."),
        ("scrying","Scrying",5,632,"Divination","Seek a creature in explored territory on a loaded map. A hostile subject can resist with a Wisdom save. Success reveals its surroundings, health, allegiance, equipment and class details."),
        ("speakDead","Speak with Dead",3,633,"Necromancy","Question a nearby humanlike corpse that has not dried out. It recalls its identity, age, allegiance and vocation. Read its wounds, skills and deeds. It may remember an existing site belonging to its faction.")
    };
    internal static string DivinationClasses(string id)=>id switch{
        "arcaneEye"=>"Wizard","augury"=>"Cleric Druid Wizard","clairvoyance"=>"Bard Cleric Sorcerer Wizard",
        "commune"=>"Cleric","communeNature"=>"Druid Ranger","contactPlane"=>"Warlock Wizard",
        "divination"=>"Cleric Druid Wizard","identify"=>"Bard Wizard","legendLore"=>"Bard Cleric Wizard",
        "locateLife"=>"Bard Druid Ranger","locateCreature" or "locateObject"=>"Bard Cleric Druid Paladin Ranger Wizard",
        "scrying"=>"Bard Cleric Druid Warlock Wizard","speakDead"=>"Bard Cleric Wizard",_=>""
    };
    internal static bool DivinationSpell(string id)=>DivinationClasses(id).Length>0;
    internal static bool DivinationRitual(string id)=>id is "augury" or "commune" or "communeNature" or "contactPlane" or "divination" or "identify" or "locateLife";
    internal static int DivinationRange(string id)=>id is "identify" or "speakDead"?2:id=="legendLore"?12:36;
    bool KnownToOracle(Thing t)=>t.Spawned && !t.Position.Fogged(t.Map) &&
        (t is not Pawn p || !p.Dead && !OracleBlocked(p));
    bool OracleSubject(string id,Thing t)=>KnownToOracle(t) && (id switch{
        "identify"=>t is Building || t.def.category==ThingCategory.Item && t is not Corpse,
        "legendLore"=>t is Pawn || t is Corpse {InnerPawn:not null} || t.def.category==ThingCategory.Item && t is not Corpse || t is Building,
        "speakDead"=>t is Corpse c && c.InnerPawn?.RaceProps.Humanlike==true && c.GetRotStage()!=RotStage.Dessicated,
        _=>false
    });
    bool DivinationAim(string id,IntVec3 cell){
        var map=Caster.Map;
        if(map==null || !cell.InBounds(map) || id!="arcaneEye" && cell.Fogged(map) || !Caster.Position.InHorDistOf(cell,DivinationRange(id)))return false;
        if(id is not ("identify" or "speakDead" or "legendLore"))return true;
        return (cell==Caster.Position || GenSight.LineOfSight(Caster.Position,cell,map,true)) &&
            cell.GetThingList(map).Any(t=>OracleSubject(id,t));
    }
    static string OracleLife(Pawn p)=>$"{p.LabelShort} · {p.Faction?.Name??"Wild"} · {p.health.summaryHealth.SummaryHealthPercent:P0} · {p.equipment?.Primary?.LabelShort??"Unarmed"}";
    static string OracleHistory(Pawn p){
        var c=p.GetComp<OriginComp>();
        return $"{p.LabelShort} · {p.ageTracker.AgeBiologicalYears} years · {p.Faction?.Name??"No faction"} · {p.story?.Title??p.kindDef.label}"+
            (c?.Active==true?" · "+c.ClassLabel:"");
    }
    static string OracleItem(Thing t){
        var quality=t.TryGetQuality(out var q)?" · "+q:"";
        return t.LabelCap.ToString()+(t.Stuff==null?"":" · "+t.Stuff.label)+quality+
            (t.def.useHitPoints?$" · {t.HitPoints}/{t.MaxHitPoints} HP":"")+$" · {t.MarketValue*t.stackCount:0.#} silver";
    }
    void CastDivination(string id,IntVec3 cell,int rank){
        var map=Caster.Map;
        if(Prophecy.Oracle(id)){
            if(ShowMotion)map.GetComponent<SpellBursts>().Reveal(id,Caster.DrawPos);
            Find.WindowStack.Add(new ProphecyWindow(this,id,map,()=>{
                if(Caster.Spawned && Caster.Map==map)ReadLocal(id,cell,map);
            }));
        }else ReadLocal(id,cell,map);
    }
    void ReadLocal(string id,IntVec3 cell,Map map){
        var menu=new List<FloatMenuOption>();
        int distance(Thing t)=>cell.DistanceToSquared(t.Position);
        void visit(Thing t){
            if(t!=null && t.Spawned && t.Map==map && KnownToOracle(t) && Find.CurrentMap==map){
                CameraJumper.TryJumpAndSelect(t);
                map.GetComponent<SpellBursts>().Reveal(id,t.DrawPos,found:true);
            }
        }
        void add(string text,Thing t=null){
            Action go=null;
            if(t!=null)go=()=>visit(t);
            menu.Add(new FloatMenuOption(DisplayText.Get(text),go));
        }
        IEnumerable<Pawn> people()=>map.mapPawns.AllPawnsSpawned.Where(p=>KnownToOracle(p)).OrderBy(distance);
        IEnumerable<Thing> objects()=>map.listerThings.AllThings.Where(KnownToOracle);
        if(id=="arcaneEye")add($"New ground revealed · {EyeReveal(map,cell)} cells");
        // The eye may have just unfogged this location. Do not mark the
        // subjects of remote searches until the player chooses a result.
        float reach=id switch{"arcaneEye" or "divination"=>12,"clairvoyance"=>16,"augury"=>8,_=>0};
        map.GetComponent<SpellBursts>().Reveal(id,cell.ToVector3Shifted(),reach,quiet:Prophecy.Oracle(id));
        if(id is "identify" or "legendLore" or "speakDead"){
            foreach(var t in cell.GetThingList(map).Where(t=>OracleSubject(id,t))){
                if(t is not (Pawn or Corpse)){
                    foreach(var fact in ObjectLore(t))add(fact,t);
                    continue;
                }
                var subject=t as Pawn??((Corpse)t).InnerPawn;
                if(id=="speakDead")Testimony(subject,map,menu);
                else{
                    if(t is Pawn living)ScoutBuild(living);
                    foreach(var fact in LifeStory(subject))add(fact,t);
                }
            }
        }else if(id=="scrying"){
            ScryChoices(map,menu);
            foreach(var remote in Find.Maps.Where(m=>m!=map && m.Tile.Valid && m.Tile.Layer==map.Tile.Layer)){
                menu.Add(new FloatMenuOption(DisplayText.Get("Distant vision · "+remote.Parent.LabelCap),()=>{
                    if(!Find.Maps.Contains(remote))return;
                    var options=new List<FloatMenuOption>();
                    ScryChoices(remote,options);
                    if(options.Count>0)Find.WindowStack.Add(ChoiceMenu.Create(options));
                    else Messages.Message(DisplayText.Get("No visible subject."),MessageTypeDefOf.RejectInput,false);
                }));
            }
        }else if(id is "locateLife" or "locateObject" or "locateCreature"){
            bool individuals=id=="locateCreature";
            IEnumerable<Thing> source=individuals?people():objects().Where(t=>id=="locateObject"?
                t.def.category==ThingCategory.Item && t is not Corpse:t is Plant || t is Pawn p && p.RaceProps.Animal);
            foreach(var group in source.GroupBy(t=>t.def).OrderBy(g=>g.Key.label)){
                var list=group.OrderBy(distance).ToArray();
                var first=list[0];
                var label=$"{group.Key.LabelCap} × {list.Sum(t=>t.stackCount)}";
                if(!individuals){add(label+$" · {Math.Sqrt(distance(first)):0} cells",first);continue;}
                menu.Add(new FloatMenuOption(DisplayText.Get(label),()=>{
                    var entries=list.OfType<Pawn>().Where(p=>KnownToOracle(p) && p.Map==map)
                        .Select(p=>new FloatMenuOption(DisplayText.Get(OracleLife(p)+$" · {Math.Sqrt(distance(p)):0} cells"),()=>visit(p))).ToList();
                    if(entries.Count>0)Find.WindowStack.Add(ChoiceMenu.Create(entries));
                }));
            }
        }else if(id=="communeNature"){
            add($"{map.Biome.LabelCap} · {map.mapTemperature.OutdoorTemp:0.#} °C");
            var wild=people().Where(p=>p.RaceProps.Animal && p.Faction==null).ToArray();
            add("Current weather · "+map.weatherManager.curWeather.LabelCap);
            foreach(var deposit in objects().Where(t=>t is Mineable && t.def.building?.isResourceRock==true ||
                    t.def==ThingDefOf.SteamGeyser).GroupBy(t=>t.def).OrderBy(g=>g.Key.label)){
                var nearest=deposit.OrderBy(distance).First();
                add($"{nearest.LabelCap} × {deposit.Count()} · {Math.Sqrt(distance(nearest)):0} cells",nearest);
            }
            if(wild.Length>0){
                add("Nearest wildlife · "+wild[0].LabelShort,wild[0]);
                var herd=wild.GroupBy(p=>p.def).OrderByDescending(g=>g.Count()).First();
                add($"{herd.Key.LabelCap} × {herd.Count()}",herd.First());
            }
            var plant=objects().OfType<Plant>().Where(p=>p.Growth>=1 && !p.Blighted).OrderBy(distance).FirstOrDefault();
            if(plant!=null)add("Mature · "+plant.Label,plant);
        }else if(id=="commune"){
            var party=people().Where(p=>p.IsFreeNonSlaveColonist).ToArray();
            var injured=party.Where(p=>p.health.summaryHealth.SummaryHealthPercent<1).OrderBy(p=>p.health.summaryHealth.SummaryHealthPercent).FirstOrDefault();
            var nearest=people().FirstOrDefault(p=>p.HostileTo(Caster));
            var low=party.Where(p=>p.needs?.mood!=null).OrderBy(p=>p.needs.mood.CurLevelPercentage).FirstOrDefault();
            add(injured==null?"No wounds":"Most wounded · "+OracleLife(injured),injured);
            add(nearest==null?"No foe detected":"Nearest foe · "+OracleLife(nearest),nearest);
            add(low==null?"No mood detected":$"Lowest mood · {low.LabelShort} · {low.needs.mood.CurLevelPercentage:P0}",low);
        }else if(id=="contactPlane"){
            foreach(var p in people().Where(p=>p.HostileTo(Caster) && !p.Downed).OrderByDescending(p=>p.kindDef.combatPower).Take(10))
                add($"{p.kindDef.combatPower:0} power · "+OracleLife(p),p);
        }else{
            int radius=id=="augury"?8:id=="clairvoyance"?16:12;
            var nearby=people().Where(p=>p.Position.InHorDistOf(cell,radius)).ToArray();
            var foes=nearby.Where(p=>p.HostileTo(Caster) && !p.Downed).ToArray();
            var danger=GenRadial.RadialCellsAround(cell,radius,true).Where(c=>c.InBounds(map) && !c.Fogged(map))
                .SelectMany(c=>c.GetThingList(map)).Where(t=>t is Fire or Building_Trap).Distinct().ToArray();
            if(id=="augury")add(foes.Length+danger.Length==0?"Weal · No danger detected":$"Woe · {foes.Length} foes, {danger.Length} hazards");
            if(id=="divination")add($"{nearby.Count(p=>p.IsFreeNonSlaveColonist && !p.Downed)} standing colonists · {foes.Length} standing foes");
            foreach(var p in id is "augury" or "divination"?foes:nearby){
                if(id is "clairvoyance" or "arcaneEye")ScoutBuild(p);
                add(OracleLife(p)+(id=="clairvoyance"?" · "+(p.CurJobDef?.label??"Idle"):""),p);
            }
            if(id is "arcaneEye" or "augury")foreach(var t in danger)add(t.LabelCap,t);
        }
        if(menu.Count==0)add("Nothing detected");
        if(menu.All(m=>m.Disabled))menu.Add(new FloatMenuOption(DisplayText.Get("Close"),()=>{}));
        Find.WindowStack.Add(ChoiceMenu.Create(menu));
    }
}
