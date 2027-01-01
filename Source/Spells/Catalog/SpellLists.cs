using System;
using System.Collections.Generic;
using System.Linq;
using C=RimDND.PathClass;

namespace RimDND;

// Stable spell IDs, independent of atlas positions and localized labels.
// Ordinary access and automatic preparation can start at different levels.
internal static class SpellLists
{
    static HashSet<string> List(string ids)=>new(ids.Split(' '));
    static readonly Dictionary<C,HashSet<string>> common=new(){
        [C.Wizard]=List("thunderwave shatter fireball lightningBolt iceStorm construct aberration fiend bolt armor shield ray haste hold repose mirror chill falseLife enfeeble animate drain blight unseen familiar grease misty web daggers door tentacles cloudkill fog fey steel hand earth gate teleport circle sun poly truePoly shapechange pwk mistForm alterSelf pws"),
        [C.Cleric]=List("lifePrayer flare celestial spare sacred word cure bless restore massWord deathWard massCure heal regenerate holyAura massHeal revivify raise resurrect trueReturn guiding inflict silence spirits strike blade sun guidance food repose greater antidote hold pwh"),
        [C.Druid]=List("thunderwave iceStorm beast guidance spare word cure restore massCure heal regenerate revivify trueReturn sun greater antidote blight fog fey hold earth poly shapechange"),
        [C.Bard]=List("thunderwave shatter hand word cure restore massWord massCure regenerate raise resurrect silence mirror greater unseen daggers door hold teleport circle poly truePoly pwk pws pwh"),
        [C.Sorcerer]=List("thunderwave shatter fireball lightningBolt iceStorm bolt armor shield ray haste chill falseLife blight misty web daggers door cloudkill fog hold hand gate teleport circle mirror sun poly mistForm alterSelf pwk pws"),
        [C.Paladin]=List("celestial cure bless restore deathWard revivify raise food repose antidote"),
        [C.Artificer]=List("mending acidSplash bolt guidance light hand prestidigitation frostRay shockGrasp spare alarm cure detectMagic faerieFire falseLife featherFall grease identify jump longstrider aid arcaneLock enhance heatMetal invisibility restore magicWeapon antidote seeInvisible web dispel flight glyph haste energyWard revivify waterBreathing arcaneEye fabricate freedom stoneShape stoneskin shadowCreation greater telekinesis wallStone"),
        [C.Ranger]=List("beast cure restore revivify silence greater antidote fog fey steel earth"),
        [C.Warlock]=List("aberration fiend chill hand falseLife unseen enfeeble misty daggers hold mirror drain fey blight door circle gate teleport sun trueReturn truePoly mistForm pwk pws")
    };
    static Dictionary<string,int> Grants(params (int level,string ids)[] rows){
        var grants=new Dictionary<string,int>();
        foreach(var row in rows)foreach(string id in row.ids.Split(' '))grants.Add(id,row.level);
        return grants;
    }
    static readonly Dictionary<(C,string),Dictionary<string,int>> bonus=new(){
        [(C.Cleric,"Life")]=Grants((3,"aid bless cure restore"), (5,"massWord revivify"), (7,"lifeAura deathWard"), (9,"greater massCure")),
        [(C.Cleric,"Light")]=Grants((3,"burningHands faerieFire ray seeInvisible"), (5,"daylight fireball"), (7,"arcaneEye wallFire"), (9,"strike scrying")),
        [(C.Cleric,"Trickery")]=Grants((3,"charmPerson disguiseSelf invisibility passTrace"), (5,"hypnoticPattern nondetection"), (7,"confusion door"), (9,"dominatePerson modifyMemory")),
        [(C.Cleric,"War")]=Grants((3,"guiding magicWeapon faithShield weapon"), (5,"crusader spirits"), (7,"fireShield freedom"), (9,"holdMonster steel")),
        [(C.Cleric,"Knowledge")]=Grants((3,"command languages detectMagic detectThoughts identify mindSpike"), (5,"dispel nondetection tongues"), (7,"arcaneEye banishment confusion"), (9,"legendLore scrying synapticStatic")),
        [(C.Cleric,"Grave")]=Grants((3,"detectEvil falseLife repose enfeeble spare"), (5,"revivify drain"), (7,"blight deathWard"), (9,"dispelEvil raise")),
        [(C.Cleric,"Arcana")]=Grants((3,"detectMagic magicMissile magicWeapon magicAura"), (5,"magicalSilence dispel"), (7,"arcaneEye secretChest"), (9,"arcaneHand circle")),
        [(C.Paladin,"Oath of Devotion")]=Grants((3,"protectEvil faithShield"), (5,"aid truthZone"), (9,"beacon dispel"), (13,"freedom guardianFaith"), (17,"commune strike")),
        [(C.Paladin,"Oath of Glory")]=Grants((3,"guiding heroism"), (5,"enhance magicWeapon"), (9,"haste energyWard"), (13,"compulsion freedom"), (17,"legendLore")),
        [(C.Paladin,"Oath of the Ancients")]=Grants((3,"ensnaringStrike animals"), (5,"misty moonbeam"), (9,"growth energyWard"), (13,"iceStorm stoneskin"), (17,"communeNature treeStride")),
        [(C.Paladin,"Oath of Vengeance")]=Grants((3,"bane"), (5,"hold misty"), (9,"haste energyWard"), (13,"banishment door"), (17,"holdMonster scrying")),
        [(C.Paladin,"Oath of the Noble Genies")]=Grants((3,"chromaticOrb elementalism"), (5,"mirror phantasmalForce"), (9,"flight mistForm"), (13,"conjureMinor earth"), (17,"contactPlane")),
        [(C.Druid,"Moon")]=Grants((3,"cure moonbeam starryWisp"), (5,"conjureAnimals"), (9,"massCure")),
        [(C.Druid,"Sea")]=Grants((3,"fog gustWind frostRay shatter thunderwave"), (5,"lightningBolt waterBreathing"), (7,"controlWater iceStorm"), (9,"conjureElemental holdMonster")),
        [(C.Druid,"Stars")]=Grants((3,"guidance guiding")),
        [(C.Ranger,"Winter Walker")]=Grants((3,"iceKnife"), (5,"hold"), (9,"curseRemoval"), (13,"iceStorm"), (17,"coneCold")),
        [(C.Ranger,"Hollow Warden")]=Grants((5,"alterSelf"), (9,"phantomSteed"), (13,"dominateBeast"), (17,"steel")),
        [(C.Ranger,"Fey Wanderer")]=Grants((3,"charmPerson"), (5,"misty"), (9,"fey"), (13,"door"), (17,"mislead")),
        [(C.Ranger,"Gloom Stalker")]=Grants((3,"disguiseSelf"), (5,"ropeTrick"), (9,"fear"), (13,"greaterInvis"), (17,"seeming")),
        [(C.Sorcerer,"Aberrant")]=Grants((3,"calm detectThoughts whispers mindSliver"), (5,"sending"), (7,"tentacles aberration"), (9,"telepathicBond telekinesis")),
        [(C.Sorcerer,"Clockwork")]=Grants((3,"aid alarm restore protectEvil"), (5,"dispel energyWard"), (7,"freedom construct"), (9,"greater wallForce")),
        [(C.Sorcerer,"Draconic")]=Grants((3,"alterSelf chromaticOrb command dragonBreath"), (5,"fear flight"), (7,"arcaneEye charmMonster"), (9,"legendLore summonDragon")),
        [(C.Sorcerer,"Spellfire")]=Grants((3,"cure guiding restore ray"), (5,"vitalityAura dispel"), (7,"fireShield wallFire"), (9,"greater strike")),
        [(C.Sorcerer,"Shadow")]=Grants((3,"bane darkness inflict passTrace"), (5,"nondetection"), (7,"greaterInvis phantasmalKiller"), (9,"contagion shadowCreation")),
        [(C.Warlock,"Archfey")]=Grants((3,"calm faerieFire misty phantasmalForce sleep"), (5,"blinkWard growth"), (7,"dominateBeast greaterInvis"), (9,"dominatePerson seeming")),
        [(C.Warlock,"Fiend")]=Grants((3,"burningHands command ray suggestion"), (5,"fireball stinkCloud"), (7,"fireShield wallFire"), (9,"geas insectPlague")),
        [(C.Warlock,"Great Old One")]=Grants((3,"detectThoughts whispers phantasmalForce laughter"), (5,"clairvoyance"), (7,"confusion aberration"), (9,"modifyMemory telekinesis")),
        [(C.Warlock,"Celestial")]=Grants((3,"aid cure guiding restore light sacred"), (5,"daylight revivify"), (7,"guardianFaith wallFire"), (9,"greater celestial")),
        [(C.Warlock,"Undead")]=Grants((3,"bane blindness phantasmalForce sicknessRay"), (5,"speakDead"), (7,"greaterInvis phantasmalKiller"), (9,"antilife cloudkill")),
        [(C.Artificer,"Alchemist")]=Grants((3,"word sicknessRay"), (5,"flamingSphere acidArrow"), (9,"mistForm massWord"), (13,"deathWard vitriolicSphere"), (17,"cloudkill raise")),
        [(C.Artificer,"Armorer")]=Grants((3,"magicMissile thunderwave"), (5,"mirror shatter"), (9,"hypnoticPattern lightningBolt"), (13,"fireShield greaterInvis"), (17,"passwall wallForce")),
        [(C.Artificer,"Artillerist")]=Grants((3,"shield thunderwave"), (5,"ray shatter"), (9,"fireball windWall"), (13,"iceStorm wallFire"), (17,"coneCold wallForce")),
        [(C.Artificer,"Battle Smith")]=Grants((3,"heroism shield"), (5,"shiningSmite wardBond"), (9,"vitalityAura"), (13,"purity fireShield"), (17,"massCure")),
        [(C.Wizard,"Necromancer")]=Grants((6,"animate")),
        [(C.Wizard,"Transmuter")]=Grants((3,"alterSelf"), (10,"poly")),
        [(C.Bard,"College of Spirits")]=Grants((3,"guidance"), (6,"spirits")),
        [(C.Bard,"College of the Moon")]=Grants((6,"moonbeam")),
        [(C.Druid,"Arid")]=Grants((3,"blur burningHands bolt"),(5,"fireball"),(7,"blight"),(9,"wallStone")),
        [(C.Druid,"Polar")]=Grants((3,"fog hold frostRay"),(5,"sleetStorm"),(7,"iceStorm"),(9,"coneCold")),
        [(C.Druid,"Temperate")]=Grants((3,"misty shockGrasp sleep"),(5,"lightningBolt"),(7,"freedom"),(9,"treeStride")),
        [(C.Druid,"Tropical")]=Grants((3,"acidSplash sicknessRay web"),(5,"stinkCloud"),(7,"poly"),(9,"insectPlague"))
    };

