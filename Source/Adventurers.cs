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

    internal bool MakeAdventurer(C path,int level){
        if(level<1 || level>6 || Build.Level!=0 || !RimDndMod.Included(Caster) ||
            !Caster.RaceProps.Humanlike || Caster.Faction?.HostileTo(Faction.OfPlayer)!=true)return false;
        string sub=path switch{C.Barbarian=>"Berserker",C.Fighter=>"Champion",C.Cleric=>"Life",C.Wizard=>"Evocation",_=>null};
        if(sub==null)return false;
        bool ranged=Caster.equipment?.Primary?.def.IsRangedWeapon==true;
        var draft=new Progression{XP=Experience.Total(level)};
        for(int rank=1;rank<=level;rank++){
            string style=path==C.Fighter && rank==1?(ranged?"Archery":"Defense"):"";
            string training=draft.NeedsTraining(path)?draft.AvailableTrainings(path).First():"";
            if(!draft.Take(path,training,style,rank==3?sub:""))return false;
            while(draft.HasPending){
                string key=draft.GrantKeys().First(k=>draft.Grant(k)=="" && draft.GrantOptions(k).Length>0);
                var options=draft.GrantOptions(key);
                string preferred=path is C.Wizard or C.Cleric?"Alert":"Tough";
                if(!draft.SetGrant(key,key=="Origin" && options.Contains(preferred)?preferred:options[0]))return false;
            }
        }
        build=draft;
        adventurerLevel=level;
        if(draft.Points>0 && RimDndMod.Settings.mode!=WorldMode.Neutral && Read() is Block data){
            int main=path switch{C.Cleric=>4,C.Wizard=>3,C.Fighter when ranged=>1,_=>0};
            var bonus=new int[6];
            foreach(int i in new[]{main,2,1}.Distinct())
                bonus[i]=Math.Clamp(draft.AllocationCap(i)-data.Scores[i],0,draft.Points-bonus.Sum());
            if(draft.Spend(data.Scores,bonus))ApplySpent(data);
        }
        PrepareAdventurer(path);
        Invalidate();
        return true;
    }

    internal bool HasRecruitRebuild=>adventurerLevel>0 && Build.Level==adventurerLevel;
    internal bool CanRebuildAdventurer=>HasRecruitRebuild &&
        CanRetrain && !Caster.Downed && !CastingSpell;

    internal bool CommitRecruit(Progression draft){
        if(!CanRebuildAdventurer || draft==null || draft.Level!=adventurerLevel || draft.HasPending)return false;
        var packed=draft.Pack();
        var verified=Progression.Unpack(packed);
        if(verified.Pack()!=packed)return false;
        verified.XP=Build.XP;
        build=verified;
        adventurerLevel=0;
        toLearn=null;
        unprepared=null;
        EnsurePsylink();
        if(origin!=null)ApplySpent(origin);
        UnlockPages(new int[Pages.Length]);
        Invalidate();
        return true;
    }
}
