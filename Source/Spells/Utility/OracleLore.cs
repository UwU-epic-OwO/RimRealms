using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimDND;
public sealed partial class OriginComp
{
    bool OraclePierces=>ThirdEyeOpen || UtilityActive("trueSeeing") || FeatOn("Boon of Truesight") || build?.Selected("Witch Sight")==true;
    bool OracleBlocked(Pawn pawn)=>pawn.GetComp<OriginComp>()?.DivinationHidden==true && !OraclePierces;

    static IEnumerable<string> ObjectLore(Thing item){
        yield return OracleItem(item);
        if(item.TryGetComp<CompArt>() is CompArt art && art.Active){
            if(!art.Title.NullOrEmpty())yield return "Title · "+art.Title;
            yield return "Creator · "+art.AuthorName;
        }
        if(ModsConfig.IdeologyActive && item.StyleSourcePrecept is Precept_Relic relic)
            yield return "Sacred relic · "+relic.LabelCap;
        if(item.TryGetComp<CompBiocodable>() is {Biocoded:true} bond)
            yield return "Bound to · "+bond.CodedPawnLabel;
        if(ModsConfig.RoyaltyActive && item.TryGetComp<CompBladelinkWeapon>()?.TraitsListForReading is {Count:>0} traits)
            foreach(var trait in traits)yield return "Persona · "+trait.LabelCap;
        if(item.TryGetComp<CompApparelReloadable>() is CompApparelReloadable device)
            yield return $"Charges · {device.RemainingCharges} / {device.MaxCharges}";
        if(item.TryGetComp<CompRefuelable>() is CompRefuelable fuel)
            yield return $"Fuel · {fuel.FuelPercentOfMax:P0}";
        if(item.TryGetComp<CompFoodPoisonable>() is {PoisonPercent:>0} poison)
            yield return $"Contamination · {poison.PoisonPercent:P0}";
        if(item.TryGetComp<CompRottable>() is CompRottable decay)
            yield return "Preservation · "+decay.Stage;
    }

    static IEnumerable<string> LifeStory(Pawn p){
        yield return OracleHistory(p);
        if(p.story?.Childhood is BackstoryDef child)yield return "Childhood · "+child.TitleCapFor(p.gender);
        if(p.story?.Adulthood is BackstoryDef adult)yield return "Adulthood · "+adult.TitleCapFor(p.gender);
        if(p.records!=null){
            int kills=p.records.GetAsInt(RecordDefOf.Kills);
            int tended=p.records.GetAsInt(RecordDefOf.TimesTendedOther);
            if(kills>0 || tended>0)yield return $"Life’s deeds · {kills} kills · {tended} patients tended";
        }
        if(p.skills!=null){
            var best=p.skills.skills.Where(s=>!s.TotallyDisabled).OrderByDescending(s=>s.Level).Take(2);
            foreach(var skill in best)yield return $"Talent · {skill.def.LabelCap} {skill.Level}";
        }
    }

