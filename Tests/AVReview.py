"""Regenerate the audiovisual review queues from the -rrgeometry report and Core sources."""
import argparse
import csv
import io
from pathlib import Path
import re
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
DESIGN = ROOT / "Design"
FILES = {p.stem: p for p in (ROOT / 'Source').rglob('*.cs')}
CODE = {k: p.read_text(encoding='utf-8-sig') for k, p in FILES.items()}


def table(path):
    with path.open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream, delimiter="\t"))


def check_sounds():
    # A valid SoundDef can still reference a missing or mis-cased clip. Use
    # actual directory entries so a Windows check also protects Linux players.
    clips = {p.relative_to(ROOT / 'Sounds').with_suffix('').as_posix(): p
             for p in (ROOT / 'Sounds').rglob('*.ogg')}
    defs = {}
    for path in (ROOT / 'Defs').glob('*Sounds.xml'):
        for sound in ET.parse(path).findall('SoundDef'):
            name = sound.findtext('defName')
            if name in defs:
                raise ValueError(f'Duplicate SoundDef {name}')
            defs[name] = sound
    cues = set(re.findall(r'"(RimRealms_\w+)"', CODE['CombatFeedback']))
    for name in sorted(cues):
        if name not in defs:
            raise ValueError(f'Missing SoundDef {name}')
        sound = defs[name]
        if sound.findtext('context') != 'MapOnly' or int(sound.findtext('maxSimultaneous', '0')) < 1:
            raise ValueError(f'Check the map context and voice limit of {name}')
        paths = sound.findall('.//clipPath')
        if not paths:
            raise ValueError(f'No local sound asset for {name}')
        for ref in paths:
            if ref.text not in clips:
                raise ValueError(f'{name} expects Sounds/{ref.text}.ogg')
            with clips[ref.text].open('rb') as stream:
                if stream.read(4) != b'OggS':
                    raise ValueError(f'Invalid Ogg header for {name}')
    print(f'Sound assets: {len(cues)} Core cues checked')


def location(stem, pos):
    return f"{FILES[stem].relative_to(ROOT).as_posix()}:{CODE[stem].count(chr(10),0,pos)+1}"


def cues(stem):
    # A candidate is evidence in one source file, not proof of playback for any row.
    return " ".join(sorted(set(re.findall(r'\bBattleCue\.(\w+)', CODE[stem])))) or "-"


MOTIONS = dict(Slip='uncannyDodge',Bind='parry',Turn='deflect',Ambush='sneakAttack',
               Counter='soulOfVengeance',Radiant='radiantStrikes',Frenzy='frenzy',
               Hammer='brutal',Palm='quiveringPalm',Fury='rage',Flurry='focus',Guard='patientDefense',Thrust='lunge')


