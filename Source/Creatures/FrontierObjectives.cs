using System;
using C=RimDND.PathClass;

namespace RimDND;

internal sealed partial class FrontierRun
{
    // The first slot is the marked target unless the entire force is wanted.
    internal (int x,int z,C role,int rank,string people,bool animal) Defender(int i){
        int support=Math.Max(1,level-i);
        switch(job){
            case GuildJob.Warrens:
                return i==0?(0,14,C.Fighter,level,null,false):(-14,2,C.Ranger,support,null,true);
            case GuildJob.WarrensRace:
                return i switch{
                    0=>(0,14,C.Barbarian,level,"Orc",false),
                    1=>(3,14,C.Sorcerer,support,null,false),
                    2=>(-3,14,C.Fighter,support,"Orc",false),
                    _=>((i%2==0?1:-1)*14,i-5,i%3==0?C.Rogue:C.Ranger,Math.Max(1,level/3),null,i==3 || i==4)};
            case GuildJob.Mine:
                return i==0?(14,14,C.Rogue,level,null,false):(-14,1,C.Ranger,support,null,true);
            case GuildJob.MineCollapse:
                return i switch{
                    0=>(0,14,C.Fighter,level,null,true),
                    1=>(3,13,C.Paladin,support,"Dragonborn",false),
                    2=>(-3,13,C.Sorcerer,support,null,false),
                    _=>(i%2==0?14:-14,i-3,C.Ranger,support,null,false)};
            default:
                return i==0?(0,13,C.Barbarian,level,null,false):
                    (i==1?0:i%2==0?-3:3,i==1?1:10+i,
                    i switch{2=>C.Cleric,3=>C.Wizard,4=>C.Rogue,_=>C.Fighter},support,
                    i switch{2=>"Dwarf",3=>"Tiefling",4=>"Goblin",_=>null},false);
        }
    }
}