    // Keep leads stable for a given informant and destination. Never manufacture a quest,
    // expose secret site parts, or advance the storyteller's RNG on repeat readings.
    static bool KnowsLead(int person,int site)=>((uint)Gen.HashCombineInt(person,site)%4)==0;
    static Site SiteLead(Pawn p,Map map){
        if(p.Faction==null || !map.Tile.Valid)return null;
        return Find.WorldObjects.Sites.Where(s=>s.Spawned && s.sitePartsKnown && s.Faction==p.Faction &&
            s.Tile.Valid && s.Tile.Layer==map.Tile.Layer && s.Tile!=map.Tile && KnowsLead(p.thingIDNumber,s.ID))
            .OrderBy(s=>Find.WorldGrid.ApproxDistanceInTiles(map.Tile,s.Tile)).FirstOrDefault();
    }
    static void Testimony(Pawn p,Map map,List<FloatMenuOption> menu){
        foreach(var fact in LifeStory(p))menu.Add(new FloatMenuOption(DisplayText.Get(fact),null));
        foreach(var wound in p.health.hediffSet.hediffs.OfType<Hediff_Injury>().OrderByDescending(h=>h.Severity).Take(3))
            menu.Add(new FloatMenuOption(DisplayText.Get(wound.LabelCap.ToString()+$" · {wound.Severity:0.#}"),null));
        var site=SiteLead(p,map);
        if(site!=null)menu.Add(new FloatMenuOption(DisplayText.Get($"Recalled site · {site.LabelCap} · {Find.WorldGrid.ApproxDistanceInTiles(map.Tile,site.Tile):0} tiles"),
            ()=>{if(site.Spawned)CameraJumper.TryJumpAndSelect(site);}));
    }
    void ReadThoughts(Pawn p){
        var menu=new List<FloatMenuOption>();
        if(p.IsPrisoner)Testimony(p,p.Map,menu);
        else menu.Add(new FloatMenuOption(p.LabelShort,null));
        if(p.needs?.mood is Need_Mood mood){
            var worst=mood.thoughts.memories.Memories.OrderBy(h=>h.MoodOffset()).FirstOrDefault();
            menu.Add(new FloatMenuOption(DisplayText.Get($"Mood · {mood.CurLevelPercentage:P0} · "+(worst?.LabelCap.ToString()??"No memory")),null));
        }
        if(ModsConfig.AnomalyActive && HediffDefOf.MetalhorrorImplant!=null &&
            p.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.MetalhorrorImplant) is Hediff parasite){
            menu.Add(new FloatMenuOption(DisplayText.Get("Alien presence · Metalhorror"),null));
            if(!parasite.Visible)MetalhorrorUtility.Detect(p,"Detect Thoughts","A metalhorror is hiding inside "+p.LabelShort+".",1f);
        }
        menu.Add(new FloatMenuOption(DisplayText.Get("Close"),()=>{}));
        Find.WindowStack.Add(ChoiceMenu.Create(menu));
    }
    static int EyeReveal(Map map,IntVec3 center){
        if(!center.InBounds(map))return 0;
        int count=0;
        foreach(var c in GenRadial.RadialCellsAround(center,12,true)){
            if(!c.InBounds(map) || !c.Fogged(map))continue;
            map.fogGrid.Unfog(c);
            count++;
        }
        return count;
    }
    void ScryVision(Pawn target){
        if(!Caster.Spawned || !KnownToOracle(target))return;
        if(target.HostileTo(Caster) && SpellSaved("scrying",target)){
            if(ShowMotion)Caster.Map.GetComponent<SpellBursts>().Reveal("resistVision",Caster.DrawPos);
            Messages.Message(DisplayText.Get("Your subject resists the vision."),Caster,MessageTypeDefOf.RejectInput,false);
            return;
        }
        ScoutBuild(target);
        CameraJumper.TryJumpAndSelect(target);
        target.Map.GetComponent<SpellBursts>().Reveal("scrying",target.DrawPos);
        Messages.Message(DisplayText.Get(OracleLife(target)),target,MessageTypeDefOf.NeutralEvent,false);
    }
    void ScryChoices(Map map,List<FloatMenuOption> menu){
        var visible=map.mapPawns.AllPawnsSpawned.Where(p=>KnownToOracle(p)).OrderBy(p=>p.LabelShort).ToList();
        foreach(var group in visible.GroupBy(p=>p.def).OrderBy(g=>g.Key.label)){
            var party=group.ToArray();
            menu.Add(new FloatMenuOption(DisplayText.Get($"{group.Key.LabelCap} × {party.Length}"),()=>{
                var entries=party.Where(p=>KnownToOracle(p) && p.Map==map)
                    .Select(p=>new FloatMenuOption(p.LabelShort,()=>ScryVision(p))).ToList();
                if(entries.Count>0)Find.WindowStack.Add(ChoiceMenu.Create(entries));
            }));
        }
    }
}