def motion_hooks():
    # Require each new martial contact/response to be assigned to a review case.
    mapping = {}
    for group, cue in re.findall(r'((?:Motion\.\w+(?: or )?)+|_)=>BattleCue\.(\w+)', CODE['MartialMotion']):
        for name in re.findall(r'Motion\.(\w+)|(_)',group):
            mapping[name[0] or name[1]] = cue
    hooks = {}
    for stem, text in CODE.items():
        for m in re.finditer(r'\b(Contact|Respond|MotionAt)\(\s*Motion\.(\w+)', text):
            if stem=='StyleEffects' and m[2]=='Bind':
                continue  # Silent guard pose. The Intercede accent carries the sound.
            key = {('FeatEffects','Bind'):'triggerDefensiveDuelist', ('DivineReview','Slip'):'shadowDodge'}.get(
                (stem,m[2]), MOTIONS[m[2]])
            hooks[key] = (stem, f"{location(stem,m.start())} {m[1]} {m[2]}",mapping.get(m[2],mapping['_']))
    accents = {
        'Song': ('inspire', 'Inspire'), 'Words': ('cutting', 'Discord'),
        'Wind': ('wind', 'Recover'), 'Hands': ('hands handsOne handsPoison', 'Heal'),
        'Light': ('light', 'Heal'), 'Divinity': ('channel', 'Heal'),
        'Flash': ('wardingFlare', 'Flare'), 'Glory': ('gloryGuard', 'Flare'),
        'Mind': ('psiField', 'Block'), 'Step': ('windStep', 'Slip'),
        'Shift': ('tacticalShift', 'Haste'), 'Surge': ('surge', 'Haste'),
        'Escape': ('cunning evade', 'Slip'),
        'Critical': ('critical','Hammer'), 'Fatal': ('deathStrike','Ambush'),
        'Mark': ('huntersMark','Glimpse'), 'PsychicBlade': ('psychicBlades','Turn'),
        'PsiStrike': ('psiStrike','Block'), 'Stun': ('stunningStrike','Hammer'),
        'CounterSong': ('counterSong', 'Inspire'), 'Aid': ('restoreBalance bendLuck cosmicOmen', 'Glimpse'),
        'Tides': ('tides', 'Refraction'), 'Indomitable': ('indomitable', 'Bind'),
        'Majesty': ('majestic', 'Flare'), 'Fey': ('beguilingDefense', 'Refraction'),
        'Twist': ('beguilingTwist', 'Discord'), 'Charm': ('xwCharm', 'Discord'),
        'SpellThief': ('spellThief', 'Refraction'), 'BladeSong': ('xwDefense', 'Inspire'),
        'Intercede': ('styleIntercept styleProtect', 'Bind'), 'Opportunity': ('opportunity', 'native'),
        'Polearm': ('triggerPolearmMaster', 'native'), 'WarCast': ('triggerWarCaster', 'cantrip'),
        'Stop': ('triggerSentinel', 'Shackle'), 'Smite': ('paladinSmite', 'Flare'),
        'Stone': ('rrGiantGift', 'Bind'), 'Thunder': ('rrGiantGift', 'Thunder'),
        'Ember': ('rrGiantGift', 'Kindle'), 'Rime': ('rrGiantGift', 'Frost'),
        'Tumble': ('rrGiantGift', 'Hammer'), 'Nimbus': ('oathPower', 'Flare'),
        'Legend': ('oathPower', 'Glimpse'), 'Elder': ('oathPower', 'Heal'),
        'Marid': ('oathPower', 'Gale'), 'Vengeance': ('oathPower', 'Roar'),
    }
    shared = {('Luck','Luck'):('strokeOfLuck','Glimpse'), ('CasterFinish','Luck'):('peerlessSkill','Glimpse'),
              ('FeatEffects','Luck'):('triggerBoonofFate','Glimpse'), ('CombatConditions','Mind'):('beguilingTwist','Block'),
              ('HeroHunt','Mind'):('stunningStrike','Block'), ('Psionics','Stun'):('rendMind','Turn'),
              ('BarbarianPaths','Flash'):('divineFury','Flare'), ('BarbarianPaths','Glory'):('zealPresence','Flare'),
              ('BarbarianPaths','Tumble'):('roots','Hammer'), ('BarbarianPaths','Wind'):('godsHeal','Recover'),
              ('MartialReview','Wind'):('survivor','Recover'), ('MartialReview','Hands'):('mercyHand wholeness','Heal'),
              ('Disciplines','Hands'):('ultimateMercy','Heal'), ('GiantPowers','Hands'):('rrAngelicTouch','Heal')}
    def add(key,stem,detail,cue):
        if key in hooks:
            _, old, played = hooks[key]
            detail = old + ' + ' + detail
            cue = ' '.join(dict.fromkeys((played+' '+cue).split()))
        hooks[key] = (stem,detail,cue)
    # Shared motifs can play for unrelated actions. Record each caller against
    # its own command instead of crediting the original owner of the motif.
    scoped = {
        'ExpansionDivine': {'Song':'xdMoon','Aid':'xdKnowledge','Mind':'xdArcana','SpellThief':'xdArcana',
                            'Flash':'xdAvenger','Mark':'xdGrave'},
        'ExpansionOccult': {'Wither':'xoVow','Stun':'xoVow xoDread','Intercede':'xoVow xoRelic',
                            'Escape':'xoGhost','Mark':'xoHound','Glory':'xoFlare','Flash':'xoFlare'},
        'ExpansionMartial': {'Intercede':'xmbanner'},
        'ExpansionWizard': {'Stone':'xwStone','Mind':'xwGaze','BladeSong':'xwSong xwDefense','Charm':'xwCharm xwGaze'},
        'AlliedFolk': {'Escape':'warrenRun','Step':'springStep','Surge':'polymerStride'},
        'FolkPowers': {'Surge':'adrenalineRush'}, 'JoePowers': {'Step':'joeAgility'}
    }
    for stem, text in CODE.items():
        for m in re.finditer(r'\bSpellBursts\.AccentAt\(([^;]+)\);', text):
            for name in re.findall(r'\bSignature\.(\w+)', m[1]):
                if stem in scoped:
                    keys=scoped[stem][name]
                    cue='silent' if 'audible:false' in m[0] or ',false)' in m[0] else accents[name][1]
                    if stem=='ExpansionOccult':
                        if name=='Wither' and 'second,victim' in m[0]:continue  # Phantom's secondary hit, no toggle
                        if name=='Stun':keys='xoVow' if 'victim' in m[0] else 'xoDread'
                        if name=='Intercede':keys='xoVow' if 'victim' in m[0] else 'xoRelic'
                    if stem=='ExpansionWizard':
                        if name=='BladeSong':keys='xwDefense' if m.start()>text.index('float WizardFactor(') else 'xwSong'
                        if name=='Charm':keys='xwGaze' if 'charmed?' in m[0] else 'xwCharm'
                else:keys, cue = shared.get((stem,name)) or accents[name]
                for key in keys.split():
                    add(key, stem, f"{location(stem,m.start())} AccentAt {name}", cue)
    for stem, cases in {
        'Disciplines': {'elementBurst':'Detonate IceDouble Venom'},
        'DivineReview': {'turnDead':'Flare','dawnBurst':'Dawn','rootsOath':'Shackle','abjureFoes':'Discord'},
    }.items():
        where=location(stem,CODE[stem].index('SpellBursts.TechniqueArea('))
        for key,cue in cases.items():
            add(key,stem,where+' TechniqueArea',cue)
    for key,stem,method,cue in [
        ('rrGiantGift','GiantPowers','TravelBySpell','Refraction'),
        ('treeStep','BarbarianPaths','TravelBySpell','Heal'), ('branches','BarbarianPaths','TravelBySpell','Heal'),
        ('soulBlink','RogueFinish','TravelBySpell','Curse'), ('chargeBlink','MartialFinish','TravelBySpell','Refraction'),
        ('xwStep','ExpansionWizard','TravelBySpell','Refraction'), ('shadowStep','Disciplines','SpellBursts.Manifest','Release'),
        ('warBond','Disciplines','SpellBursts.Cross','Forge')
    ]:
        anchor = method + ('("' + key + '"' if method == 'TravelBySpell' else '(')
        add(key,stem,location(stem,CODE[stem].index(anchor))+' '+method,cue)
    for stem,anchor,keys,cue in [
        ('Forms','SpellBursts.FormAt(Caster,form);','form/change','Roar Unfold'),
        ('Forms','if(source=="wild")preferredWild=id','shape','Fury'),
        ('Forms','SpellBursts.FormAt(Caster,old,true)','form/revert','Release Break'),
        ('WildSkywyrm','SpellBursts.BreathAt','form/breath','Exhale Gale Voltage Venom'),
        ('GiantPowers','SpellBursts.BreathAt','rrBreathWeapon','Exhale Gale Voltage Venom'),
        ('GiantPowers','SpellBursts.AncestryAt(Caster,revealed','rrRevelation','Unfold Flare Undertone'),
        ('GiantPowers','SpellBursts.AncestryAt(Caster,"Goliath"','rrGiantSize','RaiseWall'),
        ('JoePowers','SpellBursts.AncestryAt','joeShift','Rend'),
        ('JoePowers','SpellBursts.FolkSense','joeScent','Oracle'),
        ('FolkPowers','SpellBursts.FolkSense','stonecunning','Oracle'),
        ('FolkPowers','SpellBursts.RestoreAt','orcEndurance','Heal'),
        ('AlliedFolk','SpellBursts.RestoreAt','spiritBalm secondSpring','Heal'),
        ('AlliedFolk','SpellBursts.FolkSense','foxFireVeil','Oracle'),
        ('AlliedFolk','SpellBursts.AncestryAt','guardianLantern','Grace'),
        ('AlliedFolk','SpellBursts.AncestryAt','packHowl','Roar'),
        ('AlliedFolk','SpellBursts.AncestryAt','dawnMantle','Raise'),
        ('AlliedFolk','SpellBursts.AncestryAt','bloodHunt','Rend'),
        ('AlliedFolk','SpellBursts.AncestryAt','kiiroFlurry','Flurry'),
        ('AlliedFolk','SpellBursts.AncestryAt','moonVolley','Volley'),
        ('ExpansionDivine','SpellBursts.RestoreAt','xdHealer','Heal'),
        ('ExpansionWizard','SpellBursts.RestoreAt','xwMend','Heal'),
        ('ExpansionWizard','SummonedPawn.BindSpirit','xwSplit','silent'),
        ('SubclassSigns','SubclassSign.Bind=>','xmShot','Shackle Refraction Discord Hammer Bind Sever'),
        ('SubclassSigns','SubclassSign.Palm=>','xmPalm','Gale'),
        ('SubclassSigns','SubclassSign.Mystic=>','xmmystic','Flurry'),
        ('SubclassSigns','SubclassSign.Rime=>','xmwarden/Winter_Walker','Frost'),
        ('SubclassSigns','SubclassSign.Hunger=>','xmwarden/Hollow_Warden','Drag'),
        ('SubclassSigns','SubclassSign.Fangs=>','xoHound','Rend'),
        ('SubclassSigns','SubclassSign.Dread=>','xoDread','Discord'),
        ('ExpansionMartial','SubclassSign.Efreet','xmEfreet','Kindle'),
        ('SpiritPowers','SpellBursts.SpiritGift','spirit/beast spirit/fey','Strike'),
        ('SpiritPowers','SpellBursts.SpiritGift','spirit/earth spirit/steed','Hammer'),
        ('SpiritPowers','SpellBursts.SpiritGift','spirit/construct','Block'),
        ('SpiritPowers','SpellBursts.SpiritGift','spirit/phantom','Slip'),
        ('SpiritPowers','SpellBursts.SpiritGift','spirit/fiend','Rend'),
        ('SpiritPowers','SpellBursts.SpiritGift','spirit/insect','Bind'),
        ('SpiritPowers','SpellBursts.SpiritGift','spirit/simulacrum spirit/aberration','Discord'),
        ('SpiritPowers','SpellBursts.RestoreAt','spirit/celestial','Heal'),
        ('SpiritPowers','DragonBody.Exhale','spirit/dragon','Exhale')
    ]:
        for key in keys.split():
            add(key.replace('_',' '),stem,location(stem,CODE[stem].index(anchor))+' '+anchor,cue)
    missing = (set(MOTIONS.values()) | {k for keys,_ in accents.values() for k in keys.split()}) - set(hooks)
    if missing:
        raise ValueError(f"Check removed motion hooks {sorted(missing)}")
    return hooks


