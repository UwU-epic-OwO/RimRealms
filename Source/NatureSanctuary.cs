using System.Linq;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using RimWorld;
using UnityEngine;
using Verse;
using D=RimDND.DamageFamily;

namespace RimDND;

public sealed partial class OriginComp
{
    // Derived map index. Recreate it from saved pawn state on spawn. No faction-wide scan per injury.
    static readonly ConditionalWeakTable<Map,List<OriginComp>> shelters=new();
    void RegisterShelter(){
        if(sanctuaryMap<0 || !Caster.Spawned || Caster.Map.uniqueID!=sanctuaryMap)return;
        var active=shelters.GetOrCreateValue(Caster.Map);
        if(!active.Contains(this))active.Add(this);
    }
    const int SanctuaryRadius=4;
    int sanctuaryMap=-1,sanctuaryDraw;
    IntVec3 sanctuaryCenter;
    static readonly Color SanctuaryColor=new(.29f,.92f,.54f,.84f);

    D BiomeWard(){
        string biome=Caster.Map.Biome.defName.ToLowerInvariant();
        return biome.Contains("ice") || biome.Contains("tundra") || biome.Contains("boreal")?D.Cold:
            biome.Contains("desert") || biome.Contains("arid")?D.Fire:
            biome.Contains("swamp") || biome.Contains("tropical")?D.Acid:D.Lightning;
    }
    bool SanctuarySite(IntVec3 cell)=>Caster.Spawned && Caster.Position.InHorDistOf(cell,12) &&
        FieldReaches(Caster.Position,cell,Caster.Map) && !cell.Fogged(Caster.Map);
    void AimSanctuary(){
        var map=Caster.Map;
        Find.Targeter.BeginTargeting(new TargetingParameters{
            canTargetLocations=true,canTargetPawns=false,canTargetBuildings=false,
            validator=t=>t.Map==map && Caster.Map==map && SanctuarySite(t.Cell)
        },t=>{if(Caster.Map==map)PlaceSanctuary(t.Cell);},highlightAction:null,targetValidator:null,onUpdateAction:t=>{
            if(!Caster.Spawned || Caster.Map!=map || map!=Find.CurrentMap)return;
            GenDraw.DrawRadiusRing(Caster.Position,12);
            if(t.IsValid && SanctuarySite(t.Cell))
                GenDraw.DrawFieldEdges(GenRadial.RadialCellsAround(t.Cell,SanctuaryRadius,true)
                    .Where(c=>FieldReaches(t.Cell,c,map) && !c.Fogged(map)).ToList(),SanctuaryColor);
        });
    }
    bool PlaceSanctuary(IntVec3 cell){
        if(NatureProblem("natureSanctuary")!=null || !SanctuarySite(cell) || !SpendShape())return false;
        sanctuaryMap=Caster.Map.uniqueID;
        sanctuaryCenter=cell;
        sanctuaryDraw=0;
        (natureReady??=new())["natureSanctuary"]=PowerTick+1800;
        RegisterShelter();
        Cue(BattleCue.Grace);
        return true;
    }
    // The cooldown and field expire together. Resolve occupants at hit time.
    int SanctuaryEnd=>natureReady!=null && natureReady.TryGetValue("natureSanctuary",out int end)?end:0;
    int SanctuaryUntil(){
        if(!Caster.Spawned || Caster.Faction==null || !shelters.TryGetValue(Caster.Map,out var active))return 0;
        int until=0;
        for(int i=active.Count-1;i>=0;i--){
            var source=active[i];
            var pawn=source.Caster;
            if(!pawn.Spawned || pawn.Map!=Caster.Map || source.sanctuaryMap!=Caster.Map.uniqueID || source.SanctuaryEnd<=PowerTick){
                active.RemoveAt(i);
                continue;
            }
            if(pawn.Faction!=Caster.Faction || source.SanctuaryEnd<=until || !Caster.Position.InHorDistOf(source.sanctuaryCenter,SanctuaryRadius) ||
                pawn.HostileTo(Caster) || !FieldReaches(source.sanctuaryCenter,Caster.Position,Caster.Map))continue;
            until=source.SanctuaryEnd;
        }
        return until;
    }
    void TickSanctuary(){
        if(sanctuaryMap<0 || sanctuaryDraw>PowerTick)return;
        if(!Caster.Spawned || sanctuaryMap!=Caster.Map.uniqueID || SanctuaryEnd<=PowerTick){
            if(Caster.Spawned && shelters.TryGetValue(Caster.Map,out var list))list.Remove(this);
            sanctuaryMap=-1;
            return;
        }
        DrawFieldRing(sanctuaryCenter,SanctuaryRadius,false,SanctuaryColor);
        sanctuaryDraw=PowerTick+15;
    }
}
