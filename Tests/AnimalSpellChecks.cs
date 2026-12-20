using System;
using System.Linq;
using RimWorld;
using Verse;
namespace RimDND;
public sealed partial class OriginComp
{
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
            animal.animalRecipient=Caster;
            animal.animalDeadline=PowerTick;
            animal.TickAnimalMessenger();
            check(animal.animalRecipient==null,"Expired animal message does not persist");
        }finally{if(wolf.Spawned)wolf.Destroy();}
    }
}