# Start reviews at the handler rather than the labels or damage declarations.
# A specialized branch can override its family's starting point.
FAMILIES = {
    'AnimalSpell': ('AnimalSpells', 'Trace the animal, its new task or body, and the result.'),
    'BoonSpell': ('BoonSpells', 'Separate application, sustained state and expiry. Check a moving recipient.'),
    'Call': ('CallSpells', 'Locate the arrival and distinguish a new ally from an existing one.'),
    'Companion': ('SpellActions', 'Follow the summon into its first task and through dismissal.'),
    'ControlSpell': ('ControlSpells', 'Separate resisted, affected and freed targets. Test an empty legal area.'),
    'Craft': ('CraftSpells', 'Identify every changed tile, object or product and where it appeared.'),
    'Divination': ('Divinations', 'Make the revealed location or information visible and signal completion once.'),
    'FormSpell': ('TransformationSpells', 'Check silhouette, transition and reversion with worn gear.'),
    'Grave': ('GraveMagic', 'Distinguish caster gain from harm, blocked healing or weakness on the victim.'),
    'Ground': ('Conjuration', 'Show landing, movement and footprint. Compare empty ground and occupied tiles.'),
    'Healing': ('DivineSpells', 'Distinguish restoration or ward from a failed cast. Check recipient and expiry.'),
    'MageHand': ('MageHand', 'Follow the selected object to its actual destination.'),
    'Prayer': ('DivineCombat', 'Check the source and recipient, including empty ground where permitted.'),
    'Return': ('DivineReturn', 'Link corpse and outcome, including late failure and a missing body.'),
    'Soul': ('SoulSpells', 'Follow the shell or host through transfer, return and destruction.'),
    'Spell': ('SpellActions', 'Trace launch to contact or confirm protection on the actual recipient.'),
    'Spirit': ('SpiritSummons', 'Check the arrival point, allegiance and dismissal or death.'),
    'StrikeSpell': ('StrikeSpells', 'Read impact and damage family on empty space where legal and on a moving victim.'),
    'Structure': ('Structures', 'Compare visible boundary, occupied tiles and removal under obstructed placement.'),
    'Utility': ('UtilitySpells', 'Find the change in the map or interface, including a failed or interrupted use.'),
    'Way': ('WaySpells', 'Trace origin, landing and any return route or failed journey.'),
    'Zone': ('Zones', 'Verify boundary, first pulse, subsequent pulses and expiry with moving targets.'),
}
SPECIAL = {
    'fireStorm': ('SpellArea', 'Rotating fire front reaches visible cells. Gust opens into a roar.'),
    'strike': ('SpellArea', 'Descending column and expanding rim. Whistle precedes one heavy impact.'),
    'sun': ('SpellArea', 'Charging orb ruptures into rays. Rising tone breaks into a bright ring.'),
    'meteorSwarm': ('MeteorSwarm', 'Match one sound and flash to each actual landing, including blocked sites and reload. Check gaps and overlapping targets.'),
    'shield': ('SpellActions', 'Separate activation, hit absorption and shattering from a spent reaction.'),
    'haste': ('SpellActions', 'Afterimages follow the actual recipient. Stop on expiry or lost focus.'),
    'armor': ('SpellActions', 'Read an armor application on the recipient without implying expendable HP.'),
    'fabricate': ('IndustryMagic', 'Synchronize forge audio with completed work and spawned products.'),
    'stopTime': ('StillTime', 'Test moving camera, paused projectiles, heavy ticks and simultaneous release.'),
    'pwk': ('KillingWord', 'Distinguish execution and nonlethal outcome. Do not telegraph death prematurely.'),
    'pwh': ('PowerWords', 'Check wound recovery and visible cleansing on the selected pawn.'),
    'pws': ('PowerWords', 'Differentiate stun from failed eligibility and subsequent recovery.'),
    'simulacrum': ('SpiritSummons', 'Compare ice copy with original face, clothes and weapon. Check shattering.'),
    'wish': ('HighMagic', 'Compare item, creature and other outcomes. No success sting on cancel.'),
    'daggers': ('Conjuration', 'Show the old field disappearing and blades moving to the new footprint.'),
    'rebuke': ('DivineSpells', 'Trace fire back to the attacker. Check automatic use while another reaction cools down.'),
    'magicalSilence': ('DivineSpells', 'Identify the interrupted caster. Compare manual and automatic use.'),
}
BLASTS = {'thunderwave', 'shatter', 'fireball', 'lightningBolt', 'iceStorm'}


