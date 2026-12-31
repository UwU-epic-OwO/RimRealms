using System;
using System.Collections.Generic;
using System.Linq;
using static RimDND.PathClass;

namespace RimDND
{
    // Numeric ids are persisted. Append future classes in stable order.
    public enum PathClass { Fighter, Wizard, Barbarian, Bard, Cleric, Druid, Monk, Paladin, Ranger, Rogue, Sorcerer, Warlock, Artificer }

    public sealed partial class Progression
    {
        readonly List<PathClass> levels=new();
        readonly List<string> picks=new();
        public string Pick(int level)=>picks[level-1];
        public const int ClassCount=(int)Artificer+1;
        readonly int[] ranks=new int[ClassCount],spent=new int[6];
        readonly string[] trainingByClass=Enumerable.Repeat("",ClassCount).ToArray(), specialties=Enumerable.Repeat("",ClassCount).ToArray();
        readonly Dictionary<string,double> factors=new();
        public int Level=>levels.Count;
        public int Rank(PathClass path)=>ranks[(int)path];
        public int Fighter=>Rank(PathClass.Fighter);
        public int Wizard=>Rank(PathClass.Wizard);
        public PathClass ClassAt(int level)=>levels[level-1];
        public IEnumerable<PathClass> Classes=>levels.Distinct();
        public string Style {get;private set;}="";
        public string Training(PathClass path)=>trainingByClass[(int)path];
        public string Subclass(PathClass path)=>specialties[(int)path];
        public string FighterTraining=>Training(PathClass.Fighter);
        public string WizardTraining=>Training(PathClass.Wizard);
        public int XP {get;set;}
        public int Cost=>Experience.Cost(Level);
        public int Points {get;private set;}
        public int Spent(int i)=>spent[i]+FeatIncrease(i);
        public static readonly string[] Styles={"Archery","Dueling","Defense","Two-Weapon Fighting","Great Weapon Fighting","Thrown Weapon Fighting","Unarmed Fighting","Blind Fighting","Interception","Protection"};
        static readonly string[] martial={"Athletics","Field Engineering","Scouting","Animal Handling"};
        static readonly string[] scholarly={"Scholarship","Arcana","Medicine","Investigation"};
        static readonly string[] social={"Diplomacy","Performance","Medicine","Investigation"};
        static readonly string[] nature={"Animal Handling","Survival","Medicine","Scouting"};
        static readonly string[] agile={"Scouting","Investigation","Athletics","Field Engineering"};
        public static string[] Trainings(PathClass path)=>path switch{
            PathClass.Fighter or Barbarian=>martial, Monk or Rogue=>agile,
            Artificer=>new[]{"Arcana","Field Engineering","Medicine","Scholarship"},
            Ranger or Druid=>nature, Bard or Paladin or Cleric=>social, _=>scholarly
        };
        public bool CanTake(PathClass path)=>Level<20 && (uint)path<ClassCount;
        public string[] AvailableTrainings(PathClass path)=>Trainings(path).Except(KnownSkills).ToArray();
        public bool NeedsTraining(PathClass path)=>CanTake(path) && (Level==0 || Rank(path)==2 && Training(path)=="")
            && AvailableTrainings(path).Length>0;
        public bool IsExpert(string name)=>!string.IsNullOrEmpty(name) && KnownSkills.Contains(name) && (picks.Contains(name)||Grant("Expertise")==name);
        public string[] ExpertiseOptions(string pendingTraining="")=>KnownSkills
            .Concat(new[]{pendingTraining}).Where(s=>!string.IsNullOrEmpty(s) && bonuses.ContainsKey(s) && !Styles.Contains(s))
            .Except(picks).Except(new[]{Grant("Expertise")}).ToArray();
        internal bool Selected(string option)=>picks.Contains(option);
        internal bool EligiblePick(string name)=>name switch{
            "Devouring Blade" or "Lifedrinker"=>Selected("Pact of the Blade"),
            "Ancient Secrets"=>Selected("Pact of the Tome"),
            "Pact of the Blade"=>!Selected("Ancient Secrets"),
            "Pact of the Tome"=>!Selected("Devouring Blade") && !Selected("Lifedrinker"),
            "Pact of the Chain"=>!Selected("Ancient Secrets") && !Selected("Devouring Blade") && !Selected("Lifedrinker"),
            _=>true
        };
        public ClassCatalog.DecisionDef NextDecision(PathClass path,string subclass="",string pendingTraining="")
        {
            if(!CanTake(path))return null;
            var d=ClassCatalog.PickAt(path,Rank(path)+1,Rank(path)==2?subclass:Subclass(path));
            if(d?.Title=="Fighting Style")return new ClassCatalog.DecisionDef{Title=d.Title,Subclass=d.Subclass,Options=AvailableStyles};
            if(d!=null && path==Warlock)return new ClassCatalog.DecisionDef{Title=d.Title,Subclass=d.Subclass,Options=d.Options.Where(EligiblePick).ToArray()};
            if(d==null || !d.Expertise)return d;
            var names=ExpertiseOptions(NeedsTraining(path) && AvailableTrainings(path).Contains(pendingTraining)?pendingTraining:"");
            return names.Length==0?null:new ClassCatalog.DecisionDef{Title=d.Title,Subclass="",Options=names,Expertise=true};
        }
        public static bool ASI(PathClass path,int n)=>n is 4 or 8 or 12 or 16 ||
            path==PathClass.Fighter && n is 6 or 14 || path==Rogue && n==10;
        readonly string[] feats=Enumerable.Repeat("",20).ToArray();
        public string FeatAt(int level)=>feats[level-1];
        public bool HasFeat(string name)=>!string.IsNullOrEmpty(name) && (Origin==name || Array.IndexOf(feats,name)>=0);
        public string[] FeatOptions(PathClass path){
            if(!CanTake(path))return Array.Empty<string>();
            int n=Rank(path)+1;
            if(n==19)return AvailableBoons();
            return ASI(path,n)?ClassCatalog.Feats.Where(x=>CanTakeFeat(x) && (x!="Resilient" || GrantOptions("Score Resilient").Length>0) && (x!="Skilled" || Skills.Except(KnownSkills).Count()>=3) && (x!="Skill Expert" || Skills.Except(KnownSkills).Any())).ToArray():Array.Empty<string>();
        }
        public bool Take(PathClass path,string training,string style,string subclass="",string choice=null,string feat="")
            =>TakeCore(path,training,style,subclass,choice,feat,false);
        bool TakeCore(PathClass path,string training,string style,string subclass,string choice,string feat,bool restoring)
        {
            if(!CanTake(path) || XP<Cost) return false;
            int n=Rank(path)+1;
            if(NeedsTraining(path)?!AvailableTrainings(path).Contains(training):training!="")return false;
            if(path==PathClass.Fighter && n==1?!AvailableStyles.Contains(style):style!="")return false;
            if(n==3?!ClassCatalog.Allows(path,subclass,restoring):subclass!="")return false;
            var decision=NextDecision(path,subclass,training);
            choice??=decision?.Options[0]??"";
            if(decision==null?choice!="":!decision.Options.Contains(choice))return false;
            // Old builds could take Recall without spell slots. A retrained character
            // can also have acquired their first caster level after the boon.
            if(feat!="" && !(restoring && n==19 && feat=="Boon of Spell Recall") && !FeatOptions(path).Contains(feat))return false;
            feats[Level]=feat==ClassCatalog.Improvement?"":feat;
            picks.Add(choice);
            XP-=Cost;
            levels.Add(path);ranks[(int)path]++;
            if(training!="")trainingByClass[(int)path]=training;
            if(style!="")Style=style;
            if(n==3)specialties[(int)path]=subclass;
            if(ASI(path,n) && (feat=="" || feat==ClassCatalog.Improvement))Points+=2;
            Refresh();
            return true;
        }
        public int UnclaimedBoon {
            get{
                if(Level<19)return 0;
                foreach(var c in Classes)if(Rank(c)>=19){
                    int n=0;
                    for(int i=1;i<=Level;i++)if(ClassAt(i)==c && ++n==19)return FeatAt(i)==""?i:0;
                }
                return 0;
            }
        }
        public bool ClaimBoon(string name){
            int i=UnclaimedBoon;
            if(i==0 || !AvailableBoons().Contains(name))return false;
            feats[i-1]=name;

            Refresh();
            return true;
        }
        public bool ChampionAbility(int i)=>(i is 0 or 2 && Rank(Barbarian)>=20) || (i is 1 or 4 && Rank(Monk)>=20);
        public int AllocationCap(int i)=>ChampionAbility(i)?24:20;
        public bool Spend(int[] current,int[] changes)
        {
            if(current==null || changes==null || current.Length!=6 || changes.Length!=6)return false;
            int total=0;
            for(int i=0;i<6;i++){
                int n=changes[i];
                if(n<0 || n>Points || n>0 && current[i]>AllocationCap(i)-n)return false;
                total+=n;
            }
            if(total==0 || total>Points)return false;
            for(int i=0;i<6;i++)spent[i]+=changes[i];
            Points-=total;
            return true;
        }
        public string Pack(){
            // Only Artificer levels require the wider version 6 packet.
            bool expanded=Rank(Artificer)>0;
            int width=expanded?ClassCount:12;
            string data=string.Join("|","3",XP,string.Join(",",levels.Select(v=>(int)v)),Style,
            string.Join(",",trainingByClass.Take(width)),string.Join(",",specialties.Take(width)),string.Join(",",picks),string.Join(",",spent));
            if(expanded)return "6"+data.Substring(1)+"|"+string.Join(",",feats.Take(Level))+"|"+GrantData();
            if(grants.Count>0)return "5"+data.Substring(1)+"|"+string.Join(",",feats.Take(Level))+"|"+GrantData();
            return feats.Any(x=>x!="")?"4"+data.Substring(1)+"|"+string.Join(",",feats.Take(Level)):data;
        }

