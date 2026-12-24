using System;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    int adventurerLevel;
    internal bool HostileAdventurer=>adventurerLevel>0 && Active && !Caster.Dead &&
        !Caster.IsPrisoner && Caster.Faction?.HostileTo(Faction.OfPlayer)==true;

    // A bond and its companion require their own raid budget and lifecycle.
    static readonly string[] raidRangers=ClassCatalog.Options(C.Ranger).Where(s=>s!="Beast Master").ToArray();
    internal static int RaidBranchCount(C path)=>path==C.Ranger?raidRangers.Length:ClassCatalog.Options(path).Length;
    internal static string RaidSubclass(C path,int seed){
        var choices=path==C.Ranger?raidRangers:ClassCatalog.Options(path);
        return choices[unchecked((uint)seed)%(uint)choices.Length];
    }

    internal bool MakeAdventurer(C path,int level)=>MakeAdventurer(path,level,null);

    internal bool MakeAdventurer(C path,int level,string subclass){
        if(level<1 || level>20 || suspendedClass!=null || Build.Level!=0 || HasForm || !RimDndMod.Included(Caster) ||
            !Caster.RaceProps.Humanlike || Caster.Faction?.HostileTo(Faction.OfPlayer)!=true)return false;
        bool ranged=Caster.equipment?.Primary?.def.IsRangedWeapon==true;
        var scores=RimDndMod.Settings.mode==WorldMode.Neutral?null:GeneratedScores();
        var draft=AdventurerDraft(path,level,ranged,scores?.Scores,subclass);
        if(draft==null)return false;
        build=draft;
        adventurerLevel=level;
        if(scores!=null)ApplySpent(scores);
        if(BattleMaster){
            // The first maneuver is a level choice. The remainder live in the martial tray.
            extraTechniques=new();
            for(int i=0;i<Techniques.Length && ManeuversToLearn>0;i++)
                if(!Knows(i))extraTechniques.Add(Techniques[i]);
        }
        PrepareAdventurer(path);
        Invalidate();
        return true;
    }

    // Build through normal advancement so a captured specialist can retrain every choice.
    static Progression AdventurerDraft(C path,int level,bool ranged,int[] scores,string subclass=null){
        string sub=subclass??(path switch{
            C.Barbarian=>"Berserker",C.Fighter=>"Champion",C.Cleric=>"Life",C.Wizard=>"Evocation",
            C.Bard=>"Valor",C.Druid=>"Land",C.Monk=>"Warrior of the Open Hand",
            C.Paladin=>"Oath of Vengeance",C.Ranger=>"Hunter",C.Rogue=>"Assassin",
            C.Sorcerer=>"Draconic",C.Warlock=>"Fiend",_=>null
        });
        if(sub==null || level<1 || level>20 || sub=="Beast Master" || !ClassCatalog.Options(path).Contains(sub))return null;
        int main=path switch{
            C.Cleric or C.Druid=>4,C.Wizard=>3,C.Bard or C.Warlock or C.Sorcerer=>5,
            C.Rogue or C.Ranger or C.Monk=>1,_=>ranged?1:0
        };
        int second=path switch{
            C.Paladin=>5,C.Monk or C.Ranger=>4,
            C.Fighter when sub is "Eldritch Knight" or "Psi Warrior"=>3,
            C.Rogue when sub=="Arcane Trickster"=>3,_=>2
        };
        var priority=new[]{main,second,2,1,4,0,3,5}.Distinct().ToArray();
        string boon=path switch{
            C.Wizard or C.Druid or C.Cleric or C.Bard or C.Sorcerer or C.Warlock=>"Boon of Energy Resistance",
            C.Rogue or C.Monk=>"Boon of the Night Spirit",_=>"Boon of Fortitude"
        };
        var draft=new Progression{XP=Experience.Total(level)};
        for(int rank=1;rank<=level;rank++){
            string style=path==C.Fighter && rank==1?(ranged?"Archery":"Defense"):"";
            string training=draft.NeedsTraining(path)?draft.AvailableTrainings(path).First():"";
            string branch=rank==3?sub:"";
            var decision=draft.NextDecision(path,branch,training);
            string choice=decision?.Title switch{
                "Fighting Style" when ranged && !draft.HasStyle("Archery")=>"Archery",
                "Fighting Style" when !draft.HasStyle("Defense")=>"Defense",
                "Fighting Style"=>"Dueling",
                "Maneuver"=>ranged?"Precision Attack":"Parry",
                "Divine Order" when !ranged=>"Protector",
                "Primal Order" when !ranged=>"Warden",
                "Pact Boon" when !ranged=>"Pact of the Blade",
                "Field Invocations"=>"Fiendish Vigor",
                "Invocations of Insight"=>"Witch Sight",
                "Deepened Invocations" when !ranged=>"Lifedrinker",
                "Final Invocation" when !ranged=>"Devouring Blade",
                _=>null
            };
            if(!draft.Take(path,training,style,branch,choice,rank==19?boon:""))return null;
            if(rank==1 && !draft.SetGrant("Origin",ranged || main>=3?"Alert":"Tough"))return null;
            if(rank==3 && sub=="Lore" && !draft.SetGrant("Lore proficiency",
                draft.GrantOptions("Lore proficiency").First()))return null;
            if(rank==19){
                int score=priority.FirstOrDefault(i=>scores==null || scores[i]<20);
                if(!draft.SetGrant("Score "+boon,Progression.Abilities[score]))return null;
            }
        }
        draft.FillSpellChoices();
        if(draft.HasPending || draft.UnclaimedBoon!=0)return null;
        if(draft.Points>0 && scores!=null){
            // Spend every ASI. Give the primary ability 18 and the next two priorities
            // 12 first, so martials raise their physical trio instead of leaving DEX at 10.
            var current=Enumerable.Range(0,6).Select(i=>scores[i]+draft.FeatIncrease(i)).ToArray();
            var bonus=new int[6];
            for(int pass=0;pass<priority.Length && bonus.Sum()<draft.Points;pass++){
                int i=priority[pass],cap=pass switch{0=>18,1 or 2=>12,_=>20};
                int room=Math.Max(0,Math.Min(cap,20)-current[i]-bonus[i]);
                bonus[i]=Math.Min(room,draft.Points-bonus.Sum());
            }
            if(bonus.Sum()>0 && !draft.Spend(current,bonus))return null;
        }
        if(draft.Points>0 && RimDndMod.Settings.mode!=WorldMode.Neutral)return null;
        return draft;
    }

    internal bool HasRecruitRebuild=>adventurerLevel>0 && Build.Level==adventurerLevel;
    internal bool CanRebuildAdventurer=>HasRecruitRebuild &&
        CanRetrain && !Caster.Downed && !CastingSpell;

    internal bool CommitRecruit(Progression draft){
        if(!CanRebuildAdventurer || draft==null || draft.Level!=adventurerLevel ||
            draft.HasPending || draft.UnclaimedBoon!=0)return false;
        var packed=draft.Pack();
        var verified=Progression.Unpack(packed);
        if(verified.Pack()!=packed)return false;
        verified.XP=Build.XP;
        build=verified;
        adventurerLevel=0;
        extraTechniques=null;
        favoriteTechnique=-1;
        toLearn=null;
        unprepared=null;
        EnsurePsylink();
        if(origin!=null)ApplySpent(origin);
        UnlockPages(new int[Pages.Length]);
        Invalidate();
        return true;
    }
}
