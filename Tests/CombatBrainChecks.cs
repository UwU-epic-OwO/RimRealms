using System;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    internal static void CheckCombatBrains(Action<bool,string> check,Action<string> log){
        var map=Find.CurrentMap;
        Current.Game.GetComponent<SetupControls>().nativeLineages=true;
        var pos=GenRadial.RadialCellsAround(map.mapPawns.FreeColonistsSpawned.First().Position,50,true)
            .First(c=>CellRect.CenteredOn(c,9,5).All(t=>t.InBounds(map) && !t.Fogged(map) && t.Standable(map) &&
                 t.GetFirstPawn(map)==null && t.GetEdifice(map)==null));
        var enemySpells=Enum.GetValues(typeof(PathClass)).Cast<PathClass>().SelectMany(RaidKit).Distinct().ToArray();
        var playerSpells=Pages.Select(p=>p.id).Where(id=>SilverCost(id)==0 && (id is "bolt" or "armor" or "ray" or "haste" or "shield" || AutomaticPrayer(id))).ToArray();
        log($"Spell policies player {playerSpells.Length} hostile {enemySpells.Length} shared {playerSpells.Intersect(enemySpells).Count()}");
        log("Delegate "+string.Join(" ",playerSpells));
        log("Enemy "+string.Join(" ",enemySpells));
        check(playerSpells.All(id=>SpellLists.Index(id)>=0) && enemySpells.All(id=>SpellLists.Index(id)>=0),"Valid spell registrations");
        check(!playerSpells.Contains("cloudkill") && !playerSpells.Contains("wish"),"No persistent poison or wish");
        OriginComp Spawn(bool raid,XenotypeDef type,int offset){
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,raid?Faction.OfPirates:Faction.OfPlayer,
                tile:map.Tile,forceGenerateNewPawn:true,fixedBiologicalAge:25,allowPregnant:false,
                canGeneratePawnRelations:false,forcedXenotype:type,
                // The torso cut below causes 31.25% pain before modifiers.
                validatorPostGear:q=>type.defName!="Sanguophage" ||
                    q.GetStatValue(StatDef.Named("PainShockThreshold"))>.5f));
            p.health.Reset();
            p.equipment.DestroyAllEquipment();
            GenSpawn.Spawn(p,pos+IntVec3.East*offset,map);
            var c=p.GetComp<OriginComp>();
            if(raid)check(c.MakeAdventurer(PathClass.Fighter,3),"Raider "+type.defName);
            else{
                p.drafter.Drafted=true;
                c.FeatFixture(3);
                c.SetDelegate(3);
            }
            p.jobs.StopAll();
            p.stances.SetStance(new Stance_Mobile());
            return c;
        }
        // Collect actual tray entries independently of whether the pawn has personal rules.
        var audit=Spawn(false,XenotypeDefOf.Baseliner,0);
        var ids=new System.Collections.Generic.SortedSet<string>(StringComparer.Ordinal);
        var deferred=new System.Collections.Generic.SortedSet<string>(StringComparer.Ordinal);
        int builds=0;
        foreach(PathClass path in Enum.GetValues(typeof(PathClass))){
            foreach(var branch in ClassCatalog.Options(path)){
                if(branch=="Beast Master")continue; // Requires a bonded companion.
                var draft=AdventurerDraft(path,20,false,null,branch);
                if(draft==null){log("No draft "+path+"/"+branch);continue;}
                builds++;
                audit.build=draft;
                audit.Invalidate();
                foreach(var entry in audit.Actions()){
                    string id=entry.Id;
                    if(!entry.CanAuto || id==null || SpellLists.Index(id)>=0 || id.StartsWith("ray",StringComparison.Ordinal))continue;
                    ids.Add(id);
                    if(audit.Mode(id)==AutoMode.Off && !audit.DelegateReaction(id,1,false,3))deferred.Add(id);
                }
            }
        }
        log($"Delegate nonspell Auto policies {ids.Count-deferred.Count}/{ids.Count} across {builds} builds. Deferred {string.Join(" ",deferred)}");
        log("Tray "+string.Join(" ",ids));
        check(builds>=73 && ids.Count>=81 && deferred.SetEquals(new[]{"contactPatron","over"}),"Subclass action sweep");
        audit.Caster.Destroy();
        void Hurt(Pawn p){
            var wound=HediffMaker.MakeHediff(HediffDefOf.Cut,p,p.RaceProps.body.corePart);
            wound.Severity=p.genes?.Xenotype?.defName=="Sanguophage"?25:9;
            p.health.AddHediff(wound);
        }
        foreach(var type in DefDatabase<XenotypeDef>.AllDefs.Where(t=>VanillaLineages.For(t.defName)!=null)){
            var gift=VanillaLineages.For(type.defName);
            if(type.defName=="Sanguophage"){
                var patient=Spawn(false,type,0);
                var foe=Spawn(true,XenotypeDefOf.Baseliner,1);
                Hurt(patient.Caster);
                int left=patient.Charges(gift.actionId,patient.FolkUses);
                patient.Caster.health.AddHediff(HediffDefOf.Anesthetic);
                patient.TickFolkPowers();
                check(patient.Caster.Downed && !patient.PersonalFolk(type.defName) &&
                    patient.Charges(gift.actionId,patient.FolkUses)==left,"Downed pawn saves Blood Mist");
                patient.Caster.Destroy();foe.Caster.Destroy();
            }
            int samples=type.defName=="Sanguophage" && GenCommandLine.CommandLineArgPassed("rrmist")?40:1;
            for(int sample=0;sample<samples;sample++)
            foreach(bool raid in new[]{false,true}){
                var c=Spawn(raid,type,0);
                var opponent=Spawn(!raid,XenotypeDefOf.Baseliner,1);
                var p=c.Caster;
                if(type.defName=="Hussar")p.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("Gun_AssaultRifle")));
                if(type.defName is "Sanguophage" or "Genie" or "Impid" or "Starjack")Hurt(p);
                if(type.defName is "Dirtmole" or "Impid" or "Starjack")p.pather.StartPath(pos+IntVec3.West*3,PathEndMode.OnCell);
                check(Math.Abs(c.FolkFactor(gift.statName)-(1+gift.bonus/100d))<.0001,"Passive "+type.defName);
                int before=c.Charges(gift.actionId,c.FolkUses);
                if(type.defName=="Sanguophage"){
                    check(!p.Downed && p.Awake() && WorstWound(p)!=null && (raid?c.RaiderGiftReady:
                        p.Drafted && c.Delegated && c.CanAutomate && c.VisibleFoe(9) && c.HeritageReady),
                        $"Blood mist sample={sample} raid={raid} down={p.Downed} pain={p.health.hediffSet.PainTotal} drafted={p.Drafted}");
                }
                if(raid)c.TickHostileAdventurer(1);
                else{
                    check(c.Actions().Any(a=>a.Id==gift.actionId && a.CanAuto && a.Name==gift.Power),"Tray "+gift.Power);
                    c.TickFolkPowers();
                }
                check(c.Charges(gift.actionId,c.FolkUses)==before-1 && c.PersonalFolk(type.defName),
                    $"{type.defName} raid={raid} health={p.health.summaryHealth.SummaryHealthPercent} moving={p.pather.Moving} triggered");
                if(type.defName=="Hussar"){
                    var aim=StatDefOf.AimingDelayFactor.parts.OfType<ClassPart>().Single();
                    var req=StatRequest.For(p);
                    float Aim(){float factor=1;aim.TransformValue(req,ref factor);return factor;}
                    p.equipment.DestroyAllEquipment();
                    float raw=Aim();
                    check(raw<1 && Math.Abs(c.FolkFactor("AimingDelayFactor")-.9*.75)<.0001,"Hussar passive and active stack");
                    foreach(var (gun,share) in new[]{("Gun_AssaultRifle",50),("Gun_Autopistol",75)}){
                        p.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(ThingDef.Named(gun)));
                        double expected=1-(1-raw)*share/100d;
                        string report=aim.ExplanationPart(req);
                        log($"{gun} aim {Aim()} expected {expected} report {report}");
                        check(Math.Abs(Aim()-expected)<.0001 && report.Contains(share+"%") &&
                            report.Contains("×"+expected.ToString("0.####")),"Hussar aim report "+gun);
                        p.equipment.DestroyAllEquipment();
                    }
                }
                check(!c.UseXenotype(gift,raid),"No double spending");
                p.Destroy();opponent.Caster.Destroy();
            }
        }
        foreach(bool raid in new[]{false,true}){
            var c=Spawn(raid,XenotypeDefOf.Baseliner,0);
            var p=c.Caster;
            Hurt(p);
            var dose=(MagicSupply)ThingMaker.MakeThing(ThingDef.Named("RR_PotionHealing"));
            check(p.inventory.innerContainer.TryAdd(dose),"Pack one dose");
            if(!raid){
                foreach(int level in new[]{1,2}){
                    c.SetDelegate(level);
                    c.nextDrink=0;
                    check(!c.TryDrink(true),"Save only dose at "+level);
                }
                c.SetDelegate(3);
                c.nextDrink=0;
                check(c.TryDrink(true),"Delegate starts drinking");
                c.PersonalPaused=true;
                for(int i=0;i<4;i++)Find.TickManager.DoSingleTick();
                check(c.Drinking && dose.InBag(p),"Personal pause leaves delegated drink intact");
                c.SetDelegate(0);
                for(int i=0;i<4;i++)Find.TickManager.DoSingleTick();
                check(!c.Drinking && dose.InBag(p),"Delegate off cancels without cost");
                c.SetDelegate(3);
                p.jobs.StopAll();
                c.nextDelegateAction=c.nextDrink=0;
                c.TickDelegate();
            }else c.TickHostileAdventurer(1);
            check(c.Drinking,"Automatic job "+raid);
            for(int i=0;i<120 && c.Drinking;i++)Find.TickManager.DoSingleTick();
            check(!c.Drinking && dose.Destroyed && c.healingReady>PowerTick,"Paid once and applied cooldown "+raid);
            Hurt(p);
            var berry=(MagicSupply)ThingMaker.MakeThing(ThingDef.Named("RR_Goodberry"));
            check(p.inventory.innerContainer.TryAdd(berry),"Pack berry");
            p.needs.food.CurLevelPercentage=.1f;
            if(!raid && p.foodRestriction?.CurrentFoodPolicy is {} foodPolicy){
                foodPolicy.filter.SetAllow(berry.def,false);
                check(!c.WantsDrink(berry,true),"Automatic berries respect forbidden food");
                foodPolicy.filter.SetAllow(berry.def,true);
            }
            p.jobs.StopAll();
            p.stances.SetStance(new Stance_Mobile());
            c.nextDrink=0;
            check(c.TryDrink(true),"Eat when hungry and injured "+raid);
            for(int i=0;i<120 && c.Drinking;i++)Find.TickManager.DoSingleTick();
            check(berry.Destroyed && p.needs.food.CurLevelPercentage>.5f,"Berry consumed "+raid);
            foreach(string name in new[]{"Antitoxin","Stoneblood","Stride","Sight","Invisible"}){
                var item=(MagicSupply)ThingMaker.MakeThing(ThingDef.Named("RR_Potion"+name));
                check(p.inventory.innerContainer.TryAdd(item),"Pack "+name);
                p.jobs.StopAll();
                p.stances.SetStance(new Stance_Mobile());
                c.nextDrink=0;
                if(name=="Antitoxin"){
                    check(!c.WantsDrink(item,true),"Skip antitoxin while healthy");
                    HealthUtility.AdjustSeverity(p,HediffDefOf.ToxicBuildup,.25f);
                }else check(!c.WantsDrink(item,false),"No idle expenditure "+name);
                if(name=="Stride")c.delegateMovement=4;
                if(name is "Sight" or "Invisible"){
                    bool expect=name=="Sight"?map.glowGrid.GroundGlowAt(p.Position)<.3f:false;
                    check(c.WantsDrink(item,true)==expect,"Light and health gates "+name);
                    item.Destroy();
                    continue;
                }
                check(c.TryDrink(true),"Start "+name);
                for(int i=0;i<120 && c.Drinking;i++)Find.TickManager.DoSingleTick();
                check(item.Destroyed && (name=="Antitoxin"?c.PoisonWard:name=="Stoneblood"?c.TempHP==16:c.HasBoon("longstrider")),
                    "Applied "+name+" "+raid);
            }
            p.Destroy();
        }
    }
}
