# Spell audit and redesign progress

Each spell in the [catalog](SpellCoverage.md) has one assessment based on its source. Complete means the core gameplay loop is present, Adapted means a useful RimWorld interpretation, Redesign flags a missing or weak interaction and Deferred identifies a dependency on future systems. These are design ratings. The gameplay probes cover selected paths and do not exhaustively exercise all 364 spells.

The [spell decisions](SpellDecisions.md) record the completed review. Remaining work follows those decisions. Each school links its design assessments to the implementation.

| School | Complete | Adapted | Redesign | Deferred | Total |
| --- | ---: | ---: | ---: | ---: | ---: |
| [Abjuration](SpellAudit-B.md#abjuration) | 19 | 32 | 0 | 1 | 52 |
| [Conjuration](SpellAudit-A.md#conjuration) | 28 | 32 | 0 | 5 | 65 |
| [Divination](SpellAudit-D.md#divination) | 10 | 20 | 0 | 1 | 31 |
| [Enchantment](SpellAudit-C.md#enchantment) | 14 | 24 | 0 | 0 | 38 |
| [Evocation](SpellAudit-C.md#evocation) | 22 | 33 | 0 | 0 | 55 |
| [Illusion](SpellAudit-C.md#illusion) | 9 | 20 | 0 | 0 | 29 |
| [Necromancy](SpellAudit-A.md#necromancy) | 13 | 16 | 0 | 1 | 30 |
| [Transmutation](SpellAudit-B.md#transmutation) | 24 | 40 | 0 | 0 | 64 |
| **Total** | 139 | 217 | 0 | 8 | 364 |

## What changed

All 31 rituals in the 2024 Player’s Handbook have both casting modes. Beast Sense and Feign Death are new. Detect Evil and Good retains ritual access for existing builds. The remaining eight deferred entries need destination maps or access to unloaded sites. The most important limits for playtesting are listed below.

* **Time Stop** suspends spawned things. It leaves quest clocks, map services and absolute deadlines running. **Sequester** currently suspends living allies only.
* **Illusions** influence attacks and future path requests. They yield when another mod already customizes a path. Disguises use a visual guise and concealment.
* **Domination** and **Magic Jar** use the host’s native jobs. Gear changes persist, and access to special powers remains outside the order menu.
* **Wards** use a limited selection of stored spells. Forbiddance covers local teleportation and Arcane Gates. Clone recalls the original pawn to an installed vessel from other maps and caravans. Older coordinate bonds retain their original map restriction.


* **Memory and commands** give the player a choice of memory, a prisoner or slave interaction including breaking unwavering loyalty, or an order such as disarming or retreating. Geas can punish repeated attacks and Remove Curse can lift it.
* **Awaken** keeps the original animal and gives it conversation, temperament and optional chores. **Animal Shapes** uses a selected form for the group. **Simulacrum** takes a snapshot of skills and selected combat abilities, with six spell points for its lifetime.
* **Scouting** includes local leads, an Arcane Eye survey and Sending to caravans or eligible factions. Scrying still needs a safe way to preview unloaded settlements and is counted under Deferred.
* **Combat** includes primed weapon hits, a mobile Conjure Minor Elementals aura, a staged Contagion illness with repeat saves, and a choice to bind victims of qualifying necromancy spells.

* **Wish** grants one eligible stack or one legendary weapon wielded by a new hostile ancient. It can also complete eligible current research or reverse up to twenty years of a colonist’s biological age, respecting species adulthood and a 25-year floor. Classic healing, protection and spell recovery remain. The picker excludes special object subclasses, untradeable items and objects without usable materials. Ordinary items cap at Masterwork. No permanent Wish loss is imposed.
* **Prophecy** reads the caster’s map. Queued incidents have scheduled attempts. Cycle estimates use the active storyteller’s on/off settings and settlement time. Caravan spacing is an eligibility bound. A random event’s mean interval cannot identify a future raid. Custom storytellers without compatible components may show only queued events. These readings never schedule or force incidents.
* **Commune** permits three questions per casting. **Contact Other Plane** shows faction, strength and arrival data when present. **Foresight** warns the affected player pawn about the next queued threat during its remaining duration. Mind Blank now blocks magical scans.
* **Colony production** now uses native jobs for Fabricate, rank-based materials for Creation and a temporary local weather override. The decisions document lists later passes, including additional Wish effects and committed forecasts.
