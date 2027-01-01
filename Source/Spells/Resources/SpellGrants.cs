using System;
using System.Collections.Generic;
using System.Linq;
using C=RimDND.PathClass;
namespace RimDND;

public sealed partial class Progression
{
    // Keep keys and spell IDs stable across translation, catalogue sorting and save upgrades.
    static readonly string[] lists={"Cleric","Druid","Wizard"};
    static readonly string[] stats={"INT","WIS","CHA"};
    internal static readonly string[] Arcana={"Mystic Arcanum VI","Mystic Arcanum VII","Mystic Arcanum VIII","Mystic Arcanum IX"};
    internal static readonly string[] DomainMastery={"Arcane Mastery VI","Arcane Mastery VII","Arcane Mastery VIII","Arcane Mastery IX"};
    static readonly string[] prior={"gate","teleport","sun","trueReturn"};
    internal const string Master1="Spell Mastery I",Master2="Spell Mastery II",Sig1="Signature Spells I",Sig2="Signature Spells II";
    static readonly string[] paths={"Initiate I","Initiate II","Initiate III"};
    static readonly string[] firstKeys=paths.Select(p=>p+First).ToArray();
    static readonly string[] secondKeys=paths.Select(p=>p+Second).ToArray();
    static readonly string[] spellKeys=paths.Select(p=>p+LevelOne).ToArray();
    static readonly string[] pools={"initiate1","initiate2","initiate3"};
    const string ListKey=" · List",StatKey=" · Ability",First=" · Cantrip A",Second=" · Cantrip B",LevelOne=" · Rank 1";
    internal const string FeySpell="Fey Touched · Rank 1",ShadowSpell="Shadow Touched · Rank 1";
    internal static readonly string[] RitualKeys={"Ritual I","Ritual II","Ritual III","Ritual IV","Ritual V","Ritual VI"};
    // Build the lists lazily. The spell catalogue itself depends on class definitions.
    static class FeatPages{
        static string[] Filter(Func<string,string,bool> eligible)=>OriginComp.Pages
            .Where(p=>p.rank==1 && eligible(p.id,p.school)).OrderBy(p=>p.name,StringComparer.Ordinal).Select(p=>p.id).ToArray();
        internal static readonly string[] Rituals=Filter((id,_)=>OriginComp.OptionalRitual(id) || OriginComp.Ritual(id,1));
        internal static readonly string[] Fey=Filter((_,school)=>school is "Divination" or "Enchantment");
        internal static readonly string[] Shadow=Filter((_,school)=>school is "Illusion" or "Necromancy");
    }
    partial void SpellKeys(List<string> keys){
        ClassSpellKeys(keys);
        int n=GrantedFeats.Count(x=>x=="Magic Initiate");
        foreach(string p in paths.Take(n)){
            keys.Add(p+ListKey);keys.Add(p+StatKey);
            keys.Add(p+First);keys.Add(p+Second);keys.Add(p+LevelOne);
        }
        if(HasFeat("Ritual Caster"))keys.AddRange(RitualKeys.Take(Math.Min(Tier(Level)+1,FeatPages.Rituals.Length)));
        if(HasFeat("Fey Touched"))keys.Add(FeySpell);
        if(HasFeat("Shadow Touched"))keys.Add(ShadowSpell);
        if(Rank(C.Wizard)>=18){keys.Add(Master1);keys.Add(Master2);}
        if(Rank(C.Wizard)>=20){keys.Add(Sig1);keys.Add(Sig2);}
        if(Rank(C.Cleric)>=17 && Subclass(C.Cleric)=="Arcana")keys.AddRange(DomainMastery);
        for(int i=0;i<4;i++)if(Rank(C.Warlock)>=11+2*i)keys.Add(Arcana[i]);
    }
    internal static bool IsSpellChoice(string key)=>GroupOf(key)!=null || key is Master1 or Master2 or Sig1 or Sig2 || RitualKeys.Contains(key) ||
        Arcana.Contains(key) || DomainMastery.Contains(key) || key.EndsWith(First)||key.EndsWith(Second)||key.EndsWith(LevelOne);
    internal static string SpellLabel(string key,string id)=>key is LandKey or VestigeKey?GroupLabel(key,id):IsSpellChoice(key) && SpellLists.Index(id) is int i && i>=0?OriginComp.Pages[i].name:id;
    partial void ChangingSpellGrant(string key,string value){
        if(!key.EndsWith(ListKey)||Grant(key)==value)return;
        string p=key.Substring(0,key.Length-ListKey.Length);
        grants.Remove(p+First);grants.Remove(p+Second);grants.Remove(p+LevelOne);
    }
    // Options are read every UI frame. Cache the stable catalogue by source and rank.
    static readonly Dictionary<(C,int,bool),string[]> catalog=new();
    partial void SpellOptions(string key,ref string[] choices){
        if(key==LandKey){choices=terrains;return;}
        if(key==VestigeKey){choices=domains;return;}
        if(GroupOf(key) is {} group){choices=ClassSpellOptions(key,group);return;}
        if(key==FeySpell){choices=FeatPages.Fey;return;}
        if(key==ShadowSpell){choices=FeatPages.Shadow;return;}
        if(RitualKeys.Contains(key)){
            choices=FeatPages.Rituals.Except(RitualKeys.Where(k=>k!=key).Select(Grant)).ToArray();
            return;
        }
        if(key.EndsWith(ListKey)){
            choices=lists.Except(paths.Select(p=>p+ListKey).Where(k=>k!=key).Select(Grant)).ToArray();
            return;
        }
        if(key.EndsWith(StatKey)){choices=stats;return;}
        if(!IsSpellChoice(key))return;
        C path=C.Wizard;
        int rank=key switch{Master1=>1,Master2=>2,Sig1 or Sig2=>3,_=>0};
        string other=key==Sig1?Grant(Sig2):key==Sig2?Grant(Sig1):"";
        int a=Array.IndexOf(Arcana,key);
        int domain=Array.IndexOf(DomainMastery,key);
        if(a>=0){path=C.Warlock;rank=6+a;}
        else if(domain>=0)rank=6+domain;
        else if(rank==0){
            string p=paths.First(s=>key.StartsWith(s+" · ",StringComparison.Ordinal));
            if(!Enum.TryParse(Grant(p+ListKey),out path))return;
            if(key.EndsWith(LevelOne))rank=1;
            else other=Grant(p+(key.EndsWith(First)?Second:First));
        }
        bool mastery=key is Master1 or Master2;
        var source=(path,rank,mastery);
        if(!catalog.TryGetValue(source,out var pages)){
            pages=OriginComp.Pages.Where((s,i)=>s.rank==rank && SpellLists.Required(path,"",i)>0 &&
                !OriginComp.Ritual(s.id,rank) && !(mastery && s.id is "shield" or "rebuke" or "magicalSilence"))
                .OrderBy(s=>s.name,StringComparer.Ordinal).Select(s=>s.id).ToArray();
            catalog[source]=pages;
        }
        choices=other==""?pages:pages.Where(id=>id!=other).ToArray();
    }
    // Preserve pre-choice Wizard loadouts until the player confirms replacements.
    internal string WizardPick(string key)=>Grant(key) is {Length:>0} id?id:key switch{
        Master1=>"armor",Master2=>"misty",Sig1=>"haste",Sig2=>"animate",_=>""};
    internal string WizardGift(string id,int rank){
        if(Rank(C.Wizard)<18)return null;
        if(rank==1 && id==WizardPick(Master1)||rank==2 && id==WizardPick(Master2))return "mastery";
        if(rank!=3 || Rank(C.Wizard)<20)return null;
        if(id==WizardPick(Sig1))return "signature";
        if(id==WizardPick(Sig2))return "signature2";
        return null;
    }
    internal bool DomainGift(int rank,string id)=>rank is >=6 and <=9 && Rank(C.Cleric)>=17 &&
        Subclass(C.Cleric)=="Arcana" && Grant(DomainMastery[rank-6])==id;
    internal bool ArcanumAllows(int rank,string id)=>rank<6 || Grant(Arcana[rank-6]) is not {Length:>0} chosen || chosen==id;
    internal bool ArcanumReady(int rank,string id)=>rank>=6 && Rank(C.Warlock)>=2*rank-1 &&
        (Grant(Arcana[rank-6]) is {Length:>0} chosen?chosen:prior[rank-6])==id;
    internal void FillSpellChoices(int seed=0){
        if(HasFeat("Boon of Energy Resistance") && Grant(EnergyA)=="" && Grant(EnergyB)==""){
            SetGrant(EnergyA,"Fire");
            SetGrant(EnergyB,"Cold");
        }
        var keys=new List<string>();
        SpellKeys(keys);
        foreach(string key in keys){
            if(Grant(key)!="")continue;
            int i=Array.IndexOf(Arcana,key);
            if(!SetGrant(key,i>=0?prior[i]:WizardPick(key))){
                var options=GrantOptions(key);
                if(options.Length==0)continue;
                string preferred=key switch{
                    LandKey or VestigeKey=>options[(seed&int.MaxValue)%options.Length],
                    "Magical Discoveries I"=>"fireball","Magical Discoveries II"=>"guiding",
                    "Student of Arcana I"=>"bolt","Student of Arcana II"=>"frostRay",
                    "Primal Lore"=>"starryWisp",TomeOne=>"detectMagic",TomeTwo=>"identify",
                    "Tome cantrip I"=>"sacred","Tome cantrip II"=>"shockGrasp","Tome cantrip III"=>"frostRay",
                    _=>null
                };
                SetGrant(key,options.Contains(preferred)?preferred:options[0]);
            }
        }
    }
    internal int InitiateIndex(string id,int start=0){
        if(!grants.ContainsKey("Initiate I · List") || string.IsNullOrEmpty(id))return -1;
        for(int i=start;i<paths.Length;i++){
            if(!grants.ContainsKey(firstKeys[i]))break;
            if(Grant(firstKeys[i])==id || Grant(secondKeys[i])==id || Grant(spellKeys[i])==id)return i;
        }
        return -1;
    }
    internal Ability InitiateStat(int i)=>Enum.Parse<Ability>(Grant(paths[i]+StatKey));
    internal string InitiateList(int i)=>Grant(paths[i]+ListKey);
    internal static string InitiatePool(int i)=>pools[i];
    internal bool HasFeatBook=>grants.ContainsKey("Initiate I · List") || grants.ContainsKey(FeySpell) ||
        grants.ContainsKey(ShadowSpell) || grants.ContainsKey(RitualKeys[0]);
    internal bool RitualGrant(string id){
        if(!grants.ContainsKey(RitualKeys[0]) || string.IsNullOrEmpty(id))return false;
        foreach(string key in RitualKeys)if(Grant(key)==id)return true;
        return false;
    }
    internal string TouchSource(string id){
        if(string.IsNullOrEmpty(id))return null;
        if(grants.TryGetValue(FeySpell,out string fey) && (id=="misty" || id==fey))return "Fey Touched";
        if(grants.TryGetValue(ShadowSpell,out string shadow) && (id=="invisibility" || id==shadow))return "Shadow Touched";
        return null;
    }
    internal Ability FeatAbility(string feat)=>Grant("Score "+feat) switch{"WIS"=>Ability.WIS,"CHA"=>Ability.CHA,_=>Ability.INT};
    // Bind cooldowns to the source, so changing the chosen spell never restores a charge.
    internal static string TouchPool(string id,string feat)=>id is "misty" or "invisibility" ? "touch."+id : "touch."+feat;
}

public sealed partial class OriginComp
{
    bool RitualFeat(string id)=>Active && build?.RitualGrant(id)==true;
    bool Initiated(string id)=>Active && build!=null && (build.InitiateIndex(id)>=0 || build.TouchSource(id)!=null || build.RitualGrant(id));
    bool GrantedPage(int i){
        var p=Pages[i];
        return Initiated(p.id) || build?.WizardGift(p.id,p.rank)!=null || build?.ArcanumReady(p.rank,p.id)==true ||
            build?.DomainGift(p.rank,p.id)==true;
    }
}
