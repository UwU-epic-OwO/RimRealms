using static RimDND.PathClass;

namespace RimDND;

public static partial class ClassCatalog
{
    static void Decisions()
    {
        // Legacy builds take the first option. Keep the former passive first when replacing one.
        Option("Quick Toss", "You hurl a pilum at an enemy within 8 cells. You need a clear line of fire.\nCost   ·   1 Superiority Die");
        Option("Parry", "You guard for 3 seconds against one sharp or blunt melee hit. Block up to 24 damage, rising to 30 at Fighter level 10 and 36 at level 18. Relentless blocks 18 instead. Add twice your positive Dexterity modifier in either case.\nCost   ·   1 Superiority Die on impact");
        Option("Precision Attack", "Your next weapon attack within 10 seconds gains +8 accuracy, rising to +10 at Fighter level 10 and +12 at level 18. Relentless grants +6 instead.\nCost   ·   1 Superiority Die when you attack");
        Option("Lunging Attack", "You close the distance to a foe within 3 cells and make a melee attack.\nCost   ·   1 Superiority Die when you strike");
        Decision(Fighter, 3, "Battle Master", "Combat Superiority", "Maneuver", "Quick Toss", "Parry", "Precision Attack", "Lunging Attack");

        Option("Bear", "While raging, also halve acid, cold, fire, lightning, poison and thunder damage.");
        Option("Eagle", "While raging, move 60% faster and shorten stagger by 80%.");
        Option("Wolf", "While raging, allies deal 35% more melee damage to foes adjacent to you.");
        Decision(Barbarian, 3, "Wild Heart", "Rage of the Wilds", "Rage of the Wilds", "Bear", "Eagle", "Wolf");

        Option("Panther", "Move faster and forage more on the road.", "MoveSpeed", 12, "ForagedNutritionPerDay", 35);
        Option("Salmon", "Recover rest faster and tire more slowly.", "RestRateMultiplier", 25, "RestFallRateFactor", -15);
        Option("Owl", "Spot traps and line up shots sooner.", "PawnTrapSpringChance", -30, "AimingDelayFactor", -12);
        Decision(Barbarian, 6, "Wild Heart", "Aspect of the Wilds", "Aspect of the Wilds", "Panther", "Salmon", "Owl");

        Option("Lion", "While raging, adjacent foes deal 35% less melee damage to your allies.");
        Option("Falcon", "While raging, move 45% faster and cut melee and ranged cooldowns by 25%.");
        Option("Ram", "While raging, your melee hits stun foes for 2 seconds on a failed Strength save. Once every 6 seconds.");
        Decision(Barbarian, 14, "Wild Heart", "Power of the Wilds", "Power of the Wilds", "Lion", "Falcon", "Ram");

        Option("Archery", "Aim ranged weapons faster, including firearms.", "AimingDelayFactor", -10);
        Option("Two-Weapon Fighting", "Chain melee attacks faster, even with only one weapon equipped.", "MeleeCooldownFactor", -15);
        Option("Defense", "While wearing torso armor, take 5% less damage from physical hits.");
        Option("Great Weapon Fighting", "A melee weapon weighing at least 2 kg deals 25% more damage on a direct hit.");
        Option("Thrown Weapon Fighting", "Pila and other thrown weapons deal 8 extra damage on a direct hit. Explosions are unaffected.");
        Option("Unarmed Fighting", "With empty hands, add 6 damage to each melee hit.");
        Option("Blind Fighting", "In darkness or below 50% Sight, deal 25% more melee damage and take 25% less from adjacent attacks.");
        Option("Interception", "With a weapon or physical shield, use your reaction to block 10 + proficiency damage from an adjacent ally’s weapon hit of 8 or more.");
        Option("Protection", "With a physical shield, use your reaction to halve a weapon hit of 8 or more against an adjacent ally.");
        Decision(Ranger, 2, "", "", "Fighting Style", Progression.Styles);
        Decision(Fighter, 7, "Champion", "", "Fighting Style", Progression.Styles);

        Option("Colossus Slayer", "Hunter’s Mark adds 3 extra damage to wounded prey, rising to 6 at Ranger 11.", "MeleeDamageFactor", 10, "RangedCooldownFactor", -6);
        Option("Horde Breaker", "Hunter’s Mark deals 3 psychic damage to a second enemy within 3 cells, rising to 6 at Ranger 11.", "MeleeCooldownFactor", -10, "AimingDelayFactor", -10);
        Decision(Ranger, 3, "Hunter", "Hunter's Prey", "Hunter's Prey", "Colossus Slayer", "Horde Breaker");

        Option("Multiattack Defense", "Take 40% less weapon damage from the same attacker until 3 seconds pass between hits.");
        Option("Escape the Horde", "Move faster and cut stagger time.", "MoveSpeed", 12, "StaggerDurationFactor", -25);
        Decision(Ranger, 7, "Hunter", "Defensive Tactics", "Defensive Tactics", "Multiattack Defense", "Escape the Horde");

        Expertise(Ranger, 9);

        Option("Dueling", "Hit harder with any melee weapon.", "MeleeDamageFactor", 10);
        Decision(Paladin, 2, "", "", "Fighting Style", Progression.Styles);

        Option("Thaumaturge", "Learn an extra Cleric cantrip. Improve treatment quality and social influence.", "MedicalTendQuality", 12, "SocialImpact", 10);
        Option("Protector", "While wearing torso armor, block physical attack damage equal to your proficiency bonus. Does not stack with Warden.", "MeleeDamageFactor", 10);
        Decision(Cleric, 1, "", "Divine Order", "Divine Order", "Thaumaturge", "Protector");

        Option("Magician", "Learn an extra Druid cantrip. Work plants faster and train animals more effectively.", "PlantWorkSpeed", 15, "TrainAnimalChance", 15);
        Option("Warden", "While wearing torso armor, block physical attack damage equal to your proficiency bonus. Does not stack with Protector.", "CarryingCapacity", 15);
        Decision(Druid, 1, "", "Primal Order", "Primal Order", "Magician", "Warden");

        Expertise(Bard, 2);

        Expertise(Bard, 9);

        Expertise(Rogue, 1);

        Expertise(Rogue, 6, "Expanded Expertise");

        Option("Quickened + Heightened","Shorten casting time or make a spell harder to resist. Learn Twinned at Sorcerer 10.");
        Option("Quickened + Twinned","Shorten casting time or affect a second target. Learn Heightened at Sorcerer 10.");
        Option("Heightened + Twinned","Raise your save DC or affect a second target. Learn Quickened at Sorcerer 10.");
        Decision(Sorcerer,2,"","Metamagic","Metamagic","Quickened + Heightened","Quickened + Twinned","Heightened + Twinned");
        foreach(var element in new[]{"Fire","Cold","Lightning","Acid","Poison"})
            Option(element+" ancestry","From Sorcerer 6, halve incoming "+element.ToLowerInvariant()+" damage.");
        Decision(Sorcerer,3,"Draconic","","Dragon Ancestor","Fire ancestry","Cold ancestry","Lightning ancestry","Acid ancestry","Poison ancestry");
        Option("Flame Strike","Your weapon strikes deal extra fire damage once every 6 seconds.");
        Option("Winter Strike","Your weapon strikes deal extra cold damage once every 6 seconds.");
        Option("Storm Strike","Your weapon strikes deal extra lightning damage once every 6 seconds.");
        Decision(Druid,7,"","Elemental Fury","Elemental Fury","Flame Strike","Winter Strike","Storm Strike");

        Option("Pact of the Tome", "Choose a rank 1 ritual in the Martial tray while undrafted. It stays prepared without counting against your limit. Use the spell tray to cast it.");
        Option("Pact of the Blade", "Bind your equipped weapon. If dropped on this map, recall it beside you. Held, reserved or burning weapons cannot return.");
        Option("Pact of the Chain", "Find Familiar is always prepared. Cast the ritual to call a spirit cat that improves your sight while nearby.");
        Decision(Warlock, 1, "", "Eldritch Invocations", "Pact Boon", "Pact of the Tome", "Pact of the Blade", "Pact of the Chain");

        Option("Devil's Sight", "Ignore personal stat penalties from low light, avoid traps and approach prey quietly.", "HuntingStealth", 15, "PawnTrapSpringChance", -10);
        Option("Eldritch Mind", "Reduce concentration save DC by 3. Lower the mental break threshold and learn faster.", "MentalBreakThreshold", -10, "GlobalLearningFactor", 8);
        Option("Fiendish Vigor", "Gain 12 temporary HP for 30 seconds on entering combat after a quiet minute. Tolerate more pain and heal wounds faster.", "PainShockThreshold", 8, "InjuryHealingFactor", 15);
        Decision(Warlock, 2, "", "Field Invocations", "Field Invocations", "Devil's Sight", "Eldritch Mind", "Fiendish Vigor");

        Option("Eldritch Might", "Carry heavier loads and strike harder.", "CarryingCapacity", 15, "MeleeDamageFactor", 12);
        Option("Otherworldly Leap", "While drafted, leap up to 8 cells across open ground. Roofs and walls block the jump. Shares a 6-second cooldown with other leaps.");
        Option("Gaze of Two Minds", "Link to an ally in sight within 10 cells. For 30 seconds, reveal hidden creatures within 16 cells of the ally every 6 seconds, even if the ally moves out of your sight.");
        Decision(Warlock, 5, "", "Further Invocations", "Further Invocations", "Eldritch Might", "Otherworldly Leap", "Gaze of Two Minds");

        Option("Lessons of the First Ones", "Learn skills faster.", "GlobalLearningFactor", 12);
        Option("Anatomical Insight", "Improve the quality of care and surgery success.", "MedicalTendQuality", 12, "MedicalSurgerySuccessChance", 6);
        Decision(Warlock, 7, "", "Eldritch Insight", "Eldritch Insight", "Lessons of the First Ones", "Anatomical Insight");

        Option("Patron's Counsel", "Research faster and negotiate more effectively.", "ResearchSpeed", 18, "NegotiationAbility", 15);
        Option("Witch Sight", "Reveal hidden foes every 6 seconds. Avoid traps and acquire targets sooner.", "PawnTrapSpringChance", -30, "AimingDelayFactor", -15);
        Option("Ancient Secrets", "Choose a second ritual up to rank 3 while undrafted. Both rituals remain prepared without counting against your limit.");
        Decision(Warlock, 9, "", "Invocations of Insight", "Invocations of Insight", "Patron's Counsel", "Witch Sight", "Ancient Secrets");

        Option("Unceasing Assault", "Shorten melee and ranged cooldowns.", "MeleeCooldownFactor", -10, "RangedCooldownFactor", -10);
        Option("Lifedrinker", "Every 6 seconds, a damaging melee hit with your bound weapon deals 6 extra necrotic damage and heals fresh injuries equal to your Charisma modifier, at least 1.");
        Decision(Warlock, 12, "", "Deepened Invocations", "Deepened Invocations", "Unceasing Assault", "Lifedrinker");

        Option("Eldritch Armor", "Gain permanent Mage Armor. Only the stronger of steel plate and worn armor applies at each hit location.", "RestFallRateFactor", -12);
        Option("Deathless Flesh", "Gain immunity and heal wounds faster.", "ImmunityGainSpeed", 30, "InjuryHealingFactor", 35);
        Decision(Warlock, 15, "", "Protective Invocations", "Protective Invocations", "Eldritch Armor", "Deathless Flesh");

        Option("Unyielding Will", "Tolerate more pain and recover quickly from stagger.", "PainShockThreshold", 18, "StaggerDurationFactor", -30);
        Option("Devouring Blade", "Increase melee damage and shorten melee cooldown.", "MeleeDamageFactor", 22, "MeleeCooldownFactor", -14);
        Option("Eternal Vigil", "Recover rest faster and lower the mental break threshold.", "RestRateMultiplier", 35, "MentalBreakThreshold", -18);
        Decision(Warlock, 18, "", "Final Invocation", "Final Invocation", "Unyielding Will", "Devouring Blade", "Eternal Vigil");
    }
}