        public static Progression Unpack(string packed)
        {
            var b=new Progression();
            if(string.IsNullOrEmpty(packed))return b;
            var f=packed.Split('|');
            bool legacy=f[0]=="1";
            bool migrate=f[0]=="2" || legacy;
            bool expanded=f[0]=="6";
            bool v5=f[0]=="5" || expanded,v4=f[0]=="4"||v5;
            var pending=new Dictionary<string,string>();
            if(v5){
                if(f.Length!=10)return b;
                foreach(var item in expanded && f[9]==""?Array.Empty<string>():f[9].Split(',')){
                    var kv=item.Split('=');
                    if(kv.Length!=2 || !pending.TryAdd(kv[0],kv[1]))return b;
                }
            }
            if((legacy?f.Length!=6:v5?false:v4?f.Length!=9:!migrate && f[0]!="3" || f.Length!=8)||!int.TryParse(f[1],out var bank)||bank<0)return b;
            var order=legacy?f[2].Select(ch=>ch=='F'?"0":ch=='W'?"1":"?").ToArray():f[2]==""?Array.Empty<string>():f[2].Split(',');
            var chosen=v4?f[8].Split(','):null;
            if(v4 && chosen.Length!=order.Length)return b;
            var trainings=legacy?new[]{f[4],f[5]}:f[4].Split(',');
            var subs=legacy?new[]{"Champion","Evocation"}:f[5].Split(',');
            var picked=legacy?null:f[6].Split(',');
            if(!legacy && picked.Length!=Math.Max(1,order.Length))return b;
            int width=expanded?ClassCount:12;
            if(order.Length>20||(!legacy&&(trainings.Length!=width||subs.Length!=width)))return b;
            if(expanded && !order.Contains(((int)Artificer).ToString()))return b;
            foreach(string key in order){
                if(!int.TryParse(key,out var id)||(uint)id>=trainings.Length)return new Progression();
                var c=(PathClass)id;
                b.XP=b.Cost;
                string training=b.NeedsTraining(c)?trainings[id]:"";
                string sub=b.Rank(c)==2?subs[id]:"";
                string choice=legacy?"":picked[b.Level];
                // Older saves could stack identical proficiencies and used unrelated stat picks for expertise.
                if(migrate && training!="" && b.trainingByClass.Contains(training))
                    training=b.AvailableTrainings(c).FirstOrDefault()??"";
                if(migrate && ClassCatalog.PickAt(c,b.Rank(c)+1,sub)?.Expertise==true)
                    choice=b.NextDecision(c,sub,training)?.Options.FirstOrDefault()??"";
                string style=id==0&&b.Fighter==0?f[3]:"";
                if(!v5){
                    if(style!="" && b.HasStyle(style))style=b.AvailableStyles.First();
                    if(b.NextDecision(c,sub,training)?.Title=="Fighting Style" && (choice=="" || b.HasStyle(choice)))
                        choice=b.AvailableStyles.First();
                }
                var needed=b.NextDecision(c,sub,training);
                if(needed!=null && (choice=="" && needed.Title is "Metamagic" or "Dragon Ancestor" or "Elemental Fury" ||
                    c==Warlock && needed.Options.Length>0 && !b.EligiblePick(choice)))choice=needed.Options[0];
                if(!b.TakeCore(c,training,style,sub,choice,v4?chosen[b.Level]:"",true) || (v5 && !b.RestoreGrants(pending)))return new Progression();
            }
            if(pending.Count!=0)return new Progression();
            if(!legacy){
                var values=f[7].Split(',');
                if(values.Length!=6)return new Progression();
                for(int i=0;i<6;i++){
                    if(!int.TryParse(values[i],out int v)||v<0||v>40)return new Progression();
                    // Old builds granted unrestricted half-feat points. Reclaim only the surplus.
                    if(!v5 && v4)v=Math.Min(v,b.Points);
                    if(v>b.Points)return new Progression();
                    b.spent[i]=v;b.Points-=v;
                }
            }
            b.RestoreLegacyElements();
            b.XP=migrate?Experience.Migrate(b.Level,bank):bank;
            return b;
        }
        private static readonly Dictionary<string, Dictionary<string, int>> bonuses =
            new Dictionary<string, Dictionary<string, int>>
        {
            { "Athletics", new Dictionary<string, int> { { "CarryingCapacity", 5 }, { "MiningSpeed", 3 }, { "DeepDrillingSpeed", 3 } } },
            { "Field Engineering", new Dictionary<string, int> { { "ConstructionSpeed", 4 }, { "SmoothingSpeed", 4 } } },
            { "Scouting", new Dictionary<string, int> { { "HuntingStealth", 5 }, { "PawnTrapSpringChance", -5 } } },
            { "Animal Handling", new Dictionary<string, int> { { "TameAnimalChance", 3 }, { "TrainAnimalChance", 3 } } },
            { "Scholarship", new Dictionary<string, int> { { "ResearchSpeed", 4 }, { "ReadingSpeed", 4 } } },
            { "Arcana", new Dictionary<string, int> { { "HackingSpeed", 4 }, { "DrugSynthesisSpeed", 4 } } },
            { "Medicine", new Dictionary<string, int> { { "MedicalTendQuality", 3 }, { "MedicalOperationSpeed", 3 } } },
            { "Investigation", new() { { "ResearchSpeed", 4 }, { "HackingStealth", 4 }, { "PawnTrapSpringChance", -3 } } },
            { "Archery", new Dictionary<string, int> { { "AimingDelayFactor", -10 } } },
            { "Survival", new() { {"ForagedNutritionPerDay", 5}, {"PlantWorkSpeed", 4} } },
            { "Diplomacy", new() { {"NegotiationAbility", 6}, {"TradePriceImprovement", 3} } },
            { "Performance", new() { {"SocialImpact", 6}, {"GlobalLearningFactor", 3} } }
        };