def spells(path):
    for item in table(path):
        key = item["id"]
        if item['issues']:
            raise ValueError(f"{key} has an unresolved dispatch issue")
        stem, goal = SPECIAL.get(key, FAMILIES[item["family"]])
        shape = item['geometry']
        if key in BLASTS:
            stem = 'Evocation'
        if key in {'armor','haste','sacred','guiding','inflict','hold','chill','blight','drain','enfeeble','falseLife'}:
            stem = 'PrayerSigns'
        if key in {'fear','colorSpray','sunbeam','prismSpray','burningHands','coneCold','thunderwave','gustWind','dragonBreath'}:
            stem = 'DirectionalMagic'
            goal = 'Follow the fan or beam from its source to the last reachable cell and listen for one cue.'
        if item['family']=='ControlSpell' and item['release']=='control point/pawn' and shape.startswith('disc'):
            stem = 'ControlRipple'
            goal = 'Compare a ripple over empty ground with a blocked cast and a mixed save result.'
        if item['family']=='StrikeSpell' and item['target form']=='cell/pawn' and shape.startswith('disc') and key not in SPECIAL:
            stem = 'StrikeDiscs'
            goal = 'Compare one impact over bare ground and a crowd. Recheck every pulse and element.'
        if key in {'iceKnife', 'acidSplash', 'lightningArrow'}:
            stem = 'StrikeDiscs'
            goal = 'One path to the center, one impact sound. Compare splash against the occupied cells.'
        elif item['family']=='StrikeSpell' and stem=='StrikeSpells' and key!='dragonBreath':
            stem = 'RaySigns'
            goal = 'Trace discharge from source to target. Check resistance, invisible caster and single sound.'
            if key in {'eldritch','magicMissile'}:
                goal += ' Compare baseline, scaled strand count and shield interception.'
            elif key in {'chainLightning','chromaticOrb'}:
                goal += ' Link only the selected secondaries to the primary.'
        if item['family']=='BoonSpell' and key!='foresight':
            stem='SupportSigns'
            goal='Confirm only actual recipients are marked. Check the link during movement, concealed targets, dismissal and a single group sound.'
        if item['family']=='Divination' or item['family']=='Utility' and key not in {'wish','rebuke','stopTime'}:
            stem='OracleSigns'
            goal='Check the revealed point, report, individual matches and empty search. Watch for leaks into fog or after a resisted scan.'
            if key in {'curseRemoval','dispel','magicalSilence'}:
                goal='Compare severing an effect and resisting an interruption. Do not show a successful cut on a save.'
            if item['family']=='Utility' and item['release']=='ground' and key!='findTraps':
                stem='WorkSigns'
        if item['family']=='Craft' and key not in {'fabricate','secretChest','shadowCreation'} or key in {'wallIce','wallForce','wallStone'}:
            stem='WorkSigns'
        if stem=='WorkSigns':
            goal='Compare changed objects or panels to the visible marks. Verify one sound per group and no extra marks on rejected cells.'
        if key=='secretChest':
            stem='PassageSigns'
        if item['family'] in {'Healing','Return'} and key not in {'bless','holyAura','deathWard','animate','createUndead'} or key in {'pwh','lifePrayer','drain'}:
            stem='RestorationSigns'
            goal+=' Verify the actual recipients, one sound per cast and no success effect on a failed return.'
        if item['family']=='Zone' and key!='prismWall' or key in {'grease','web','tentacles','cloudkill','daggers'}:
            stem='PersistentFields'
            goal='Follow the occupied cells through placement, pulse, drift or relocation, then dismissal or expiry.'
        if item['family'] in {'Companion','Spirit','Call'} or key in {
                'misty','door','teleport','gate','circle','steel','treeStride','viaPlants','recallWord',
                'greatGate','planarShift','refugePlane','simulacrum','animate','createUndead','telekinesis'}:
            stem='PassageSigns'
            goal+=' Verify actual endpoints, group audio and dismissal where applicable.'
        if item['family'] in {'Companion','Spirit','Call'} or key in {'simulacrum','animate','createUndead'}:
            stem='SummonSigns'
            goal+=' Check the arrival, departure and any power on the correct body. A split arrival shares one sound.'
        if key in {'shapechange','animalShapes','poly','truePoly','mistForm','alterSelf'}:
            stem='FormSigns'
            goal+=' Compare the form on entry, voluntary return and vitality loss. Check resisted changes stay quiet.'
        if stem=='ControlSpells':
            stem='MindSigns'
            goal+=' Compare resistance, partial damage and successful control. Check that the primary sound plays once.'
        if stem=='Structures':
            stem='SealSigns'
            goal+=' Compare the placement, activation and collapse at the anchor. Inspect the visible footprint after selecting a ward.'
        if key in {'misty','door','teleport','gate','circle','greatGate','planarShift','refugePlane',
                   'telekinesis','instantSummons','passwall','ropeTrick','secretChest'}:
            stem='RiftSigns'
            goal+=' Confirm actual endpoints, visibility on each map and any crossed barriers.'
        if key=='astralScout':
            stem='OracleSigns'
        if key in {'clone','magicJar'}:
            stem='SoulSigns'
            goal+=' Confirm the direction and result. Test a resisted possession and an unavailable vessel.'
        if shape:
            goal += ' Check edge and cover.' if not shape.startswith('group') else ' Identify all recipients.'
        if key in {'armor','falseLife','shield'}:
            stem='DefenseMotion'
            if key=='falseLife':
                goal='Watch the green ring lose lights as temporary HP falls. Ensure weaker offers leave it intact.'
        if key in {'haste','hold','bless','bane','slow'}:
            stem='ConditionSigns'
            if key!='haste':
                goal='Compare caster and recipient, successful save, active mark and expiry. Bless stays independent of focus.'
        priority = '1' if shape or key in {'shield','rebuke','magicalSilence','falseLife','armor','haste','hold','bless','bane','slow'} else '2'
        registered = item['registered area cues']
        if (f'new("{key}",' in CODE['SpellArea']) != bool(registered):
            raise ValueError(f'Rerun -rrgeometry to update area cues for {key}')
        feedback = {'armor':'Raise Bind', 'shield':'Raise Block Break', 'falseLife':'Raise Block Break',
                    'hold':'Shackle Block Sever','slow':'Drag Block Sever', 'bane':'Curse Block Sever',
                    'bless':'Grace','haste':'Haste Sever','meteorSwarm':'Infall Bombardment MeteorShard'}
        yield dict(id=key, name=item['name'], priority=priority, rank=item['rank'], family=item['family'],
                   variants=item['resource'], target=item['target form'], geometry=shape, duration=item['duration'],
                   inspection=FILES[stem].relative_to(ROOT).as_posix(), registered=registered,
                   candidates=feedback.get(key) or registered or cues(
                       {'MindSigns':'ControlRipple','RiftSigns':'PassageSigns'}.get(stem,stem)), check=goal)


