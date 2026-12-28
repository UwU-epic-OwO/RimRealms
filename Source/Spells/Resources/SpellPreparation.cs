using System;
using System.Collections.Generic;
using System.Linq;
using C=RimDND.PathClass;

namespace RimDND;

// Prepared spells are a loadout, independent of available spell slots.
// Indexed by class level (including zero), never by effective caster level.
internal sealed class PreparationPlan
{
    static readonly int[] full={0,4,5,6,7,9,10,11,12,14,15,16,16,17,17,18,18,19,20,21,22};
    static readonly int[] wizard={0,4,5,6,7,9,10,11,12,14,15,16,16,17,18,19,21,22,23,24,25};
    static readonly int[] half={0,2,3,4,5,6,6,7,7,9,9,10,10,11,11,12,12,14,14,15,15};
    static readonly int[] pact={0,2,3,4,5,6,7,8,9,10,10,11,11,12,12,13,13,14,14,15,15};
    static readonly int[] third={0,0,0,3,4,4,4,5,6,6,7,8,8,9,10,10,11,11,11,12,13};
    internal static int Capacity(C path,int level,string sub=""){
        level=Math.Clamp(level,0,20);
        return path switch{
            C.Cleric or C.Druid or C.Bard=>full[level],
            C.Sorcerer=>level switch{1=>2,2=>4,_=>full[level]},
            C.Wizard=>wizard[level], C.Warlock=>pact[level],
            C.Paladin or C.Ranger or C.Artificer=>half[level],
            C.Fighter when sub=="Eldritch Knight"=>third[level],
            C.Rogue when sub=="Arcane Trickster"=>third[level],
            _=>0
        };
    }

    internal static int CantripCapacity(C path,int level,string sub=""){
        if(level<1)return 0;
        int gains=(level>=4?1:0)+(level>=10?1:0);
        return path switch{
            C.Artificer=>1+gains, // Mending is always available and occupies the other cantrip.
            C.Bard or C.Druid or C.Warlock=>2+gains,
            C.Cleric or C.Wizard=>3+gains,
            C.Sorcerer=>4+gains,
            C.Fighter when level>=3 && sub=="Eldritch Knight"=>level>=10?3:2,
            C.Rogue when level>=3 && sub=="Arcane Trickster"=>level>=10?3:2,
            _=>0
        };
    }

    internal readonly int[] Sources;
    internal readonly List<C> Paths=new();
    readonly Dictionary<C,List<int>> assigned=new();
    readonly Dictionary<C,int> limits=new();
    internal readonly HashSet<int> Free=new();
    internal int Used,Total;
    internal PreparationPlan(Progression build,int[] sources,bool cantrips=false){
        Sources=sources;
        if(build==null)return;
        foreach(C path in build.Classes){
            int count=cantrips?CantripCapacity(path,build.Rank(path),build.Subclass(path)):
                Capacity(path,build.Rank(path),build.Subclass(path));
            if(cantrips && (path==C.Cleric && build.Selected("Thaumaturge") ||
                path==C.Druid && build.Selected("Magician")))count++;
            if(count==0)continue;
            limits[path]=count;
            assigned[path]=new();
            Paths.Add(path);
            Total+=count;
        }
    }
    internal string Breakdown()=>string.Join("\n",Paths.Select(path=>DisplayText.Get(path.ToString())+
        "   "+assigned[path].Count+" / "+limits[path]));
    internal string Counter=>Used+" / "+Total;

    // Preview a bulk change against the same constraints as individual clicks.
    // Several spells can all fit separately but compete for the same last space.
    internal int[] Fillable(IEnumerable<int> candidates){
        var preview=new PreparationPlan(null,Sources);
        foreach(var path in Paths){
            preview.Paths.Add(path);
            preview.limits[path]=limits[path];
            preview.assigned[path]=new List<int>(assigned[path]);
        }
        return candidates.Where(i=>preview.Fit(i,true)).ToArray();
    }

    // Find an augmenting path. A shared spell counts once, and can move to
    // another eligible class so it never crowds out a class-exclusive spell.
    bool Place(int spell,ref int visited,bool apply,int remove){
        foreach(C path in Paths){
            int bit=1<<(int)path;
            if((Sources[spell]&bit)==0 || (visited&bit)!=0)continue;
            visited|=bit;
            var list=assigned[path];
            if(list.Count<limits[path] || remove>=0 && list.Contains(remove)){
                if(apply)list.Add(spell);
                return true;
            }
            for(int j=0;j<list.Count;j++){
                if(!Place(list[j],ref visited,apply,remove))continue;
                if(apply)list[j]=spell;
                return true;
            }
        }
        return false;
    }
    internal bool Fit(int spell,bool apply=false,int remove=-1){
        int visited=0;
        if(!Place(spell,ref visited,apply,remove))return false;
        if(apply)Used++;
        return true;
    }
}