    internal static int GiftLevel(C c,string sub,string id,Progression build=null){
        int chosen=build?.ChoiceLevel(c,id)??0;
        if(chosen>0)return chosen;
        if(c==C.Artificer && id=="mending")return 1;
        if(c==C.Paladin && id=="findSteed")return 5;
        if(c==C.Fighter && sub=="Psi Warrior" && id=="hand")return 18;
        if(c==C.Rogue && sub=="Arcane Trickster" && id=="hand")return 3;
        if(c==C.Druid && sub=="Land")sub=build?.Grant(Progression.LandKey);
        if(c==C.Warlock && sub=="Vestige"){c=C.Cleric;sub=build?.Grant(Progression.VestigeKey);}
        return bonus.TryGetValue((c,sub),out var line) && line.TryGetValue(id,out int level)?level:0;
    }
    internal static IEnumerable<KeyValuePair<string,int>> Gifts(C c,string sub)=>
        bonus.TryGetValue((c,sub),out var line)?line:Enumerable.Empty<KeyValuePair<string,int>>();

    static SpellLists(){
        foreach(var p in OriginComp.Pages){
            string classes=OriginComp.ExtraClasses(p.id);
            if(classes==null)continue;
            foreach(string name in classes.Split(' ',StringSplitOptions.RemoveEmptyEntries))
                common[Enum.Parse<C>(name)].Add(p.id);
        }
    }
    internal static int Required(C c,string sub,int i,Progression build=null){
        int ordinary=Ordinary(c,sub,i);
        int gift=GiftLevel(c,sub,OriginComp.Pages[i].id,build);
        return ordinary==0?gift:gift==0?ordinary:Math.Min(ordinary,gift);
    }
    static int Ordinary(C c,string sub,int i)
    {
        var page=OriginComp.Pages[i];
        string id=page.id;
        int rank=Math.Max(1,page.rank);
        if(c is C.Fighter or C.Rogue){
            if(sub!=(c==C.Fighter?"Eldritch Knight":"Arcane Trickster") || !common[C.Wizard].Contains(id))return 0;
            return rank switch{1=>3,2=>7,3=>13,4=>19,_=>0};
        }
        if(!common.TryGetValue(c,out var spells))return 0;
        bool half=c is C.Paladin or C.Ranger or C.Artificer;
        if(half && rank>5)return 0;
        int level=1+(rank-1)*(half?4:2);
        if(spells.Contains(id))return level;
        if(c==C.Bard){
            if(common[C.Wizard].Contains(id)||common[C.Cleric].Contains(id)||common[C.Druid].Contains(id))
                return Math.Max(10,level);
        }
        return 0;
    }