def pairs(stem, pattern):
    return re.finditer(pattern, CODE[stem], flags=re.S)


def array(stem, field):
    data = next(pairs(stem, rf'\b{field}\s*=\s*\{{(.*?)\}};'))
    for match in re.finditer(r'"([^"]+)"', data.group(1)):
        yield match[1], data.start(1) + match.start()


# Product menus and follow-up actions are kept separate from the release of the spell.
def commands():
    direct = r'\bId\s*=\s*"(\w+)"\s*,\s*Name\s*=\s*([^,\n]+)'
    helper = r'(?:yield return |var (?:metabolism|song|tune)\s*=\s*)(\w+)\((?:C\.\w+,\s*)?"(\w+)"\s*,\s*([^,\n]+)'
    custom_names = {
        'haloLight': 'Halo light', 'warBond': 'Weapon Bond / Pact Blade',
        'beastAssist': 'Assist', 'beastAttack': 'Attack', 'beastReturn': 'Heel',
        'oathPower': 'Oath capstone', 'huntersMark': 'Hunter’s Mark',
        'cancelParry':'Cancel Parry', 'cancelPalm':'Cancel Quivering Palm',
        'cancelPrecision':'Cancel Precision Attack', 'cancelSmite':'Cancel Smite',
        'paladinSmite': "Paladin’s Smite", 'gloryAlly': 'Choose ward', 'branches': 'Branches of the Tree',
        'dismissZone':'End active zone', 'endFormFocus':'End current form', 'endField':'End active field',
        'endBoon':'End active boon', 'endControlMagic':'End active control', 'endWeaponSpell':'Release weapon spell',
        'endStrikeMagic':'End active strike'
    }
    for stem, path in FILES.items():
        if 'CombatAction' not in CODE[stem]:
            continue
        if stem == 'Artificer':  # Translated names and dynamically prefixed action IDs are read below.
            continue
        for match in pairs(stem, direct):
            key, name = match.groups()
            if key == 'shield':
                continue
            yield key, custom_names.get(key, name.strip('"')), stem, match.start(), 'command'
        for match in pairs(stem, r'\bName\s*=\s*"([^"]+)"\s*,\s*Id\s*=\s*"(\w+)"'):
            yield match[2], match[1], stem, match.start(), 'command'
        if "Characters" not in path.parts and stem not in ('StyleEffects', 'FollowUpCommands'):
            continue
        for match in pairs(stem, helper):
            method, key, name = match.groups()
            if method not in ('Action Button FieldAction Jump Maneuver NatureCommand Passive Power PsiAction '
                              'Switch Talent Toggle Trigger Guard Make BlowChoice Disarm').split():
                raise ValueError(f"Inspect new command helper {method} in {stem}")
            mode = 'trigger' if method in ('Passive', 'Guard', 'Toggle', 'Trigger', 'Switch', 'BlowChoice') else 'command'
            yield key, custom_names.get(key, name.strip('"')), stem, match.start(), mode

    for stem, start in [('DivineReview','reviewPowers={'), ('ExpansionDivine','foreach(var (id,name,icon) in new[]{')]:
        pos = CODE[stem].index(start)
        for match in re.finditer(r'\("(\w+)","([^"]+)",', CODE[stem][pos:CODE[stem].index('\n    };' if stem=='DivineReview' else '})',pos)]):
            yield match[1], match[2], stem, pos + match.start(), 'command'
    for field, prefix in [('combatFeats','trigger'), ('commandFeats','use')]:
        for name, pos in array('FeatEffects',field):
            yield prefix + name.replace(' ',''), name, 'FeatEffects', pos, 'trigger' if prefix == 'trigger' else 'command'
    names = list(array('MartialActions','TechniqueNames'))
    for (key,pos), (name,_) in zip(array('MartialActions','Techniques'),names,strict=True):
        yield key, name, 'MartialActions', pos, 'command'
    industry = ET.parse(ROOT/'Languages/English/Keyed/Industry.xml')
    for match in pairs('Artificer', r'yield return Action\("(\w+)",'):
        key = match[1]
        yield 'rr'+key, industry.find('RR_'+key).text, 'Artificer', match.start(), 'command'
    for key, stem, anchor in [('Flash', 'Artificer', 'Id="rrFlash"'), ('LastReserve', 'SpellStorage', 'void LastReserve(')]:
        yield 'rr'+key, industry.find('RR_'+key).text, stem, CODE[stem].index(anchor), 'reaction'
    text = ET.parse(ROOT/'Languages/English/Keyed/RimRealmsSheet.xml')
    for match in pairs('AlliedFolk',r'Add\("[^"]+","(\w+)","(\w+)",'):
        yield match[2], text.find('RR_'+match[1]+'Power').text, 'AlliedFolk', match.start(), 'command'
    for stem, entries in GENERATED.items():
        for key, name in entries.items():
            yield key, name, stem, CODE[stem].index('"'+key+'"'), 'command'
    for m in pairs('SpiritPowers',r'"(\w+)"=>\("([^"]+)",'):
        yield 'spirit/'+m[1], m[2], 'SpiritPowers', m.start(), 'trigger'
    gifts = next(pairs('MenagerieForms',r'enum BorrowedGift\s*\{([^}]+)\}'))
    for name in re.findall(r'\w+',gifts[1]):
        if name!='None':
            yield 'menagerie/'+name, name, 'MenagerieForms', gifts.start(), 'trigger' if name=='Displace' else 'command'
    for m in pairs('AlphaForms',r'"AA_\w+"=>"(Gaze|Acid|Spit|Barb)"'):
        yield 'alpha/'+m[1], m[1], 'AlphaForms', m.start(), 'command'
    for key, name, stem, anchor in [
            ('form/flight','Soar','BorrowedPowers','BorrowedFlight('),
            ('form/haze','Euphoric Haze','BorrowedPowers','HazeCommand('),
            ('form/breath','Shape breath','SkywyrmShape','ShapeBreathCommand('),
            ('form/revert','Revert','ClassIntegration','"Revert"'),
            ('form/change','Change shape','ClassIntegration','"Change shape"'),
            ('spirit/flight','Soar','Celestial','WingCommand(')]:
        yield key, name, stem, CODE[stem].index(anchor), 'command'


