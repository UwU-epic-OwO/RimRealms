# Run in a fresh pwsh process. Use -VerifyOnly to compare without writing.
param([switch]$VerifyOnly)
$ErrorActionPreference = 'Stop'
$source = Join-Path $PSScriptRoot '../Source'
$keyed=Join-Path $PSScriptRoot '../Languages/English/Keyed'
$titles=([xml](Get-Content "$keyed/SubclassNames.xml" -Raw)).LanguageData
$asi=([xml](Get-Content "$keyed/FeatBrowser.xml" -Raw)).LanguageData.RR_FB_ASI
function Get-SubclassTitle($path,$sub) {
    $key="RR_Sub_"+$path+"_"+$sub.Replace(' ','_')
    if($titles.$key){ return $titles.$key }
    return $sub
}
$guidePaths = @{}
foreach($entry in Get-ChildItem $source -Filter '*.cs' -File -Recurse){
    if($guidePaths.ContainsKey($entry.BaseName)){throw "Ambiguous guide source $($entry.Name)"}
    $guidePaths[$entry.BaseName]=$entry.FullName
}
function Read-GuideSource($file) { Get-Content -LiteralPath $guidePaths[$file] -Raw }

# Compile the actual catalog plus the pure display helpers from the game-facing classes.
# Keep all source in memory so the generator needs neither RimWorld nor an assembly on disk.
function Get-GuideHelper($file,$start,$end) {
    $code = Read-GuideSource $file
    $first = $code.IndexOf($start)
    $last = $code.IndexOf($end,$first)
    if ($first -lt 0 -or $last -le $first) { throw "Cannot locate $start in $file" }
    $code.Substring($first,$last-$first).Replace('internal static','public static')
}
$catalog = foreach ($file in 'Experience','ChoiceGrants','ClassCatalog','MagicClasses','ExpansionCatalog','Martial','ClassDecisions') {
    (Read-GuideSource $file).Split('namespace RimDND;',[StringSplitOptions]::None)[1]
}
$domain = @"
using C = RimDND.PathClass;
$(Read-GuideSource Progression)
namespace RimDND {
$($catalog -join [Environment]::NewLine)
public static class GuideRules {
$(Get-GuideHelper HeroPowers 'internal static int HeroUnlock' 'public void ExposeHeroes')
$(Get-GuideHelper HeroActions 'static string HeroRest' 'static string HeroPolicy')
$(Get-GuideHelper HeroReactions 'public static string ReactionText' 'void ExposeReactions')
public $(Get-GuideHelper SpellSlots 'static readonly string[] SlotRows' 'int ArcaneFighter')
}
}
"@
Add-Type -TypeDefinition $domain

$lines = [Collections.Generic.List[string]]::new()
function Write-GuideLine([string]$text='') { $lines.Add($text) }
function Format-GuideLabel([string]$text) {
    $text -creplace '(?<=[a-z])(?=[A-Z])',' '
}
function Format-GuideStats($feature) {
    $parts = foreach ($entry in $feature.Changes.GetEnumerator()) {
        (Format-GuideLabel $entry.Key) + ' ' + $entry.Value.ToString('+0;-0;0') + '%'
    }
    $parts -join ', '
}
function Format-GuidePower($path,$rank) {
    $name = [RimDND.GuideRules]::HeroName($path)
    $first = [RimDND.GuideRules]::HeroDescription($path,$rank)
    $last = [RimDND.GuideRules]::HeroDescription($path,20)
    # Compact changed numeric values into unlock-to-cap ranges.
    $numbers = [regex]::Matches($last,'\d+')
    $index = [ref]0
    $detail = [regex]::Replace($first,'\d+', [Text.RegularExpressions.MatchEvaluator]{
        param($m)
        $other = $numbers[$index.Value].Value
        $index.Value++
        if ($m.Value -eq $other) { return $other }
        return "$($m.Value)–$other"
    })
    "**$name** (active). " + $detail.Replace("`n","<br>")
}

