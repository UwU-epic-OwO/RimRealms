# Spell audit and first redesign pass

Each spell in the [catalog](SpellCoverage.md) has one assessment based on its source. Complete means the core gameplay loop is present, Adapted means a useful RimWorld interpretation, Redesign flags a missing or weak interaction and Deferred identifies a dependency on future systems. These are design ratings. The gameplay probes cover selected paths and do not exhaustively exercise all 362 spells.

[Open the decision questionnaire](SpellQuestions.html) locally in a browser. GitHub displays the source, so download the HTML first if reading online. Choose any subset, then use **Save answers as text** to share the results. The recommendations are optional.

| School | Complete | Adapted | Redesign | Deferred | Total |
| --- | ---: | ---: | ---: | ---: | ---: |
| [Abjuration](SpellAudit-B.md#abjuration) | 18 | 23 | 10 | 1 | 52 |
| [Conjuration](SpellAudit-A.md#conjuration) | 26 | 28 | 4 | 7 | 65 |
| [Divination](SpellAudit-D.md#divination) | 8 | 15 | 6 | 1 | 30 |
| [Enchantment](SpellAudit-C.md#enchantment) | 12 | 15 | 11 | 0 | 38 |
| [Evocation](SpellAudit-C.md#evocation) | 21 | 30 | 4 | 0 | 55 |
| [Illusion](SpellAudit-C.md#illusion) | 7 | 9 | 12 | 1 | 29 |
| [Necromancy](SpellAudit-A.md#necromancy) | 12 | 8 | 7 | 2 | 29 |
| [Transmutation](SpellAudit-B.md#transmutation) | 18 | 28 | 18 | 0 | 64 |
| **Total** | 122 | 156 | 72 | 12 | 362 |

## What changed

* **Wish** grants one eligible stack or one legendary weapon wielded by a new hostile ancient. It can also complete eligible current research or reverse up to twenty years of a colonist’s biological age, respecting species adulthood and a 25-year floor. Classic healing, protection and spell recovery remain. The picker excludes special object subclasses, untradeable items and objects without usable materials. Ordinary items cap at Masterwork. No permanent Wish loss is imposed.
* **Prophecy** reads the caster’s map. Queued incidents have scheduled attempts. Cycle estimates use the active storyteller’s on/off settings and settlement time. Caravan spacing is an eligibility bound. A random event’s mean interval cannot identify a future raid. Custom storytellers without compatible components may show only queued events. These readings never schedule or force incidents.
* **Commune** permits three questions per casting. **Contact Other Plane** shows faction, strength and arrival data when present. **Foresight** warns the affected player pawn about the next queued threat during its remaining duration. Mind Blank now blocks magical scans.
* **Still open** are lower-rank spell replication, magical exhaustion, individual artifact powers, world-scale scrying and binding predictions to future events. The questionnaire also covers production, possession, memory, stored spells, combat and pocket maps.