    internal static bool Always(C c,string sub,int level,string id,Progression build=null){
        int need=GiftLevel(c,sub,id,build);
        return need>0 && need<=level;
    }
    internal static string Label(C c,string sub)=>c is C.Fighter or C.Rogue?sub:c.ToString();
    internal static Ability Stat(C c)=>c switch{
        C.Fighter or C.Rogue or C.Wizard or C.Artificer=>Ability.INT,
        C.Druid or C.Cleric or C.Ranger=>Ability.WIS,
        _=>Ability.CHA
    };
    static readonly Dictionary<string,int> index=OriginComp.Pages.Select((p,i)=>(p.id,i)).ToDictionary(p=>p.id,p=>p.i);
    internal static int Index(string id)=>index.TryGetValue(id,out int i)?i:-1;
}

public sealed partial class OriginComp
{
    // Store every eligible source for shared spells. Recompute on advancement or save replacement.
    Progression spellBuild;
    int spellLevel=-1;
    int[] sources;
    int BookRequirement(C c,string sub,int i){
        int level=SpellLists.Required(c,sub,i,build);
        if(c==C.Warlock && PactPage(Pages[i].id))return Pages[i].id==tomeSecond && Pages[i].id!=TomePrimary?(level==0?9:Math.Min(level,9)):1;
        return level==0 && c==C.Cleric && sub=="Arcana" && build.DomainGift(Pages[i].rank,Pages[i].id)?17:level;
    }
    int[] SpellSources{
        get{
            if(spellBuild==build && spellLevel==(build?.Level??0))return sources;
            spellBuild=build;
            spellLevel=build?.Level??0;
            sources=new int[Pages.Length];
            if(build!=null)foreach(var c in build.Classes){
                int level=build.Rank(c);
                string sub=build.Subclass(c);
                for(int i=0;i<Pages.Length;i++){
                    int need=BookRequirement(c,sub,i);
                    if(need>0 && level>=need && (c!=C.Warlock || build.ArcanumAllows(Pages[i].rank,Pages[i].id)))sources[i]|=1<<(int)c;
                }
            }
            return sources;
        }
    }

