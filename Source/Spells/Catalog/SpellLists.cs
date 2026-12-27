using System;
using System.Collections.Generic;
using System.Linq;
using C=RimDND.PathClass;

namespace RimDND;

// Stable spell IDs, independent of atlas positions and localized labels.
// Where a signature spell is absent, the subclass uses an existing thematic analogue.
internal static class SpellLists
{
    static HashSet<string> List(string ids)=>new(ids.Split(' '));
    static readonly Dictionary<C,HashSet<string>> common=new(){
        [C.Wizard]=List("thunderwave shatter fireball lightningBolt iceStorm construct aberration fiend bolt armor shield ray haste hold repose mirror chill falseLife enfeeble animate drain blight unseen familiar grease misty web daggers door tentacles cloudkill fog fey steel hand earth gate teleport circle sun poly truePoly shapechange pwk mistForm alterSelf pws"),
        [C.Cleric]=List("celestial spare sacred word cure bless restore massWord deathWard massCure heal regenerate holyAura massHeal revivify raise resurrect trueReturn guiding inflict silence spirits strike blade sun guidance food repose greater antidote hold pwh"),
        [C.Druid]=List("thunderwave iceStorm beast guidance spare word cure restore massCure heal regenerate revivify trueReturn sun greater antidote blight fog fey hold earth poly shapechange"),
        [C.Bard]=List("thunderwave shatter hand word cure restore massWord massCure regenerate raise resurrect silence mirror greater unseen daggers door hold teleport circle poly truePoly pwk pws pwh"),
        [C.Sorcerer]=List("thunderwave shatter fireball lightningBolt iceStorm bolt armor shield ray haste chill falseLife blight misty web daggers door cloudkill fog hold hand gate teleport circle mirror sun poly mistForm alterSelf pwk pws"),
        [C.Paladin]=List("celestial cure bless restore deathWard revivify raise food repose antidote"),
        [C.Artificer]=List("mending acidSplash bolt guidance light hand prestidigitation frostRay shockGrasp spare alarm cure detectMagic faerieFire falseLife featherFall grease identify jump longstrider aid arcaneLock enhance heatMetal invisibility restore magicWeapon antidote seeInvisible web dispel flight glyph haste energyWard revivify waterBreathing arcaneEye fabricate freedom stoneShape stoneskin shadowCreation greater telekinesis wallStone"),
        [C.Ranger]=List("beast cure restore revivify silence greater antidote fog fey steel earth"),
        [C.Warlock]=List("aberration fiend chill hand falseLife unseen enfeeble misty daggers hold mirror drain fey blight door circle gate teleport sun trueReturn truePoly mistForm pwk pws")
    };
    static readonly Dictionary<(C,string),HashSet<string>> bonus=new(){
        [(C.Artificer,"Alchemist")]=List("word acidArrow massWord vitriolicSphere massCure"),
        [(C.Artificer,"Armorer")]=List("shield mirror lightningBolt fireShield wallForce"),
        [(C.Artificer,"Artillerist")]=List("thunderwave shatter fireball wallFire coneCold"),
        [(C.Artificer,"Battle Smith")]=List("heroism wardBond vitalityAura deathWard steel"),
        [(C.Wizard,"Necromancer")]=List("animate"),
        [(C.Wizard,"Transmuter")]=List("alterSelf poly"),
        [(C.Bard,"College of the Moon")]=List("guiding misty fog"),
        [(C.Bard,"College of Spirits")]=List("guidance spare spirits"),
        [(C.Cleric,"Knowledge")]=List("identify arcaneEye contactPlane"),
        [(C.Cleric,"Grave")]=List("falseLife enfeeble drain blight"),
        [(C.Cleric,"Arcana")]=List("hand shield mirror haste door steel"),
        [(C.Paladin,"Oath of the Noble Genies")]=List("thunderwave misty fireball iceStorm"),
        [(C.Ranger,"Winter Walker")]=List("armor hold iceStorm"),
        [(C.Ranger,"Hollow Warden")]=List("falseLife web blight"),
        [(C.Sorcerer,"Spellfire")]=List("guiding cure strike"),
        [(C.Sorcerer,"Shadow")]=List("beast drain tentacles"),
        [(C.Warlock,"Undead")]=List("inflict deathWard animate"),
        [(C.Warlock,"Vestige")]=List("guiding bless restore spirits"),
        [(C.Cleric,"Life")]=List("lifePrayer"),
        [(C.Cleric,"Light")]=List("flare fireball"),
        [(C.Cleric,"Trickery")]=List("mirror"),
        [(C.Cleric,"War")]=List("weapon"),
        [(C.Druid,"Land")]=List("ray web haste cloudkill"),
        [(C.Druid,"Moon")]=List("sacred misty"),
        [(C.Druid,"Sea")]=List("ray misty"),
        [(C.Druid,"Stars")]=List("guiding"),
        [(C.Ranger,"Fey Wanderer")]=List("misty fey door"),
        [(C.Ranger,"Gloom Stalker")]=List("mirror haste"),
        [(C.Paladin,"Oath of Devotion")]=List("shield lifePrayer"),
        [(C.Paladin,"Oath of Glory")]=List("guiding weapon haste"),
        [(C.Paladin,"Oath of the Ancients")]=List("fog misty fey"),
        [(C.Paladin,"Oath of Vengeance")]=List("inflict hold misty haste door"),
        [(C.Sorcerer,"Aberrant")]=List("unseen tentacles"),
        [(C.Sorcerer,"Clockwork")]=List("antidote restore greater"),
        [(C.Sorcerer,"Draconic")]=List("guiding earth"),
        [(C.Warlock,"Archfey")]=List("fog web haste"),
        [(C.Warlock,"Celestial")]=List("sacred guiding cure restore revivify strike greater"),
        [(C.Warlock,"Fiend")]=List("ray inflict strike fireball"),
        [(C.Warlock,"Great Old One")]=List("grease tentacles")
    };