$paths = [Enum]::GetValues([RimDND.PathClass]) | Sort-Object { $_.ToString() }
$links = foreach ($path in $paths) { "[$path](#$($path.ToString().ToLowerInvariant()))" }
Write-GuideLine '# RimRealms – Dungeons & Drop Pods class guide'
Write-GuideLine
Write-GuideLine ($links -join ' · ')
Write-GuideLine
Write-GuideLine '## Reading the tables'
Write-GuideLine
Write-GuideLine 'Choose a class for a colonist to start at level 1 for free. The character cap is 20 across all classes. Each level spends the XP shown under Cost. Any extra XP stays in the bank.'
Write-GuideLine
Write-GuideLine 'A **rank** counts levels in one class. Fighter 5 / Wizard 3 is character level 8. Read both class tables to those ranks and add the chosen subclass rows. Choose a subclass at rank 3. For each **choose one** entry, only the selected option applies.'
Write-GuideLine
Write-GuideLine '- **Battle Smith** requires Biotech. Artificers can choose Alchemist, Armorer or Artillerist with Core alone.'
Write-GuideLine '- **Active** powers use colony commands. Ranges show values at unlock and at class rank 20. Reactions trigger automatically.'
Write-GuideLine '- **Feats** can be retrained in Class features while undrafted after 60 seconds outside combat. You can take each feat once. Choose an epic boon at class rank 19.'
Write-GuideLine '- The spellbook lists the spells your classes and subclasses can learn. An unlocked class feature may still need a prepared spell, an eligible target or a charge.'
Write-GuideLine '- Class bonuses multiply the named RimWorld stats. A −10% cooldown shortens the delay. Two separate +10% bonuses give ×1.21. Normal stat limits still apply.'
Write-GuideLine '- Extra Attack divides both melee and ranged cooldowns. Only the highest divisor applies. Outside Neutral mode the normal allocation limit is 20. At class level 20, Barbarians can allocate up to 24 in STR and CON, Monks in DEX and WIS. Their class bonus can bring a score to 25.'
Write-GuideLine
Write-GuideLine '## Combat commands'
Write-GuideLine
Write-GuideLine 'Select a colonist. Use **Martial** for class actions, **Spells** for ordinary casts and **Reactions** for defenses. Left-click to act or target. Right-click an action to choose Off, Cautious, Balanced or Eager. Automation starts Off and requires a drafted pawn. Auto pauses or resumes the selection. Reserve last protects the final use from automation only.'
Write-GuideLine
Write-GuideLine 'Each spent charge has its own return time. Short-rest uses return after six colony hours and long-rest uses after 24. A due charge waits until the pawn is awake, standing, rested and at least 50% conscious. Pawns without a Rest need skip the rest check. Combat cooldowns run independently.'
Write-GuideLine
Write-GuideLine '| Resource | Capacity by class rank | Return per use |'
Write-GuideLine '|---|---|---|'
Write-GuideLine '| Second Wind | 2, then 3 at Fighter 4 and 4 at 10 | 6 hours |'
Write-GuideLine '| Action Surge | 1, then 2 at Fighter 17 | 6 hours |'
Write-GuideLine '| Superiority Dice | 4, then 5 at Fighter 7 and 6 at 15 | 6 hours |'
Write-GuideLine '| Rage | 2, then 3 / 4 / 5 / 6 at Barbarian 3 / 6 / 12 / 17 | 6 hours |'
Write-GuideLine '| Focus | Monk rank | 6 hours |'
Write-GuideLine '| Lay on Hands | 5 per Paladin level | 24 hours per point |'
Write-GuideLine '| Ingenuity | 2 at Artificer 3, then 3 / 4 / 5 / 6 at Artificer 7 / 11 / 15 / 19 | 6 hours per charge |'
Write-GuideLine '| Healing Light | 1 + Warlock level | 24 hours per charge |'
Write-GuideLine '| Warding Flare | WIS modifier, minimum 1 | 24 hours |'
Write-GuideLine '| Bardic Inspiration | CHA modifier, minimum 1 | 24 hours, then 6 from Bard 5 |'
Write-GuideLine '| Wild Shape | 2, then 3 at Druid 6 and 4 at 17 | 6 hours |'
Write-GuideLine '| Channel Divinity | 2, then 3 at Cleric 6 and 4 at 18. Shared with Guided Strike. | 6 hours |'
Write-GuideLine '| Paladin Channel Divinity | 2, then 3 at Paladin 11. Separate from Cleric. | 6 hours |'
Write-GuideLine '| Nature''s Veil and Wholeness of Body | WIS modifier each, minimum 1 | 24 hours |'
Write-GuideLine '| Battle Medic | One carried medicine allowed by the patient | 6 seconds |'
Write-GuideLine '| Boon of Recovery | Ten recovery dice and one Last Stand | 24 hours |'
Write-GuideLine '| Restore Balance | Proficiency bonus | 24 hours |'
Write-GuideLine '| Tides of Chaos and Beguiling Defenses | One each | 24 hours |'
Write-GuideLine '| War Priest | WIS modifier, minimum 1 | 6 hours |'
Write-GuideLine
Write-GuideLine '## Feats and epic boons'
Write-GuideLine
Write-GuideLine 'Choose one free origin feat at your first character level. An improvement gives two free points or one feat. Select any restricted increase within its feat. Spend points beside the six scores in Attributes. An epic boon replaces the usual improvement at class rank 19. Previously earned ranks keep their existing choices. Claim an unfilled rank 19 at the top of Class features.'
Write-GuideLine
foreach($name in @([RimDND.ClassCatalog]::Feats)+@([RimDND.ClassCatalog]::Boons)){
    $item=[RimDND.ClassCatalog]::Choice($name)
    $details = @($item.Description.Split([char]10)) + @(Format-GuideStats $item)
    if([RimDND.ClassCatalog]::PointsFor($name) -eq 1){
        $details[1] = "+1 to " + ([RimDND.Progression]::Related($name) -join " / ")
    }
    if([RimDND.ClassCatalog]::Origins -contains $name){$details += "Origin option"}
    if([RimDND.ClassCatalog]::Revisit($name)){$details += "[Revisit](Design/FeatReview.md)"}
    $featTitle=if($name -eq [RimDND.ClassCatalog]::Improvement){$asi}else{$name}
    Write-GuideLine ("- **$featTitle** · " + (($details | Where-Object { $_ }) -join ' · '))
}
Write-GuideLine
Write-GuideLine '## Spellcasting'
Write-GuideLine
Write-GuideLine '[Wild Shape and transformations](Design/Transformations.md) · [Power words](Guides/Casting.md#power-words)'
Write-GuideLine
Write-GuideLine '[Passive switches and combat orders](Guides/Combat.md#passives-and-combat-orders) · [Per-spell Metamagic](Guides/Casting.md#metamagic)'
Write-GuideLine ''
Write-GuideLine 'Wizard 1 can call one persistent **Unseen Servant** to fight fires, handle basic tasks, haul and clean. Right-click Gentle Repose or Silence to cast as a ritual. See [casting and rituals](Guides/Casting.md#casting-and-rituals) for component costs, target restrictions and walking into range.'
Write-GuideLine
Write-GuideLine 'Choose class cantrips separately from leveled spells. A level 1 Cleric can prepare four leveled spells. Higher prayers unlock at odd Cleric levels through 17, including Gentle Repose at 3 and Greater Restoration at 9. See [Cleric magic](Guides/Healing.md#cleric-magic) for the full progression, ranges and healing rules.'
Write-GuideLine ''
Write-GuideLine 'Wizard and Sorcerer unlock the first group at rank 1, Scorching Ray at 3 and Haste at 5. Eldritch Knight and Arcane Trickster unlock them at 3, 7 and 13. Other classes can contribute slots without granting spells. Select a source for Fire Bolt when both INT and CHA are available. Open Spellbook from Attributes or Spells to learn newly unlocked Scorching Ray and Haste. Existing casters keep their previously unlocked spells.'
Write-GuideLine
Write-GuideLine '| Action | Cost | Cast time | Effect |'
Write-GuideLine '|---|---|---|---|'
Write-GuideLine '| Fire Bolt | Free | 0.5 s | 16 + INT modifier (Sorcerer uses CHA), minimum 1 flame damage. Add 8 at each character level milestone of 5, 11 and 17. |'
Write-GuideLine '| Mage Armor | Rank 1 | 0.75 s | Use steel plate protection where it exceeds the armor covering the hit location. |'
Write-GuideLine '| Shield | Rank 1 | Instant reaction | Block 48 direct damage over six seconds. Cooldown 12 s. Auto protects the triggering hit after wards at 24 / 16 / 12 damage. |'
Write-GuideLine '| Scorching Ray | Rank 2 or higher | 1 s | Three shots at 18 flame damage each. Each higher slot rank adds one shot. All ranks share one cooldown. |'
Write-GuideLine '| Haste | Rank 3 | 1 s | Concentrate for up to 20 s. Double your movement and work speed. Halve aim time and attack cooldowns. Injury risks a CON check against 10 or half damage rounded up, whichever is higher. |'
Write-GuideLine
Write-GuideLine 'Ordinary spells have independent six-second cooldowns. Canceling a warmup releases the reserved slot. Fire Bolt and Scorching Ray require sight within 24 cells. Shots can hit allies or ignite terrain. Automated attacks need a visible engaged hostile or explicitly targeted wild animal within 8 / 16 / 24 cells and a clear lane for shots. Shield and Mage Armor reserve the final rank 1 slot by default.'
Write-GuideLine
Write-GuideLine 'See [summoned allies](Guides/Companions.md#summoned-allies) for the class lists, ranks, focuses and work specialties of the five bound spirits.'
Write-GuideLine ''
Write-GuideLine 'Shared slots recover in 24 colony hours. [Long-term summons](Guides/Companions.md#long-term-summons) hold the slot until the creature leaves, then recovery begins. Due slots wait until the caster is awake, standing, at least 50% conscious and rested. Pawns without a Rest need skip the rest check. Add all Wizard, Sorcerer, Bard, Cleric and Druid ranks. Add half the ranks in each of Ranger, Paladin and Artificer, rounding each class up. For Eldritch Knight and Arcane Trickster add one third of each rank total rounded down, or rounded up when it is the only casting class. Warlocks have a separate pool of Pact slots with six-hour returns. Eligible spells use free features first, then Pact slots, then shared slots. Mystic Arcana each return in 24 hours.'
Write-GuideLine
Write-GuideLine '| Caster level | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 |'
Write-GuideLine '|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|'
foreach ($level in 1..20) {
    $slots = [RimDND.GuideRules]::SlotRows[$level].PadRight(9,'–').ToCharArray()
    Write-GuideLine "| $level | $($slots -join ' | ') |"
}
Write-GuideLine
Write-GuideLine '## Experience'
Write-GuideLine
Write-GuideLine "Work XP scales with total character level. Each qualifying check earns $([RimDND.Experience]::WorkRate(1)) XP at level 1, $([RimDND.Experience]::WorkRate(11)) at level 11 and $([RimDND.Experience]::WorkRate(19)) at level 19. The daily work limit is worth $([RimDND.Experience]::ChecksToCap) checks at your current level. Recent combat earns $([RimDND.Experience]::Combat) XP per check without a daily cap. Defeating an enemy also awards shared XP based on the enemy’s combat power and class level."
Write-GuideLine
Write-GuideLine 'When an enemy goes down or dies, classed colonists below the level cap who exchanged blows with that enemy on the same map in the past in-game hour split the reward. An enemy pays out only once. Prisoners and player pawns give no defeat XP.'
Write-GuideLine
$pool = [RimDND.Experience]::Defeat(40,0)
Write-GuideLine "For example, an unclassed enemy with 40 combat power is worth $pool XP. Two eligible colonists each earn $($pool/2) XP. At class level 2 the same enemy is worth $([RimDND.Experience]::Defeat(40,2)) XP in total."
Write-GuideLine
Write-GuideLine 'The totals follow the [2024 character advancement table](https://www.dndbeyond.com/sources/dnd/br-2024/creating-a-character). Older saves keep their earned levels and progress toward the next level.'
Write-GuideLine
Write-GuideLine '| Level | Cost | Total XP | Level | Cost | Total XP |'
Write-GuideLine '|---:|---:|---:|---:|---:|---:|'
foreach ($level in 1..10) {
    $columns = foreach ($targetLevel in $level,($level+10)) {
        $cost = [RimDND.Experience]::Cost($targetLevel-1)
        $total = [RimDND.Experience]::Total($targetLevel)
        $targetLevel
        $cost.ToString('N0',[CultureInfo]::InvariantCulture)
        $total.ToString('N0',[CultureInfo]::InvariantCulture)
    }
    Write-GuideLine "| $($columns -join ' | ') |"
}
Write-GuideLine
Write-GuideLine '## Base damage resistance'
Write-GuideLine
Write-GuideLine 'In the [experimental health mode](Guides/Combat.md#experimental-health), base vitality scales body-part HP and healing instead. The following describes the default.'
Write-GuideLine
Write-GuideLine 'Base vitality starts at 50. Each level adds class HP and the Constitution modifier, with a minimum gain of one per level. Tough and Fortitude add to the same pool. An unclassed pawn counts its Constitution modifier once.'
Write-GuideLine
Write-GuideLine 'Incoming damage is multiplied by **50 ÷ base vitality**. A level 20 Fighter with Constitution 16 and no HP feats has 50 + 124 + 60 = 234 vitality and 78.63% reduction. Injuries lower [current vitality](Guides/Characters.md#base-damage-resistance) for spell thresholds without weakening this reduction.'
Write-GuideLine
Write-GuideLine 'Barbarian levels give the most protection, followed by Fighter, Paladin and Ranger. Sorcerer and Wizard give the least. All other classes fall between those groups. Your first character level gives a larger increase. The planner previews the change before you commit.'
Write-GuideLine
Write-GuideLine 'Armor, fighting styles, other class features and temporary powers apply separately. Injuries still use RimWorld body parts.'
Write-GuideLine
Write-GuideLine '## Proficiency and expertise'
Write-GuideLine
Write-GuideLine 'Choose one proficiency at rank 1 of your first class and rank 3 of each later class. If you already know every proficiency offered, skip the choice. All proficiencies use **total character level**, including those you just learned. Speed bonuses from training add together. Trap avoidance reduces the remaining risk each time. For example, Scouting and Investigation together leave 95% times 97% of the original risk at tier 1. Hover an option for its full bonus. The displayed comparison uses the same tier on both sides and isolates the training choice.'
Write-GuideLine
Write-GuideLine '| Character level | Proficient | Expert |'
Write-GuideLine '|---|---:|---:|'
foreach ($first in 1,5,9,13,17) {
    $multiplier = [RimDND.Progression]::Tier($first)
    Write-GuideLine "| $first–$($first+3) | ×$multiplier | ×$($multiplier*2) |"
}
Write-GuideLine
Write-GuideLine 'At Rogue 7, **Reliable Talent** adds one tier to each trained proficiency before Expertise. A level 7 Thief with Athletics gains +15% carrying capacity, or +30% with Expertise. This extra tier does not change saving throw proficiency or resource pools.'
Write-GuideLine
Write-GuideLine '**Expertise** doubles one known proficiency, including one just learned. You can take expertise in each proficiency once. If no eligible option remains, that choice is skipped. For example, Fighter 4 grants +5% carrying capacity from Athletics. Taking Rogue 1 brings the character to level 5, raising Athletics to +10%. Choosing Athletics expertise doubles that to +20%.'
Write-GuideLine
Write-GuideLine 'When loading an older save, duplicate training changes to an available proficiency and old expertise choices move to eligible proficiencies.'
Write-GuideLine
Write-GuideLine '| Proficiency | Bonus per tier |'
Write-GuideLine '|---|---|'
$trainingNames = $paths | ForEach-Object { [RimDND.Progression]::Trainings($_) } | Sort-Object -Unique
foreach ($name in $trainingNames) { Write-GuideLine "| $name | $(Format-GuideLabel ([RimDND.Progression]::Describe($name))) |" }

