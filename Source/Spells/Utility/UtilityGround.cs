using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    List<Thing> revealedTraps;
    int trapMarkEnd;
    void DrawTrapMarks(){
        if(revealedTraps==null)return;
        if(PowerTick>=trapMarkEnd){revealedTraps=null;return;}
        foreach(var trap in revealedTraps)
            if(trap?.Spawned==true && trap.Map==Find.CurrentMap && !trap.Position.Fogged(trap.Map))
                GenDraw.DrawTargetHighlight(trap);
    }
    static bool MendObject(Thing t)=>t.def.useHitPoints && t.HitPoints<t.MaxHitPoints &&
        (t.def.category==ThingCategory.Item || t is Building && t.Faction==Faction.OfPlayer);
    IEnumerable<Thing> UtilityObjects(string id,IntVec3 cell){
        var map=Caster.Map;
        foreach(var pos in GenRadial.RadialCellsAround(cell,UtilityData.Book[id].radius,true)){
            if(!pos.InBounds(map) || pos.Fogged(map) || pos!=cell && !GenSight.LineOfSight(cell,pos,map,true))continue;
            foreach(var t in pos.GetThingList(map)){
                if(id switch{
                    "mending"=>MendObject(t),
                    "stoneShape" when stonePick==1=>pos==cell && Carvable(t),
                    "stoneShape"=>t is Building && MendObject(t) && t.Stuff?.IsStuff==true &&
                        t.Stuff.stuffProps.categories.Contains(StuffCategoryDefOf.Stony),
                    "knock"=>t is Building_Door d && !d.Open,
                    "findTraps"=>t is Building_Trap,
                    "water"=>t is Fire,
                    "prestidigitation"=>t is Filth,
                    _=>t is Plant plant && !plant.Blighted && plant.Growth<1f
                })yield return t;
            }
        }
    }
    bool UtilityAim(string id,IntVec3 cell){
        var map=Caster.Map;
        if(!cell.InBounds(map) || cell.Fogged(map) || !Caster.Position.InHorDistOf(cell,GroundRange(id)) ||
            !GenSight.LineOfSight(Caster.Position,cell,map,true))return false;
        if(id=="weather")return !cell.Roofed(map);
        if(id=="goodberry")return cell.Standable(map);
        if(id=="findTraps")return true;
        // Avoid revealing a trap or other hidden object through the cursor.
        return UtilityObjects(id,cell).Any();
    }
    bool ConjureGoodberries(IntVec3 cell){
        var map=Caster.Map;
        var berries=ThingMaker.MakeThing(ThingDef.Named("RR_Goodberry"));
        berries.stackCount=10;
        // Place the whole cast together. A partial merge must never leave a free dose on failure.
        bool Empty(IntVec3 c)=>c.GetFirstItem(map)==null;
        if(!GenPlace.TryPlaceThing(berries,cell,map,ThingPlaceMode.Near,out var placed,extraValidator:Empty) &&
           !GenPlace.TryPlaceThing(berries,Caster.Position,map,ThingPlaceMode.Near,out placed,extraValidator:Empty)){
            berries.Destroy();
            return false;
        }
        var signs=map.GetComponent<SpellBursts>();
        signs.WorkAt("goodberry",placed.Position,placed.Position);
        signs.WorkSound("goodberry",placed.Position);
        return true;
    }
    void UtilityRelease(string id,IntVec3 cell,bool scroll=false){
        var map=Caster.Map;
        var signs=map.GetComponent<SpellBursts>();
        if(id=="weather"){
            map.GetComponent<SkyWard>().Apply(WeatherDef.Named(chosenWeather));
            signs.WorkAt(id,cell,cell);
            signs.WorkSound(id,cell);
            return;
        }
        var things=UtilityObjects(id,cell).Distinct().OrderBy(t=>t.Position.DistanceToSquared(cell)).ToArray();
        if(scroll && id=="growth"){
            var marked=Current.Game.GetComponent<GrowthRecord>().plants;
            things=things.Where(t=>t is Plant plant && marked.Add(plant)).ToArray();
        }
        if(id=="mending")things=things.OrderBy(t=>(float)t.HitPoints/t.MaxHitPoints).Take(1).ToArray();
        if(id=="druidcraft")things=things.OrderBy(t=>((Plant)t).Growth).Take(1).ToArray();
        if(id=="knock")things=things.Take(1).ToArray();
        string effect=id=="stoneShape" && stonePick==1?"carve":id;
        var soundAt=things.Length==1?things[0].Position:cell;
        foreach(var t in things){
            if(!t.Spawned || t.Map!=map)continue;
            var site=t.Position;
            var surface=t is Building?t.DrawPos:site.ToVector3Shifted();
            switch(id){
                case "stoneShape" when stonePick==1:t.Destroy(DestroyMode.Vanish);break;
                case "stoneShape":case "mending":
                    t.HitPoints=Math.Min(t.MaxHitPoints,t.HitPoints+(id=="mending"?20:250));break;
                case "knock":KnockOpen((Building_Door)t);break;
                case "findTraps":
                    if(trapMarkEnd<=PowerTick)revealedTraps=null;
                    revealedTraps??=new();
                    if(!revealedTraps.Contains(t))revealedTraps.Add(t);
                    trapMarkEnd=PowerTick+1800;
                    MoteMaker.ThrowText(t.DrawPos,map,t.LabelCap);
                    break;
                case "water":case "prestidigitation":t.Destroy();break;
                default:
                    var plant=(Plant)t;
                    plant.Growth=Math.Min(1f,plant.Growth+(id=="growth"?.30f:.05f));
                    break;
            }
            if(id=="findTraps")signs.Reveal(id,site.ToVector3Shifted(),found:true);
            else signs.WorkAt(effect,site,cell,surface);
        }
        if(id=="findTraps")signs.Reveal(id,cell.ToVector3Shifted(),UtilityData.Book[id].radius);
        else signs.WorkSound(effect,soundAt);
        if(things.Length==0)MoteMaker.ThrowText(cell.ToVector3Shifted(),map,DisplayText.Get("Nothing detected"));
    }
}