# Keys obtained through constants, switches, and non-literal constructors.
GENERATED = {
    'HeroActions': dict(rage='Rage',wind='Second Wind',focus='Flurry of Blows',channel='Channel Divinity',
                        light='Healing Light', inspire='Bardic Inspiration',shape='Wild Shape',hands='Lay on Hands',
                        cunning='Cunning Action',scales='Draconic Resilience',tireless='Tireless'),
    'HeroTechniques': dict(patientDefense='Patient Defense',windStep='Step of the Wind',tacticalShift='Tactical Shift'),
    'GiantPowers': dict(rrGiantGift='Giant ancestry by lineage',rrGiantSize='Large Form',
                        rrSkyFlight='Heavenly Wings / Draconic Flight',rrRevelation='Celestial Revelation',
                        rrAngelicTouch='Healing Hands',rrBreathWeapon='Breath Weapon'),
    'JoePowers': dict(joeScent='Keen Smell',joeAgility='Feline Agility',joeShift='Shifting'),
    'FolkPowers': dict(adrenalineRush='Adrenaline Rush',stonecunning='Stonecunning'),
    'CasterFinish': dict(tomeFirst='Book of Shadows · first',tomeSecond='Book of Shadows · second'),
    'RogueFinish': dict(useMagicDevice='Use Magic Device'),
    'MartialReview': dict(cunningFirst='Cunning Strike',cunningSecond='Second trick',mercyHand='Hand of Healing',
                          wholeness='Wholeness of Body'),
    'ForceBulwark': dict(psiBulwark='Bulwark of Force'),
    'Patrons': dict(hurlHell='Hurl Through Hell',awakenMind='Awakened Mind'),
}

