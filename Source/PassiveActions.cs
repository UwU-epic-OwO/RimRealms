using System;
using System.Collections.Generic;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    bool valorFollow=true,glamourFollow=true,eldritchRider=true,shareCure=true;
    bool reckless, sneakAttack=true, assassinate=true, frenzy=true, radiantStrikes=true;
    bool RecklessActive=>(reckless || Raging && HostileAdventurer) && Build.Rank(C.Barbarian)>=2;

    void ExposePassives(){
        ExposeInstincts();
        ExposePsionics();
        Scribe_Values.Look(ref valorFollow,"rrValorFollow",true);
        Scribe_Values.Look(ref glamourFollow,"rrGlamourFollow",true);
        Scribe_Values.Look(ref eldritchRider,"rrEldritchRider",true);
        Scribe_Values.Look(ref shareCure,"rrShareCure",true);
        Scribe_Values.Look(ref reckless,"rrReckless");
        Scribe_Values.Look(ref sneakAttack,"rrSneakAttack",true);
        Scribe_Values.Look(ref assassinate,"rrAssassinate",true);
        Scribe_Values.Look(ref frenzy,"rrFrenzy",true);
        Scribe_Values.Look(ref radiantStrikes,"rrRadiantStrikes",true);
    }

    IEnumerable<CombatAction> PassiveActions(){
        CombatAction Toggle(string id,string name,string description,bool enabled,Action flip)=>new(){
            Id=id,Name=name,Description=description,Icon=id switch{"reckless"=>45,"frenzy"=>FeatureArt.Fireball,"sneakAttack"=>49,"assassinate"=>51,"glamourFollow"=>60,"eldritchRider"=>55,"shareCure"=>46,_=>FeatureArt.Evocation},Kind=TrayKind.Martial,
            Toggle=true,CanAuto=false,Count=enabled?"On":"Off",Use=()=>{flip();Invalidate();}
        };
        foreach(var a in InstinctActions())yield return a;
        if(PathIs(C.Ranger,7,"Fey Wanderer"))
            yield return Toggle("beguilingTwist","Beguiling Twist","When a creature in sight within 12 cells saves against fear or charm, use your reaction to frighten another foe for 3s. Wisdom negates. Requires drafting and active automation.",twistEnabled,()=>twistEnabled=!twistEnabled);
        if(BardFeature("Valor",14))
            yield return Toggle("valorFollow","Battle Magic","After a ranked spell, strike your engaged melee foe once within 6s while drafted. Costs no resource.",valorFollow,()=>valorFollow=!valorFollow);
        if(BardFeature("Glamour",3))
            yield return Toggle("glamourFollow","Beguiling Magic","After Hold Person or Mirror Image, attempt to charm an engaged humanoid for 2s. Wisdom negates.",glamourFollow,()=>glamourFollow=!glamourFollow);
        if(ArcaneFighter>=10)
            yield return Toggle("eldritchRider","Eldritch Strike","A weapon hit raises your next spell save DC against that foe by 3 for up to 10s.",eldritchRider,()=>{eldritchRider=!eldritchRider;markEnd=0;});
        if(PathIs(C.Ranger,15,"Beast Master"))
            yield return Toggle("shareCure","Share Spells","Self-cast Cure Wounds, Healing Word, Heal and Death Ward also reach your chosen companion in sight within 12 cells.",shareCure,()=>shareCure=!shareCure);
        if(Build.Rank(C.Barbarian)>=2)
            yield return Toggle("reckless","Reckless Attack","Deal 35% more melee damage and take 20% more attack damage while enabled.",reckless,()=>reckless=!reckless);
        if(Build.Subclass(C.Barbarian)=="Berserker")
            yield return Toggle("frenzy","Frenzy",$"While raging, add {3+Build.Rank(C.Barbarian)/3} damage to a melee hit every 6s.",frenzy,()=>frenzy=!frenzy);
        if(Build.Rank(C.Rogue)>0)
            yield return Toggle("sneakAttack","Sneak Attack",$"Every 6s, add {3+(Build.Rank(C.Rogue)+1)/2} damage to a melee or ranged hit against a foe who is disabled, distracted, adjacent to a fighting ally or has not attacked in 5s.",sneakAttack,()=>sneakAttack=!sneakAttack);
        if(Build.Subclass(C.Rogue)=="Assassin")
            yield return Toggle("assassinate","Assassinate","Deal 40% more damage on the first hostile weapon hit after 15s without a hit. Add 4 to Sneak Attack against foes who have not attacked in 5s.",assassinate,()=>assassinate=!assassinate);
        if(Build.Rank(C.Paladin)>=11)
            yield return Toggle("radiantStrikes","Radiant Strikes","Improved Divine Smite. Deal 8 extra radiant damage on damaging melee weapon hits without spending a spell slot.",radiantStrikes,()=>radiantStrikes=!radiantStrikes);
    }
}
