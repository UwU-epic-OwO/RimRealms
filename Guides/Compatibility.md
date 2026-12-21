# Mod compatibility

[RimRealms](../README.md) / [All guides](README.md)

Core includes the shared compatibility rules. The optional content packs are documented separately.

The former RimDND package ID, assembly and save keys are unchanged. Replace any previous installation in place. Back up the colony first.

[Optional mod support in Core](#optional-mod-support-in-core) · [Creatures and mod compatibility](#creatures-and-mod-compatibility) · [Dragons and monster packs](#dragons-and-monster-packs) · [Riding dragons](#riding-dragons)

## Optional mod support in Core

Keep the official add-ons optional. **Core** supplies shared rules and compatibility for supported content from other mods. **Ancestries** and **Bestiary** supply new creatures, genes, artwork and encounters. Upgrade an older Bestiary alongside Core because the Medieval Overhaul profiles have moved to Core.

* Joe’s xenotypes can use their supported lineage abilities without Ancestries. Ordinary baseliners retain their normal rules. Medieval Overhaul’s ancient troll and both mimic bodies receive spell classifications even without Bestiary.
* Facial Animation and Show Me Your Hands keep their normal human graphics. While a form or disguise replaces the pawn’s body, Core hides the original face and hands.
* Combat Extended support is experimental. Quick Toss uses CE ballistics, Precision Attack recognizes CE firearm verbs, and War Priest checks the magazine. CE retains control of ammunition. Champion uses CE’s melee critical roll. Mage Armor and physical spell penetration use CE’s steel plate ratings. [Test coverage and known gaps](../Design/CoreReleaseChecks.md) are tracked separately.

See the [Core release checks](../Design/CoreReleaseChecks.md) for test scope and limitations.

## Creatures and mod compatibility

Humanlike pawns use the same starting distribution regardless of faction. At startup, RimRealms reads the loaded race and backstory definitions, including those added by other mods. It builds a local lookup table without editing another mod's files. Hand-authored profiles take precedence.

- **Infer missing animal templates and backstory bonuses** defaults on. Missing animal profiles use adult size, health scale, movement speed, predation, trainability and petness. Non-animal races without a profile, including mechs, stay neutral. This works from ordinary pawn definitions. A mod that replaces the pawn or stat system may need a dedicated integration.
- Backstories without an authored profile favor their strongest positive skill gains. A story with no recognized positive skills gets a stable pair of +1 bonuses based on its definition name. Disabling inference uses only authored profiles for future generation. Existing rolled abilities and background bonuses persist. A saved animal with no profile can acquire one when inference is enabled.
- **Species baseline** is the default. A typical grizzly with Strength 19 already has the game's bear stats. Only the difference from 19 affects melee damage.
- **Normalize animal effects against the human score curve** computes the human-scale bonus and factors out the species' expected bonus. Factors are divided, and offsets are subtracted. For example, Strength 20 gives a bear about +16.3% melee damage under this option (2.00 ÷ 1.72), versus +28% under the default. At Strength 19 both give zero net change. Hover a stat for the breakdown. No race definitions or weapon values are rewritten.
- Per-race exclusions use ThingDef names. The interface uses English labels alongside localized vanilla names.

## Dragons and monster packs

RimRealms recognizes all 17 creatures in [Mooloh’s DnD Menagerie](https://steamcommunity.com/sharedfiles/filedetails/?id=2751849453) and 10 selected species in [Alpha Animals](https://steamcommunity.com/sharedfiles/filedetails/?id=1541721856). Both packs are optional. Select a creature and open **Creature** to see its type, source, innate abilities and defeat reward.

- **Dragons** include the faerie dragon, decay drake and Forsaken behemoth. Their own mods control breath, movement, defenses, taming and reproduction. The sheet shows wing health where the body actually has wings. The decay drake remains flightless. The frostbound behemoth is a separate arthropod.
- **Beast spells** follow creature type. A dragon can be trained normally but is ineligible for Animal Friendship, Awaken, Animal Messenger and ranger bonds. Previously awakened pets keep their voice. Unknown animals keep the usual Beast rules.
- **Growth** scales the power used for defeat XP by the average of the dragon’s health and melee life-stage factors, bounded from 10% to 200%. The pack’s raid costs stay unchanged. Colony animals award no defeat XP.
- **Visits** pause while a supported wild dragon is on the map. Enable **World & creatures → Allow visits alongside other wild dragons** for simultaneous visits. Tamed dragons never block visitors.
- **Other monsters** keep their own attacks, including beholder rays and rust monster corrosion. Steel and stone golems reject ordinary healing. The flesh golem can receive wound healing. Fungal husks count as undead.

[Dragons Descent](https://steamcommunity.com/sharedfiles/filedetails/?id=2026992161) has preliminary mappings for 11 dragons, the drake and the talbuk. The tested definitions are from its 1.6 release. Live compatibility on RimWorld 1.7 remains unverified.

## Riding dragons

When a mounted rider uses Misty Step or crosses an Arcane Gate, the mount travels with them if the destination allows riding. Otherwise the rider dismounts before teleporting. A downed rider loses control of the mount immediately.

[Giddy-Up 2 Continued](https://steamcommunity.com/sharedfiles/filedetails/?id=3674332861) is optional. Tame an adult skywyrm, teach it Attack, then use Giddy-Up’s mount order. All four elemental variants qualify under the default settings. The rider’s equipment, the mount’s condition and Giddy-Up settings still matter.

Select the rider to aim a breath or toggle **Auto breath**. The rider and dragon share one cooldown and one toggle. Automatic breath checks the rider’s target first. Breath ignores allies. Draft the rider and choose **Soar** to fly together up to 15 cells. The dragon needs Guard training, two functional wings and a clear outdoor route. Choose an empty landing spot outside Giddy-Up’s forbidden riding areas. If the destination becomes unsafe or the pair is interrupted, they stop on safe ground along the route. The rider’s own wing powers still require dismounting.

The Creature tab shows each skywyrm wing, the jaw and the breath sac. A wing below half health grounds the dragon. An injured jaw or breath sac below half health prevents breath. Healing above the threshold restores that ability. A grounded dragon can still carry a rider if Giddy-Up allows it.

Alpha Animals’ Forsaken behemoth is eligible under default mount settings. Its breath remains under Alpha Animals’ control. The decay drake and faerie dragon are excluded by Giddy-Up’s default settings. Menagerie’s faerie dragon gives euphoric haze to its master, even after losing a wing.
