using System;
using System.Collections.Generic;
using System.Linq;
using static RimDND.PathClass;
namespace RimDND;

public sealed partial class Progression
{
    // Choices are stored by grant, never by list position in the UI.
    readonly Dictionary<string,string> grants=new();
    public static readonly string[] Abilities={"STR","DEX","CON","INT","WIS","CHA"};
    public static string[] Skills=>SkillList.All;
    static class SkillList{
        internal static readonly string[] All=Enum.GetValues(typeof(PathClass)).Cast<PathClass>().SelectMany(Trainings).Distinct().ToArray();
    }
    internal const string AdeptKey="Elemental Adept · Element",EnergyA="Energy Resistance I",EnergyB="Energy Resistance II";
    internal const string LegacyElements="All five elements (legacy)";
    static readonly string[] energyChoices={"Acid","Cold","Fire","Lightning","Thunder"};
    bool legacyAdept,legacyEnergy;
    void RestoreLegacyElements(){
        // Preserve pre-choice characters across reload and unrelated advancement.
        // The display sentinel is never offered or serialized as an option.
        legacyAdept=HasFeat("Elemental Adept") && !grants.ContainsKey(AdeptKey);
        legacyEnergy=HasFeat("Boon of Energy Resistance") && !grants.ContainsKey(EnergyA) && !grants.ContainsKey(EnergyB);
    }
    public string Grant(string key)=>grants.TryGetValue(key,out string value)?value:
        (legacyAdept && key==AdeptKey || legacyEnergy && key is EnergyA or EnergyB)?LegacyElements:"";
    public string Origin=>Grant("Origin");
    public bool HasStyle(string name)=>name!="" && (Style==name || picks.Contains(name) || Grant("Initiate")==name);
    public string[] AvailableStyles=>Styles.Where(s=>!HasStyle(s)).ToArray();
    public IEnumerable<string> KnownSkills=>HasFeat("Boon of Skill")?Skills:LearnedSkills;
    IEnumerable<string> LearnedSkills=>trainingByClass.Concat(ExtraTraining.Select(Grant)).Where(s=>s!="").Distinct();
    static readonly string[] ExtraTraining={"Skilled 1","Skilled 2","Skilled 3","Skill Expert","Lore proficiency"};
    // Unpack replays each class choice before that level's grants. Retraining
    // must offer the same choices without rebuilding a character for each row.
    int FeatLevel(string name)=>Origin==name?1:Array.IndexOf(feats,name)+1;
    int ClassRankLevel(PathClass path,int rank){
        for(int i=0;i<levels.Count;i++)if(levels[i]==path && --rank==0)return i+1;
        return 0;
    }
    bool TrainedBy(string skill,int level,bool includeGrants){
        int path=Array.IndexOf(trainingByClass,skill);
        if(path>=0){
            int learned=levels[0]==(PathClass)path?1:ClassRankLevel((PathClass)path,3);
            return learned>0 && learned<=level;
        }
        int grant=Grant("Lore proficiency")==skill?ClassRankLevel(Bard,3):
            Grant("Skill Expert")==skill?FeatLevel("Skill Expert"):FeatLevel("Skilled");
        return grant>0 && (grant<level || includeGrants && grant==level);
    }
    void TransferExpertise(string from,string to){
        if(from=="" || from==to)return;
        for(int i=0;i<picks.Count;i++)if(picks[i]==from)picks[i]=to;
        if(Grant("Expertise")==from)grants["Expertise"]=to;
    }
    public int FeatIncrease(int i)=>grants.Count(k=>k.Key.StartsWith("Score ") && k.Value==Abilities[i]);
    public bool TrainedSave(int i)=>BaseSave(i)||Grant("Score Resilient")==Abilities[i];
    bool BaseSave(int i){
        if(Level==0)return false;
        if(Rank(Monk)>=14 || Rank(Rogue)>=15 && i>=4)return true;
        if(i==4 && Rank(Ranger)>=7 && Subclass(Ranger)=="Gloom Stalker")return true;
        return ClassAt(1) switch {
            PathClass.Fighter or Barbarian=>i is 0 or 2, Monk or Ranger=>i is 0 or 1,
            Rogue=>i is 1 or 3, Bard=>i is 1 or 5, Sorcerer=>i is 2 or 5,
            Artificer=>i is 2 or 3, Druid or PathClass.Wizard=>i is 3 or 4, _=>i is 4 or 5
        };
    }
    public static string[] Related(string name){
        string indices=name switch {
            "Actor"=>"5","Inspiring Leader"=>"45",
            "Athlete" or "Charger" or "Dual Wielder" or "Grappler" or "Moderately Armored" or
            "Piercer" or "Polearm Master" or "Sentinel" or "Slasher" or "Weapon Master" or
            "Martial Weapon Training" or "Mage Slayer" or "Lightly Armored"=>"01",
            "Chef"=>"24", "Crusher" or "Heavy Armor Master"=>"02",
            "Crossbow Expert" or "Defensive Duelist" or "Medium Armor Master" or "Sharpshooter" or "Skulker"=>"1",
            "Durable"=>"2",
            "Great Weapon Master" or "Heavily Armored" or "Shield Master"=>"0",
            "Keen Mind"=>"3","Observant"=>"34","Mounted Combatant"=>"014","Poisoner"=>"13",
            "Speedy"=>"12","Dungeon Delver"=>"14",
            "Elemental Adept" or "Fey Touched" or "Ritual Caster" or "Shadow Touched" or "Spell Sniper" or
            "Telekinetic" or "Telepathic" or "War Caster"=>"345",
            _=>"012345"
        };
        return indices.Select(c=>Abilities[c-'0']).ToArray();
    }
    internal IEnumerable<string> GrantedFeats=>feats.Append(Origin).Where(s=>s!="");
    // The game assembly supplies the spell catalogue. The standalone progression tools omit it.
    partial void SpellKeys(List<string> keys);
    partial void SpellOptions(string key,ref string[] choices);
    partial void ChangingSpellGrant(string key,string value);
    bool CanTakeFeat(string name)=>name=="Magic Initiate"?GrantedFeats.Count(f=>f==name)<3:!HasFeat(name);
    // Recall restores shared slots. Pact slots, innate spells and feat charges have separate ledgers.
    internal bool HasSharedSlots=>Wizard>0 || Rank(Bard)+Rank(Cleric)+Rank(Druid)+Rank(Paladin)+Rank(Ranger)+Rank(Artificer)+Rank(Sorcerer)>0 ||
        Subclass(PathClass.Fighter)=="Eldritch Knight" || Subclass(Rogue)=="Arcane Trickster";
    internal string[] AvailableBoons()=>ClassCatalog.Boons.Where(f=>f!="Boon of Spell Recall" || HasSharedSlots).ToArray();
    public IEnumerable<string> GrantKeys(){
        if(Level==0)yield break;
        yield return "Origin";
        if(Subclass(Bard)=="Lore")yield return "Lore proficiency";
        foreach(var f in GrantedFeats){
            if(ClassCatalog.PointsFor(f)==1)yield return "Score "+f;
            if(f=="Skilled")foreach(var k in ExtraTraining.Take(3))yield return k;
            if(f=="Skill Expert"){yield return "Skill Expert";yield return "Expertise";}
            if(f=="Fighting Initiate")yield return "Initiate";
            if(f=="Elemental Adept")yield return AdeptKey;
            if(f=="Boon of Energy Resistance"){yield return EnergyA;yield return EnergyB;}
        }
        var spells=new List<string>();
        SpellKeys(spells);
        foreach(var key in spells)yield return key;
    }
    public string[] GrantOptions(string key){
        string current=Grant(key);
        if(key=="Origin")return ClassCatalog.Origins.Where(x=>(x=="Magic Initiate"?feats.Count(f=>f==x)<3:!feats.Contains(x)) &&
            (x!="Skilled" || x==current || Skills.Except(LearnedSkills).Count()>=3)).ToArray();
        if(key=="Initiate")return Styles.Where(x=>x==current || !HasStyle(x)).ToArray();
        if(key==AdeptKey)return energyChoices.ToArray();
        if(key is EnergyA or EnergyB)return energyChoices.Where(x=>x!=Grant(key==EnergyA?EnergyB:EnergyA)).ToArray();
        if(key=="Expertise"){
            int source=FeatLevel("Skill Expert");
            return LearnedSkills.Except(picks).Where(s=>TrainedBy(s,source,true)).ToArray();
        }
        if(ExtraTraining.Contains(key)){
            bool transfer=IsExpert(current);
            return Skills.Where(x=>x==current || !LearnedSkills.Contains(x) && !(transfer && IsExpert(x))).ToArray();
        }
        if(key.StartsWith("Score "))return Related(key.Substring(6)).Where(s=>key!="Score Resilient" ||
            s==current || !BaseSave(Array.IndexOf(Abilities,s))).ToArray();
        string[] options=Array.Empty<string>();
        SpellOptions(key,ref options);
        return options;
    }
    public bool SetGrant(string key,string value){
        if(!GrantKeys().Contains(key)||!GrantOptions(key).Contains(value))return false;
        ChangingSpellGrant(key,value);
        if(key==AdeptKey)legacyAdept=false;
        if(key is EnergyA or EnergyB)legacyEnergy=false;
        if(ExtraTraining.Contains(key))TransferExpertise(Grant(key),value);
        grants[key]=value;
        foreach(var old in grants.Keys.Except(GrantKeys()).ToArray())grants.Remove(old);
        if(!LearnedSkills.Contains(Grant("Expertise")))grants.Remove("Expertise");
        Refresh();
        return true;
    }
    public bool HasPending=>GrantKeys().Any(k=>Grant(k)=="" && GrantOptions(k).Length>0);
    public bool IsImprovement(int level){
        var c=ClassAt(level);
        return ASI(c,levels.Take(level).Count(x=>x==c));
    }
    internal string[] RetrainFeats(int level){
        if(level==0)return GrantOptions("Origin");
        var pool=FeatAt(level).StartsWith("Boon of ")?ClassCatalog.Boons:ClassCatalog.Feats;
        return pool.Where(f=>(f==FeatAt(level)||CanTakeFeat(f)) &&
            (f!="Boon of Spell Recall" || HasSharedSlots || f==FeatAt(level)) &&
            (f!="Resilient"||f==FeatAt(level)||GrantOptions("Score Resilient").Length>0) &&
            (f!="Skilled"||f==FeatAt(level)||Skills.Except(LearnedSkills).Count()>=3) &&
            (f!="Skill Expert"||f==FeatAt(level)||Skills.Except(LearnedSkills).Any())).ToArray();
    }
    public bool RetrainFeat(int level,string value){
        if(level==0)return SetGrant("Origin",value);
        if(level<1 || level>Level || !IsImprovement(level) && FeatAt(level)=="" || !RetrainFeats(level).Contains(value))return false;
        if(value==ClassCatalog.Improvement)value="";
        if(FeatAt(level)=="" && value!=""){
            if(Points<2)return false;
            Points-=2;
        }
        if(FeatAt(level)!="" && value=="")Points+=2;
        feats[level-1]=value;
        if(!HasFeat("Elemental Adept"))legacyAdept=false;
        if(!HasFeat("Boon of Energy Resistance"))legacyEnergy=false;
        foreach(var old in grants.Keys.Except(GrantKeys()).ToArray())grants.Remove(old);
        if(!LearnedSkills.Contains(Grant("Expertise")))grants.Remove("Expertise");
        Refresh();
        return true;
    }
    internal void RefundScores(){
        Points+=spent.Sum();
        Array.Clear(spent,0,spent.Length);
    }
    internal string[] TrainingOptions(PathClass c)=>Trainings(c).Where(s=>s==Training(c)||!KnownSkills.Contains(s)).ToArray();
    internal void RetrainSkill(PathClass c,string value){
        string old=Training(c);
        if(old==""||!TrainingOptions(c).Contains(value))return;
        trainingByClass[(int)c]=value;
        TransferExpertise(old,value);
        Refresh();
    }
    internal ClassCatalog.DecisionDef DecisionAt(int level){
        var c=ClassAt(level);
        return ClassCatalog.PickAt(c,levels.Take(level).Count(x=>x==c),Subclass(c));
    }
    internal string[] PickOptions(int level){
        var d=DecisionAt(level);
        if(d.Expertise){
            int boon=FeatLevel("Boon of Skill");
            bool all=boon>0 && boon<level;
            return (all?Skills:LearnedSkills).Where(s=>s==Pick(level) || !IsExpert(s) && (all || TrainedBy(s,level,false))).ToArray();
        }
        if(d.Title=="Fighting Style")return Styles.Where(s=>s==Pick(level)||!HasStyle(s)).ToArray();
        return d.Options.Where(EligiblePick).ToArray();
    }
    internal void RetrainPick(int level,string value){
        if(!PickOptions(level).Contains(value))return;
        picks[level-1]=value;
        Refresh();
    }
    public bool ChangeStyle(int level,string name){
        if(level<1||level>Level||!AvailableStyles.Contains(name))return false;
        if(Styles.Contains(Pick(level)))picks[level-1]=name;
        else if(ClassAt(level)==PathClass.Fighter && levels.IndexOf(PathClass.Fighter)==level-1)Style=name;
        else return false;
        Refresh();
        return true;
    }
    string GrantData()=>string.Join(",",grants.OrderBy(p=>p.Key,StringComparer.Ordinal).Select(p=>p.Key+"="+p.Value));
    bool RestoreGrants(Dictionary<string,string> pending){
        // Restore after the source level so later expertise choices can use the new proficiencies.
        if(pending.TryGetValue("Origin",out string origin)){
            if(!SetGrant("Origin",origin))return false;
            pending.Remove("Origin");
        }
        foreach(string key in GrantKeys().OrderBy(k=>k=="Expertise").ToArray()){
            if(!pending.TryGetValue(key,out string value))continue;
            // A later retraining choice can require a higher rank than the original unlock.
            // Unpack rejects every entry still unresolved after the final level.
            if(!SetGrant(key,value))continue;
            pending.Remove(key);
        }
        return true;
    }
}
