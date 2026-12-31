using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using RimWorld;

namespace RimDND;

public sealed partial class OriginComp
{
    // Store exceptions by stable spell ID. Reordering the book cannot shift preparation.
    HashSet<string> toLearn,unprepared;
    internal const int ArcanePages=5;
    internal static readonly (string id,string name,int rank,int icon,string school,string detail)[] Pages=new (string,string,int,int,string,string)[]{
        ("bolt","Fire Bolt",0,FeatureArt.Bolt,"Evocation","You hurl a mote of flame at a creature. The bolt can ignite the ground or strike a creature in its path."),
        ("armor","Mage Armor",1,FeatureArt.Armor,"Abjuration","Choose yourself or a willing allied humanoid. Shimmering plates of force guard the beneficiary's torso, neck, shoulders, arms and legs as well as a suit of steel plate. For each hit, the stronger of worn armor and the spell protects the struck part. Shields work normally."),
        ("shield","Shield",1,FeatureArt.Slot,"Abjuration","A barrier springs up before you. If you raise it in response to a blow, it protects you from that blow as well."),
        ("ray","Scorching Ray",2,FeatureArt.Ray,"Evocation","You loose three rays of fire at a creature. The flames can spread to nearby allies and buildings."),
        ("haste","Haste",3,FeatureArt.Haste,"Transmutation","Choose yourself or a willing ally, including a downed one. The beneficiary moves and works twice as fast. Melee recovery is halved. Aim and ranged recovery take up to 50% less time depending on weapon type. Gain 5 melee dodge rating and 10 percentage points of ranged evasion."),
        ("spare", "Spare the Dying", 0, 100, "Necromancy", "You staunch the bleeding of a creature you can see. Each bleeding wound receives care, but the wounds still need time to heal."),
        ("sacred", "Sacred Flame", 0, 101, "Evocation", "A shaft of searing light descends upon one foe. The light leaves no flame behind."),
        ("word", "Healing Word", 1, 102, "Abjuration", "A word of comfort closes the wounds of a creature you can see."),
        ("cure", "Cure Wounds", 1, 103, "Abjuration", "You lay a hand on a wounded creature and knit its flesh together."),
        ("bless", "Bless", 1, 104, "Enchantment", "You bless up to three allies within 5 cells of your chosen ally. Each gains +3 to melee and shooting accuracy. Repeated blessings do not stack."),
        ("restore", "Lesser Restoration", 2, 105, "Abjuration", "Your touch ends one common disease, infection, poisoning or ailment affecting sight or hearing."),
        ("massWord", "Mass Healing Word", 3, 106, "Abjuration", "Your voice carries healing magic to one creature and up to five allies within 6 cells of it. The most grievously wounded receive aid first."),
        ("deathWard", "Death Ward", 4, 107, "Abjuration", "Your touch guards a creature against death. The ward fades when it prevents a fatal combat wound or the killing word."),
        ("massCure", "Mass Cure Wounds", 5, 108, "Abjuration", "Healing light pours over a creature and up to five allies within 6 cells of it. The most grievously wounded receive aid first."),
        ("heal", "Heal", 6, 109, "Abjuration", "A surge of life closes a creature’s wounds and cures blood loss, common diseases, poisons and ailments of sight or hearing."),
        ("regenerate", "Regenerate", 7, 110, "Transmutation", "Your touch can restore one missing natural limb or digit. Wounds continue to close at 1 point per second. Installed prosthetics remain in place."),
        ("holyAura", "Holy Aura", 8, 111, "Abjuration", "You surround allies within 9 cells of your chosen ally with holy light. Each takes half damage from external attacks, even after leaving the area."),
        ("massHeal", "Mass Heal", 9, 112, "Abjuration", "A wave of healing washes over one creature and all allies within 16 cells of it. It also cures blood loss, common diseases, poisoning and ailments of sight or hearing."),
        ("revivify", "Revivify", 3, 113, "Necromancy", "You return a fallen ally to life within 60 seconds of death. The body must be fresh and its vital organs intact."),
        ("raise", "Raise Dead", 5, 114, "Necromancy", "You restore life to an ally who died within the last 10 colony days. The body must be fresh and its vital organs intact."),
        ("resurrect", "Resurrection", 7, 115, "Necromancy", "You restore life to an ally who died within the last 60 colony days. Even a decaying body can be restored. Missing natural parts regrow around existing implants."),
        ("trueReturn", "True Resurrection", 9, 116, "Necromancy", "You call an ally back to life, however long ago they died. Even a skeleton suffices. Missing natural parts regrow without disturbing implants."),
        ("guiding", "Guiding Bolt", 1, 117, "Evocation", "A bolt of light deals 50 radiant damage and marks your foe. The next direct hit against the marked creature deals 50% more damage and ends the mark."),
        ("inflict", "Inflict Wounds", 1, 118, "Necromancy", "A touch of grave magic deals 78 necrotic damage to a foe, bypassing armor."),
        ("silence", "Silence", 2, 119, "Illusion", "Maintain a fixed sphere for 12 seconds with concentration. Within 4 cells of the impact point, everyone including allies and the caster is immune to thunder damage and cannot start or finish verbal spells. Leave the sphere to escape its effect."),
        ("spirits", "Spirit Guardians", 3, 120, "Conjuration", "Guardian spirits circle you. Each second, they deal 10 radiant damage to every enemy within 4 cells of you."),
        ("strike", "Flame Strike", 5, 121, "Evocation", "Choose a creature or a point on the ground. A pillar of flame deals 59 combined fire and radiant damage to the chosen creature and enemies within 4 cells."),
        ("blade", "Blade Barrier", 6, 122, "Evocation", "Blades follow you, dealing 18 cutting damage each second to enemies within 3 cells. Use Place blades to anchor them within 18 cells, where they also cut allies. Recall them at will."),
        ("sun", "Sunburst", 8, 123, "Evocation", "Choose a creature or a point on the ground. The chosen creature and enemies within 8 cells take 70 radiant damage and are stunned for 3 seconds."),
        ("lifePrayer", "Prayer of Healing", 2, 124, "Abjuration", "You offer a prayer for a wounded creature and up to five wounded allies within 6 cells of it."),
        ("flare", "Scorching Light", 2, 125, "Evocation", "Choose a creature or a point on the ground. A flash of sunlight deals 51 radiant damage to the chosen creature and enemies within 3 cells."),
        ("mirror", "Mirror Image", 2, 126, "Illusion", "Three illusory doubles appear beside you. Each intercepts one direct hit before it vanishes."),
        ("weapon", "Spiritual Weapon", 2, 127, "Evocation", "You call forth a spectral weapon. Each second it strikes the nearest enemy within 8 cells of you for 16 force damage."),
        ("guidance", "Guidance", 0, 128, "Divination", "You touch an ally and guide their hands. Their global work speed increases by 25% for the duration."),
        ("food", "Create Food and Water", 3, 129, "Conjuration", "You conjure three simple meals nearby. They spoil as ordinary food does."),
        ("repose", "Gentle Repose", 2, 130, "Necromancy", "You ward a body against decay and reanimation, ending any existing binding. Time spent under the ward does not count toward a resurrection deadline. An expired deadline cannot be renewed."),
        ("greater", "Greater Restoration", 5, 131, "Abjuration", "Your touch removes one lasting affliction, such as a scar, cataracts or a bad back. You can also cure hypothermia or heatstroke. The creature’s age is unchanged."),
        ("antidote", "Protection from Poison", 2, 132, "Abjuration", "Your touch purges food poisoning and toxic buildup. The creature suffers half the usual exposure to toxins for the duration."),
        ("chill","Chill Touch",0,133,"Necromancy","Your touch deals 8 necrotic damage and prevents magical wound healing. The creature can still receive medical care and heal naturally."),
        ("falseLife","False Life",1,134,"Necromancy","You draw on a semblance of life and gain 16 temporary HP. Only the higher pool remains. Existing wounds are unchanged."),
        ("enfeeble","Ray of Enfeeblement",2,135,"Necromancy","A sickly ray saps a foe’s strength. Its direct physical melee attacks deal half damage."),
        ("animate","Animate Dead",3,136,"Necromancy","You bind a spirit to a humanlike corpse or skeleton. The spirit performs simple chores and can be drafted and equipped. The body remains available for revival. The spirit drops its gear when the binding ends."),
        ("drain","Vampiric Touch",3,137,"Necromancy","You draw life from a living creature, dealing 48 necrotic damage. Your wounds heal by half the damage dealt."),
        ("blight","Blight",4,138,"Necromancy","Withering magic deals 79 necrotic damage to a living creature. The magic passes through armor."),
        ("unseen","Unseen Servant",1,139,"Conjuration","You call a tireless servant to fight fires, perform basic tasks, haul goods and clean. It cannot fight or equip gear. You can have one such servant at a time."),
        ("familiar","Find Familiar",1,140,"Conjuration","A spirit takes the form of a cat and follows you. While it stays within 5 cells, you gain +10% Sight. You can have one familiar at a time."),
        ("grease","Grease",1,141,"Conjuration","You coat the ground in slippery grease. Creatures crossing the slick stagger and move at half speed. Casting the spell again clears the previous slick."),
        ("misty","Misty Step",2,142,"Conjuration","Silvery mist envelops you, and you reappear in an empty space you can see."),
        ("web","Web",2,143,"Conjuration","You weave a mass of sticky strands. Creatures caught in the webs move at one tenth of their usual speed, including you and your allies."),
        ("daggers","Cloud of Daggers",2,144,"Conjuration","You summon a whirlwind of blades at a point you can see. Each creature in the area takes 32 cutting damage when the blades appear and every second thereafter."),
        ("door","Dimension Door",4,145,"Conjuration","You open a passage to an empty space you have explored, even beyond a wall. You may bring one adjacent ally, including a downed ally. Both of you need room to arrive."),
        ("tentacles","Black Tentacles",4,146,"Conjuration","Writhing tentacles erupt from the ground. Creatures in the area move at one fifth of their usual speed and take 22 blunt damage when the tentacles appear and every second thereafter."),
        ("cloudkill","Cloudkill",5,147,"Conjuration","You conjure a bank of poisonous vapor. Creatures of flesh in the cloud gain 12% toxic buildup each second, reduced by toxic resistance. The cloud drifts one cell away from you every 2 seconds until obstructed."),
        ("fog","Fog Cloud",1,148,"Conjuration","You fill the air with thick fog. The smoke obscures shots through it and blocks automated turrets’ sight. The smoke disperses naturally."),
        ("fey","Summon Fey",3,149,"Conjuration","A briar fox springs from the undergrowth. It sows and harvests crops, cuts marked plants and hauls supplies. You can call one fox at a time."),
        ("steel","Steel Wind Strike",5,150,"Conjuration","You vanish in a flurry of steel. You strike up to five visible enemies within 12 cells of you for 53 force damage each, then reappear in an empty space beside one of them."),
        ("hold","Hold Person",2,151,"Enchantment","You bind a humanlike foe in place. While held, the creature cannot move, attack or cast spells. A successful Wisdom save frees it."),
        ("hand","Mage Hand",0,152,"Conjuration","A spectral hand brings you a loose item you can see. It carries up to 5 kg from a stack and leaves the rest in place. You cannot take corpses, forbidden goods, burning items or supplies reserved for a job. You can also release an immovable rod remotely."),
        ("earth","Summon Elemental",4,153,"Conjuration","A mantle of basalt rises around a living core. The elemental mines designated rock and hauls supplies. You can call one elemental at a time."),
        ("gate","Arcane Gate",6,154,"Conjuration","You link the ground at your feet to a visible point more than 3 cells away. Right-click a portal to walk through it with your load. Use Traverse Gate to move a downed ally."),
        ("teleport","Teleport",7,155,"Conjuration","Choose a point on this map or take a party across the world. Up to eight companions can travel with you. On a world journey, you may bring as much cargo as the party can carry."),
        ("circle","Teleportation Circle",5,156,"Conjuration","In a clear 3×3 area, you inscribe a circle linked to a permanent settlement on this layer. Load travelers and supplies, then send them together. You may stay behind."),
        ("alterSelf","Alter Self",2,157,"Transmutation","You reshape your flesh into a human guise. Your new shape allows speech and gestures."),
        ("mistForm","Gaseous Form",3,158,"Transmutation","You turn yourself or an ally you touch into drifting mist. The mist has 20 vitality, resists physical damage and avoids traps. It cannot attack or cast spells. Walls still block its path."),
        ("poly","Polymorph",4,159,"Transmutation","Choose a beast and transform yourself, an ally or a foe into that beast. The beast’s six ability scores replace the creature’s own, and it cannot cast spells. A hostile creature can resist the change."),
        ("shapechange","Shapechange",9,160,"Transmutation","You assume a form of your choice. You keep your training, Intelligence, Wisdom and Charisma. You can change shape every 6 seconds without regaining vitality or extending the spell. A human guise allows spellcasting."),
        ("truePoly","True Polymorph",9,161,"Transmutation","You reshape yourself, an ally or a foe into a creature of your choice. The new shape supplies all six ability scores, including Intelligence, Wisdom and Charisma. In human form the subject keeps its training and can cast spells. A hostile creature can resist the change."),
        ("pwk","Power Word Kill",9,162,"Enchantment","You utter a word of death. If your foe has 100 internal vitality or less in its current form, a spectral scythe holds it still for 0.9 seconds, then kills it even if transformed. Otherwise it deals 56 necrotic damage. Death Ward can foil the killing word. Hostile use requires the All ranks setting."),
        ("pwh","Power Word Heal",9,163,"Enchantment","Your word closes all naturally healing wounds and ends blood loss and Power Word Stun. Scars, missing limbs and implants remain unchanged."),
        ("pws","Power Word Stun",8,164,"Enchantment","A foe with 150 vitality or less is stunned for up to 24 seconds. A hardier foe is stunned for 6 seconds. A Constitution save ends the effect early."),
        ("beast","Summon Beast",2,165,"Conjuration","A wolf pads out of the wilds to join your pack. It carries supplies and tears into foes with its fangs and claws. It cannot wear gear."),
        ("construct","Summon Construct",4,166,"Conjuration","You bind a sentinel of enchanted brass. It shields nearby allies with its hammer arms and carries supplies when undrafted."),
        ("celestial","Summon Celestial",5,167,"Conjuration","A winged celestial lion answers your call. It mends up to 10 points of injury on a nearby ally every 12 seconds. Draft it to fight with fang and claw or fly up to 15 cells. A badly wounded wing grounds it."),
        ("fiend","Summon Fiend",6,168,"Conjuration","A hellhound steps through a veil of embers. Its tail draws fire from the home area and kindles its claws in battle. It carries supplies in its jaws."),
        ("aberration","Summon Aberration",4,169,"Conjuration","You draw a strange intelligence into a mortal vessel. It unravels mysteries at a research bench (Intellectual 16) and has a keen eye for distant targets (Shooting 12)."),
        ("thunderwave","Thunderwave",1,170,"Evocation","A wave of thunder sweeps out from you in a 4-cell cone. Each creature in its path takes 45 thunder damage and is pushed up to 2 cells away."),
        ("shatter","Shatter",2,171,"Evocation","A piercing note erupts at a point you choose. Creatures in the area take 51 thunder damage. Structures take 44 blunt damage, even if they occupy several cells."),
        ("fireball","Fireball",3,172,"Evocation","A spark blossoms into a roaring ball of flame. Each creature in the area takes 68 fire damage. The ground can catch fire, and the flames can spread."),
        ("lightningBolt","Lightning Bolt",3,173,"Evocation","A stroke of lightning leaps from your hand to the chosen point. Each creature along the line takes 76 lightning damage."),
        ("iceStorm","Ice Storm",4,174,"Evocation","A sudden hailstorm pelts the area with shards of ice. Each creature there takes 58 cold damage and staggers for 3 seconds.")
    }.Concat(ControlPages).Concat(BoonPages).Concat(StrikePages).Concat(SoulPages).Concat(AnimalPages).Concat(CallPages).Concat(CraftPages).Concat(DivinationPages).Concat(WayPages).Concat(StructurePages).Concat(ZonePages).Concat(UtilityPages).Concat(AdditionalRites).ToArray();
    internal int DivineRank=>Math.Min(9,((build?.Rank(PathClass.Cleric)??0)+1)/2);
    internal bool HasBook=>LineageBook || Active && build!=null && (build.HasFeatBook || Array.Exists(SpellSources,mask=>mask!=0));
    internal static bool GraveSpell(string id)=>id is "animate" or "chill" or "falseLife" or "enfeeble" or "drain" or "blight";
    bool PowerWordAllowed=>Caster.Faction==Faction.OfPlayer || HostileAdventurer && EnemySpellAllowed("pwk");
    internal bool InBook(int i)=>Initiated(Pages[i].id) || LineageSource(Pages[i].id,out _)!=null || build!=null && (Pages[i].id!="pwk" || PowerWordAllowed) && build.Classes.Any(c=>(c!=PathClass.Warlock || build.ArcanumAllows(Pages[i].rank,Pages[i].id)) && BookRequirement(c,build.Subclass(c),i)>0);
    internal int NewPages { get{if(toLearn==null)return 0; _=Preparation;return toLearn.Count(id=>!PactPage(id));} }
    internal string BookLabel=>NewPages==0?"Spellbook":$"Spellbook +{NewPages}";
    internal bool AvailablePage(int i)=>(uint)i<Pages.Length && (Initiated(Pages[i].id) || LineageSpell(Pages[i].id) || Active && SpellSources[i]!=0) &&
        (!HostileAdventurer || EnemySpellAllowed(Pages[i].id)) && (Pages[i].id!="pwk" || PowerWordAllowed);
    internal bool Learned(int i)=>AvailablePage(i) && (Pages[i].rank==0?Prepared(Pages[i].id):AlwaysReady(i) || toLearn?.Contains(Pages[i].id)!=true);
    internal bool Prepared(string id)
    {
        if(id.Length==4 && id.StartsWith("ray",StringComparison.Ordinal) && char.IsDigit(id[3]))id="ray";
        int index=SpellLists.Index(id);
        if(index<0)return true; // Dismissal, recovery and other non-spell commands.
        if(HostileAdventurer && !EnemySpellAllowed(Pages[index].id))return false;
        if(Preparation.Free.Contains(index))return true;
        return Initiated(id) || LineageSpell(id) || PactPage(id) || toLearn?.Contains(id)!=true && unprepared?.Contains(id)!=true;
    }
    void ExposeBook(){
        Scribe_Collections.Look(ref toLearn,"rdNewSpells",LookMode.Value);
        Scribe_Collections.Look(ref unprepared,"rdStoredSpells",LookMode.Value);
        if(Scribe.mode!=LoadSaveMode.LoadingVars)return;
        int learn=0,stored=0;
        Scribe_Values.Look(ref learn,"rdLearn");
        Scribe_Values.Look(ref stored,"rdUnprepared");
        string[] legacy={"bolt","armor","shield","ray","haste"};
        for(int i=0;i<legacy.Length;i++){
            if((learn&(1<<i))!=0)(toLearn??=new()).Add(legacy[i]);
            if((stored&(1<<i))!=0)(unprepared??=new()).Add(legacy[i]);
        }
    }
    void UnlockPages(int[] previous){
        var current=SpellSources;
        for(int i=0;i<Pages.Length;i++)
            if(Pages[i].rank!=1 && previous[i]==0 && current[i]!=0 && !LineageSpell(Pages[i].id)){
                if(Pages[i].rank>0 && current[i]==1<<(int)PathClass.Wizard)(toLearn??=new()).Add(Pages[i].id);
                else (unprepared??=new()).Add(Pages[i].id);
            }
        ResetPreparation();
    }
    internal string PreparationLock=>Caster.Drafted?"Undraft to change prepared spells":CastingSpell?"Finish casting first":null;
    internal bool ChangePage(int i)
    {
        if(!CanAdvance || (uint)i>=Pages.Length || !AvailablePage(i) || PreparationLock!=null)return false;
        string id=Pages[i].id;
        if(AlwaysReady(i))return false;
        if(Prepared(id))(unprepared??=new()).Add(id);
        else{
            if(!PlanFor(i).Fit(i))return false;
            toLearn?.Remove(id);
            unprepared?.Remove(id);
        }
        ResetPreparation();
        return true;
    }
    internal void OpenBook(){
        if(!HasBook || !CanCommandHero)return;
        if(Active)CharacterSheet.Open(Caster,SheetPage.Book);
        else Find.WindowStack.Add(new InnateBook(this));
    }
}

