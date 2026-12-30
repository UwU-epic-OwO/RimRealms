using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using Verse;
using UnityEngine;

namespace RimDND;

public sealed partial class GameProbe
{
    static int voiceCalls,voiceSounds;
    static void CountVoice()=>voiceCalls++;
    static void CountSound()=>voiceSounds++;
    static readonly string[] ancestries={"Human","Dwarf","Halfling","Gnome","Elf","Goliath","Orc","Dragonborn","Tiefling","Aasimar","Goblin","Kobold"};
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
            float w=rect.width/6;
            for(int i=0;i<ancestries.Length;i++){
                float x=w*(i%6),y=55+277*(i/6);
                GUI.DrawTexture(new Rect(x,y,w,w),PortraitsCache.Get(pawns[i],new Vector2(280,280),facing,cameraZoom:1.08f,renderHeadgear:false));
                Widgets.Label(new Rect(x,y+w,w,32),ancestries[i]);
            }
            Text.Anchor=TextAnchor.UpperLeft;
        }
    }
    Gallery gallery;
    static bool HaloMatchesDraw(Pawn p,string key,bool? draw=null){
        var file=System.IO.Path.Combine(GenFilePaths.SaveDataFolderPath,key+"-halo.txt");
        if(draw.HasValue)System.IO.File.WriteAllText(file,draw.Value.ToString());
        bool expected=bool.Parse(System.IO.File.ReadAllText(file));
        return (!expected || ModsConfig.IsActive("redmattis.bettergeneinheritance")) &&
            p.genes.GenesListForReading.Any(g=>g.def.defName=="RR_Halo")==expected;
    }
    static void CheckLongevity(Pawn pawn,string label,float expected,Action<bool,string> check){
        var age=pawn.ageTracker;
        long before=age.AgeBiologicalTicks;
        float rate=age.AgeBiologicalYears<18?1f:1f/expected;
        float actual=Longevity.Factor(pawn);
        check(Mathf.Approximately(actual,expected) && Mathf.Approximately(Longevity.AgeRate(pawn),rate),
            $"{label} longevity {actual}×, age rate {Longevity.AgeRate(pawn)}");
        // Run the stock age accumulator in isolation so growth and birthday events cannot alter the fixture.
        const int interval=2520;
        float ticks=(age.AgeBiologicalYears<1?age.ChildAgingMultiplier:age.AdultAgingMultiplier)*rate*interval;
        HarmonyLib.AccessTools.Method(typeof(Pawn_AgeTracker),"TickBiologicalAge").Invoke(age,new object[]{interval});
        long elapsed=age.AgeBiologicalTicks-before;
        check(Math.Abs(elapsed-ticks)<=1.01f,$"{label} biological ticks {elapsed} of expected {ticks}");
    }
    static void CheckNativeBiology(Pawn p,string id,Action<bool,string> check){
        if(id=="Elf")check(p.genes.Endogenes.Any(g=>g.def.defName=="Beauty_Beautiful" && !g.Overridden),"Elf inherits active Beautiful gene");
        int metabolism=p.genes.Endogenes.Where(g=>!g.Overridden).Sum(g=>g.def.biostatMet);
        check(metabolism==(id switch{
            "Goliath"=>-3,"Orc" or "Aasimar" or "Dragonborn"=>-2,"Dwarf"=>-1,"Kobold" or "Goblin"=>2,_=>0
        }),$"{id} endogene metabolism {metabolism}");
        float factor=id switch{
            "Elf"=>6f,"Gnome"=>4f,"Dwarf"=>3.5f,"Halfling" or "Aasimar"=>1.75f,"Tiefling"=>1.25f,_=>1f
        };
        CheckLongevity(p,id,factor,check);
        check(Mathf.Approximately(p.GetStatValue(StatDefOf.LifespanFactor),1f),id+" avoids double lifespan scaling");
    }
    void AlliedChecks(bool reload,Map map,Func<IntVec3> spot,Action<bool,string> check){
        var errors=LanguageDatabase.activeLanguage.loadErrors;
        if(errors?.Count>0)System.IO.File.WriteAllLines(System.IO.Path.Combine(GenFilePaths.SaveDataFolderPath,"provider-translations.txt"),errors);
        if(GenCommandLine.CommandLineArgPassed("rrcinder")){
            // Run with Cinders alone, with HAR, with Biotech, and with both.
            const string id="polymerStride";
            var kind=DefDatabase<PawnKindDef>.GetNamed("Cinder_Colonist");
            var pawn=reload?map.mapPawns.FreeColonistsSpawned.First(p=>AlliedFolk.ForPawn(p)=="Cinder"):
                PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind,Faction.OfPlayer,tile:map.Tile,forceGenerateNewPawn:true,
                    canGeneratePawnRelations:false,fixedBiologicalAge:26,allowPregnant:false));
            if(!reload)GenSpawn.Spawn(pawn,spot(),map);
            var c=pawn.GetComp<OriginComp>();
            var ancestry=Ancestry.Of(pawn);
            check(c.HeritageName=="Cinder" && c.Families.Single()=="Cinder" && c.HeritageLocked &&
                ancestry.Concept=="Cinder" && string.Equals(ancestry.Provider,"BreadMo.Cinders",StringComparison.OrdinalIgnoreCase),
                $"Cinder identity {pawn.def.defName} {pawn.genes?.Xenotype?.defName} {ancestry.Provider}");
            check(Ancestry.Mapped(new XenotypeDef{defName="Cinder_Xenotype"})==null &&
                AlliedFolk.Family(new ThingDef{defName="Alien_Cinder"})==null &&
                AlliedFolk.Family(ThingDef.Named("Cinder_Trailer"))==null &&
                map.mapPawns.FreeColonistsSpawned.Any(p=>p!=pawn && p.def==ThingDefOf.Human &&
                    AlliedFolk.ForPawn(p)==null && !p.GetComp<OriginComp>().Actions().Any(a=>a.Id==id)),
                "Cinder excludes lookalikes, trailer animals and ordinary humans");
            var action=c.Actions().Single(a=>a.Id==id);
            bool chinese=GenCommandLine.CommandLineArgPassed("rrchinese");
            check(action.Name==(chinese?"聚合物疾步":"Polymer Stride") && !action.Description.Contains("RR_") &&
                DisplayText.Get("Cinder")==(chinese?"烟烬":"Cinder"),"Localized "+action.Name);
            float StatFactor(string name){
                float value=1;
                DefDatabase<StatDef>.GetNamed(name).parts.OfType<ClassPart>().Single().TransformValue(StatRequest.For(pawn),ref value);
                return value;
            }
            check(Mathf.Approximately(StatFactor("GeneralLaborSpeed"),1.15f) && StatFactor("WorkSpeedGlobal")==1,
                "Fleet Mechanic improves general labor only");
            if(!reload){
                check(action.Disabled==null && StatFactor("MoveSpeed")==1 && StatFactor("StaggerDurationFactor")==1,
                    "Ready "+id+" "+action.Disabled);
                if(GenCommandLine.CommandLineArgPassed("rrcinderauto")){
                    var cell=GenRadial.RadialCellsAround(pawn.Position,9,false).First(t=>t.InBounds(map) &&
                        !t.InHorDistOf(pawn.Position,6) && !t.Fogged(map) && t.Standable(map) &&
                        t.GetFirstPawn(map)==null && GenSight.LineOfSight(pawn.Position,t,map));
                    var foe=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
                    GenSpawn.Spawn(foe,cell,map);
                    bool drafted=pawn.Drafted;
                    try{
                        var auto=HarmonyLib.AccessTools.Method(typeof(OriginComp),"AutoAllied");
                        pawn.drafter.Drafted=true;
                        c.SetMode(id,AutoMode.Cautious);
                        check(c.CanAutomate && foe.HostileTo(pawn) && !foe.Downed,"Drafted Cinder faces a visible pirate");
                        auto.Invoke(c,new object[]{"Cinder"});
                        check(c.Charges(id,2)==2 && StatFactor("MoveSpeed")==1,"Cautious waits beyond 6 cells");
                        c.SetMode(id,AutoMode.Balanced);
                        auto.Invoke(c,new object[]{"Cinder"});
                        auto.Invoke(c,new object[]{"Cinder"});
                        check(c.Charges(id,2)==1 && StatFactor("MoveSpeed")==1.25f,"Balanced triggers once within 9 cells");
                    }finally{
                        pawn.drafter.Drafted=drafted;
                        if(foe.Spawned)foe.Destroy();
                    }
                }else action.Use();
                action.Use();
                c.SetMode(id,AutoMode.Balanced);
                CharacterSheet.Open(pawn,SheetPage.Creature);
                var panel=InspectTabManager.GetSharedInstance(typeof(AttributeTab));
                HarmonyLib.AccessTools.Field(typeof(AttributeTab),"page").SetValue(panel,3);
            }
            check(c.Mode(id)==AutoMode.Balanced && c.Charges(id,2)==1 && c.Actions().Single(a=>a.Id==id).Disabled!=null &&
                c.PowerLines(true).Any(line=>line.Contains(action.Name)),"Single charge, timer and policy "+id);
            check(StatFactor("MoveSpeed")==1.25f && StatFactor("StaggerDurationFactor")==.25f,"Polymer Stride stat effects");
            if(!reload){
                int start=Find.TickManager.TicksGame;
                try{
                    Find.TickManager.DebugSetTicksGame(start+479);
                    check(StatFactor("MoveSpeed")==1.25f,"Polymer Stride lasts eight seconds");
                    Find.TickManager.DebugSetTicksGame(start+480);
                    check(StatFactor("MoveSpeed")==1 && StatFactor("StaggerDurationFactor")==1 &&
                        c.Charges(id,2)==1 && c.Actions().Single(a=>a.Id==id).Disabled==null,"Stride expires without refund");
                }finally{Find.TickManager.DebugSetTicksGame(start);}
            }
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrrevia")){
            bool bio=GenCommandLine.CommandLineArgPassed("rrbio");
            Pawn Make(string kind,XenotypeDef x=null,IntVec3? center=null){
                var def=DefDatabase<PawnKindDef>.GetNamed(kind);
                var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(def,Faction.OfPlayer,tile:map.Tile,
                    forceGenerateNewPawn:true,canGeneratePawnRelations:false,fixedBiologicalAge:26,allowPregnant:false,forcedXenotype:x));
                var cell=center==null?spot():GenRadial.RadialCellsAround(center.Value,3,false).First(t=>t.InBounds(map) &&
                    t.Standable(map) && t.GetFirstPawn(map)==null && GenSight.LineOfSight(center.Value,t,map));
                GenSpawn.Spawn(p,cell,map);
                return p;
            }
            if(GenCommandLine.CommandLineArgPassed("rrvoice") && !reload){
                var rat=Make("RatkinColonist");
                var comp=rat.AllComps.Single(x=>x.GetType().FullName=="SqueakyRatkin.CompSqueaker");
                var patch=new HarmonyLib.Harmony("rimrealms.test.voice");
                patch.Patch(HarmonyLib.AccessTools.Method(comp.GetType(),"Notify_Attack"),prefix:new HarmonyLib.HarmonyMethod(typeof(GameProbe),nameof(CountVoice)));
                patch.Patch(HarmonyLib.AccessTools.Method(comp.GetType(),"PlayOneShot"),prefix:new HarmonyLib.HarmonyMethod(typeof(GameProbe),nameof(CountSound)));
                var run=rat.GetComp<OriginComp>().Actions().Single(a=>a.Id=="warrenRun");
                voiceCalls=voiceSounds=0;
                run.Use();
                run.Use();
                check(voiceCalls==1 && voiceSounds<=1,$"Warren voice calls={voiceCalls} playback={voiceSounds}");
            }
            var rev=reload?map.mapPawns.FreeColonistsSpawned.First(p=>AlliedFolk.ForPawn(p)=="Revia"):
                bio?Make(PawnKindDefOf.Colonist.defName,DefDatabase<XenotypeDef>.GetNamed("RevianXenotype")):Make("ReviaRaceColonist");
            var mono=reload?map.mapPawns.FreeColonistsSpawned.First(p=>p.def.defName=="MNRace"):
                Make("Monolyn_WandererPlayer",center:rev.Position);
            foreach(var (p,family,id) in new[]{(rev,"Revia","bloodHunt"),(mono,"Monolyn","guardianLantern")}){
                var c=p.GetComp<OriginComp>();
                check(c.HeritageName==family && c.Families.Single()==family && Ancestry.Of(p).Concept==family,
                    $"Recognized {family} via {p.def.defName} {p.genes?.Xenotype?.defName}");
                var action=c.Actions().Single(a=>a.Id==id);
                check(!action.Name.StartsWith("RR_"),"Power "+action.Name);
                if(!reload){
                    check(action.Disabled==null,"Ready "+id+" "+action.Disabled);
                    action.Use();
                    action.Use();
                    c.SetMode(id,AutoMode.Balanced);
                }
                check(c.Mode(id)==AutoMode.Balanced && c.Charges(id,2)==1,$"Once only {id} mode={c.Mode(id)} charges={c.Charges(id,2)}");
                check(c.PowerLines(true).Any(line=>line.Contains(action.Name)),"Timer "+id);
            }
            var r=rev.GetComp<OriginComp>();
            var m=mono.GetComp<OriginComp>();
            m.UpdateHalo();
            check(r.AlliedFactor("MoveSpeed")==1.25 && r.AlliedFactor("MeleeCooldownFactor")==.7,"Blood Hunt");
            check(m.HaloLit && m.AlliedFactor("SocialImpact")==1.2,"Guardian Lantern");
            var temp=HarmonyLib.AccessTools.Property(typeof(OriginComp),"TempHP");
            check((float)temp.GetValue(r)==10 && (float)temp.GetValue(m)==10,"Lantern ward protects both");
            check(!AlliedFolk.Revian(new XenotypeDef{defName="RevianXenotype"}) &&
                AlliedFolk.Family(new ThingDef{defName="ReviaRaceAlien"})==null,"Lookalike defs excluded");
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrcelestialtest")){
            Pawn lotl=null;
            foreach(var (race,kindName,family,id) in new[]{
                ("Axolotl","Axolotl_Colonist","MoeLotl","secondSpring"),
                ("Alien_Miho","Miho_PlayerColonist","Miho","spiritBalm")}){
                var kind=DefDatabase<PawnKindDef>.GetNamed(kindName);
                var pawn=reload?map.mapPawns.FreeColonistsSpawned.First(p=>p.def.defName==race):
                    PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind,Faction.OfPlayer,tile:map.Tile,forceGenerateNewPawn:true,
                        canGeneratePawnRelations:false,fixedBiologicalAge:26,allowPregnant:false));
                if(!reload){
                    var cell=lotl==null?spot():GenRadial.RadialCellsAround(lotl.Position,3,false).First(t=>
                        t.InBounds(map) && t.Standable(map) && t.GetFirstPawn(map)==null && GenSight.LineOfSight(lotl.Position,t,map));
                    GenSpawn.Spawn(pawn,cell,map);
                }
                lotl??=pawn;
                var c=pawn.GetComp<OriginComp>();
                check(pawn.def.defName==race && c.HeritageName==family && c.Families.Single()==family,"Provider "+family);
                check(c.AlliedFactor(family=="Miho"?"MedicalTendQuality":"ImmunityGainSpeed")==1.15,"Trait "+family);
                var action=c.Actions().Single(a=>a.Id==id);
                check(!action.Name.StartsWith("RR_"),"Power "+action.Name);
                if(!reload){
                    action.Use();
                    check(c.Charges(id,2)==2,"No charge wasted "+id);
                    var wound=HediffMaker.MakeHediff(HediffDefOf.Cut,lotl,lotl.RaceProps.body.corePart);
                    wound.Severity=6;
                    lotl.health.AddHediff(wound);
                    if(GenCommandLine.CommandLineArgPassed("rrbalmauto")){
                        pawn.drafter.Drafted=true;
                        var auto=HarmonyLib.AccessTools.Method(typeof(OriginComp),"AutoAllied");
                        c.SetMode(id,AutoMode.Cautious);
                        auto.Invoke(c,new object[]{family});
                        check(c.Charges(id,2)==2 && wound.Severity>5,"Cautious ignores small wound "+id);
                        c.SetMode(id,AutoMode.Eager);
                        auto.Invoke(c,new object[]{family});
                        pawn.drafter.Drafted=false;
                    }else action.Use();
                    check(wound.Severity<.01f || !lotl.health.hediffSet.hediffs.Contains(wound),
                        $"Healed fresh wound {id} severity={wound.Severity} charges={c.Charges(id,2)} ready={c.HeritageReady} disabled={action.Disabled} eligible={Creatures.Of(lotl).CanHeal}");
                    c.SetMode(id,AutoMode.Balanced);
                }
                check(c.Mode(id)==AutoMode.Balanced && c.Charges(id,2)==1,"Single charge and policy "+id);
                check(c.Actions().Single(a=>a.Id==id).Disabled!=null,"Cooldown "+id);
            }
            check(!DefDatabase<ThingDef>.AllDefsListForReading.Any(d=>d.defName.StartsWith("Alien_Miho_Mech") &&
                AlliedFolk.Family(d)!=null),"No machine inherits Miho powers");
            if(!GenCommandLine.CommandLineArgPassed("rrextrafolk"))return;
        }
        var cases = new (string Race, string Heritage, string ActionId)[]
        {
            ("Ratkin", "Ratkin", "warrenRun"),
            ("Milira_Race", "Milira", "dawnMantle"),
            ("Wolfein_Race", "Wolfein", "packHowl"),
            ("Kiiro_Race","Kiiro","kiiroFlurry"),
            ("Rabbie","Rabbie","moonVolley"),
            ("Kurin_Race","Kurin","foxFireVeil"),
            ("Alien_BunTribe","Bun","springStep")
        };
        foreach(var (race,family,id) in cases){
            bool extra=family is "Kiiro" or "Kurin" or "Rabbie" or "Bun";
            if(extra && !GenCommandLine.CommandLineArgPassed("rrextrafolk"))continue;
            var kind=DefDatabase<PawnKindDef>.AllDefs.FirstOrDefault(k=>k.race?.defName==race && k.RaceProps.Humanlike &&
                !k.defName.ToLowerInvariant().Contains("leader"));
            check(kind!=null,"Provider kind "+race);
            var pawn=reload?map.mapPawns.FreeColonistsSpawned.First(p=>p.def.defName==race):
                PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind,Faction.OfPlayer,tile:map.Tile,forceGenerateNewPawn:true,
                    canGeneratePawnRelations:false,fixedBiologicalAge:26,allowPregnant:false));
            if(!reload)GenSpawn.Spawn(pawn,spot(),map);
            var c=pawn.GetComp<OriginComp>();
            check(c.HeritageName==family && c.Families.Single()==family && c.HeritageLocked,"Native HAR family "+family);
            var action=c.Actions().Single(a=>a.Id==id);
            check(!action.Name.StartsWith("RR_") && !action.Description.Contains("RR_"),"Translated "+action.Name);
            if(!reload){
                check(action.Disabled==null && c.Charges(id,2)==2,"Ready "+id+" "+action.Disabled);
                action.Use();
                action.Use();
            }
            check(c.Charges(id,2)==1,"Single use "+id);
            if(extra){
                check(c.PowerLines(true).Any(line=>line.Contains(action.Name)),"Effect timer "+id);
                if(!reload)c.SetMode(id,AutoMode.Cautious);
                check(c.Mode(id)==AutoMode.Cautious,"Autocast policy "+id);
            }
            check(family switch{
                "Ratkin"=>c.AlliedFactor("MoveSpeed")==1.75 && c.AlliedFactor("MiningSpeed")==1.2,
                "Milira"=>c.AlliedFactor("ResearchSpeed")==1.2 && c.Actions().Single(a=>a.Id==id).Disabled!=null,
                "Kiiro"=>c.AlliedFactor("PlantWorkSpeed")==1.2 && c.AlliedFactor("MeleeCooldownFactor")==.6,
                "Rabbie"=>c.AlliedFactor("ConstructionSpeed")==1.2 && c.AlliedFactor("AimingDelayFactor")==.5,
                "Kurin"=>c.AlliedFactor("NegotiationAbility")==1.2 && c.AlliedFactor("IncomingDamageFactor")==.65,
                "Bun"=>c.AlliedFactor("ForagedNutritionPerDay")==1.25 && c.AlliedFactor("PawnTrapSpringChance")==.1,
                "Wolfein"=>c.AlliedFactor("MeleeDamageFactor")==1.35,
                _=>false
            },"Active "+id);
        }
        if(!Heritage.NativeEnabled)return;
        var elf=reload?map.mapPawns.FreeColonistsSpawned.First(p=>p.genes?.Xenotype?.defName=="RR_Elf"):
            PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,tile:map.Tile,
                forceGenerateNewPawn:true,fixedBiologicalAge:26,forcedXenotype:DefDatabase<XenotypeDef>.GetNamed("RR_Elf")));
        if(!reload)GenSpawn.Spawn(elf,spot(),map);
        var origin=elf.GetComp<OriginComp>();
        if(!reload)check(origin.ChoosePath("Elf","Drow"),"Choose Drow");
        check(origin.Lineage("Elf")=="Drow" && origin.FolkFactor("RestRateMultiplier")==2,"Elven Trance");
        var skin=elf.story.SkinColor;
        var hair=elf.story.HairColor;
        check(skin==(Color)new Color32(85,73,102,255) && hair==(Color)new Color32(235,234,244,255),"Drow appearance");
        origin.naturalColors=true;
        bool Different(Color a,Color b)=>Mathf.Abs(a.r-b.r)+Mathf.Abs(a.g-b.g)+Mathf.Abs(a.b-b.b)>.01f;
        check(Different(skin,elf.story.SkinColor) && Different(hair,elf.story.HairColor),$"Reveal original colors {elf.story.SkinColor} {elf.story.HairColor}");
        origin.naturalColors=false;
        Pawn Native(string name){
            if(reload)return map.mapPawns.FreeColonistsSpawned.First(p=>p.genes?.Xenotype?.defName=="RR_"+name);
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,tile:map.Tile,
                forceGenerateNewPawn:true,fixedBiologicalAge:26,forcedXenotype:DefDatabase<XenotypeDef>.GetNamed("RR_"+name)));
            GenSpawn.Spawn(p,spot(),map);
            return p;
        }
        var angel=Native("Aasimar").GetComp<OriginComp>();
        var halo=angel.Actions().Single(a=>a.Id=="haloLight");
        if(!reload)halo.Use();
        angel.UpdateHalo();
        check(angel.HaloLit,"Halo illuminates cell");
        halo.Use();
        check(!angel.HaloLit,"Halo releases glow handle");
        halo.Use();
        var drake=Native("Dragonborn");
        var scales=drake.GetComp<OriginComp>();
        if(!reload){
            float before=drake.GetStatValue(StatDefOf.ComfyTemperatureMin,cacheStaleAfterTicks:0);
            check(scales.ChoosePath("Dragonborn","Silver"),"Choose silver scales");
            check(Mathf.Approximately(before-20,drake.GetStatValue(StatDefOf.ComfyTemperatureMin,cacheStaleAfterTicks:0)),"Cold tolerance");
        }
        check(scales.ScaleClimate(true)==-20 && scales.ScaleClimate(false)==0,"Cold affinity persists");
        CharacterSheet.Open(elf,SheetPage.Creature);
        var tab=InspectTabManager.GetSharedInstance(typeof(AttributeTab));
        HarmonyLib.AccessTools.Field(typeof(AttributeTab),"page").SetValue(tab,3);
    }
    void HeritageChecks(bool reload,Action<bool,string> check,Action<string> log){
        var map=Find.CurrentMap;
        XenotypeDef Def(string id)=>id=="Human"?XenotypeDefOf.Baseliner:DefDatabase<XenotypeDef>.GetNamed("RR_"+id);
        IntVec3 Spot()=>GenRadial.RadialCellsAround(map.mapPawns.FreeColonistsSpawned.First().Position,40,true)
            .First(c=>c.InBounds(map)&&c.Standable(map)&&!c.Fogged(map)&&c.GetFirstPawn(map)==null);
        if(GenCommandLine.CommandLineArgPassed("rrallied")){AlliedChecks(reload,map,Spot,check);return;}
        if(GenCommandLine.CommandLineArgPassed("rrenablelineages"))Current.Game.GetComponent<SetupControls>().nativeLineages=true;
        check(SetupControls.NativeLineages && AncestryGeneration.Families.Length==11,"Eleven native families enabled");
        if(!reload){
            var people=new List<Pawn>();
            foreach(string id in ancestries){
                var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,tile:map.Tile,
                    fixedGender:people.Count%2==0?Gender.Female:Gender.Male,forceGenerateNewPawn:true,canGeneratePawnRelations:false,
                    fixedBiologicalAge:26,allowPregnant:false,mustBeCapableOfViolence:true,forcedXenotype:Def(id)));
                GenSpawn.Spawn(p,Spot(),map);
                people.Add(p);
                CheckNativeBiology(p,id,check);
                check(p.genes.Xenotype==Def(id) && p.GetComp<OriginComp>().IsPerson && Ancestry.Of(p).Concept==id,"Roster "+id+" · "+Heritage.Stature(p));
            }
            var elfGenes=people.First(p=>p.genes.Xenotype==Def("Elf")).genes;
            var ageless=elfGenes.AddGene(DefDatabase<GeneDef>.GetNamed("Ageless"),true);
            check(elfGenes.BiologicalAgeTickFactor==0,"Ageless takes precedence over Elven longevity");
            elfGenes.RemoveGene(ageless);
            check(Mathf.Approximately(elfGenes.BiologicalAgeTickFactor,1f/6),"Elven aging resumes after xenogene removal");
            var dwarf=people.First(p=>p.genes.Xenotype==Def("Dwarf"));
            var genesBefore=dwarf.genes.Endogenes.ToArray();
            var adapter=genesBefore.Single(g=>g.def.defName.StartsWith("RR_MetabolicAdaptation"));
            check(adapter.def.biostatArc>0 && !adapter.def.canGenerateInGeneSet,"Archite metabolism excluded from normal extraction and genepacks");
            dwarf.genes.RemoveGene(adapter);
            var edit=dwarf.genes.AddGene(DefDatabase<GeneDef>.GetNamed("RR_Halo"),false);
            Longevity.Migrate(dwarf,dwarf.GetComp<OriginComp>());
            check(!dwarf.genes.HasEndogene(adapter.def) && dwarf.genes.Endogenes.Contains(edit),"Migration preserves edited genomes");
            dwarf.genes.RemoveGene(edit);
            Longevity.Migrate(dwarf,dwarf.GetComp<OriginComp>());
            Longevity.Migrate(dwarf,dwarf.GetComp<OriginComp>());
            check(dwarf.genes.Endogenes.Count==genesBefore.Length && dwarf.genes.HasEndogene(adapter.def),"Pure ancestry migration is idempotent");
            gallery=new Gallery{pawns=people.ToArray()};
            Find.WindowStack.Add(gallery);
            // A Biotech world may replace the ordinary pirate faction entirely.
            var faction=Find.FactionManager.AllFactionsListForReading.FirstOrDefault(f=>f.def.defName=="Pirate")??
                Find.FactionManager.AllFactionsListForReading.First(f=>f.def.defName is "OutlanderCivil" or "OutlanderRough");
            var request=new PawnGenerationRequest(PawnKindDefOf.Pirate,faction,PawnGenerationContext.NonPlayer);
            var pool=AncestryGeneration.Pool(request);
            var baseline=XenotypeDefOf.Baseliner;
            log("Pool "+string.Join(" ",pool.Select(d=>d.defName))+" · "+request.Faction.def.defName+" "+request.AllowedDevelopmentalStages);
            check(pool.Length==(Ancestry.HasExternal("Elf")?7:11),"Per-provider faction pool");
            var o=RimDndMod.Settings;
            bool before=o.ancestryFactions;
            try{
                var colony=Current.Game.GetComponent<SetupControls>();
                colony.nativeLineages=false;
                try{
                    check(AncestryGeneration.Choose(request,baseline,0)==baseline &&
                        !people[0].GetComp<OriginComp>().HasHeritage("Human") &&
                        !people[1].GetComp<OriginComp>().HasHeritage("Dwarf") &&
                        people[1].genes.Xenotype==Def("Dwarf"),"Colony opt-out retains genes without native powers or extra rolls");
                }finally{colony.nativeLineages=true;}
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
        if(gallery==null){
            // Also run against pre-overhaul HeritageCheck saves. The old adults have no new serialized fields.
            foreach(string id in ancestries.Skip(1)){
                var member=map.mapPawns.AllPawnsSpawned.First(p=>p.genes?.Xenotype==Def(id) &&
                    p.ageTracker.AgeBiologicalYears==26 && p.GetComp<OriginComp>()?.familyOrigins==null);
                CheckNativeBiology(member,id,check);
            }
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
            check(valid && genes.Any(g=>g.defName=="RR_EmberScales"),"Shared scales in embryo");
            bool haloDraw=genes.Contains(extra.def);
            var baby=PregnancyUtility.ApplyBirthOutcome(RitualOutcomeEffectDefOf.ChildBirth.BestOutcome,1,null,genes,
                mother,mother,father,null,null,null,true) as Pawn;
            check(baby!=null && !baby.Dead,"Healthy live hybrid birth");
            check(HaloMatchesDraw(baby,"child",haloDraw),"First birth follows gene draw including implant policy");
        }
        // Keep this lazy. CheckBiotechFamily creates two additional infants below.
        var infants=map.mapPawns.AllPawnsSpawned.SelectMany(p=>new[]{p,p.carryTracker?.CarriedThing as Pawn})
            .Where(p=>p?.def==ThingDefOf.Human && p.genes!=null && p.ageTracker.AgeBiologicalYears<1);
        foreach(var infant in infants)
            log($"Infant {infant.ThingID} {Ancestry.Of(infant).Concept} spawned={infant.Spawned} relations="+
                string.Join(",",infant.relations.DirectRelations.Select(r=>r.def.defName+" "+Ancestry.Of(r.otherPawn).Concept)));
        var child=infants.First(p=>Ancestry.Of(p).Concept=="Dragonborn / Tiefling");
        CheckLongevity(child,"Dragonborn / Tiefling newborn",1.125f,check);
        if(GenCommandLine.CommandLineArgPassed("rrpaths")){
            if(gallery!=null){
                check(child.GetComp<OriginComp>().HeritageName==null,"Mixed family awaits a single choice");
                // Exercise the choice at adult age without fast-forwarding 18 colony years.
                var grown=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                    tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,fixedBiologicalAge:22,
                    fixedGender:Gender.Male,forcedXenotype:XenotypeDefOf.Baseliner));
                GenSpawn.Spawn(grown,Spot(),map);
                var adult=grown.GetComp<OriginComp>();
                adult.familyOrigins=child.GetComp<OriginComp>().familyOrigins.ToList();
                Longevity.Inherit(grown,gallery.pawns[8],gallery.pawns[7]);
                check(adult.ChoosePath("Tiefling","Chthonic") && !adult.ChoosePath("Dragonborn","Green") &&
                    adult.LineageSpell("chill") && !adult.HasHeritage("Dragonborn") &&
                    adult.BreathDefense(DamageFamily.Necrotic)==1 && !adult.ReplacesFire,"Hybrid selects one path without missing genes being granted");
                CheckBiotechFamily(map,grown,child,Spot,check);
                CheckLongevity(grown,"Hybrid after path choice and gene implantation",1.125f,check);
                gallery.Close();
                CharacterSheet.Open(gallery.pawns[5],SheetPage.Creature);
            }else{
                var grown=map.mapPawns.AllPawnsSpawned.First(p=>p.ageTracker.AgeBiologicalYears>18 &&
                    p.GetComp<OriginComp>()?.familyOrigins?.SequenceEqual(new[]{"Dragonborn","Tiefling"})==true);
                CheckLongevity(grown,"Reloaded adult hybrid",1.125f,check);
                var hybrid=grown.GetComp<OriginComp>();
                check(hybrid.HeritageLocked && hybrid.LineageSpell("chill") && !hybrid.HasHeritage("Dragonborn"),"Single hybrid path persists");
                var dragon=map.mapPawns.AllPawnsSpawned.First(p=>p.genes?.Xenotype?.defName=="RR_Dragonborn");
                var c=dragon.GetComp<OriginComp>();
                check(c.ReplacesFire && c.HeritageLocked && c.Lineage("Dragonborn")=="Blue","Blue lineage persists");
                var orc=map.mapPawns.AllPawnsSpawned.First(p=>p.genes?.Xenotype?.defName=="RR_Orc");
                check(orc.GetComp<OriginComp>().Charges("adrenalineRush",2)==1,"Unclassed charge persists");
            }
            var newborns=infants.ToArray();
            CheckLongevity(newborns.First(p=>Ancestry.Of(p).Concept=="Dwarf / Elf"),"Surrogate birth",4.75f,check);
            CheckLongevity(newborns.First(p=>Ancestry.Of(p).Concept=="Dragonborn / Elf / Tiefling"),
                "Vat grandchild, equal shares per parent",3.5625f,check);
            if(Ancestry.HasExternal("Elf"))
                CheckLongevity(newborns.First(p=>p.genes.hybrid && Ancestry.Of(p).Concept=="Elf"),
                    "Native and external Elf",3.5f,check);
            check(newborns.Any(p=>Ancestry.Of(p).Concept=="Dwarf / Elf" &&
                p.relations.DirectRelations.Any(r=>r.def==PawnRelationDefOf.ParentBirth && Ancestry.Of(r.otherPawn).Concept=="Human")),
                "Surrogate relation retained without passing her ancestry");
            check(newborns.Any(p=>Ancestry.Of(p).Concept=="Dragonborn / Elf / Tiefling" &&
                p.GetComp<OriginComp>().HeritageName==null && HaloMatchesDraw(p,"vat")),
                "Vat-born grandchild retains three origins and the gene draw without a chosen path");
            check(map.listerThings.ThingsOfDef(ThingDefOf.Genepack).OfType<Genepack>().Any(pack=>
                pack.GeneSet.GenesListForReading.Any(g=>g.defName=="RR_EmberScales")),"Extracted scales remain in a usable genepack");
            if(Ancestry.HasExternal("Elf"))
                check(newborns.Any(p=>p.genes.hybrid && p.GetComp<OriginComp>().HasHeritage("Elf") &&
                    p.GetComp<OriginComp>().Families.SequenceEqual(new[]{"Elf"})),
                    "Two Elf providers retain a single Elf tradition through a hybrid birth");
        }
        check(Ancestry.Of(child).Concept=="Dragonborn / Tiefling" && child.genes.Endogenes.Any(g=>g.def.defName=="RR_EmberScales") &&
            HaloMatchesDraw(child,"child"),"Hybrid identity and inherited genes");
    }
    void CheckBiotechFamily(Map map,Pawn grown,Pawn child,Func<IntVec3> spot,Action<bool,string> check){
        Building Place(string name){
            var building=(Building)ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed(name));
            building.SetFaction(Faction.OfPlayer);
            var center=GenRadial.RadialCellsAround(spot(),45,true).First(c=>GenRadial.RadialCellsAround(c,3,true)
                .All(t=>t.InBounds(map) && t.Standable(map) && !t.Fogged(map) && t.GetEdifice(map)==null && t.GetFirstPawn(map)==null));
            return (Building)GenSpawn.Spawn(building,center,map,Rot4.South);
        }
        var elf=gallery.pawns[4];
        var dwarf=gallery.pawns[1];
        var surrogate=gallery.pawns[0];
        var draw=PregnancyUtility.GetInheritedGenes(dwarf,elf,out bool valid);
        var carried=PregnancyUtility.ApplyBirthOutcome(RitualOutcomeEffectDefOf.ChildBirth.BestOutcome,1,null,draw,
            elf,surrogate,dwarf,preventLetter:true) as Pawn;
        bool Parent(Pawn baby,Pawn parent)=>baby.relations.DirectRelations.Any(r=>r.def==PawnRelationDefOf.Parent && r.otherPawn==parent);
        check(valid && carried?.Spawned==true && Parent(carried,elf),"Surrogate birth uses genetic mother");

        // Reproduce the baby's endogenes on its adult stand-in without ageing the colony.
        foreach(var g in child.genes.Endogenes)
            if(!grown.genes.Endogenes.Any(other=>other.def==g.def))grown.genes.AddGene(g.def,false);
        if(!grown.genes.GenesListForReading.Any(g=>g.def.defName=="RR_Halo"))
            grown.genes.AddGene(DefDatabase<GeneDef>.GetNamed("RR_Halo"),true);
        var vat=Place("GrowthVat");
        var mom=elf;
        var dad=grown;
        var genes=PregnancyUtility.GetInheritedGenes(dad,mom,out valid);
        // Like a real embryo, only proceed with a viable gene set.
        for(int i=1;!valid && i<10;i++)genes=PregnancyUtility.GetInheritedGenes(dad,mom,out valid);
        check(valid,"Viable embryo for hybrid and Elf donors");
        bool haloDraw=genes.Any(g=>g.defName=="RR_Halo");
        var grandchild=PregnancyUtility.ApplyBirthOutcome(RitualOutcomeEffectDefOf.ChildBirth.BestOutcome,1,null,genes,
            mom,vat,dad,preventLetter:true) as Pawn;
        check(grandchild?.Spawned==true,"Growth vat delivered a living child");
        check(Parent(grandchild,dad) && Parent(grandchild,mom),"Growth vat uses both donors");
        check(HaloMatchesDraw(grandchild,"vat",haloDraw),"Growth vat follows gene draw including implant policy");
        if(Ancestry.HasExternal("Elf")){
            var externalDad=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                tile:map.Tile,fixedGender:Gender.Male,forceGenerateNewPawn:true,canGeneratePawnRelations:false,
                fixedBiologicalAge:25,forcedXenotype:DefDatabase<XenotypeDef>.GetNamed("Joe_WoodElf_Xeno")));
            GenSpawn.Spawn(externalDad,spot(),map);
            genes=PregnancyUtility.GetInheritedGenes(externalDad,elf,out valid);
            var shared=PregnancyUtility.ApplyBirthOutcome(RitualOutcomeEffectDefOf.ChildBirth.BestOutcome,1,null,genes,
                elf,vat,externalDad,preventLetter:true) as Pawn;
            check(valid && shared?.Spawned==true && Ancestry.Of(shared).Concept=="Elf","Joe and native parents share an Elf ancestry");
        }

        // Force one extractable candidate, then run the stock extractor's completion and genepack logic.
        var machine=(Building_GeneExtractor)Place("GeneExtractor");
        var donor=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
            tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,fixedBiologicalAge:25,
            forcedXenotype:XenotypeDefOf.Baseliner));
        var scales=DefDatabase<GeneDef>.GetNamed("RR_EmberScales");
        foreach(var gene in donor.genes.GenesListForReading.ToArray())
            if(gene.def.endogeneCategory!=EndogeneCategory.Melanin)donor.genes.RemoveGene(gene);
        donor.genes.AddGene(scales,false);
        machine.GetDirectlyHeldThings().TryAddOrTransfer(donor);
        HarmonyLib.AccessTools.Method(typeof(Building_GeneExtractor),"Finish").Invoke(machine,null);
        check(donor.Spawned && !donor.Dead && donor.genes.HasActiveGene(scales),"Extractor returns live donor with intact endogenes");
        var recipient=gallery.pawns[3];
        var c=recipient.GetComp<OriginComp>();
        var transplant=recipient.genes.AddGene(scales,true);
        check(c.BreathDefense(DamageFamily.Fire)==.5f && c.HasHeritage("Gnome") && !c.ReplacesFire,
            "Implanted scales grant fire resistance without Dragonborn heritage");
        recipient.genes.RemoveGene(transplant);
        check(c.BreathDefense(DamageFamily.Fire)==1 && c.HasHeritage("Gnome"),"Removing implanted scales clears resistance");
    }
}
