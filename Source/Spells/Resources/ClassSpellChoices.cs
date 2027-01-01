using System;
using System.Collections.Generic;
using System.Linq;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class Progression
{
    internal const string LandKey="Land terrain",VestigeKey="Vestige domain";
    internal const string TomeOne="Tome ritual I",TomeTwo="Tome ritual II";
    static readonly string[] terrains={"Arid","Polar","Temperate","Tropical"};
    static readonly string[] domains={"Life","Light","Trickery","War"};
    static readonly string[] discovery={"Magical Discoveries I","Magical Discoveries II"};
    static readonly string[] arcanaTricks={"Student of Arcana I","Student of Arcana II"};
    static readonly string[] moonTrick={"Primal Lore"};
    static readonly string[] tome={"Tome cantrip I","Tome cantrip II","Tome cantrip III",TomeOne,TomeTwo};
    static readonly string[] studies=Enumerable.Range(1,9).Select(i=>"School study "+i).ToArray();
    internal static string SchoolOf(string sub)=>sub switch{
        "Conjurer"=>"Conjuration","Enchanter"=>"Enchantment","Necromancer"=>"Necromancy","Transmuter"=>"Transmutation",
        "Abjuration" or "Evocation" or "Illusion" or "Divination"=>sub,_=>null
    };
    static string[] GroupOf(string key)=>discovery.Contains(key)?discovery:arcanaTricks.Contains(key)?arcanaTricks:
        moonTrick.Contains(key)?moonTrick:tome.Contains(key)?tome:studies.Contains(key)?studies:null;

    void ClassSpellKeys(List<string> keys){
        if(Subclass(C.Druid)=="Land")keys.Add(LandKey);
        if(Subclass(C.Warlock)=="Vestige")keys.Add(VestigeKey);
        if(Selected("Pact of the Tome"))keys.AddRange(tome);
        if(Subclass(C.Bard)=="Lore" && Rank(C.Bard)>=6)keys.AddRange(discovery);
        if(Subclass(C.Bard)=="College of the Moon")keys.AddRange(moonTrick);
        if(Subclass(C.Cleric)=="Arcana")keys.AddRange(arcanaTricks);
        if(SchoolOf(Subclass(C.Wizard))!=null)keys.AddRange(studies.Take((Rank(C.Wizard)+1)/2));
    }

    // A grant belongs to its own class even if the page was learned elsewhere.
    internal int ChoiceLevel(C path,string id){
        if(grants.Count==0)return 0;
        var group=path switch{
            C.Bard=>Subclass(path)=="Lore"?discovery:moonTrick,
            C.Cleric=>arcanaTricks,C.Warlock=>tome,_=>null
        };
        if(group!=null)foreach(var key in group)if(Grant(key)==id)
            return group==tome?1:group==discovery?Math.Max(6,2*OriginComp.Pages[SpellLists.Index(id)].rank-1):3;
        return 0;
    }
    internal bool Studied(string id){
        foreach(string key in studies)if(Grant(key)==id)return true;
        return false;
    }
    string[] ClassSpellOptions(string key,string[] group){
        var taken=new HashSet<string>(group.Where(k=>k!=key).Select(Grant));
        var school=SchoolOf(Subclass(C.Wizard));
        bool Valid(int i){
            var p=OriginComp.Pages[i];
            if(taken.Contains(p.id))return false;
            if(group==tome)return key is TomeOne or TomeTwo?p.rank==1 && OriginComp.OptionalRitual(p.id):p.rank==0;
            if(group==studies)return p.rank>0 && p.rank<=Math.Max(2,Array.IndexOf(studies,key)+1) &&
                p.school==school && SpellLists.Required(C.Wizard,"",i)>0;
            if(group==discovery)return p.rank<=Math.Min(9,(Rank(C.Bard)+1)/2) &&
                (SpellLists.Required(C.Cleric,"",i)>0 || SpellLists.Required(C.Druid,"",i)>0 || SpellLists.Required(C.Wizard,"",i)>0);
            return p.rank==0 && SpellLists.Required(group==arcanaTricks?C.Wizard:C.Druid,"",i)>0;
        }
        return Enumerable.Range(0,OriginComp.Pages.Length).Where(Valid).OrderBy(i=>OriginComp.Pages[i].rank)
            .ThenBy(i=>OriginComp.Pages[i].name,StringComparer.Ordinal).Select(i=>OriginComp.Pages[i].id).ToArray();
    }
    internal static string GroupLabel(string key,string value)=>key==VestigeKey?
        DisplayText.Specialization(C.Cleric,value):DisplayText.Get(value);
    internal static string GroupDetail(string key,string value)=>string.Join("\n",
        SpellLists.Gifts(key==LandKey?C.Druid:C.Cleric,value).GroupBy(p=>p.Value).OrderBy(g=>g.Key)
            .Select(g=>"RR_InnateLevel".Translate(g.Key,string.Join(" · ",g.Select(p=>
                DisplayText.Get(OriginComp.Pages[SpellLists.Index(p.Key)].name)))).ToString()));
}