        internal static IEnumerable<KeyValuePair<string,int>> TrainingStats(string name)=>bonuses[name];

        // Speed bonuses share a baseline. Each source of risk reduction acts
        // on the risk left over after the previous source, including expertise.
        internal static double CombineTraining(string stat,double prior,int percent)=>
            stat=="PawnTrapSpringChance"?prior*(1+percent/100d):prior+percent/100d;
        readonly Dictionary<string,double> trainingFactors=new();
        public double TrainingFactor(string stat)=>trainingFactors.TryGetValue(stat,out var value)?value:1;
        internal int NextTrainingTier(PathClass path)=>TrainingTier(Level+1)+(path==Rogue && Rank(Rogue)==6?1:0);

        public static int Tier(int level)=>level<=0?0:1+(level-1)/4;
        public int TrainingTier(int level)=>Tier(level)+(Rank(Rogue)>=7 && (level>=Level || levels.Take(level).Count(c=>c==Rogue)>=7)?1:0);
        public int Multiplier(PathClass path)=>TrainingTier(Level)*(IsExpert(Training(path))?2:1);
        public static int Die(PathClass c)=>c switch {
            Barbarian=>12, PathClass.Fighter or Paladin or Ranger=>10,
            PathClass.Wizard or Sorcerer=>6, _=>8
        };
        public static int HitGain(PathClass c,int level)=>level==1?Die(c):Die(c)/2+1;
        // Constitution is read live, never baked into a saved class record.
        internal static int VitalityGain(PathClass c,int level,int modifier)=>Math.Max(1,HitGain(c,level)+modifier);
        internal int VitalityBonus(int modifier){
            if(Level==0)return modifier;
            if(modifier>=-3)return HitPoints+Level*modifier;
            int total=HitPoints;
            for(int i=1;i<=Level;i++){
                var path=ClassAt(i);
                total+=VitalityGain(path,i,modifier)-HitGain(path,i);
            }
            return total;
        }
        internal const int ToughPerLevel=2, FortitudeBonus=35;
        internal static int FeatVitality(string name,int level)=>name switch{
            "Tough"=>ToughPerLevel*level,
            "Boon of Fortitude"=>FortitudeBonus,
            _=>0
        };
        internal int ToughVitality=>HasFeat("Tough")?FeatVitality("Tough",Level):0;
        internal int FortitudeVitality=>HasFeat("Boon of Fortitude")?FeatVitality("Boon of Fortitude",Level):0;
        public int HitPoints {get;private set;}
        public static double Resistance(int points)=>points/(50d+points);
        public double HitResistance=>Resistance(HitPoints);
        public static string Describe(string choice,int multiplier=1)
        {
            Dictionary<string, int> entries;
            if (string.IsNullOrEmpty(choice) || !bonuses.TryGetValue(choice, out entries)) return "";
            var parts = new List<string>();
            foreach (var entry in entries)
                parts.Add(entry.Key + " " + (entry.Value*multiplier).ToString("+0;-0;0") + "%");
            return string.Join(", ", parts);
        }

