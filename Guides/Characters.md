# Characters and progression

[RimRealms](../README.md) / [All guides](README.md)

[Class tables](../CLASS_GUIDE.md) · [Feats and epic boons](../CLASS_GUIDE.md#feats-and-epic-boons)

Start with a colonist’s existing backstory, choose a first class and plan up to 20 levels across classes.

[Character controls](#character-controls) · [Starting scores and world rules](#starting-scores-and-world-rules) · [Attributes](#attributes) · [Build plans](#build-plans) · [Class progression](#class-progression) · [Proficiencies and expertise](#proficiencies-and-expertise) · [Base damage resistance](#base-damage-resistance) · [Character progression](#character-progression) · [In-game screenshots](#in-game-screenshots)

## Character controls

Open **Attributes** for a pawn's abilities and theme. Classed colonists get a larger sheet with in-place pages for class features, proficiencies, spells and all effects. When points are available, use + and − beside the scores on **Abilities**. Preview the effects, then apply one or more points. Unspent points carry over. Origins sits beneath the theme selector. The button beside the level crest opens the separate planner. The **Classes** command on the map opens the planner even between levels. **Level up** replaces it when enough XP is banked.

## Starting scores and world rules

[Character selection](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/StartingScores.png) · [World rules](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/CreationRules.png) · [Reroll and swap](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/RollScores.png) · [Point buy](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/BuyScores.png) · [Point buy after landing](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/JoinScores.png) · [Reroll after landing](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/LandedRoll.png)

On **Create characters**, select a pawn. The six icons show their scores with backstory bonuses. Click an icon or **Ability scores** to edit. Choose two rows to swap their base values. **Roll new scores** generates another set, and **Roll again** repeats it when unlimited changes are allowed. The tabs keep separate drafts. **Apply scores** commits only the visible tab. Backstory bonuses, classes and earned improvements stay on their original abilities.

Open **RimRealms rules** on that page or **Options → Mod settings → RimRealms** to edit the same global rules. They apply across colonies. Changing generation updates unedited starting candidates and future rolls. Saved rolls and confirmed starting choices remain intact.

- **World rolls** default to 8–12 before backstories for all humanlike factions. The alternative rolls four six-sided dice separately for each ability and drops the lowest die. Animals normally vary by up to one point around their species template. You can also use world rolls for animal variation, centered on 10 or 12 respectively.
- **Starting pawn selection** defaults to Unlimited. **After joining the colony** defaults to Once. Either can be Locked. Locked starting candidates can still be inspected.
- **Once** gives each pawn one random alternative and one confirmed change. You can instead rearrange existing scores or use point buy. Cancel keeps the original scores and the same offered roll. Reloading a colony preserves that offer. A pawn leaving and returning keeps the same allowance.
- **Point buy** starts at 8 in each ability with 27 points by default. Each step through 13 costs one point, then 14 and 15 cost two each. The global budget ranges from 15 to 42. Unspent points do not carry over to level-ups.
- After landing or recruitment, open **Attributes → Edit base scores** while undrafted and out of combat. In Classes only mode, an unclassed pawn gets a separate command. Starting colonists and eligible colonists in older saves also get the joining allowance. It has no time limit. Neutral mode suspends editing.

## Attributes

- Select an ability to see the stat changes it contributes to. Shared effects show the combined adjustment from all relevant abilities. Hover a row for the source and formula. Accuracy ratings feed RimWorld's own probability curves. Percentage points (pp) modify a threshold directly.
- **Origins** shows the natural roll, background contributions capped at +3 per score, and spent ability points in a separate column. The background cap does not consume earned points. Adult backgrounds can be added later. An existing pawn gets an origin on first use. Scores are saved with the pawn.
- **All effects** lists the stats touched by the six abilities. Change shows the combined attribute adjustment before vanilla limits. Current shows the in-game value including other modifiers. Green means beneficial, red means detrimental. For example, less time between attacks is beneficial. Vanilla skills and passions remain on the Bio tab.
- Click an origin row to jump to its ability.
- **Options → Mod settings → RimRealms** offers Living world, Neutral (all 10s, retain class effects) and Classes only. The exclusion field accepts comma-separated race ThingDef names. Mode changes preserve origins.
- Choose a sheet theme in the same settings. **Moonrise** is the default. **Ember** uses a sunset citadel and bronze trim. **Classic** keeps RimWorld's plain dark panels. Change individual pawns from their sheet, overview, planner or spellbook. Default follows the global choice.
- Major effects improve at even scores. STR 14 and 15 both grant +28% melee damage, while STR 16 grants +48%. Minor effects such as carrying capacity improve at every point. Existing saves keep their rolled abilities and use the new effect schedules.

## Build plans

To use a saved colony preset, select one or more workers on the map → **Assign build** → pick the preset. Check the eligible count before clicking. This replaces future plans for matching pawns and turns on auto-level. Existing levels and choices stay intact. Incompatible pawns and recruits with an unresolved rebuild are skipped.

![The Assign build command and a shared preset](../Design/Workshop/Showcase/Assign-EN.gif)

### Save your first preset

1. Open **Classes** or **Level up**. Click a future class feature and choose **Plan to level**. Complete the required choices inline. Planning spends no XP.
2. Open **Build plans**. Review the class sequence and feats, queue ability points and rank spells by priority. Preparation still follows class limits. Name and save the preset for this colony.
3. New plans auto-level by default, including the free first level. Later levels require earned XP. The pawn must be awake, undrafted, in normal form and free to act. If a choice becomes invalid, revise the plan. Banked XP stays available.

![Timeline, inline choices, points and spell priorities](../Design/Workshop/Showcase/Planner-EN.gif)

Open **RimRealms guide → XP and build plans** for a reminder in game. Try your build on a training dummy under **Architect → Security**. Practice spends resources, awards no class XP and can send stray shots past the dummy.

## Class progression

Select an eligible humanlike colonist or colony slave on a map and use **Choose class**. The first level is free. Choose training and any class-specific options. Confirm to keep the level permanently. Later levels default to the last class. Use **Change class** to multiclass. A new class gains its own training at rank 3.

- All classes share a 20-level limit. Choose a subclass at class level 3. See the [weapon comparisons and feedback guide](../Design/CombatFeedback.md) for damage values and how abilities signal a hit. See the [class guide](../CLASS_GUIDE.md) for individual benefits and decisions. Native skills, passions and origins stay intact.
- Click a named feature to inspect its effects. **Compare classes** shows independent ranks. Click future classes on the timeline to test a different route. Predictions do not spend XP.
- All learned proficiency bonuses grow together at character levels 5, 9, 13 and 17. Extra Attack divides melee and ranged cooldowns by the best unlocked multiplier. Multiple classes granting Extra Attack do not multiply it again.
- Choose a [free origin feat](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/OriginFeat.png) with your first class. Existing characters can claim it in **Class features**. A character receives only one across all classes.
- At ranks 4, 8, 12 and 16, plus Fighter 6 and 14 and Rogue 10, choose a feat or take two free ability points. Find feats by name, effect or score. If a feat grants a [restricted point](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/RestrictedFeat.png), choose an eligible score before committing. A fixed increase applies directly. At class rank 19 choose an epic boon.
- Open **Class features → [Feats, styles & retraining](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/Retraining.png)** to change training, styles, individual feature choices, feats and boons for free while undrafted and out of combat for 60 seconds. You can refund ordinary ASI points and reallocate them on the attribute sheet. Class ranks and subclasses stay fixed.
- Battle Medic tends one fresh injury using one carried dose allowed by the patient's care policy. Durable improves natural healing. Neither uses Hit Dice. No furniture or special rest job is required.
- See [all feat effects](../CLASS_GUIDE.md#feats-and-epic-boons) and the [revisit list](../Design/FeatReview.md) for adaptations awaiting further work.
- Qualifying work pays every 250 ticks. Each check earns 2 XP at level 1, 20 at level 11 and 36 at level 19. The daily limit equals 100 checks at your current level. Recent hostile combat grants 50 XP instead, without a daily limit. Defeat XP is also uncapped. Hover the level crest for daily totals and the latest split. The [advancement table](../CLASS_GUIDE.md#experience) reaches level 20 at 355,000 XP. In developer mode use **DEV +level XP** for accelerated testing.
- Active powers appear as pawn commands. Wild Shape replaces the visible body, portrait, physical scores and attacks. [Transformation rules and available bodies](../Design/Transformations.md). Most passive features translate directly into vanilla stat modifiers. [Hostile adventurers](Combat.md#hostile-adventurers) can use class powers in eligible raids.

[First class](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/ChooseClass.png) · [Subclass](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/Subclass.png) · [Maneuver](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/Maneuver.png) · [Spend points](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/SpendPoints.png) · [Overview](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/ClassOverview.png) · [Level 20](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/Level20.png) · [Compare classes](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/ClassPaths.png)

## Proficiencies and expertise

Open **Attributes → Proficiencies** to review all eleven proficiencies, live bonuses and next tier. Each can be learned once. Total character level sets every tier, including new proficiencies. Rogue 1 and 6, Bard 2 and 9, and Ranger 9 can double one existing proficiency, including future increases. If every known proficiency is already expert, the opportunity passes without another bonus. A first-level Rogue can upgrade the training selected on the same level.

Older saves retain levels, banked full levels and fractional progress to the next level. Legacy duplicate training is replaced by the first unused option for that class where possible. Old expertise picks convert to the first eligible learned proficiency. Keep a backup before migrating.

[Proficiencies](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/Proficiencies.png) · [Expertise](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/Expertise.png) · [Current XP thresholds](../CLASS_GUIDE.md#experience)

## Base damage resistance

Hover over **Vitality** on the character sheet for current and maximum values, the Constitution contribution and the active health model.

| Value | What changes it |
| --- | --- |
| Base vitality | Start at 50. Add class HP and the Constitution modifier for each level, with at least one point per level. Tough adds 2 per character level. Boon of Fortitude adds 35 once. Unclassed pawns count the modifier once. Neutral mode suppresses this modifier. |
| Default damage taken | Multiply by **50 ÷ base vitality**. Armor and other protections apply separately. An injured pawn retains the same reduction. |
| Current vitality | Multiply base vitality by the original body’s native health scale and remaining health fraction. Round up, minimum 1. A transformation uses its own remaining pool. Temporary HP does not raise spell thresholds. |

A healthy human with 16 Constitution (+3) starts at 53 vitality without a class. At Fighter 20 with no HP feats, that becomes 50 + 124 + 60 = **234**. At half health the sheet shows **117 / 234**. The default reduction stays at **78.63%**, but another injury could put the Fighter within [Power Word Kill](Casting.md#power-words) range.

[Experimental health](Combat.md#experimental-health) applies the same pool to body parts and healing instead. See the [class guide](../CLASS_GUIDE.md#base-damage-resistance) for class comparisons.

## Recruitment and colony wealth

Prisoners keep their class when recruited. **World rules → World & creatures → Allow classes for colony slaves** defaults on. Colony slaves can then choose classes, earn XP and use abilities.

> [!WARNING]
> Disabling this option permanently clears class levels, XP and class-derived attribute bonuses from existing and newly enslaved colony slaves. This also affects other saves loaded while it is off. Base attributes and ancestry remain. Re-enabling lets them start over. Back up first.

Each level adds 5% of the pawn’s original market value. Level 10 gives ×1.5 and level 20 gives ×2. Eligible humanlike colonists and classed colony slaves count. Prisoners, guests, animals and RimRealms summons are excluded. Wealth-based storytellers use the normal colony total. There is no additional raid-point surcharge.

## Character progression

[Feat selection](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/FeatChoice.png) · [Epic boon](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/EpicBoon.png) · [Sorcerer powers](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/SorcererPowers.png)

## In-game screenshots

![Strength and combined effects](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/Strength.png)

[Ember](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/Dexterity.png) · [Classic](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/Classic.png) · [Origins](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/Origins.png) · [All effects](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/AllEffects.png) · [Animal origins](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/Animal.png) · [Animal curve](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/AnimalCurve.png) · [Background and earned points](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/HeroOrigins.png)