$featureCount = $decisionCount = $subCount = $reservedCount = 0
foreach ($path in $paths) {
    Write-GuideLine
    Write-GuideLine "## $path"
    Write-GuideLine
    Write-GuideLine "**Proficiencies** · $([RimDND.Progression]::Trainings($path) -join ' · ')"
    $options = [RimDND.ClassCatalog]::Options($path)
    $unlock = [RimDND.GuideRules]::HeroUnlock($path)
    $sharedPower = [RimDND.GuideRules]::HeroAvailable($path,'')
    foreach ($sub in (@('') + $options)) {
        if ($sub) {
            $subCount++
            Write-GuideLine
            Write-GuideLine "### $(Get-SubclassTitle $path $sub)"
        }
        Write-GuideLine
        Write-GuideLine '| Rank | Features and effects |'
        Write-GuideLine '|---:|---|'
        $features = @([RimDND.ClassCatalog]::For($path,$sub) | Where-Object { $_.Subclass -ceq $sub })
        foreach ($rank in 1..20) {
            $row = [Collections.Generic.List[string]]::new()
            if (!$sub) {
                if ($rank -eq 3) { $row.Add("**Choose a subclass** · $(($options | ForEach-Object { Get-SubclassTitle $path $_ }) -join ', ')") }
                if ([RimDND.Progression]::ASI($path,$rank)) { $row.Add('[Feat or two ability points](#feats-and-epic-boons)') }
                if ($rank -eq 19) { $row.Add('[Choose an epic boon](#feats-and-epic-boons)') }
                if ($path -eq 'Fighter') {
                    if ($rank -eq 1) {
                        $row.Add('**Fighting Style** · choose one')
                        foreach ($style in [RimDND.Progression]::Styles) { $row.Add("$style · $([RimDND.ClassCatalog]::Choice($style).Description)") }
                    }
                    if ($rank -eq 2) { $row.Add('**Action Surge** (active). Gain self haste for 6 s: move and work twice as fast, aim faster and recover from weapon attacks twice as fast. Cooldown 6 s.') }
                    if ($rank -eq 11) { $row.Add('**Extra Attack** · cooldowns ÷3') }
                    if ($rank -eq 20) { $row.Add('**Extra Attack** · cooldowns ÷4') }
                }
                if ($path -eq 'Wizard' -and $rank -eq 2) {
                    $row.Add('**Arcane Recovery** (active). Once every 24 colony hours restore one spent slot, highest eligible first. Maximum slot rank is half Wizard rank rounded up, capped at 5.')
                }
            } else {
                if ($path -eq 'Wizard' -and $sub -eq 'Evocation' -and $rank -eq 3) { $row.Add('Starter attacks deal +2 damage per hit.') }
                if ($sub -eq 'Battle Master') {
                    switch ($rank) {
                        3 { $row.Add('Choose the first maneuver here and two more in Martial. Each costs one Superiority Die. Precision adds +8 accuracy and Parry blocks 24 + twice the positive DEX modifier. Auto requires 20 / 12 / 5 damage. Reactions share a 6 s lock. Other maneuvers each have a 6 s cooldown.') }
                        7 { $row.Add('Learn the remaining maneuver. Superiority Dice increase to 5.') }
                        10 { $row.Add('Parry now blocks 30 plus its DEX bonus. Precision Attack adds +10 accuracy.') }
                        15 { $row.Add('Superiority Dice increase to 6.') }
                        18 { $row.Add('Parry now blocks 36 plus its DEX bonus. Precision Attack adds +12 accuracy.') }
                    }
                }
                $variant = [RimDND.GuideRules]::HeroVariant($path,$sub)
                if ($variant -and $rank -eq [Math]::Max(3,$unlock)) { $row.Add($variant) }
            }
            if (!$sub -and $path -in 'Cleric','Wizard' -and $rank -eq 3) {
                $row.Add('[Hold Person](Guides/Casting.md#saving-throws)')
            }
            $arcane = !$sub -and $path -in 'Wizard','Sorcerer'
            if (!$sub -and $path -eq 'Wizard' -and $rank -in 1,3,5,7) {
                $names = @{1='Chill Touch and False Life';3='Ray of Enfeeblement and Gentle Repose';5='Animate Dead and Vampiric Touch';7='Blight'}
                $row.Add("[$($names[$rank])](Guides/Healing.md#wizard-necromancy)")
            }
            if (!$sub -and $path -eq 'Wizard' -and $rank -in 1,3,5,7,9,11,13) {
                $spatial = @{1='Mage Hand, Find Familiar, Unseen Servant, Fog Cloud and Grease';3='Misty Step, Web and Cloud of Daggers';5='Summon Fey';7='Dimension Door, Black Tentacles, Summon Elemental, Summon Construct and Summon Aberration';9='Cloudkill, Steel Wind Strike and Teleportation Circle';11='Arcane Gate and Summon Fiend';13='Teleport'}
                $row.Add("[$($spatial[$rank])](Guides/Travel.md#wizard-conjuration)")
            }
            $thirdCaster = $sub -in 'Eldritch Knight','Arcane Trickster'
            if (($arcane -and $rank -eq 1) -or ($thirdCaster -and $rank -eq 3)) {
                $row.Add('[Fire Bolt, Mage Armor and Shield](#spellcasting)')
            }
            if (($arcane -and $rank -eq 3) -or ($thirdCaster -and $rank -eq 7)) { $row.Add('[Scorching Ray](#spellcasting)') }
            if (($arcane -and $rank -eq 5) -or ($thirdCaster -and $rank -eq 13)) { $row.Add('[Haste](#spellcasting)') }
            if ($rank -eq $unlock -and (!$sub -or !$sharedPower) -and [RimDND.GuideRules]::HeroAvailable($path,$sub)) {
                $row.Add((Format-GuidePower $path $rank))
            }
            $reaction = [RimDND.GuideRules]::ReactionText($path,$sub,$rank)
            if ($reaction -and (!$sub -or !$reaction.Equals([RimDND.GuideRules]::ReactionText($path,'',$rank)))) {
                if ($path -eq 'Monk') { $row.Add('**Deflect Attacks** · Arm for 3 s or enable automation. Block up to 15 + Monk rank + positive DEX modifier in physical damage. Uses the shared 6 s reaction lock.') }
                else { $row.Add("**Automatic** · $reaction") }
            }
            if ($rank -eq [RimDND.ClassCatalog]::ExtraAt($path,$sub) -and (!$sub -or $rank -ne [RimDND.ClassCatalog]::ExtraAt($path,''))) {
                $row.Add('**Extra Attack** · cooldowns ÷2')
            }
            $decision = [RimDND.ClassCatalog]::PickAt($path,$rank,$sub)
            if ($decision -and $decision.Subclass -ceq $sub) {
                $decisionCount++
                if ($decision.Expertise) {
                    $row.Add("**$($decision.Title)** · Double one known proficiency that lacks expertise, if available.")
                } else {
                    $row.Add("**$($decision.Title)** · choose one")
                }
                foreach ($name in $decision.Options) {
                    $choice = [RimDND.ClassCatalog]::Choice($name)
                    $effect = if ($name -in 'Protector','Warden','Eldritch Armor') { "$($choice.Description) $(Format-GuideStats $choice)" } elseif ($choice.Changes.Count) { Format-GuideStats $choice } else { $choice.Description.Replace("`n","<br>") }
                    $row.Add("• $name · $effect")
                }
            }
            foreach ($feature in $features) {
                if ($feature.Rank -ne $rank) { continue }
                $featureCount++
                if ($feature.Reserved) {
                    $reservedCount++
                    $row.Add("Reserved · **$($feature.Name)** · $($feature.Description)")
                } elseif (!$feature.Changes.Count) {
                    $row.Add("**$($feature.Name)** · $($feature.Description)")
                } else {
                    $row.Add("**$($feature.Name)** · $($feature.Description) $(Format-GuideStats $feature)")
                }
            }
            if (!$row.Count -and !$sub) { $row.Add('No new base feature. Check your subclass below.') }
            if ($row.Count) { Write-GuideLine "| $rank | $(($row -join '<br>').Replace('|','&#124;')) |" }
        }
    }
}
Write-GuideLine
Write-GuideLine '_Generated from the mod catalog with Tests/ClassGuide.ps1._'
if ($paths.Count -ne 13 -or $subCount -ne 74 -or !$decisionCount -or $reservedCount) { throw 'Incomplete class guide' }
foreach ($path in $paths) {
    $start = $lines.IndexOf("## $path")
    $firstTitle = Get-SubclassTitle $path ([RimDND.ClassCatalog]::Options($path)[0])
    $end = $lines.IndexOf("### $firstTitle",$start)
    $ranks = foreach ($line in $lines[$start..$end]) { if ($line -match '^\| (\d+) \|') { $Matches[1] } }
    if (($ranks -join ',') -ne (1..20 -join ',')) { throw "Incomplete ranks for $path" }
}
$target = Join-Path $PSScriptRoot '../CLASS_GUIDE.md'
$contents = ($lines -join "`n")+"`n"
if ($VerifyOnly) {
    if (![IO.File]::Exists($target) -or ![string]::Equals([IO.File]::ReadAllText($target).ReplaceLineEndings("`n"),$contents,[StringComparison]::Ordinal)) {
        throw 'CLASS_GUIDE.md is missing or stale. Run pwsh -File Tests/ClassGuide.ps1 to regenerate it.'
    }
    $action = 'Verified'
} else {
    [IO.File]::WriteAllText($target,$contents)
    $action = 'Generated'
}
"$action $($paths.Count) classes, $subCount subclasses, $decisionCount decisions and $featureCount catalog features ($reservedCount reserved)."
