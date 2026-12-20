using System;
using System.Linq;
using RimWorld;
using Verse;
namespace RimDND;
public sealed partial class OriginComp
{
    internal void ProbeDivinations(Action<bool,string> check){
        foreach(var p in DivinationPages){
            int i=DivineIndex(p.id);
            check(i>=0 && GroundSpell(p.id) && GroundRange(p.id)==DivinationRange(p.id) &&
                OptionalRitual(p.id)==DivinationRitual(p.id) && DivinationClasses(p.id).Split(' ').All(
                    name=>SpellLists.Required((PathClass)Enum.Parse(typeof(PathClass),name),"",i)>0),
                "Divination catalog "+p.name);
        }
        check(DivinationAim("augury",Caster.Position) && !DivinationAim("locateObject",IntVec3.Invalid),
            "Divinations require valid explored origins");
        check(OracleLife(Caster).Contains(Caster.LabelShort) && OracleHistory(Caster).Contains(Caster.LabelShort),"Scrying and lore recognize the subject");
        var sample=ThingMaker.MakeThing(ThingDefOf.Steel);
        sample.stackCount=3;
        check(OracleItem(sample).Contains("silver") && !OracleSubject("identify",sample),"Identify values stacks and refuses unspawned targets");
    }
}
