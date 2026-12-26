using System;
using System.Collections.Generic;

namespace RimDND
{
    public static class Origins
    {
        private const int Str = 0, Dex = 1, Con = 2, Int = 3, Wis = 4, Cha = 5;

        // FNV-1a over UTF-16 code units. String.GetHashCode varies between runtimes.
        private static uint Hash(string seed)
        {
            uint state = 2166136261u;
            foreach (char c in seed)
                state = unchecked((state ^ c) * 16777619u);
            return state == 0 ? 1u : state;
        }

        private static int[] Vary(string seed, int[] template, int radius)
        {
            uint state = Hash(seed);
            int[] scores = new int[6];
            for (int i = 0; i < scores.Length; i++)
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                int delta = (int)(state % (uint)(radius * 2 + 1)) - radius;
                scores[i] = System.Math.Max(1, (template == null ? 10 : template[i]) + delta);
            }
            return scores;
        }

        public static int[] Roll(string seed) => Vary(seed, null, 2);
        // Use an independent deterministic stream. Opening the editor cannot affect storyteller RNG.
        public static int[] Generate(string seed,bool heroic)
        {
            if(!heroic)return Roll(seed);
            var result=new int[6];
            uint state=Hash("4d6|"+seed);
            for(int i=0;i<6;i++){
                int sum=0,low=7;
                for(int die=0;die<4;die++){
                    state^=state<<13;
                    state^=state>>17;
                    state^=state<<5;
                    int n=1+(int)(state%6);
                    sum+=n;
                    low=System.Math.Min(low,n);
                }
                result[i]=sum-low;
            }
            return result;
        }

        public static int BuyCost(int value)=>value switch{
            >=8 and <=13=>value-8,14=>7,15=>9,_=>-1
        };
        public static int BuyTotal(int[] scores)
        {
            if(scores==null || scores.Length!=6)return -1;
            int total=0;
            foreach(int value in scores){
                int n=BuyCost(value);
                if(n<0)return -1;
                total+=n;
            }
            return total;
        }
        public static bool Arrangement(int[] source,int[] target)
        {
            if(source?.Length!=6 || target?.Length!=6)return false;
            var a=(int[])source.Clone();
            var b=(int[])target.Clone();
            System.Array.Sort(a);
            System.Array.Sort(b);
            for(int i=0;i<6;i++)if(a[i]!=b[i])return false;
            return true;
        }

        public static int[] Animal(string seed, int[] template) => Vary(seed, template, 1);

        private static int[] Bonus(int first, int second)
        {
            int[] scores = new int[6];
            scores[first]++;
            scores[second]++;
            return scores;
        }

        public static int[] Background(string defName, Dictionary<string, int> gains)
        {
            if (string.IsNullOrEmpty(defName)) return new int[6];
            switch (defName)
            {
                case "SewerKid57": return Bonus(Dex, Wis);
                case "NavyScientist52": return Bonus(Int, Int);
                case "GlitterworldEmpath26": return Bonus(Wis, Cha);
                case "GlitterworldSurgeon15": return Bonus(Dex, Int);
                case "MedievalFarmOaf58": return Bonus(Str, Con);
                case "MedievalMinstrel95": return Bonus(Cha, Cha);
                case "Blacksmith72": return Bonus(Str, Dex);
                case "MessageCarrier77": return Bonus(Con, Wis);
                case "Inventor6": return Bonus(Dex, Int);
                case "Teacher20": return Bonus(Int, Cha);
                case "VatgrownSoldier8": return Bonus(Str, Dex);
            }

            if (gains == null) return new int[6];
            long[] weights = new long[6];
            foreach (var gain in gains)
            {
                if (gain.Value <= 0) continue;
                switch (gain.Key)
                {
                    case "Melee": case "Construction": weights[Str] += gain.Value; break;
                    case "Shooting": case "Crafting": weights[Dex] += gain.Value; break;
                    case "Mining": weights[Con] += gain.Value; break;
                    case "Intellectual": weights[Int] += gain.Value; break;
                    case "Medicine": case "Plants": case "Animals": case "Cooking":
                        weights[Wis] += gain.Value; break;
                    case "Social": case "Artistic": weights[Cha] += gain.Value; break;
                }
            }

            // Scan from a story-specific offset so tied scores don't always favor STR.
            int start = (int)(Hash(defName) % 6);
            int first = -1, second = -1;
            for (int n = 0; n < 6; n++)
            {
                int i = (start + n) % 6;
                if (weights[i] == 0) continue;
                if (first < 0 || weights[i] > weights[first])
                {
                    second = first;
                    first = i;
                }
                else if (second < 0 || weights[i] > weights[second]) second = i;
            }
            if (first >= 0) return Bonus(first, second < 0 ? first : second);
            // No recognizable skill gains. Distribute two distinct bonuses consistently.
            return Bonus(start, (start + 1 + (int)(Hash(defName) / 6 % 5)) % 6);
        }