        public int Attacks=>Fighter>=20?4:Fighter>=11?3:Classes.Any(c=>ClassCatalog.ExtraAt(c,Subclass(c))<=Rank(c))?2:1;
        void Refresh()
        {
            factors.Clear();
            HitPoints=0;
            for(int i=1;i<=Level;i++)HitPoints+=HitGain(ClassAt(i),i);
            HitPoints+=ToughVitality+FortitudeVitality;
            void Apply(string stat,int pct)=>factors[stat]=Factor(stat)*(1+pct/100d);
            trainingFactors.Clear();
            MeleeFlat=0;
            VisitModifiers((stat,pct,group,name,skill)=>{
                if(skill)trainingFactors[stat]=CombineTraining(stat,TrainingFactor(stat),pct);
                else Apply(stat,pct);
            },()=>{
                foreach(var pair in trainingFactors)factors[pair.Key]=Factor(pair.Key)*pair.Value;
            },(_,value)=>MeleeFlat+=value);
            // OriginComp applies vitality separately through damage reduction or body health.
            foreach(string key in new[]{"MeleeCooldownFactor","RangedCooldownFactor"}) factors[key]=Factor(key)/Attacks;
        }
        // Use the same ordered sources for the cache and the inspection panel.
        // Resolve training as a group before multiplying later choices.
        internal void VisitModifiers(Action<string,int,string,string,bool> visit,Action endTraining,Action<string,int> addDamage=null){
            void Choice(string label,string group){
                Feature(ClassCatalog.Choice(label),group);
            }
            void Feature(ClassCatalog.Feature f,string group){
                if(f.MeleeFlat!=0)addDamage?.Invoke(f.Name,f.MeleeFlat);
                foreach(var pair in f.Changes)visit(pair.Key,pair.Value,group,f.Name,false);
            }
            foreach(string feat in GrantedFeats)Choice(feat,"Feat");
            foreach(var c in Classes){
                int n=Rank(c);
                foreach(var f in ClassCatalog.For(c,Subclass(c)))if(f.Rank<=n)
                    Feature(f,f.Subclass??c.ToString());
            }
            foreach(var name in KnownSkills){
                bool expert=IsExpert(name);
                int scale=TrainingTier(Level)*(expert?2:1);
                foreach(var pair in TrainingStats(name))
                    visit(pair.Key,pair.Value*scale,expert?"Expertise":"Proficiency",name,true);
            }
            endTraining();
            foreach(var pick in picks)if(pick!="" && !Skills.Contains(pick))Choice(pick,"Level choice");
            foreach(var style in new[]{Style,Grant("Initiate")})if(style!="")Choice(style,"Fighting Style");
        }
        internal int MeleeFlat {get;private set;}
        public double Factor(string stat)=>factors.TryGetValue(stat,out double value)?value:1;
    }
}
