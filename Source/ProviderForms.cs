using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

internal static partial class Forms
{
    // Keep only def references. Provider comps, faction AI, reproduction and
    // loot stay on real animals, never on a transformed colonist.
    static readonly Dictionary<string,PawnKindDef> kinds=new();
    static readonly HashSet<string> inferred=new();
    internal static PawnKindDef Kind(ThingDef race)=>race!=null && kinds.TryGetValue(race.defName,out var k)?k:race?.race?.AnyPawnKind;
    internal static string Provider(string id)=>id!=null && kinds.TryGetValue(id,out var k)?k.race.modContentPack?.PackageIdPlayerFacing:null;
    internal static bool NaturalVerb(Type type)=>type!=null && (typeof(Verb_MeleeAttackDamage).IsAssignableFrom(type) ||
        type.FullName=="CombatExtended.Verb_MeleeAttackCE");
    internal static bool Usable(Tool tool)=>tool?.power>0 && tool.cooldownTime>0 && tool.capacities?.Count>0 &&
        tool.Maneuvers.Any(m=>NaturalVerb(m?.verb?.verbClass));

    static void DiscoverBodies(){
        var candidates=DefDatabase<PawnKindDef>.AllDefsListForReading
            .Where(k=>k.race?.race?.Animal==true && !k.isBoss &&
                k.lifeStages?.LastOrDefault()?.bodyGraphicData is {texPath:{Length:>0}})
            .OrderByDescending(k=>k.defName==k.race.defName).ThenBy(k=>k.defName,StringComparer.Ordinal);
        foreach(var kind in candidates){
            var def=kind.race;
            string id=def.defName;
            if(Bodies.ContainsKey(id) || Creatures.Conflict(def) || def.race.body?.corePart==null ||
               def.thingClass==null || typeof(SummonedPawn).IsAssignableFrom(def.thingClass))continue;
            var spec=def.GetModExtension<FormProfile>();
            var mapped=Creatures.Mapping(def);
            if(mapped?.denyForms==true || def.modContentPack?.PackageIdPlayerFacing=="rimdnd.attributes")continue;
            bool auto=spec==null && mapped==null;
            if(auto && (def.modContentPack==null || def.modContentPack.IsOfficialMod || def.thingClass!=typeof(Pawn) ||
                !def.race.IsFlesh || Creatures.DefaultType(def)!=CreatureType.Beast || def.race.Dryad))continue;
            if(spec!=null && (spec.vitality<1 || spec.wildRank<0 || spec.wildRank>20 ||
                spec.scores!=null && (spec.scores.Count!=6 || spec.scores.Any(v=>v<1 || v>100)))){
                Log.Warning("[RimRealms] Invalid transformation profile on "+id);
                continue;
            }
            if(def.tools?.Any(Usable)!=true || !(Speed(def)>0))continue;
            // Scale on adult stats. A Thrumbo-sized animal sits near the end
            // of the druid progression. Very large modded bodies remain bounded.
            float health=Math.Clamp(def.race.baseHealthScale,.1f,8f);
            float power=Math.Clamp(kind.combatPower,0,1000);
            int rank=Creatures.BeastForm(def)?Math.Clamp((int)Math.Ceiling(Math.Max(power/30f,health*2)),2,20):0;
            int life=Math.Clamp((int)Math.Round(26*health+.12f*power),6,240);
            Bodies[id]=spec==null?(rank,life):(spec.wildRank,spec.vitality);
            kinds.Add(id,kind);
            if(auto)inferred.Add(id);
        }
    }
}
