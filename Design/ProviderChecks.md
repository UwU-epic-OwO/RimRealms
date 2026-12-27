# Optional provider checks after 0.5.0

Run on RimWorld 1.7.5041 with Harmony and a disposable copy of Core built with `./Build.ps1 -Smoke`. Fetch the needed Workshop items by ID with `./Tests/CreatureDownloads.ps1 -Items` in PowerShell. Supply the providers and their dependencies in the test engine only. Use a copy of an early colony with free colonists as `Saves/autostart.rws`. Add `-savedatafolder="<profile>" -rimdndclass` to the switches below. Check `classes.txt` and the full startup log. For reloads, copy the indicated save into a fresh profile under the same autostart name and add `-rimdndreload`. Set Chinese preferences and add `-rrchinese` for localized checks.

## Cinders of the Embergarden

Use `-rrheritage -rrallied -rrcinder` with 3421959154. Repeat with neither, either and both of HAR (839005762) and Biotech. Reload HeritageCheck across languages. Core matches BreadMo.Cinders by the Alien_Cinder race, Cinder_Xenotype or, on a Human without Biotech, both provider-owned tentacles and regeneration. A trailer animal, isolated genes and copied labels give no powers.

**Guide handoff.** The existing Attributes → Ancestry and Martial paths apply with Core and Cinders alone. Fleet Mechanic adds 15% general labor speed. Polymer Stride gives 25% more movement speed and 75% shorter staggers for eight seconds. Each use recharges separately after 24 colony hours. The provider keeps healing, revival and body management. The Ancestries guide chapter still requires the optional RimRealms module.

All four classless creation and reload combinations passed. The English CE and Chinese no-DLC profiles also ran `-rrcinderauto` on creation. Against a visible pirate between six and nine cells, Cautious waited and Balanced triggered once. The probe calls the automatic decision directly. It checks effect expiry at tick 480, duplicate activation and the saved policy. The periodic scan and mixed-parent inheritance remain outside this test.

## External dragons

Use `-rrmonsters` and reload MonsterCheck. Check [natural armor](NaturalArmor.md) separately.

- Load Giant Creature Framework (3845638184), Valstrax (3846640934) and Rathalos (3846126389). Both creatures previously counted as Beasts and tames accepted Awaken. Wild and tamed variants now count as Dragons, keep their native abilities and use the provider icons on the sheet. Their custom rigs and lack of ordinary melee tools rule out borrowed forms. Wild dragons can block skywyrm visits. Tame dragons do not. Check an incoming wild dragon on reload and the scorpion’s two Signal Chips with Biotech. Without Biotech the absent chip reference must produce no errors.
- For Dragons Descent (2026992161) use VEF. On the 1.7 build, 33 checks passed both before and after reload. Eleven dragons qualify for Shapechange and True Polymorph. Drake and talbuk stay beasts. Run `Tests/MonsterProfiles.ps1 -GiantCreatures` with both dragon packs, Alpha Animals and Menagerie cached to verify the mapped races.

## Equipment and furniture

Use `-rrproviders` on each provider set. The probe writes ProviderCheck. CE runs use a CE-native or CE-resaved colony.

- With Tasty Armory Core (3469863391) and High Medieval (3480089301), load CE first. The provider’s XPath looks for a child named TA_Headscarf. Its own failed operation still logs an error. The Core fallback changes the unmodified Overhead layer to CE’s OnHead. The scarf and simple helmet then pass the game's joint wear check. Without CE, Overhead remains and the two conflict.
- With UF Light Industries Furniture (3651799915), check for six cross-reference errors on a no-DLC baseline. Core uses MoteGlow for the four scanner directions and skips missing school desk and ritual altar links. With the official expansions, the original scanner shader and links remain. Check startup as well as the resolved list because a failed lookup can leave an empty list. The test covers definitions, not scanner animation or crafting jobs.

## Progression mods

Use fresh default settings and `-rrproviders` with each RPG mod separately. Start with at least one colonist whose Core Dexterity changes movement. Record the same pawn and compare MoveSpeed before and after reloading ProviderCheck.

- ISEKAI RPG LEVELING 1.2.1 (3657580708) supplies its own stat part. The probe grants three levels through its developer helper and spends three points on Dexterity. It temporarily removes each speed modifier in turn and restores the list before saving. The measured values were 4.6000 without either, 4.5655 with Core, 5.9470 with ISEKAI and 5.9024 combined. Core’s factor of 0.9925 applied once. Reversing mod order and loading the English save in Chinese preserved level 21, Dexterity 14 and all four values.
- Reeve’s RPG Growth (3622694946) declares support through 1.6. In the 1.7 test, three ranks added 0.06 once both with and without Core’s attribute effect. The ranks survived cross-language reloads.

The [ISEKAI combat and XP checks](IsekaiChecks.md) cover melee damage, incoming damage, aiming delay, split defeat credit, level advancement and saving between hits. The Core integration preserves queued awards. ISEKAI still calculates and applies its own XP.

With ISEKAI, CE and Bestiary together, `-rrskyarmor` passed all 31 locations. Creature ranks changed the armor inputs. The five skywyrms took 7.573–8.545 mean damage in this sample. Compare each against its own bypass control.

Other combat multipliers, joint XP pacing and combinations of multiple progression mods need separate trials. Other collection names in the compatibility FAQ have no confirmed package list or specific conflict report. Chinese Cinders runs and some Giant Creature Framework profiles logged translation warnings. The new commands, traits, dragon names and descriptions passed their own language checks.