    static SpellLists(){
        foreach(var p in OriginComp.Pages){
            string classes=OriginComp.ExtraClasses(p.id);
            if(classes==null)continue;
            foreach(string name in classes.Split(' ',StringSplitOptions.RemoveEmptyEntries))
                common[Enum.Parse<C>(name)].Add(p.id);
        }
    }
    internal static int Required(C c,string sub,int i)
    {
        var page=OriginComp.Pages[i];
        string id=page.id;
        int rank=Math.Max(1,page.rank);
        if(c==C.Fighter && sub=="Psi Warrior" && id=="hand")return 18;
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
            if(bonus.TryGetValue((c,sub),out var college) && college.Contains(id))return Math.Max(3,level);
            if(sub=="Lore" && id is "shield" or "spirits")return 6;
            if(common[C.Wizard].Contains(id)||common[C.Cleric].Contains(id)||common[C.Druid].Contains(id))
                return Math.Max(10,level);
        }
        return bonus.TryGetValue((c,sub),out var extra) && extra.Contains(id)?Math.Max(3,level):0;
    }

    internal static bool Always(C c,string sub,int level,string id){
        if(c==C.Artificer && id=="mending")return true;
        if(c==C.Wizard && level<6)return false;
        if(level>=3 && bonus.TryGetValue((c,sub),out var gifts) && gifts.Contains(id))return true;
        if(c==C.Bard && sub=="Lore" && level>=6 && id is "shield" or "spirits")return true;
        return false;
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
        int level=SpellLists.Required(c,sub,i);
        if(c==C.Warlock && PactPage(Pages[i].id))return Pages[i].id==tomeSecond && Pages[i].id!=tomeFirst?9:1;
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
                if(SpellLists.Required(c,build.Subclass(c),i)>0)mask|=1<<(int)c;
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
