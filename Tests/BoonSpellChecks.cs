using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeBoonSpells(Action<bool,string> check){
        ProbeBarkskin(check);
        ProbeGuard(check);
        ProbeHazards(check);
        ProbeIllness(check);
        ProbeMonkDefense(check);
        ProbeNatureDefense(check);
        var shooter=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,Caster.Map.Tile);
        try{
            GenSpawn.Spawn(shooter,CellFinder.RandomClosewalkCellNear(Caster.Position,Caster.Map,6),Caster.Map);
            ProbeDefense(shooter,check);
        }finally{if(!shooter.Destroyed)shooter.Destroy();}
        foreach(var page in BoonPages){
            int i=DivineIndex(page.id);
            check(i>=0 && Pages[i].rank==page.rank && BoonRange(page.id)>0 &&
                BoonClasses(page.id).Split(' ').All(name=>SpellLists.Required(Enum.Parse<PathClass>(name),"",i)>0),
                "Support spell entry · "+page.name);
        }
        var prior=(boons,boonFocus,boonDeadline,boonRecipients,temporary,tempFlash);
        try{
            boons=null;
            boonFocus=null;
            boonRecipients=null;
            temporary=null;
            CastBoon("longstrider",Caster,1);
            check(BoonFactor("MoveSpeed")==1.3 && !BoonTarget("longstrider",Caster),"Longstrider changes movement once");
            CastBoon("bladeWard",Caster,0);
            check(BoonFocused && BoonFactor("IncomingDamageFactor")==.85 && BoonCommands().Single().Id=="endBoon",
                "Blade Ward grants defense and can be dismissed");
            CastBoon("heroism",Caster,1);
            check(!HasBoon("bladeWard") && TempHP==8 && FearlessBoon && BoonFactor("MoveSpeed")==1.3,
                "Heroism replaces concentration but preserves Longstrider");
            GrantTemp(18,"Aid",PowerTick+20000);
            EndBoonFocus();
            check(!FearlessBoon && TempHP==18 && !BoonFocused,"Stronger temporary HP survives Heroism");
            CastBoon("stoneskin",Caster,4);
            var defense=new Protections();
            BoonResists(ref defense);
            check(defense.Factor(DamageFamily.Piercing)==.5f && defense.Factor(DamageFamily.Fire)==1,
                "Stoneskin resists only physical damage");
            EndBoonFocus();
            CastBoon("mindBlank",Caster,8);
            defense=new Protections();
            BoonResists(ref defense);
            check(defense.Factor(DamageFamily.Psychic)==0 && MindImmune(true) && MindImmune(false),
                "Mind Blank blocks psychic damage, fear and charm");
            CastBoon("flight",Caster,3);
            check(SureFootedBoon && BoonFactor("PawnTrapSpringChance")==0 && BoonFactor("MoveSpeed")==2.6,
                "Fly stacks with Longstrider while keeping traps harmless");
            CastBoon("sphereWard",Caster,4);
            var blow=new DamageInfo(DamageDefOf.Blunt,15,instigator:Caster);
            bool absorbed=false;
            BoonImpact(ref blow,ref absorbed);
            check(absorbed && blow.Amount==0 && !SureFootedBoon,"Resilient Sphere blocks damage and releases flight");
            EndBoonFocus();
            CastBoon("foresight",Caster,9);
            check(BoonSaveBonus==5 && MagicAvoidance==35 && BoonFactor("IncomingDamageFactor")==1,
                "Foresight improves both saves and survival");
            foreach(var b in boons)b.end=PowerTick;
            TickBoons();
            check(boons==null && BoonFactor("MoveSpeed")==1,"Timed benefits expire and release their stat factors");
        }finally{
            (boons,boonFocus,boonDeadline,boonRecipients,temporary,tempFlash)=prior;
            Invalidate();
        }
    }
}
