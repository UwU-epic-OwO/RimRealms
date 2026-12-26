# Magical weapon damage

Core owns resistance checks. Equipment providers own their launch snapshots and the scope around each melee or projectile impact, including CE. A magical cut remains slashing. It does not count as spell damage, bypass armor, disable Rage, or trigger spell bonuses. A spell that deals physical damage bypasses nonmagical protection and remains a spell.

## Provider contract

Read the weapon when the attack is made. Keep both values with any projectile until impact, including across save and reload. A snapshot with `magical = false` is meaningful. A late buff must not enchant a projectile already in flight.

```csharp
bool magical = enchanted || RimDND.MagicalDamage.IsMagicWeapon(wielder, weapon);
ThingDef material = weapon.Stuff;
```

Scope each primary hit around the actual synchronous damage call. Use the instigator in the DamageInfo. The scope is thread-local, nests, and matches one target, instigator and wound type. Always dispose, including on exceptions. Keep secondary hits separate.

```csharp
using (RimDND.MagicalDamage.Impact(target, hit.Instigator, hit.Def, magical, material))
    target.TakeDamage(hit);
```

Core alone checks Magic Weapon on the matching equipped primary at impact. An explicit snapshot takes priority. Without a snapshot Core cannot recover an unequipped weapon's material or its state at launch. A spell impact keeps its own damage classification.

## Creature definitions

Add an optional extension to a race ThingDef, PawnKindDef or RimDND.CreatureProfileDef. Use one rule per Def. Each rule ignores damage outside bludgeoning, piercing and slashing. During transformation only the active body's race and profile apply.

```xml
<modExtensions>
  <li Class="RimDND.NonmagicalProtection">
    <resistance>Bludgeoning, Piercing</resistance>
    <immunity>Slashing</immunity>
    <bypassMaterials>
      <li>Silver</li>
    </bypassMaterials>
  </li>
</modExtensions>
```

This creature takes half damage from ordinary blunt hits and piercing projectiles, and ignores ordinary cuts. Silver or magic bypasses just this rule. Other defenses still apply. Immunity wins and duplicate resistance halves only once. Omit the material list for a magic-only bypass. Existing unconditional resistance and immunity fields retain their meaning.

The smoke build's `-rrgifts` probe checks the contract with and without CE. Test a provider's actual projectile path separately.
