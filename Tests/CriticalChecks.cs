using System;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void CriticalChecks(Action<bool,string> check,Action<string> log){
        check(ExtendedCritical.Enabled,"CE melee critical adapter installed");
        var type=AccessTools.TypeByName("CombatExtended.Verb_MeleeAttackCE");
        var chance=AccessTools.DeclaredMethod(type,"GetComparativeChanceAgainst");
        var stat=DefDatabase<StatDef>.GetNamed("MeleeCritChance");
        var old=(build,critOn,athleteUntil,heroicUntil);
        var foe=PawnGenerator.GeneratePawn(PawnKindDef.Named("Muffalo"),Faction.OfPirates,Caster.Map.Tile);
        try{
            var cell=GenAdj.CellsAdjacent8Way(Caster).First(c=>c.Standable(Caster.Map) && c.GetFirstPawn(Caster.Map)==null);
            GenSpawn.Spawn(foe,cell,Caster.Map);
            float Measure()=>(float)chance.Invoke(null,new object[]{Caster,foe,stat,.1f,1f});
            build=new Progression{XP=355000};
            for(int i=1;i<=15;i++){
                if(!build.Take(C.Fighter,i==1?Progression.Trainings(C.Fighter)[0]:"",i==1?"Dueling":"",i==3?"Champion":""))
                    throw new Exception("Cannot train Champion "+i);
                if(i!=3 && i!=15)continue;
                critOn=false;
                float original=Measure();
                critOn=true;
                float enhanced=Measure();
                check(Math.Abs(enhanced-Math.Min(1f,original+(i==3?.05f:.10f)))<.0001f,
                    "CE native comparative chance widens at Fighter "+i);
            }
            // Choose a CE weapon explicitly. An ancestry may also grant non-CE natural attacks.
            Caster.equipment.DestroyAllEquipment();
            Caster.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("MeleeWeapon_LongSword"),ThingDefOf.Steel));
            var verb=Caster.equipment.PrimaryEq.AllVerbs.FirstOrDefault(v=>type.IsInstanceOfType(v));
            check(type.IsInstanceOfType(verb),"Uses CE melee verb");
            var crit=AccessTools.Field(type,"isCrit");
            var last=AccessTools.PropertySetter(type,"LastAttackVerb");
            var hit=new DamageInfo(DamageDefOf.Cut,12,.1f,-1,Caster);
            last.Invoke(null,new object[]{verb});
            try{
                for(int n=0;n<100;n++)ChampionHit(foe,ref hit);
                check(hit.Amount==12,"CE damage bypasses duplicate crit rolls");
            }finally{last.Invoke(null,new object[]{null});}
            athleteUntil=heroicUntil=0;
            crit.SetValue(verb,true);
            try{
                AccessTools.DeclaredMethod(type,"ApplyMeleeDamageToTarget").Invoke(verb,new object[]{new LocalTargetInfo(foe)});
                check(athleteUntil>PowerTick && heroicUntil>PowerTick,"CE critical grants Champion movement and accuracy");
            }finally{crit.SetValue(verb,false);}
        }finally{
            (build,critOn,athleteUntil,heroicUntil)=old;
            Invalidate();
            if(foe.Spawned)foe.Destroy();
        }
    }
}
