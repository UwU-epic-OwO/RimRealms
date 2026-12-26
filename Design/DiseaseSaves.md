# Constitution saves against illness

Implementation notes for [IllnessSaves.cs](../Source/Combat/IllnessSaves.cs), based on the installed RimWorld 1.7.5041 rev1065 and Combat Extended. See [IllnessChecks.cs](../Tests/IllnessChecks.cs) for the game probes.

## Rules

Eligible flesh pawns make one additional Constitution save after the game decides to apply a new illness. Food poisoning uses DC 12, wound infection DC 14 and outbreaks DC 16. Each has an independent switch under Combat and shares the opt-in for older colonies. Treatment and immunity still apply. Rolls use the usual history and result text settings. Class features that rescue failed saves still work.

An additional save reduces risk even at average Constitution. For one exposure with vanilla probability p and conditional save success s, final risk is p × (1 − s). A 50% save turns 20% into 10%. This reduction is intentional. Never roll inside a stat getter or globally intercept AddHediff.

## Food poisoning

* Verse.Thing.Ingested rolls for humanlikes using FoodPoisonChanceFixedHuman × FoodUtility.GetFoodPoisonChanceFactor. A trait override replaces the entire product. The factor combines difficulty, hediff stages and Biotech genes. Illness-preventing Anomaly mutants get zero.
* RimWorld.CompFoodPoisonable.Notify_RecipeProduced checks the kitchen first, then the cook if the kitchen check fails. Contamination probability is kitchen + (1 − kitchen) × cook. A contaminated product starts at 100%. Merging stacks averages by quantity and splitting copies the percentage. PostIngested rolls PoisonPercent × the eater's factor separately, without the dangerous-food trait override.
* Both paths call RimWorld.FoodUtility.AddFoodPoisoningHediff(Pawn, Thing, FoodPoisonCause). A successful save in a Harmony prefix can skip both creation and the associated message. Pass through existing cases because vanilla can reset severity to just below stage 2. Scope the prefix to the verified ingestion paths to avoid changing scripted or modded direct calls.

If both paths fire, reuse one save result per pawn and food within that Ingested invocation. Clear scoped state in a finalizer, including nested calls and exceptions. Avoid a tick-wide cache that conflates separate meals. For fixed independent chances a and b, combined exposure risk is 1 − (1 − a)(1 − b). Rolling twice for the save would change the intended protection.

## Disease incidents

RimWorld.IncidentWorker_DiseaseHuman.ActualVictims samples a count between rounded candidate-count × fraction endpoints, clamped to 1 through diseaseMaxVictims. It takes up to that many shuffled eligible victims. Candidate counts include free colonists and prisoners on maps or in caravans. Eligibility filters include flesh, developmental stage, cryptosleep, dryads and applicable body parts. Do not replace saved victims by drawing again.

IncidentWorker_Disease.ApplyToPawns rolls Rand.Chance on Verse.ImmunityHandler.DiseaseContractChanceFactor for each selected pawn. The default is 1. Race, mutant, hediff or gene immunity and an existing matching disease on the same part can return zero. A matching immunity record gives clamp01(1 − immunity / 0.6). The incident passes a null part. At 30% immunity a selected pawn faces 50% risk before a save.

The patch branches before HediffGiverUtility.TryApply. A save skips the illness tale and affected list, and adds the pawn to a translated section of blockedInfo. An outbreak can end with zero infections and a populated letter. The supported list includes the eight ordinary Core human diseases, animal flu and plague, and Royalty abasia and blood rot. Single-pawn organ decay, direct scripted hediffs and unfamiliar incident definitions bypass this hook.

## Wound infection

Verse.HediffComp_Infecter.CompPostPostAdd excludes permanent wounds, solid parts and directly added parts or their descendants. It schedules a check with Props.infectionChance (× 0.1 for animals) after 15,000–45,000 ticks. CompPostTickInterval invokes private CheckMakeInfection when the countdown expires.

At that point the WoundInfection contract factor for the wounded part must exceed 0.001 and regeneration must be absent. Partial immunity above the threshold does **not** multiply risk. The final Rand.Value comparison uses the following product, effectively capped at 100%.

* Severity curve from 0.1 at severity 1 to 1 at severity 12.
* If currently tended, the room infection factor captured during tending and a quality curve from 0.7 at quality 0 to 0.4 at quality 1.
* Player-faction difficulty multiplier playerPawnInfectionChanceFactor.

The save runs after the final comparison succeeds and before ticksUntilInfect becomes −4. Success follows the original failure path (−3), so the wound cannot retry after a reload. Scaria is excluded.

## Combat Extended

CE replaces the component on many injuries. Its check takes elapsed time without treatment, wound depth, severity, treatment, difficulty and immunity into account. The optional hook runs after CE's probability check and before it marks the wound as infected. The timer has already been cleared. No CE assembly is needed when CE is absent. Both transpilers require a unique instruction match and leave the original check in place on a mismatch.

## Verification

Controlled colonies exercised successful and failed saves in both profiles, an outbreak with all victims protected, repeat flu exposure, disabling outbreak saves, terminal infection timers, contaminated simple meals, repeated poisoning and direct food poisoning calls. The CE profile exercised HediffComp_InfecterCE itself.

The additional probes in `ProbeIllness` check the affected list and translated report used to build a mixed outbreak letter. An unspawned caravan member with partial immunity who saves should appear only in the resisted section. At full immunity the same pawn should receive vanilla immunity credit without rolling. This tests the letter inputs, not the rendered letter or storyteller selection. The vanilla wound probe checks Scaria separately because CE's replacement component lacks the Scaria flag. The dual exposure probe forces both poisoning callbacks inside one meal scope and checks that both outcomes use one roll. It does not depend on a food definition rolling both causes naturally.

For each profile, run `ProbeWoundReload(false, check)` on a healthy colonist with no torso cuts, save immediately, reload that save and call `ProbeWoundReload(true, check)` on the same colonist. The caller owns saving and loading. The first pass tends a cut and exercises the delayed infection check until a save succeeds. The second checks treatment, the terminal timer and CE's applied flag where applicable, advances the infection component by a day, verifies no second roll or infection, and removes the test cut. Use a disposable colony.

### Compatibility pass

The vanilla and CE disposable colonies passed the DC 12 meal, DC 14 wound and DC 16 outbreak probes, including mixed outbreak reporting and the unspawned caravan pawn. Both the old-save vanilla fixture and a fresh CE colony retained a tended wound’s terminal state through resave and a simulated day. The CE grenade probe confirmed a single save on the pressure wave and no extra explosion save on a fragment or shotgun slug.