# Source-level review paths, including reactions without a tray command.
REACTIONS = set("""
    styleIntercept styleProtect spellThief soulOfVengeance beguilingTwist uncannyDodge parry deflect
    majestic beguilingDefense bendLuck peerlessSkill xwDefense xwCharm wardingFlare gloryGuard indomitable
    cutting psiField triggerWarCaster triggerDefensiveDuelist triggerPolearmMaster triggerSentinel opportunity
    counterSong restoreBalance cosmicOmen tides strokeOfLuck triggerBoonofFate rrGiantGift
""".split())
TRIGGERS = set("""
    relentless truesightWatch stunningStrike gloryGuard over adeptPush empowerHits restoreMind useMagicDevice
    lastStand lifeDrinker mercyHarm quiveringPalm paladinSmite xmShot
""".split())
PREFER = {
    'sneakAttack': 'HeroTechniques', 'assassinate': 'HeroTechniques', 'frenzy': 'HeroTechniques',
    'styleIntercept': 'StyleEffects', 'styleProtect': 'StyleEffects', 'opportunity': 'CombatHooks',
    'searing': 'CombatHooks', 'undying': 'CombatHooks', 'triggerWarCaster': 'CombatHooks',
    'triggerPolearmMaster': 'CombatHooks', 'triggerSentinel': 'CombatHooks', 'beguilingTwist': 'CombatConditions',
}
GOALS = {
    'surge': 'Run, fire and stop. Check the speed trail starts on activation and vanishes on expiry.',
    'uncannyDodge': 'Show a near miss without moving the pawn. Half damage still lands. Compare below threshold.',
    'deflect': 'Show incoming direction and any return strike. Do not show a return after a simple block.',
    'parry': 'Check the contact point on a real hit and an unused guard expiring. One metallic impact.',
    'shadowDodge': 'Separate the surviving half-hit from immunity. Test a second hit inside the cooldown.',
    'sneakAttack': 'Show the extra strike at contact. Compare ranged and melee, then a denied opening.',
    'frenzy': 'Distinguish entering Rage from a bonus hit while raging. No cue on ordinary follow-ups.',
    'opportunity': 'Read who swings as the foe leaves reach. No swing on failed pathing or a rejected attack.',
    'wardingFlare': 'Distinguish who protected whom. Compare successful ward, spent reaction and rejected threat.',
    'soulOfVengeance': 'Link the reactive counter to its provocation. Hold fire if the target is out of reach.',
    'radiantStrikes': 'Show the extra radiant rider once without drowning out the weapon during repeated attacks.',
    'oathPower': 'Test every oath. Identify the actual change to pawn, nearby foes or allies.',
    'rrGiantGift': 'Test each lineage, including active movement, on-hit riders and incoming damage responses.',
}


