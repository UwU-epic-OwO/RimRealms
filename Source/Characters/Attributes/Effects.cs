using System;
using System.Collections.Generic;
using static RimDND.Ability;
using static RimDND.EffectUnit;
namespace RimDND
{
    public enum Ability { STR, DEX, CON, INT, WIS, CHA }
    internal enum EffectUnit { Percent, Points, Rating, Recovery, SquaredRecovery }
    public sealed class Effect
    {
        public bool Major => modifierBased || stepped;
        private readonly bool modifierBased, stepped, linear;
        public readonly bool Offset;
        private readonly EffectUnit unit;
        private readonly Ability first;
        private readonly Ability second;
        private readonly double coefficient;
        private readonly double secondary;
        private readonly double penalty;
        internal Effect(Ability first, double coefficient, Ability second = STR, double secondary = 0,
            EffectUnit unit = Percent, bool modifierBased = false, double? penalty = null, bool stepped = false, bool linear = false)
        {
            this.first = first;
            this.coefficient = coefficient;
            this.second = second;
            this.secondary = secondary;
            this.unit = unit;
            this.penalty = penalty ?? coefficient;
            this.modifierBased = modifierBased;
            this.stepped = stepped;
            this.linear = linear;
            Offset = unit == Rating || unit == Points;
        }
        public bool Uses(Ability a) => a == first || (secondary != 0 && a == second);
        public string Sources() => secondary == 0 ? first.ToString() : first + " + " + second;
        public string Format(double value)
        {
            double number = unit == Rating ? value : (Offset ? value : value - 1) * 100;
            string suffix = unit == Rating ? " rating" : Offset ? " pp" : "%";
            return number.ToString("+0.##;-0.##;0") + suffix;
        }
        public double Weight(int[] scores, int[] baseline, Ability a)
        {
            int i = (int)a;
            int score = scores[i], start = baseline == null ? 10 : baseline[i];
            if (modifierBased) return Effects.Mod(score) - Effects.Mod(start);
            if (linear) return score - start;
            // Each source advances independently, including odd animal baselines.
            if (stepped) { score -= score & 1; start -= start & 1; }
            return Effects.Minor(score) - Effects.Minor(start);
        }
        public double Normalized(int[] scores, int[] baseline)
        {
            double individual = Value(scores, null);
            double expected = Value(baseline, null);
            return Offset ? individual - expected : individual / expected;
        }
        public double Value(int[] scores, int[] baseline)
        {
            if (!modifierBased)
            {
                double change = coefficient * Weight(scores, baseline, first);
                if (secondary != 0) change += secondary * Weight(scores, baseline, second);
                if (unit == Rating) return change;
                change /= 100;
                if (Offset) return change;
                if (linear) return Math.Max(0.25, 1 + change);
                return change >= -0.60 ? 1 + change : 0.40 / (1 + (-change - 0.60) / 0.40);
            }
            double m = Weight(scores, baseline, first);
            double amount = m * (m < 0 ? penalty : coefficient);
            if (unit == Rating) return amount;
            if (Offset) return amount / 100;
            if (unit == SquaredRecovery && m > 0) amount *= m;
            double factor = Math.Max(0.25, 1 + amount / 100);
            return unit == Recovery || unit == SquaredRecovery ? 1 / factor : factor;
        }
        public string Describe(Ability a)
        {
            if (!Uses(a)) return string.Empty;
            string suffix = unit == Rating ? " rating" : unit == Points ? " pp" : "%";
            if (unit == Recovery || unit == SquaredRecovery) suffix += " recovery rate";
            double rate = a == first ? coefficient : secondary;
            string formula = rate.ToString("+0.##;-0.##;0") + suffix + (modifierBased ? " × modifier" : linear ? " × points" : stepped ? " × even-score weight" : " × point weight");
            if (unit == SquaredRecovery) formula += "²";
            if (modifierBased && (penalty != coefficient || unit == SquaredRecovery))
                formula += " (negative M: " + penalty + suffix + " × M)";
            return formula;
        }
    }
    public static class Effects
    {
        public static int Mod(int score) => (int)Math.Floor((score - 10.0) / 2);
        public static double Minor(int score)
        {
            double p = score - 10.0;
            return p > 0 ? p + p * p / 10 : p / 4;
        }
        // Table values use percentages, percentage points or raw ratings.
        public static readonly Dictionary<string, Effect> All = new Dictionary<string, Effect>
        {
            { "CarryingCapacity", new Effect(STR, 6) },
            { "MeleeDamageFactor", new Effect(STR, 5, stepped: true) },
            { "MeleeHitChance", new Effect(STR, 0.6, DEX, 0.25, Rating, stepped: true) },
            { "ShootingAccuracyPawn", new Effect(WIS, 0.2, DEX, 0.6, Rating, stepped: true) },
            { "AimingDelayFactor", new Effect(DEX, -1, WIS, -1) },
            { "IncomingDamageFactor", new Effect(CON, 1, unit: Rating, modifierBased: true) },
            { "StaggerDurationFactor", new Effect(CON, -1, STR, -1) },
            { "MoveSpeed", new Effect(DEX, 1.5, stepped: true) },
            { "MiningSpeed", new Effect(STR, 4, CON, 1) },
            { "DeepDrillingSpeed", new Effect(STR, 4, CON, 1) },
            { "ConstructionSpeed", new Effect(DEX, 1.5, STR, 2) },
            { "GeneralLaborSpeed", new Effect(DEX, 2.5, INT, 1.5) },
            { "PawnTrapSpringChance", new Effect(DEX, -2, WIS, -2) },
            { "HuntingStealth", new Effect(DEX, 2, WIS, 2) },
            { "FilthRate", new Effect(DEX, -1.5, WIS, -1.5) },
            { "CleaningSpeed", new Effect(DEX, 2) },
            { "ImmunityGainSpeed", new Effect(CON, 2.5) },
            { "InjuryHealingFactor", new Effect(CON, 2.5) },
            { "RestFallRateFactor", new Effect(CON, -1.5) },
            { "ResearchSpeed", new Effect(INT, 5, stepped: true) },
            { "ReadingSpeed", new Effect(INT, 5) },
            { "HackingSpeed", new Effect(DEX, 1, INT, 3) },
            { "DrugSynthesisSpeed", new Effect(DEX, 1, INT, 3) },
            { "MentalBreakThreshold", new Effect(WIS, -0.75, unit: Points, stepped: true) },
            { "MedicalTendQuality", new Effect(INT, 1, WIS, 2) },
            { "MedicalOperationSpeed", new Effect(DEX, 2, INT, 1) },
            { "PlantWorkSpeed", new Effect(DEX, 1, WIS, 2) },
            { "FoodPoisonChance", new Effect(WIS, -2.5, INT, -1.5) },
            { "TameAnimalChance", new Effect(WIS, 1.5, CHA, 1.5) },
            { "TrainAnimalChance", new Effect(WIS, 1.5, CHA, 1.5) },
            { "NegotiationAbility", new Effect(CHA, 3.5, WIS, 1, stepped: true) },
            { "SocialImpact", new Effect(CHA, 4, stepped: true) },
            { "ArrestSuccessChance", new Effect(CHA, 4) },
            { "TradePriceImprovement", new Effect(CHA, 0.4, unit: Points, stepped: true) },
            { "MeleeCooldownFactor", new Effect(STR, 4, unit: SquaredRecovery, modifierBased: true) },
            { "MeleeDodgeChance", new Effect(DEX, 2, unit: Rating, modifierBased: true, penalty: 1) },
            { "RangedCooldownFactor", new Effect(DEX, 15, unit: Recovery, modifierBased: true, penalty: 5) },
            { "PainShockThreshold", new Effect(CON, 3, unit: Points, modifierBased: true, penalty: 2) },
            { "RestRateMultiplier", new Effect(CON, 7.5, linear: true) },
            { "GlobalLearningFactor", new Effect(INT, 20, modifierBased: true) },
            { "MedicalSurgerySuccessChance", new Effect(WIS, 2.5, linear: true) },
            { "ForagedNutritionPerDay", new Effect(WIS, 10, linear: true) },
            { "BondAnimalChanceFactor", new Effect(CHA, 15, linear: true) }
        };
    }
}