        public static int[] InferSpecies(double size, double health, double speed,
            bool predator, string training, double petness)
        {
            // Adult race defaults only. Compress the wide body-size range into playable scores.
            int Score(double value, int min, int max) =>
                (int)Math.Round(Math.Clamp(double.IsFinite(value) ? value : 10, min, max));
            double scale = Math.Sqrt(Math.Max(0, size));
            int intellect = training == "Advanced" ? 4 : training == "Intermediate" ? 3 : 2;
            return new[]
            {
                Score(11 * scale + (predator ? 2 : 0), 2, 24),
                Score(11 + 2 * (speed - 4) + 3 * (1 - scale), 5, 18),
                Score(7 + 5 * Math.Sqrt(Math.Max(0, health)), 7, 20),
                intellect,
                9 + intellect + (predator ? 2 : 0),
                Score(5 + 6 * petness, 5, 12)
            };
        }

        // Keep shared profiles private. Callers receive an independent snapshot.
        private static readonly Dictionary<string, int[]> Profiles = BuildProfiles();

        private static Dictionary<string, int[]> BuildProfiles()
        {
            var profiles = new Dictionary<string, int[]>();
            void Add(string names, params int[] scores)
            {
                foreach (string name in names.Split(' ')) profiles.Add(name, scores);
            }

            // STR, DEX, CON, INT, WIS, CHA
            Add("Bear_Grizzly Bear_Polar", 19, 10, 16, 2, 13, 6);
            Add("Ostrich Emu Cassowary", 13, 15, 12, 2, 11, 5);
            Add("Cougar Panther", 16, 16, 13, 3, 14, 7);
            Add("Lynx", 10, 16, 11, 3, 14, 7);
            Add("Cat", 3, 16, 9, 3, 12, 9);
            Add("YorkshireTerrier", 4, 13, 9, 3, 12, 10);
            Add("GuineaPig Chinchilla", 2, 12, 8, 2, 10, 9);
            Add("LabradorRetriever Husky", 12, 13, 13, 3, 13, 11);
            Add("Monkey", 6, 16, 10, 5, 12, 9);
            Add("Chicken Duck", 3, 11, 8, 2, 10, 5);
            Add("Turkey Goose", 5, 11, 10, 2, 11, 5);
            Add("Cow Boomalope Dromedary", 16, 9, 14, 2, 11, 6);
            Add("Muffalo Bison Yak", 18, 9, 16, 2, 11, 6);
            Add("Goat Ibex", 11, 14, 12, 2, 12, 6);
            Add("Elk Caribou", 16, 13, 14, 2, 13, 7);
            Add("Horse", 18, 13, 14, 2, 12, 8);
            Add("Donkey", 14, 11, 14, 2, 12, 7);
            Add("Elephant", 22, 9, 17, 4, 13, 8);
            Add("Rhinoceros", 21, 9, 18, 2, 12, 5);
            Add("Hare Snowhare Squirrel", 2, 16, 8, 2, 12, 6);
            Add("Megascarab", 8, 14, 12, 2, 10, 3);
            Add("Spelopede", 13, 13, 14, 2, 11, 3);
            Add("Megaspider", 17, 12, 16, 2, 12, 4);
            Add("Thrumbo", 24, 13, 20, 5, 16, 11);
            Add("Cobra", 4, 16, 10, 2, 12, 4);
            Add("Tortoise", 5, 5, 16, 2, 11, 5);
            Add("Alphabeaver", 12, 10, 13, 2, 11, 5);
            Add("Pig WildBoar", 13, 11, 14, 3, 11, 6);
            Add("Deer Gazelle", 11, 16, 11, 2, 13, 7);
            Add("Sheep Alpaca", 11, 10, 12, 2, 11, 7);
            Add("Megasloth", 21, 8, 18, 2, 12, 6);
            Add("Capybara", 8, 11, 11, 2, 11, 8);
            Add("Rat Boomrat", 2, 14, 9, 2, 11, 4);
            Add("Raccoon", 5, 15, 10, 3, 12, 7);
            Add("Iguana", 4, 12, 10, 2, 11, 4);
            Add("Warg", 17, 14, 15, 3, 14, 6);
            Add("Wolf_Timber Wolf_Arctic", 13, 15, 13, 3, 14, 7);
            Add("Fox_Fennec Fox_Red Fox_Arctic", 6, 16, 10, 3, 14, 7);
            return profiles;
        }

        public static int[] Species(string defName)
        {
            int[] profile;
            return defName != null && Profiles.TryGetValue(defName, out profile)
                ? (int[])profile.Clone() : null;
        }
    }
}