    internal bool WarlockSpell(string id){
        int i=SpellLists.Index(id.StartsWith("ray",StringComparison.Ordinal)?"ray":id);
        return i>=0 && (SpellSources[i] & (1<<(int)C.Warlock))!=0;
    }
    int SpellCastingMod(string id){
        int i=SpellLists.Index(id);
        int mask=i<0?0:SpellSources[i];
        // Locked spellbook entries preview the modifier of a future eligible source.
        bool innate=LineageSpell(id);
        int initiated=build?.InitiateIndex(id)??-1;
        string touched=build?.TouchSource(id);
        bool ritual=RitualFeat(id);
        if(initiated<0 && touched==null && !ritual && !innate && mask==0 && i>=0 && build!=null)
            foreach(var c in build.Classes)
                if(SpellLists.Required(c,build.Subclass(c),i,build)>0)mask|=1<<(int)c;
        if(mask==0 && !innate && initiated<0 && touched==null && !ritual)return 0;
        int best=innate?HeritageCastingMod:int.MinValue;
        if(touched!=null)best=Math.Max(best,SaveMod(build.FeatAbility(touched)));
        if(ritual)best=Math.Max(best,SaveMod(build.FeatAbility("Ritual Caster")));
        for(int n=initiated;n>=0;n=build.InitiateIndex(id,n+1))best=Math.Max(best,SaveMod(build.InitiateStat(n)));
        for(int bit=0;mask!=0;bit++,mask>>=1)
            if((mask&1)!=0)best=Math.Max(best,SaveMod(SpellLists.Stat((C)bit)));
        return best;
    }

    internal IEnumerable<string> SpellClasses(int i,bool requirements=false){
        if(Initiated(Pages[i].id)){
            if(build.InitiateIndex(Pages[i].id)>=0)yield return "Magic Initiate";
            if(build.TouchSource(Pages[i].id) is string feat)yield return feat;
            if(RitualFeat(Pages[i].id))yield return "Ritual Caster";
        }
        if(LineageSource(Pages[i].id,out int level) is string source)
            yield return source+(requirements?" ancestry · character level "+level:"");
        foreach(var c in Build.Classes){
            string sub=Build.Subclass(c);
            int n=BookRequirement(c,sub,i);
            if(n>0)yield return SpellLists.Label(c,sub)+(requirements?" level "+n:"");
        }
    }
}
