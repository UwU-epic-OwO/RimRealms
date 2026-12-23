# Constitution saves against illness

Static review of the installed RimWorld 1.7.5041 rev1065 Assembly-CSharp.dll using ILSpy. The hooks below are proposals. No Harmony patch or gameplay test was run.

## Approved design for the next pass

Give every eligible pawn one extra Constitution save after vanilla would apply new illness. Cover new food poisoning, wound infection and disease outbreaks in separate, tested hooks. Leave existing illness, immunity gain and treatment alone. Reuse source-specific floating results, history and the older-colony opt-in.

An additional save reduces risk even at average Constitution. For one exposure with vanilla probability p and conditional save success s, final risk is p × (1 − s). A 50% save turns 20% into 10%. This reduction is intentional. Never roll inside a stat getter or globally intercept AddHediff.

## Food poisoning

* Verse.Thing.Ingested rolls for humanlikes using FoodPoisonChanceFixedHuman × FoodUtility.GetFoodPoisonChanceFactor. A trait override replaces the entire product. The factor combines difficulty, hediff stages and Biotech genes. Illness-preventing Anomaly mutants get zero.
* RimWorld.CompFoodPoisonable.Notify_RecipeProduced checks the kitchen first, then the cook if the kitchen check fails. Contamination probability is kitchen + (1 − kitchen) × cook. A contaminated product starts at 100%. Merging stacks averages by quantity and splitting copies the percentage. PostIngested rolls PoisonPercent × the eater's factor separately, without the dangerous-food trait override.
* Both paths call RimWorld.FoodUtility.AddFoodPoisoningHediff(Pawn, Thing, FoodPoisonCause). A successful save in a Harmony prefix can skip both creation and the associated message. Pass through existing cases because vanilla can reset severity to just below stage 2. Scope the prefix to the verified ingestion paths to avoid changing scripted or modded direct calls.

If both paths fire, reuse one save result per pawn and food within that Ingested invocation. Clear scoped state in a finalizer, including nested calls and exceptions. Avoid a tick-wide cache that conflates separate meals. For fixed independent chances a and b, combined exposure risk is 1 − (1 − a)(1 − b). Rolling twice for the save would change the intended protection.

## Disease incidents

RimWorld.IncidentWorker_DiseaseHuman.ActualVictims samples a count between rounded candidate-count × fraction endpoints, clamped to 1 through diseaseMaxVictims. It takes up to that many shuffled eligible victims. Candidate counts include free colonists and prisoners on maps or in caravans. Eligibility filters include flesh, developmental stage, cryptosleep, dryads and applicable body parts. Do not replace saved victims by drawing again.

IncidentWorker_Disease.ApplyToPawns rolls Rand.Chance on Verse.ImmunityHandler.DiseaseContractChanceFactor for each selected pawn. The default is 1. Race, mutant, hediff or gene immunity and an existing matching disease on the same part can return zero. A matching immunity record gives clamp01(1 − immunity / 0.6). The incident passes a null part. At 30% immunity a selected pawn faces 50% risk before a save.

Hook the successful chance branch before HediffGiverUtility.TryApply, skipping the illness tale and victim-list insertion together on a save. Preserve vanilla immunity-cause reporting and append localized save details to blockedInfo separately. TryExecuteWorker returns false for no victims and empty blockedInfo. Test all-saved singular letters explicitly because singular formatting reads the newly applied hediff and the empty-list path retains the raw label. Restrict to reviewed human disease defs. The base worker also serves animal incidents and can represent other conditions.

## Wound infection

Verse.HediffComp_Infecter.CompPostPostAdd excludes permanent wounds, solid parts and directly added parts or their descendants. It schedules a check with Props.infectionChance (× 0.1 for animals) after 15,000–45,000 ticks. CompPostTickInterval invokes private CheckMakeInfection when the countdown expires.

At that point the WoundInfection contract factor for the wounded part must exceed 0.001 and regeneration must be absent. Partial immunity above the threshold does **not** multiply risk. The final Rand.Value comparison uses the following product, effectively capped at 100%.

* Severity curve from 0.1 at severity 1 to 1 at severity 12.
* If currently tended, the room infection factor captured during tending and a quality curve from 0.7 at quality 0 to 0.4 at quality 1.
* Player-faction difficulty multiplier playerPawnInfectionChanceFactor.

Insert a save after the final comparison succeeds and before ticksUntilInfect becomes −4. Route success to vanilla failure (−3), preserving serialized state and avoiding repeat checks. Exclude fromScaria because that branch applies ScariaInfection despite checking WoundInfection immunity. A global contract-factor multiplier would barely affect this threshold.

## Compatibility checks before enabling

Require a unique verified instruction match for each branch patch. On mismatch log once and leave that path vanilla. With saves disabled or ineligible, verify identical random draws and outcomes. Test forced successes and failures, full immunity, mixed and all-blocked incident letters, caravan targets, tended and untended wounds across reload, Scaria, merged food stacks, trait overrides, dual exposures and repeat poisoning. Check other Harmony owners for conflicting skips or replacements.