public sealed partial class OriginComp
{
    PreparationPlan preparation,cantrips;
    internal PreparationPlan Cantrips {get{_=Preparation;return cantrips;}}
    internal PreparationPlan PlanFor(int i)=>Pages[i].rank==0?Cantrips:Preparation;
    internal void ResetPreparation(){preparation=null;trayKinds=null;}

    // Reuse stable stored/learned IDs. On legacy saves, move any overflow to
    // storage once, preserving learned spells, spell slots, cooldowns and policies.
    internal PreparationPlan Preparation{
        get{
            var mask=SpellSources;
            if(preparation!=null && preparation.Sources==mask)return preparation;
            var next=new PreparationPlan(build,mask);
            cantrips=new PreparationPlan(build,mask,true);
            List<int> choices=null;
            for(int i=0;i<Pages.Length;i++){
                if(mask[i]==0)continue;
                var p=Pages[i];
                // Temporary pact access must not permanently teach a multiclass Wizard
                // a page, or erase the player's existing storage choice on swap.
                if(PactPage(p.id)){next.Free.Add(i);continue;}
                bool free=LineageSpell(p.id) || GrantedPage(i) ||
                    p.id=="hand" && (build.Subclass(C.Rogue)=="Arcane Trickster" ||
                        build.Subclass(C.Fighter)=="Psi Warrior" && build.Rank(C.Fighter)>=18);
                if(!free)foreach(C path in next.Paths){
                    if((mask[i]&(1<<(int)path))!=0 &&
                        SpellLists.Always(path,build.Subclass(path),build.Rank(path),p.id)){free=true;break;}
                }
                if(p.rank==0){
                    // Chosen tricks share the existing saved spell IDs. Legacy characters
                    // keep a legal selection and can exchange it on the Spells tab.
                    toLearn?.Remove(p.id);
                    if(free){next.Free.Add(i);continue;}
                    if(unprepared?.Contains(p.id)!=true)(choices??=new()).Add(i);
                    continue;
                }
                if(free){
                    next.Free.Add(i);
                    toLearn?.Remove(p.id);
                    unprepared?.Remove(p.id);
                    continue;
                }
                // Only spells exclusive to a Wizard's book need transcription.
                if(mask[i]!=(1<<(int)C.Wizard))toLearn?.Remove(p.id);
                if(toLearn?.Contains(p.id)==true || unprepared?.Contains(p.id)==true)continue;
                if(!next.Fit(i,true))(unprepared??=new()).Add(p.id);
            }
            // Prefer the player's configured autocasts when upgrading a save
            // that previously had every cantrip (or after losing capacity).
            if(choices!=null)foreach(int i in choices.OrderByDescending(i=>StoredMode(Pages[i].id)!=AutoMode.Off)){
                if(!cantrips.Fit(i,true))(unprepared??=new()).Add(Pages[i].id);
            }
            return preparation=next;
        }
    }
    internal bool AlwaysReady(int i)=>Initiated(Pages[i].id) || LineageSpell(Pages[i].id) || Preparation.Free.Contains(i);
    internal bool CanPrepare(int i)=>AvailablePage(i) && (AlwaysReady(i) || Prepared(Pages[i].id) || PlanFor(i).Fit(i));
    internal bool SwapPrepared(int add,int remove){
        if(!CanAdvance || PreparationLock!=null || !AvailablePage(add) || !AvailablePage(remove) ||
            AlwaysReady(add) || AlwaysReady(remove) || Prepared(Pages[add].id) || !Prepared(Pages[remove].id) ||
            (Pages[add].rank==0)!=(Pages[remove].rank==0) || !PlanFor(add).Fit(add,remove:remove))return false;
        (unprepared??=new()).Add(Pages[remove].id);
        unprepared.Remove(Pages[add].id);
        toLearn?.Remove(Pages[add].id);
        ResetPreparation();
        return true;
    }
    internal void LearnOnly(int i){
        if(!CanAdvance || PreparationLock!=null || !AvailablePage(i) || Pages[i].rank==0 || Learned(i))return;
        (unprepared??=new()).Add(Pages[i].id);
        toLearn?.Remove(Pages[i].id);
        ResetPreparation();
    }
}
