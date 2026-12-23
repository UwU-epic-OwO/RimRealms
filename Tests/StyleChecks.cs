using System;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeStyles(Action<bool,string> check){
        var state=(build,interceptStyle,protectStyle,reactionUntil,pausedAutomation);
        void Train(string style){
            build=new Progression{XP=355000};
            if(!build.Take(C.Fighter,"Athletics",style))throw new Exception("Could not learn "+style);
            Invalidate();
        }
        try{
            pausedAutomation=false;
            reactionUntil=0;
            interceptStyle=protectStyle=true;
            Caster.stances.SetStance(new Stance_Mobile());
            check(Progression.Styles.Distinct().Count()==10 &&
                Progression.Styles.All(style=>!string.IsNullOrWhiteSpace(ClassCatalog.Choice(style).Description)),
                "Ten styles with descriptions");
            Train("Two-Weapon Fighting");
            check(Math.Abs(build.Factor("MeleeCooldownFactor")-.85)<.0001,"Two-Weapon Fighting shortens melee recovery");
            Train("Blind Fighting");
            var blindHit=new DamageInfo(DamageDefOf.Blunt,8);
            ResolveStyleStrike(ref blindHit,true,true,true);
            check(blindHit.Amount==10,"Blind Fighting improves strikes in darkness");
            Train("Great Weapon Fighting");
            var hit=new DamageInfo(DamageDefOf.Cut,20,weapon:ThingDef.Named("MeleeWeapon_LongSword"));
            ResolveStyleStrike(ref hit,true,false,false);
            check(hit.Amount==25,"Great Weapon Fighting empowers a longsword");
            hit=new DamageInfo(DamageDefOf.Cut,20,weapon:ThingDef.Named("MeleeWeapon_Gladius"));
            ResolveStyleStrike(ref hit,true,false,false);
            check(hit.Amount==20,"Great Weapon Fighting excludes a gladius");
            Train("Thrown Weapon Fighting");
            hit=new DamageInfo(DamageDefOf.Bullet,20,weapon:ThingDef.Named("Pila"));
            ResolveStyleStrike(ref hit,false,false,false);
            check(hit.Amount==28 && !StyleThrown(ThingDef.Named("Gun_AssaultRifle")),"Thrown Weapon Fighting recognizes pila and excludes rifles");
            Train("Unarmed Fighting");
            hit=new DamageInfo(DamageDefOf.Blunt,6);
            ResolveStyleStrike(ref hit,true,false,false);
            ResolveStyleStrike(ref hit,true,true,false);
            check(hit.Amount==12,"Unarmed Fighting requires empty hands");
            Train("Interception");
            for(int n=2;n<7;n++)
                if(!build.Take(C.Fighter,"","",n==3?"Champion":""))throw new Exception("Champion "+n);
            check(!build.Take(C.Fighter,"","","","Interception") && build.Take(C.Fighter,"","","","Protection"),
                "Champion selects a distinct second style");
            build=Progression.Unpack(build.Pack());
            var gear=Caster.apparel.WornApparel.First();
            check(!PhysicalShield && GuardBlock(50)==(CanIntercept?10+Proficiency:0),"Protection requires a physical shield");
            if(OptionalShields.Physical==null)return;
            var shield=(ThingComp)Activator.CreateInstance(OptionalShields.Physical);
            shield.parent=gear;
            OptionalShields.Equipped.SetValue(shield,true);
            gear.AllComps.Add(shield);
            try{
            check(StyleActions().Count()==2 && GuardBlock(7)==0 && GuardBlock(18)==10+Proficiency && GuardBlock(50)==25,
                "Both guards persist and only the stronger reduction applies");
            StyleActions().Single(a=>a.Id=="styleProtect").Use();
            check(GuardBlock(50)==10+Proficiency,"Disabling Protection retains Interception");
            reactionUntil=PowerTick+360;
            check(GuardBlock(50)==0,"Style guards share reaction cooldown");
            reactionUntil=0;
            pausedAutomation=true;
            check(GuardBlock(50)==0,"Global pause suppresses style guards");
            }finally{gear.AllComps.Remove(shield);}
        }finally{
            (build,interceptStyle,protectStyle,reactionUntil,pausedAutomation)=state;
            Invalidate();
        }
    }
}
