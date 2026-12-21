using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using Verse;
using UnityEngine;

namespace RimDND;

public sealed partial class GameProbe
{
    static readonly string[] ancestries={"Human","Dwarf","Halfling","Gnome","Elf","Goliath","Orc","Dragonborn","Tiefling","Aasimar"};
    sealed class Gallery : Window{
        internal Pawn[] pawns;
        internal Rot4 facing=Rot4.South;
        public override Vector2 InitialSize=>new Vector2(1080,660);
        public override void DoWindowContents(Rect rect){
            Text.Anchor=TextAnchor.MiddleCenter;
            Text.Font=GameFont.Medium;
            GUI.color=new Color(1,.84f,.53f);
            Widgets.Label(new Rect(0,0,rect.width,55),"RimRealms   ·   Ancestries");
            GUI.color=Color.white;
            Text.Font=GameFont.Small;
            float w=rect.width/5;
            for(int i=0;i<10;i++){
                float x=w*(i%5),y=55+277*(i/5);
                GUI.DrawTexture(new Rect(x,y,w,w),PortraitsCache.Get(pawns[i],new Vector2(280,280),facing,cameraZoom:1.08f,renderHeadgear:false));
                Widgets.Label(new Rect(x,y+w,w,32),ancestries[i]);
            }
            Text.Anchor=TextAnchor.UpperLeft;
        }
    }
    Gallery gallery;
    void HeritageChecks(bool reload,Action<bool,string> check,Action<string> log){
        var map=Find.CurrentMap;
        XenotypeDef Def(string id)=>id=="Human"?XenotypeDefOf.Baseliner:DefDatabase<XenotypeDef>.GetNamed("RR_"+id);
        IntVec3 Spot()=>GenRadial.RadialCellsAround(map.mapPawns.FreeColonistsSpawned.First().Position,40,true)
            .First(c=>c.InBounds(map)&&c.Standable(map)&&!c.Fogged(map)&&c.GetFirstPawn(map)==null);
        if(!reload){
            var people=new List<Pawn>();
            foreach(string id in ancestries){
                var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,tile:map.Tile,
                    fixedGender:people.Count%2==0?Gender.Female:Gender.Male,forceGenerateNewPawn:true,canGeneratePawnRelations:false,
                    fixedBiologicalAge:26,allowPregnant:false,mustBeCapableOfViolence:true,forcedXenotype:Def(id)));
                GenSpawn.Spawn(p,Spot(),map);
                people.Add(p);
                check(p.genes.Xenotype==Def(id) && p.GetComp<OriginComp>().IsPerson && Ancestry.Of(p).Concept==id,"Roster "+id+" · "+Heritage.Stature(p));
            }
            gallery=new Gallery{pawns=people.ToArray()};
            Find.WindowStack.Add(gallery);
            // A Biotech world may replace the ordinary pirate faction entirely.
            var faction=Find.FactionManager.AllFactionsListForReading.FirstOrDefault(f=>f.def.defName=="Pirate")??
                Find.FactionManager.AllFactionsListForReading.First(f=>f.def.defName is "OutlanderCivil" or "OutlanderRough");
            var request=new PawnGenerationRequest(PawnKindDefOf.Pirate,faction,PawnGenerationContext.NonPlayer);
            var pool=AncestryGeneration.Pool(request);
            var baseline=XenotypeDefOf.Baseliner;
            log("Pool "+string.Join(" ",pool.Select(d=>d.defName))+" · "+request.Faction.def.defName+" "+request.AllowedDevelopmentalStages);
            check(pool.Length==(Ancestry.HasExternal("Elf")?5:9),"Per-provider faction pool");
            var o=RimDndMod.Settings;
            bool before=o.ancestryFactions;
            try{
                var draft=o.Copy();
                var elf=AncestryGeneration.Families.Single(f=>f.native==Def("Elf"));
                var original=o.Copy();
                try{
                    foreach(var f in AncestryGeneration.Families)draft.ancestryChoices[f.native.defName]=4;
                    check(AncestryGeneration.Pool(request).Length==pool.Length && o.ancestryChoices.Count==0,"Isolated faction settings draft");
                    o.Use(draft);AncestryGeneration.Refresh();
                    check(!AncestryGeneration.Pool(request).Any(),"All family rolls disabled");
                    draft.ancestryChoices[elf.native.defName]=1;
                    check(!elf.Choices(o).Any(),"Settings apply by value");
                    o.Use(draft);AncestryGeneration.Refresh();
                    check(AncestryGeneration.Choose(request,baseline,0)==elf.native &&
                        AncestryGeneration.Choose(request,baseline,.20f)==baseline,"Native override and exact upper bound");
                    o.ancestryChoices[elf.native.defName]=2;
                    AncestryGeneration.Refresh();
                    var external=AncestryGeneration.Pool(request);
                    check(external.All(d=>Ancestry.IsExternal(d) && Ancestry.Mapped(d)=="Elf") &&
                        external.Length==(Ancestry.HasExternal("Elf")?2:0),"Provider only, no implicit fallback");
                    o.ancestryChoices[elf.native.defName]=3;
                    o.ancestryChoices[Def("Gnome").defName]=1;
                    AncestryGeneration.Refresh();
                    check(AncestryGeneration.Pool(request).Length==external.Length+2 &&
                        AncestryGeneration.Choose(request,baseline,.101f)==Def("Gnome"),"One share per family, regardless of provider count");
                    check(people.Any(p=>p.genes.Xenotype==elf.native),"Roster unchanged");
                }finally{o.Use(original);AncestryGeneration.Refresh();}
                o.ancestryFactions=false;
                check(AncestryGeneration.Choose(request,baseline,.01f)==baseline,"Faction opt out");
                o.ancestryFactions=true;
                var forced=new PawnGenerationRequest(PawnKindDefOf.Pirate,faction,forcedXenotype:baseline);
                check(AncestryGeneration.Choose(forced,baseline,.01f)==baseline &&
                    AncestryGeneration.Choose(request,Def("Elf"),.01f)==Def("Elf"),"Preserve forced and existing xenotypes");
                Rand.PushState(42);
                try{
                    var results=Enumerable.Range(0,400).Select(i=>PawnGenerator.GetXenotypeForGeneratedPawn(request)).ToArray();
                    log("Generated "+string.Join(" ",results.GroupBy(x=>x).Select(g=>g.Key?.defName+"="+g.Count())));
                    check(results.Any(x=>pool.Contains(x)) && results.Contains(baseline),"Live faction generation");
                    Pawn generated=null;
                    for(int i=0;i<96 && generated==null;i++){
                        var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Pirate,faction,
                            PawnGenerationContext.NonPlayer,map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false));
                        if(pool.Contains(p.genes.Xenotype))generated=p;
                        else p.Destroy();
                    }
                    check(generated!=null && generated.genes.Endogenes.Any() && generated.GetComp<OriginComp>().IsPerson,
                        "Naturally generated faction pawn · "+generated?.genes?.Xenotype?.defName);
                    generated.Destroy();
                }finally{Rand.PopState();}
            }finally{o.ancestryFactions=before;}
            return;
        }
        if(gallery!=null){
            if(GenCommandLine.CommandLineArgPassed("rrpaths")){
                foreach(var p in gallery.pawns)p.GetComp<OriginComp>().CheckLineage(check,log);
                if(Ancestry.HasExternal("Elf")){
                    foreach(var kind in new[]{"WoodElf","DarkElf","Dragonborn"}){
                        var external=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                            tile:map.Tile,forceGenerateNewPawn:true,fixedBiologicalAge:22,canGeneratePawnRelations:false,
                            forcedXenotype:DefDatabase<XenotypeDef>.GetNamed("Joe_"+kind+"_Xeno")));
                        GenSpawn.Spawn(external,Spot(),map);
                        var c=external.GetComp<OriginComp>();
                        check(c.ExternalHeritage && c.HeritageLocked && (kind=="Dragonborn"?
                            c.HasHeritage(kind) && !c.ReplacesFire && !c.Actions().Any(a=>a.Id=="rrBreathWeapon") &&
                            external.abilities.AllAbilitiesForReading.Count(a=>a.def.defName=="FireSpew")==1 :
                            c.Lineage("Elf")== (kind=="DarkElf"?"Drow":"Wood") &&
                            c.LineageSpell(kind=="DarkElf"?"dancingLights":"druidcraft")),"Provider "+kind);
                    }
                }
            }
            var mother=gallery.pawns[8];var father=gallery.pawns[7];
            var extra=mother.genes.AddGene(DefDatabase<GeneDef>.GetNamed("RR_Halo"),true);
            // Biotech can keep a recessive gene in the list. Check what will be expressed.
            int validCrosses=0;
            for(int i=0;i<40;i++){
                var draw=PregnancyUtility.GetInheritedGenes(gallery.pawns[5],gallery.pawns[2],out bool ok);
                var expressed=GeneUtility.NonOverriddenGenes(draw,false);
                if(ok && expressed.Count(g=>g.defName is "RR_Small" or "RR_Tall")<=1)validCrosses++;
            }
            check(validCrosses==40,"Forty Goliath and Halfling draws respect stature exclusion");
            var genes=PregnancyUtility.GetInheritedGenes(father,mother,out bool valid);
            log("Inheritance "+valid+" "+string.Join(" ",genes.Select(g=>g.defName)));
            check(valid && !genes.Contains(extra.def) && genes.Any(g=>g.defName=="RR_EmberScales"),"Shared scales and no implanted halo");
            var baby=PregnancyUtility.ApplyBirthOutcome(RitualOutcomeEffectDefOf.ChildBirth.BestOutcome,1,null,genes,
                mother,mother,father,null,null,null,true) as Pawn;
            check(baby!=null && !baby.Dead,"Healthy live hybrid birth");
        }
        var child=map.mapPawns.AllPawnsSpawned.First(p=>p.ageTracker.AgeBiologicalYears<1 && p.GetComp<OriginComp>()?.familyOrigins!=null);
        if(GenCommandLine.CommandLineArgPassed("rrpaths")){
            if(gallery!=null){
                check(child.GetComp<OriginComp>().HeritageName==null,"Mixed family awaits a single choice");
                // Exercise the choice at adult age without fast-forwarding 18 colony years.
                var grown=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                    tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,fixedBiologicalAge:22,
                    forcedXenotype:XenotypeDefOf.Baseliner));
                GenSpawn.Spawn(grown,Spot(),map);
                var adult=grown.GetComp<OriginComp>();
                adult.familyOrigins=child.GetComp<OriginComp>().familyOrigins.ToList();
                check(adult.ChoosePath("Tiefling","Chthonic") && !adult.ChoosePath("Dragonborn","Green") &&
                    adult.LineageSpell("chill") && !adult.HasHeritage("Dragonborn") &&
                    adult.BreathDefense(DamageFamily.Necrotic)==1 && !adult.ReplacesFire,"Hybrid selects one path without missing genes being granted");
                gallery.Close();
                CharacterSheet.Open(gallery.pawns[5],SheetPage.Creature);
            }else{
                var hybrid=map.mapPawns.AllPawnsSpawned.First(p=>p.ageTracker.AgeBiologicalYears>18 && p.GetComp<OriginComp>()?.familyOrigins!=null).GetComp<OriginComp>();
                check(hybrid.HeritageLocked && hybrid.LineageSpell("chill") && !hybrid.HasHeritage("Dragonborn"),"Single hybrid path persists");
                var dragon=map.mapPawns.AllPawnsSpawned.First(p=>p.genes?.Xenotype?.defName=="RR_Dragonborn");
                var c=dragon.GetComp<OriginComp>();
                check(c.ReplacesFire && c.HeritageLocked && c.Lineage("Dragonborn")=="Blue","Blue lineage persists");
                var orc=map.mapPawns.AllPawnsSpawned.First(p=>p.genes?.Xenotype?.defName=="RR_Orc");
                check(orc.GetComp<OriginComp>().Charges("adrenalineRush",2)==1,"Unclassed charge persists");
            }
        }
        check(Ancestry.Of(child).Concept=="Dragonborn / Tiefling" && child.genes.Endogenes.Any(g=>g.def.defName=="RR_EmberScales") &&
            !child.genes.GenesListForReading.Any(g=>g.def.defName=="RR_Halo"),"Hybrid identity and inherited genes");
    }
}