def abilities():
    hooks = motion_hooks()
    extra = [('spellThief','Spell Thief','MartialMagic','StolenBy('),
             ('soulOfVengeance','Soul of Vengeance','Vengeance','TickVengeance('),
             ('wildAspect3','Wild Heart spirit at level 3','BarbarianInstincts','"wildAspect"'),
             ('wildAspect14','Wild Heart spirit at level 14','BarbarianInstincts','"wildAspect"')]
    triggers = ((key, name, stem, CODE[stem].index(anchor), 'trigger') for key,name,stem,anchor in extra)
    for key, name, source, pos, kind in [*commands(), *triggers]:
        # Two mutually exclusive Ranger powers share a saved toggle.
        if key=='xmwarden':
            key += '/' + {'Rime Strike':'Winter Walker','Hollow Hunger':'Hollow Warden'}[name]
        if key in REACTIONS:
            kind = 'reaction'
        elif key in TRIGGERS:
            kind = 'trigger'
        stem = PREFER.get(key, source)
        stem, evidence, cue = hooks.get(key, (stem,'',''))
        if key in {'surge','windStep','tacticalShift','cunning','evade'}:
            evidence += ' + Source/Presentation/MotionTrail.cs DrawMotionTrail'
        default = {'command': 'Compare activation with a denied attempt and verify the result or expiry.',
                   'reaction': 'Compare eligible hit or roll and one on cooldown. Link the protected pawn and source.',
                   'trigger': 'Compare eligible and ineligible events. Check feedback on the outcome, separate from the toggle.'}
        yield dict(id=key, name=name, priority='1' if key in GOALS or kind=='reaction' or evidence else '2',
                   case=kind, declaration=location(source,pos), inspection=FILES[stem].relative_to(ROOT).as_posix(),
                   motion=evidence, candidates=cue or cues(stem), check=GOALS.get(key,default[kind]))


def write(name, entries, verify):
    path = DESIGN / f'AV{name}.tsv'
    old = {r['id']:r for r in table(path)} if path.exists() else {}
    output = io.StringIO()
    rows = sorted(entries,key=lambda r:r['id'])
    fields = ('verdict','clip','reviewer','issues')
    header = [f for f in rows[0] if f!='check'] + [*fields,'check']
    writer = csv.DictWriter(output,fieldnames=header,delimiter='\t',lineterminator='\n')
    writer.writeheader()
    seen = set()
    for row in rows:
        key = row['id']
        if key in seen or not key or not row['name']:
            raise ValueError(f"Inspect duplicate or incomplete {name} entry {key} in {row['inspection']}")
        seen.add(key)
        previous = old.pop(key, {})
        for f in fields:
            row[f] = previous.get(f,'unreviewed' if f=='verdict' else '')
        if row['verdict'] not in ('unreviewed','needs work','approved in game'):
            raise ValueError(f'Unknown verdict on {key}')
        if row['verdict']=='approved in game' and not (row['clip'].strip() and row['reviewer'].strip()):
            raise ValueError(f'{key} needs a clip and reviewer')
        if row['verdict']=='needs work' and not row['issues'].strip():
            raise ValueError(f'{key} needs an issue description')
        writer.writerow(row)
    if old:
        raise ValueError(f'Review removed IDs in {name} before deleting rows: {sorted(old)}')
    if verify:
        if output.getvalue() != path.read_text(encoding='utf-8-sig'):
            raise ValueError(f'{path.name} is stale')
    else:
        path.write_text(output.getvalue(), encoding='utf-8', newline='')
    print(f'{name}: {len(rows)} items, {sum(r["priority"]=="1" for r in rows)} priority, '
          f'{sum(r["verdict"]=="approved in game" for r in rows)} approved in game')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("inventory",type=Path,help="spell-inventory.tsv from -rrgeometry")
    parser.add_argument("--check",action="store_true",help="Fail on stale rows without modifying files")
    args = parser.parse_args()
    check_sounds()
    write('Abilities',abilities(),args.check)
    write('Spells',spells(args.inventory),args.check)