internal sealed partial class Spellbook
{
    readonly OriginComp owner;
    SheetStyle Style=>owner.PawnStyle;
    static Color Gold=>SheetStyle.Accent(new Color(1f,.82f,.51f));
    static readonly Color Light=new(.94f,.94f,.89f),Green=new(.52f,.91f,.71f);
    const TextAnchor Mid=TextAnchor.MiddleCenter;
    internal int selected;
    Vector2 scroll,listScroll;
    readonly int[] all;
    int[] indices;
    static readonly string[] Labels={"School","Rank","Class","Action"};
    readonly string[] filters=new string[Labels.Length];
    readonly string[][][] tags=new string[OriginComp.Pages.Length][][];
    static IEnumerable<string> Actions(string id,int rank){
        if(!OriginComp.Ritual(id,rank))yield return id is "shield" or "rebuke" or "magicalSilence"?"Reaction":"Regular";
        if(OriginComp.OptionalRitual(id) || OriginComp.Ritual(id,rank))yield return "Ritual";
    }
    bool Matches(int i,int skip=-1){
        for(int f=0;f<filters.Length;f++)
            if(f!=skip && filters[f]!=null && !tags[i][f].Contains(filters[f]))return false;
        return true;
    }
    void Filter(int f,string value){
        filters[f]=value;
        indices=all.Where(i=>Matches(i)).ToArray();
        if(!indices.Contains(selected))selected=indices[0];
        FocusSelection();
    }
    void FocusSelection(){
        scroll=Vector2.zero;
        listScroll=new Vector2(0,Math.Max(0,Array.IndexOf(indices,selected)-2)*62);
    }
    internal void ShowSchool(string school,string id){
        Array.Clear(filters,0,filters.Length);
        Filter(0,all.Any(i=>OriginComp.Pages[i].school==school)?school:null);
        selected=indices.Where(i=>OriginComp.Pages[i].id==id).DefaultIfEmpty(indices[0]).First();
        FocusSelection();
    }
    void Dropdown(Rect r,int f){
        bool active=filters[f]!=null;
        if(active || Mouse.IsOver(r))ClassWindow.OverviewWash(r,Style.Selected);
        ClassWindow.OverviewRule(r.x,r.yMax-2,r.width);
        TextLine(new(r.x+5,r.y,r.width-25,r.height),f==0 && active?DisplayText.School(filters[f]):filters[f]??Labels[f],active?Gold:Light);
        TextLine(new(r.xMax-21,r.y,20,r.height),"▼",Style.Muted,Mid);
        TooltipHandler.TipRegion(r,DisplayText.Get(Labels[f]+" · "+(active && f==0?DisplayText.School(filters[f]):filters[f]??"All")));
        if(!Widgets.ButtonInvisible(r))return;
        var menu=new List<FloatMenuOption>{new(DisplayText.Get("All"),()=>Filter(f,null))};
        var choices=all.Where(i=>Matches(i,f)).SelectMany(i=>tags[i][f]).Distinct();
        if(f!=1)choices=choices.OrderBy(s=>s);
        foreach(var value in choices)menu.Add(new FloatMenuOption(f==0?DisplayText.School(value):DisplayText.Get(value),()=>Filter(f,value)));
        Find.WindowStack.Add(ChoiceMenu.Create(menu,Labels[f]));
    }
    internal Spellbook(OriginComp c){
        owner=c;
        all=indices=Enumerable.Range(0,OriginComp.Pages.Length).Where(c.InBook)
            .OrderBy(i=>OriginComp.Pages[i].rank).ThenBy(i=>OriginComp.Pages[i].name).ToArray();
        foreach(int i in all){
            var page=OriginComp.Pages[i];
            tags[i]=new[]{new[]{page.school},new[]{page.rank==0?"Cantrip":"Rank "+page.rank},
                owner.SpellClasses(i).ToArray(),Actions(page.id,page.rank).ToArray()};
        }
        selected=-1;
        for(int i=0;i<OriginComp.Pages.Length;i++)if(c.AvailablePage(i)&&!c.Learned(i)){selected=i;break;}
        if(c.Cantrips.Used<c.Cantrips.Total){
            int pick=Array.FindIndex(all,i=>OriginComp.Pages[i].rank==0 && c.AvailablePage(i) && !c.Learned(i) && c.CanPrepare(i));
            if(pick>=0)selected=all[pick];
        }
        if(selected<0)selected=indices[0];
        FocusSelection();
    }
    static void TextLine(Rect r,string s,Color color,TextAnchor align=TextAnchor.MiddleLeft,bool large=false){
        Text.Font=large?GameFont.Medium:GameFont.Small;Text.Anchor=align;GUI.color=color;
        var shown=DisplayText.Get(s).Truncate(r.width);
        Widgets.Label(r,shown);
        if(shown!=DisplayText.Get(s))TooltipHandler.TipRegion(r,DisplayText.Get(s));
        Text.Font=GameFont.Small;Text.Anchor=TextAnchor.UpperLeft;GUI.color=Color.white;
    }
    bool Link(Rect r,string text,bool active=false){
        bool hot=Mouse.IsOver(r);
        if(active||hot)ClassWindow.OverviewWash(r,Style.Selected);
        ClassWindow.OverviewRule(r.x,r.yMax-2,r.width);
        TextLine(r,text,active||hot?Gold:Light,Mid);
        return Widgets.ButtonInvisible(r);
    }
    void Manage(){
        var shown=indices.Where(i=>OriginComp.Pages[i].rank>0 && owner.Learned(i) && !owner.AlwaysReady(i)).ToArray();
        var stored=shown.Where(i=>!owner.Prepared(OriginComp.Pages[i].id)).ToArray();
        var ready=shown.Except(stored).ToArray();
        var fresh=indices.Where(i=>OriginComp.Pages[i].rank>0 && owner.AvailablePage(i) && !owner.Learned(i)).ToArray();
        var menu=new List<FloatMenuOption>();
        void Add(string label,int[] group,bool prepare){
            if(group.Length==0)return;
            menu.Add(new FloatMenuOption(DisplayText.Get($"{label} ({group.Length})"),()=>{
                foreach(int i in group)
                    if(owner.Learned(i) && owner.Prepared(OriginComp.Pages[i].id)!=prepare)owner.ChangePage(i);
            }));
        }
        Add("Fill remaining preparations",owner.Preparation.Fillable(stored),true);
        Add("Store shown spells",ready,false);
        if(owner.Wizard>=5 && fresh.Length>0)
            menu.Add(new FloatMenuOption(DisplayText.Get($"Learn shown spells ({fresh.Length})"),()=>{
                foreach(int i in fresh)owner.LearnOnly(i);
            }));
        if(menu.Count==0)menu.Add(new FloatMenuOption(DisplayText.Get("No room to prepare another spell. Select a spell to swap."),null));
        Find.WindowStack.Add(ChoiceMenu.Create(menu,"Manage"));
    }
    void ReplacePage(int add){
        var menu=new List<FloatMenuOption>();
        var plan=owner.PlanFor(add);
        foreach(int i in all){
            var p=OriginComp.Pages[i];
            if((p.rank==0)!=(OriginComp.Pages[add].rank==0) || !owner.AvailablePage(i) || owner.AlwaysReady(i) || !owner.Prepared(p.id) || !plan.Fit(add,remove:i))continue;
            menu.Add(new FloatMenuOption(DisplayText.Get(p.name),()=>owner.SwapPrepared(add,i)){
                tooltip=new TipSignal(DisplayText.Get(p.detail))
            });
        }
        if(menu.Count>0)Find.WindowStack.Add(ChoiceMenu.Create(menu,OriginComp.Pages[add].rank==0?"RR_TrickSwap".Translate().ToString():null));
    }
    internal void Draw(Rect area)
    {
        Widgets.BeginGroup(area);
        try{
            float w=area.width,foot=area.height,left=Math.Min(304,w*.36f);
            float x=left+26,rw=w-x;
            var plan=owner.Preparation;
            bool filtered=filters.Any(f=>f!=null);
            bool manage=owner.PreparationLock==null && indices.Any(i=>OriginComp.Pages[i].rank>0 && (owner.Learned(i) && !owner.AlwaysReady(i) || owner.Wizard>=5 && owner.AvailablePage(i) && !owner.Learned(i)));
            float right=left;
            if(manage){
                var button=new Rect(right-82,0,78,27);
                TooltipHandler.TipRegion(button,DisplayText.Get("Prepare or store the spells shown by these filters."));
                if(Link(button,"Manage"))Manage();
                right-=84;
            }
            var counts=new Rect(2,0,right-(filtered?68:4),29);
            TextLine(counts,DisplayText.Get("Prepared")+"  "+plan.Counter,Style.Muted);
            TooltipHandler.TipRegion(counts,plan.Breakdown()+"\n\n"+"RR_SpellPlanTip".Translate());
            if(filtered){
                if(Link(new(right-66,0,62,27),"Clear")){
                    Array.Clear(filters,0,filters.Length);
                    Filter(0,null);
                }
            }
            var tricks=owner.Cantrips;
            float offset=tricks.Total>0?30:0;
            if(offset>0){
                var bar=new Rect(2,30,left-6,28);
                TooltipHandler.TipRegion(bar,tricks.Breakdown()+"\n\n"+"RR_TrickTip".Translate());
                if(Link(bar,"RR_TrickCount".Translate(tricks.Used,tricks.Total),filters[1]=="Cantrip" || tricks.Used<tricks.Total)){
                    bool reset=filters[1]=="Cantrip";
                    Array.Clear(filters,0,filters.Length);
                    Filter(1,reset?null:"Cantrip");
                }
            }
            const float row=62;
            float top=94+offset;
            for(int f=0;f<filters.Length;f++)
                Dropdown(new Rect((f%2)*left/2,30+offset+(f/2)*30,left/2-4,28),f);
            Widgets.BeginScrollView(new Rect(0,top,left,foot-top-1),ref listScroll,new Rect(0,0,left-19,indices.Length*row));
            left-=19;
            try{for(int n=Math.Max(0,(int)(listScroll.y/row)-1);n<indices.Length && n*row<listScroll.y+foot;n++){
                int i=indices[n];
                var entry=OriginComp.Pages[i];
                bool known=owner.Learned(i),open=owner.AvailablePage(i),on=owner.Prepared(entry.id);
                var r=new Rect(0,n*row,left,row-3);
                if(i==selected||Mouse.IsOver(r))ClassWindow.OverviewWash(r,i==selected?Style.Selected:Style.Row);
                float size=Math.Min(49,r.height-7);
                FeatureArt.Draw(entry.icon,r.x+6,r.center.y-size/2,size,open?1f:.48f);
                TextLine(new(r.x+63,r.center.y-24,left-70,24),entry.name,i==selected?Gold:Light);
                string status=!open?"Locked":!known?entry.rank==0?"RR_TrickAvailable".Translate().ToString():"New":owner.LineageSpell(entry.id)?"Innate":owner.AlwaysReady(i)?"Always ready":entry.rank==0?"RR_TrickKnown".Translate().ToString():on?"Prepared":"Stored";
                TextLine(new(r.x+63,r.center.y,left-70,24),(entry.rank==0?"Cantrip":"Rank "+entry.rank)+"   ·   "+status,!open?Style.Muted:!known?Gold:on?Green:Style.Muted);
                if(Widgets.ButtonInvisible(r)){selected=i;scroll=Vector2.zero;}
            }
            }finally{Widgets.EndScrollView();}
            var page=OriginComp.Pages[selected];
            bool unlocked=owner.AvailablePage(selected);
            DrawEntry(x,rw,foot,unlocked);
            bool swap=unlocked && !owner.CanPrepare(selected);
            string label=page.rank==0?(swap?"RR_TrickSwap":owner.Prepared(page.id)?"RR_TrickDrop":"RR_TrickLearn").Translate().ToString():swap?"Replace a spell…":!owner.Learned(selected)?"Learn & prepare":owner.Prepared(page.id)?"Unprepare":"Prepare";
            var control=new Rect(x+rw*.15f,foot-48,rw*.7f,37);
            if(unlocked && OriginComp.CanSustain(page.id)){
                control=new Rect(x,foot-48,rw*.46f,37);
                var toggle=new Rect(x+rw*.48f,foot-48,rw*.52f,37);
                TooltipHandler.TipRegion(toggle,DisplayText.Get(owner.BondHint(page.id)));
                if(Link(toggle,owner.Sustain(page.id)?"Long-term · Hold slot":"Timed · 24 hours",owner.Sustain(page.id)))
                    owner.BondMenu(page.id);
            }
            if(owner.LineageSpell(page.id))TextLine(control,owner.LineageStatus(page.id,page.rank),Gold,Mid);
            else if(unlocked && owner.AlwaysReady(selected))TextLine(control,"Always ready · no preparation cost",Gold,Mid);
            else if(unlocked && owner.PreparationLock==null){
                if(Link(control,label,true)){
                    if(swap)ReplacePage(selected);
                    else owner.ChangePage(selected);
                }
            }else TextLine(control,unlocked?owner.PreparationLock:"Requires a higher level",Style.Muted,Mid);
        }finally{Widgets.EndGroup();}
    }
}
