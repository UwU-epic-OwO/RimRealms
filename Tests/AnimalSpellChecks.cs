using System;
using System.Linq;
using RimWorld;
using Verse;
namespace RimDND;
public sealed partial class OriginComp
{
    static readonly string[] PracticeSpells={"friendship","animals","messenger","awaken","beastSense"};
    internal void CheckAnimalPractice(Action<bool,string> check){
        foreach(var id in PracticeSpells){
            string problem=CastProblem(id,Pages[SpellLists.Index(id)].rank);
            check(Prepared(id) && problem==null,"Ready "+id+" "+problem);
        }
    }
    internal Pawn AnimalPlay(Action<bool,string> check,Action<string> log){
        var map=Caster.Map;
        var spot=GenRadial.RadialCellsAround(Caster.Position,45,false).First(c=>
            c.DistanceToSquared(Caster.Position)>100 && GenRadial.RadialCellsAround(c,4,true).All(x=>
            x.InBounds(map) && x.Standable(map) && !x.Fogged(map) && !x.Roofed(map) && x.GetEdifice(map)==null &&
            x.GetFirstPawn(map)==null && !x.ContainsStaticFire(map)));
        var hero=GuildCompany.Spawn(map,spot,GuildCompany.Register(),PathClass.Druid,11,false);
        hero.SetFaction(Faction.OfPlayer);
        var c=hero.GetComp<OriginComp>();
        hero.drafter.Drafted=true;
        c.StockTestMetal(ThingDefOf.Gold,200);
        c.ProbeLoadout(PracticeSpells);
        void Animal(string id,IntVec3 offset,bool wild){
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDef.Named(id),wild?null:Faction.OfPlayer,
                tile:map.Tile,forceGenerateNewPawn:true,fixedBiologicalAge:4,allowPregnant:false));
            GenSpawn.Spawn(p,spot+offset,map);
            check(CanAsk(hero,p) && c.ManualTarget("friendship",p)==wild && (wild || c.AnimalTarget("awaken",p)),id+" wild="+wild);
        }
        Animal("Muffalo",IntVec3.North*3,true);
        Animal("Alpaca",IntVec3.West*3,true);
        Animal("Alpaca",IntVec3.East*3,true);
        Animal("Wolf_Timber",IntVec3.South*3,false);
        log("Druid "+hero.LabelShort+" at "+spot);
        CameraJumper.TryJumpAndSelect(hero);
        Find.CameraDriver.SetRootPosAndSize(hero.DrawPos,12f);
        return hero;
    }

    internal void ProbeAnimals(Action<bool,string> check){
        foreach(var page in AnimalPages){
            int i=DivineIndex(page.id);
            check(i>=0 && AnimalSpell(page.id) && SaveAbility(page.id)==AnimalSave(page.id) &&
                AnimalClasses(page.id).Split(' ').All(name=>SpellLists.Required((PathClass)Enum.Parse(typeof(PathClass),name),"",i)>0),
                "Animal magic catalog "+page.name);
        }
        var map=Caster.Map;
        var wolf=PawnGenerator.GeneratePawn(PawnKindDef.Named("Wolf_Timber"),Faction.OfPlayer,map.Tile);
        try{
            var near=GenAdj.CellsAdjacent8Way(Caster).First(c=>c.Standable(map) && c.GetFirstPawn(map)==null);
            GenSpawn.Spawn(wolf,near,map);
            check(!AnimalTarget("friendship",wolf) && !AnimalTarget("animalShapes",wolf) &&
                !AnimalTarget("awaken",Caster),"Only eligible animals and willing colonists");
            bool eligible=AnimalStudent(wolf);
            bool changed=AnimalLesson(wolf,Caster);
            check(eligible==changed && wolf.Faction==Faction.OfPlayer && !AnimalLesson(wolf,Caster),
                "Awaken respects native training limits");
            var animal=wolf.GetComp<OriginComp>();
            check(AnimalTarget("awaken",wolf),"Trained animals can still awaken");
            CastAnimal("awaken",wolf,5);
            check(BoonTarget("beastSense",wolf) && !BoonTarget("beastSense",Caster),"Only tame animal scouts");
            CastBoon("beastSense",wolf,2);
            check(animal.HasBoon("beastSense") && BoonCommands().Any(a=>a.Id=="viewScout"),"Scout link and camera command");
            EndConcentration();
            check(!animal.HasBoon("beastSense"),"Concentration ends scout link");
            check(animal.AnimalVoice && !AnimalTarget("awaken",wolf) && animal.AnimalCommands().Any() &&
                wolf.Faction==Faction.OfPlayer,"Awaken gives one persistent voice and temperament");
            check(animal.Converse(Caster) && animal.voiceReady>PowerTick,"Awakened animal reports and comforts");
            Find.WindowStack.WindowOfType<ChoiceMenu>()?.Close();
            animal.Volunteer();
            animal.animalWork=false;
            animal.nextChore=0;
            check(animal.Volunteer()==null && animal.nextChore==0,"Volunteering can be disabled");
            animal.animalRecipient=Caster;
            animal.animalDeadline=PowerTick;
            animal.TickAnimalMessenger();
            check(animal.animalRecipient==null,"Expired animal message does not persist");
            check(BoonTarget("feignDeath",wolf),"Living ally can feign death");
            CastBoon("feignDeath",wolf,3);
            var protection=new Protections();
            animal.BoonResists(ref protection);
            check(animal.FeigningDeath && animal.HiddenFromSearch && !wolf.Dead && wolf.stances.stunner.Stunned &&
                protection.Factor(DamageFamily.Piercing)==.5f && protection.Factor(DamageFamily.Psychic)==1,
                "Feign Death conceals, stuns and resists physical but not psychic damage");
        }finally{if(wolf.Spawned)wolf.Destroy();}
    }
}
