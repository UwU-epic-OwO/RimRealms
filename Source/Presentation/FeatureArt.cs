using UnityEngine;
using Verse;

namespace RimDND;

[StaticConstructorOnStartup]
internal static class FeatureArt
{
    internal const int Style=0, Surge=1, Champion=2, Bolt=3, Armor=4, Recovery=5, Evocation=6,
        Ray=7, Training=8, ASI=9, Attack=10, Slot=11, Fireball=12, Haste=13, Book=14, Level=15,
        Feat=32, Boon=33;
    internal static int FeatIcon(string name)=>name switch {
        ClassCatalog.Improvement=>ASI, "Alert"=>40,"Athlete"=>41,"Crafter"=>42,"Dungeon Delver"=>43,
        "Durable"=>44,"Great Weapon Master"=>45,"Healer"=>46,"Keen Mind"=>47,"Lucky"=>48,
        "Observant"=>49,"Resilient"=>50,"Sharpshooter"=>51,"Skilled"=>52,"Speedy"=>53,
        "Tough"=>54,"War Caster"=>55,
        "Boon of Fortitude"=>57,"Boon of Speed"=>58,"Boon of Recovery"=>59,
        "Magic Initiate"=>200,
        "Musician"=>201,
        "Savage Attacker"=>202,
        "Tavern Brawler"=>203,
        "Actor"=>204,
        "Charger"=>205,
        "Chef"=>206,
        "Crossbow Expert"=>207,
        "Crusher"=>208,
        "Defensive Duelist"=>209,
        "Dual Wielder"=>210,
        "Elemental Adept"=>211,
        "Fey Touched"=>212,
        "Fighting Initiate"=>213,
        "Grappler"=>214,
        "Heavily Armored"=>215,
        "Heavy Armor Master"=>216,
        "Inspiring Leader"=>217,
        "Lightly Armored"=>218,
        "Mage Slayer"=>219,
        "Martial Weapon Training"=>220,
        "Medium Armor Master"=>221,
        "Moderately Armored"=>222,
        "Mounted Combatant"=>223,
        "Piercer"=>224,
        "Poisoner"=>225,
        "Polearm Master"=>226,
        "Ritual Caster"=>227,
        "Sentinel"=>228,
        "Shadow Touched"=>229,
        "Shield Master"=>230,
        "Skill Expert"=>231,
        "Skulker"=>232,
        "Slasher"=>233,
        "Spell Sniper"=>234,
        "Telekinetic"=>235,
        "Telepathic"=>236,
        "Weapon Master"=>237,
        "Boon of Dimensional Travel"=>238,
        "Boon of Energy Resistance"=>239,
        "Boon of Irresistible Offense"=>240,
        "Boon of Skill"=>241,
        "Boon of Spell Recall"=>242,
        "Boon of Truesight"=>243,
        "Boon of Fate"=>60,"Boon of Combat Prowess"=>61,"Boon of the Night Spirit"=>62,_=>name.StartsWith("Boon of ")?Boon:Feat
    };
    internal static readonly Texture2D Atlas=DivineArt.FeatureAtlas();
    internal static Rect UV(int i)=>new((i%4)*.25f,(3-i/4)*.25f,.25f,.25f);
    internal static Texture2D Texture(int id,out Rect uv)
    {
        if(id>=0 && id<16){uv=UV(id);return Atlas;}
        uv=new Rect(0,0,1,1);
        if(id>=300 && id<710)return DivineArt.Icon(id-225);
        if(id>=100 && id<175)return DivineArt.Icon(id-100);
        return DivineArt.Emblem(id);
    }
    internal static void Draw(int id,float x,float y,float size,float brightness=1)=>
        IconFinish.Draw(Texture(id,out var uv),uv,x,y,size,brightness);
}

internal sealed partial class DivineArt
{
    // Distinct from the spell's own icon, which belongs to the adjacent
    // action that keeps concentration (move daggers, traverse a gate, etc.).
    static Texture2D brokenFocus,cancelCast;
    internal static Texture2D StopIcon(bool casting){
        ref var cached=ref (casting?ref cancelCast:ref brokenFocus);
        if(cached)return cached;
        var art=new DivineArt();
        art.Background(Ruby);
        if(casting)art.Tome();
        else{
            art.Ring(32,32,25,2,Rose);
            art.Shape(Mint,32,8,50,32,32,56,14,32);
            art.Shape(Teal,32,15,45,32,32,49,19,32);
            art.Shape(Ink,32,19,42,32,32,45,22,32);
            art.Star(14,14,5);
            art.Star(50,50,5);
        }
        art.Shape(Ink,5,53,53,5,60,12,12,60);
        art.Shape(Ruby,6,54,54,6,59,11,11,59);
        art.Shape(Rose,6,54,54,6,57,9,9,57);
        return cached=Texture(art.Bevel(),N);
    }
}
