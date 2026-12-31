using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimDND;

internal enum MonsterRank { Ordinary, Elite, Boss }
internal enum Anatomy { Single, Beak, Hands, Heads, Lashes, Wyrm }

internal sealed record MonsterProfile(Anatomy Body, int[] Scores)
{
    // Only our independent creatures. Neither provider replacements nor bound spirits opt in.
    static readonly Dictionary<string,MonsterProfile> profiles=new(){
        ["RimRealms_Owlbear"]=new(Anatomy.Beak,new[]{18,12,16,3,12,7}),
        ["RimRealms_WinterWolf"]=new(Anatomy.Single,new[]{18,14,14,7,12,8}),
        ["RimRealms_Basilisk"]=new(Anatomy.Single,new[]{17,10,16,2,10,7}),
        ["RimRealms_Troll"]=new(Anatomy.Hands,new[]{19,12,20,7,9,7}),
        ["RimRealms_Hydra"]=new(Anatomy.Heads,new[]{24,10,20,2,10,7}),
        ["RimRealms_Mimic"]=new(Anatomy.Single,new[]{17,12,15,5,13,8}),
        ["RimRealms_GelatinousCube"]=new(Anatomy.Single,new[]{19,7,20,1,6,1}),
        ["RimRealms_DisplacerBeast"]=new(Anatomy.Lashes,new[]{18,16,16,6,12,8})
    };
    static readonly MonsterProfile wyrm=new(Anatomy.Wyrm,new[]{22,16,20,14,15,17});
    internal static MonsterProfile For(ThingDef d)=>d?.defName switch{
        SkywyrmComp.Race or SkywyrmComp.Frost or SkywyrmComp.Storm or SkywyrmComp.Venom=>wyrm,
        null=>null,_=>profiles.TryGetValue(d.defName,out var profile)?profile:null
    };
    internal static float Scale(MonsterRank rank)=>rank switch{MonsterRank.Elite=>1.18f,MonsterRank.Boss=>1.36f,_=>1f};
    internal static string Name(MonsterRank rank)=>(rank==MonsterRank.Boss?"RR_BeastBoss":"RR_BeastElite").Translate();
}
