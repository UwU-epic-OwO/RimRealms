using System;
using System.Linq;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // Keep class preparation and ancestry separate. A dormant heritage must
    // never leave behind a class spell, or erase a previously stored page.
    internal bool LineageBook=>!HasForm && HeritageName is "Elf" or "Gnome" or "Tiefling" or "Aasimar";
    bool LineageReady=>Ready || !Active && Caster.Spawned && !Caster.Dead && HeritageReady && LineageBook;
    internal bool LineageAdvantage(Ability ability,string effect){
        if(ability is Ability.INT or Ability.WIS or Ability.CHA && HasHeritage("Gnome"))return true;
        if(!HasHeritage("Elf") || effect==null)return false;
        foreach(var page in Pages)
            if(CharmSpell(page.id) && (effect==page.name || effect==page.id || effect.StartsWith(page.name+" · ",StringComparison.Ordinal)))return true;
        return false;
    }
    // One unlock list for both the branch preview and live spell eligibility.
    static readonly (string family,string path,string id,int level)[] innate={
        ("Aasimar",null,"light",1),
        ("Elf","Wood","druidcraft",1),("Elf","Wood","longstrider",3),("Elf","Wood","passTrace",5),
        ("Elf","Drow","dancingLights",1),("Elf","Drow","faerieFire",3),("Elf","Drow","darkness",5),
        ("Elf","High","prestidigitation",1),("Elf","High","detectMagic",3),("Elf","High","misty",5),
        ("Gnome","Rock","mending",1),("Gnome","Rock","prestidigitation",1),
        ("Gnome","Forest","minorIllusion",1),("Gnome","Forest","animals",1),
        ("Tiefling",null,"thaumaturgy",1),
        ("Tiefling","Abyssal","poisonSpray",1),("Tiefling","Abyssal","sicknessRay",3),("Tiefling","Abyssal","hold",5),
        ("Tiefling","Chthonic","chill",1),("Tiefling","Chthonic","falseLife",3),("Tiefling","Chthonic","enfeeble",5),
        ("Tiefling","Infernal","bolt",1),("Tiefling","Infernal","rebuke",3),("Tiefling","Infernal","darkness",5)
    };
    static readonly System.Collections.Generic.Dictionary<string,(string family,string path,string id,int level)[]> innateBySpell=
        innate.GroupBy(g=>g.id).ToDictionary(g=>g.Key,g=>g.ToArray());
    internal static string LineageMagicDescription(string name,string lineage){
        string passive=name switch{
            "Elf"=>"Advantage against charms. Magical sleep cannot affect you.",
            "Gnome"=>"Advantage on Intelligence, Wisdom and Charisma saves.",
            _=>""
        };
        var grants=innate.Where(g=>g.family==name && (g.path==null || g.path==lineage))
            .GroupBy(g=>g.level).Select(group=>"RR_InnateLevel".Translate(group.Key,
                string.Join(" · ",group.Select(g=>DisplayText.Get(Pages[SpellLists.Index(g.id)].name)))).ToString());
        string uses=name!="Gnome"?"RR_InnateFree".Translate().ToString():lineage=="Rock"?
            DisplayText.Get("Both cantrips are always prepared."):"RR_InnateForest".Translate().ToString();
        return (passive==""?"":DisplayText.Get(passive)+"\n")+string.Join("\n",grants)+"\n"+uses;
    }
    string LineageSource(string id,out int level){
        level=1;
        if(id!=null && innateBySpell.TryGetValue(id,out var sources))
            foreach(var g in sources)
                if(HasHeritage(g.family) && (g.path==null || Lineage(g.family)==g.path)){
                    level=g.level;
                    return g.family;
                }
        return null;
    }
    internal bool LineageSpell(string id)=>LineageSource(id,out int need)!=null && Math.Max(1,build?.Level??0)>=need;
    int HeritageCastingMod=>Math.Max(SaveMod(Ability.INT),Math.Max(SaveMod(Ability.WIS),SaveMod(Ability.CHA)));
    int LineageLimit(string id)=>id=="animals"?Math.Max(2,Proficiency):1;
    string LineageGift(string id,int rank,bool spend){
        if(!LineageSpell(id) || rank!=Pages[SpellLists.Index(id)].rank)return null;
        string key="ancestry."+id;
        int max=LineageLimit(id),left=Charges(key,max);
        if(left<=0 || spend && !SpendCharge(key,max))return null;
        return "RR_InnateCost".Translate(left,max);
    }
    internal string LineageStatus(string id,int rank){
        if(rank==0)return "Innate · Always prepared";
        string key="ancestry."+id;
        int max=LineageLimit(id);
        return "RR_InnateStatus".Translate(Charges(key,max),max);
    }
}
