using System;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

// Disposable scenes. Natural warmup and payment, then damage packets through
// each actual protection handler without harming either actor.
public sealed partial class OriginComp
{
    internal void DefenseScene(string id,Pawn attacker,int frame,Action<bool,string> check){
        var fx=Caster.Map.GetComponent<SpellBursts>();
        if(frame==0){
            check(!fx.AnyDefense(Caster),"Clean start for "+id);
            build=new Progression{XP=355000};
            for(int i=1;i<=5;i++)
                if(!build.Take(C.Wizard,build.NeedsTraining(C.Wizard)?build.AvailableTrainings(C.Wizard).First():"",
                    "",i==3?(id=="ward"?"Abjuration":"Evocation"):""))throw new Exception("Defense scene wizard "+i);
            armorUntil=reactionUntil=0;
            arcaneWard=bastion=dragonWard=0;
            temporary=null;
            spells=new SpellState();
            usedCharges=null;
            toLearn=new();
            policies=new();
            unprepared=new(Pages.Select(p=>p.id));
            Invalidate();
            ResetPreparation();
            if(id=="life"){
                int sound=CombatFeedback.SoundSequence;
                int prior=cloakEnd;
                try{
                    cloakEnd=PowerTick+60;
                    GrantTemp(6,"False Life",PowerTick+600);
                    bool absorbed=false;
                    var impact=new DamageInfo(DamageDefOf.Bullet,8,0,-1,attacker);
                    SpendTemp(ref impact,ref absorbed);
                    check(TempHP==0 && !absorbed && impact.Amount==2 && !fx.AnyDefense(Caster) &&
                        CombatFeedback.SoundSequence==sound,"Concealed defense resolves silently");
                }finally{cloakEnd=prior;}
            }
            var spell=id switch{"shield"=>"shield","life"=>"falseLife",_=>"armor"};
            int index=SpellLists.Index(spell);
            check(PlanFor(index).Fit(index,true),"Prepared "+spell);
            unprepared.Remove(spell);
            if(id!="shield")
                check(BeginSpell(spell,1,Caster),"Begin defensive spell "+id);
        }
        if(frame==5 && id=="shield"){
            check(RaiseShield() && Shielded && !RaiseShield() && reactionUntil==PowerTick+360,
                "Only one Shield reaction");
            check(fx.HasDefense(Caster,GuardLayer.Shield,GuardEvent.Form),"Shield formation");
        }
        if(frame==27){
            check(!CastingSpell && spells.Used(1)==1,"One paid slot for "+id);
            check(id switch{
                "plate"=>Armored && arcaneWard==0 && !Shielded && TempHP==0,
                "life"=>TempHP==16 && !GrantTemp(12,"False Life",PowerTick+600) && TempHP==16,
                "shield"=>Shielded && spells.shield==ShieldCapacity,
                "ward"=>Armored && arcaneWard==12,
                _=>false
            },"Distinct defenses for "+id);
        }
        if(id=="plate" && (frame==36 || frame==54)){
            if(ExtendedArmor.Enabled)return;
            var torso=Caster.RaceProps.body.corePart;
            check(MageArmor.UsePlate(Caster,torso,StatDefOf.ArmorRating_Sharp,out _),"Plate covers torso");
            bool glance=frame==36;
            float amount=12;
            Rand.PushState(54321);
            try{
                for(int n=0;n<(glance?24:1) && amount==12;n++){
                    var damage=DamageDefOf.Bullet;
                    amount=ArmorUtility.GetPostArmorDamage(Caster,12,glance?0:5,torso,ref damage,out _,out _);
                }
            }finally{Rand.PopState();}
            check(Armored && (amount<12)==glance && fx.HasDefense(Caster,GuardLayer.Plate,GuardEvent.Hit)==glance,
                glance?"Reduced armor roll flashes plate":"Full penetration gives no false block");
        }
        if(id!="plate"){
            int first=id=="shield"?28:id=="life"?35:34;
            int last=id=="shield"?48:id=="life"?52:54;
            if(frame==first || frame==last){
                float pool=id=="shield"?spells.shield:id=="life"?TempHP:arcaneWard;
                bool broken=frame==last;
                float amount=broken?pool+3:pool/2;
                var hit=new DamageInfo(DamageDefOf.Bullet,amount,0,-1,attacker);
                bool absorbed=false;
                int sounds=CombatFeedback.SoundSequence;
                if(id=="shield")Absorb(ref hit,out absorbed);
                else if(id=="life")SpendTemp(ref hit,ref absorbed);
                else WardImpact(ref hit,ref absorbed);
                var layer=id=="shield"?GuardLayer.Shield:id=="life"?GuardLayer.Life:GuardLayer.Ward;
                float remaining=id=="shield"?spells.shield:id=="life"?TempHP:arcaneWard;
                check(absorbed!=broken && hit.Amount==(broken?3:0) && remaining==(broken?0:pool/2),
                    id+(broken?" depletes, passing excess damage":" absorbs a hit"));
                check(fx.HasDefense(Caster,layer,broken?GuardEvent.Shatter:GuardEvent.Hit) &&
                    CombatFeedback.SoundSequence==sounds+1,"One synchronized impact for "+id);
                if(!broken)check(fx.FacingThreat(Caster,attacker),"Impact faces visible attacker for "+id);
                if(id=="ward")check(Armored,"Plate remains independent of Arcane Ward");
            }
        }
        if(frame==74)check(!fx.AnyDefense(Caster),"Short effects retired for "+id);
    }
}

public sealed partial class SpellBursts
{
    internal bool AnyDefense(Pawn pawn)=>defenses.Any(d=>d.Pawn==pawn);
    internal bool HasDefense(Pawn pawn,GuardLayer layer,GuardEvent kind)=>
        defenses.Any(d=>d.Pawn==pawn && d.Layer==layer && d.Event==kind);
    internal bool FacingThreat(Pawn pawn,Pawn attacker)=>defenses.Any(d=>d.Pawn==pawn && d.Event==GuardEvent.Hit &&
        !float.IsNaN(d.Bearing) && d.Bearing==(attacker.DrawPos-pawn.DrawPos).AngleFlat());
}
