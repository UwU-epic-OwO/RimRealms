using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // Rendering only. No new save keys or caster references on the recipient.
    // Each Hold pulse renews the drawing for at most the remaining stun.
    int heldSignUntil,focusShatterUntil;

    void MarkHold(int end){
        int until=PowerTick+System.Math.Min(12,Caster.stances.stunner.StunTicksLeft);
        heldSignUntil=System.Math.Max(heldSignUntil,System.Math.Min(end,until));
    }

    [StaticConstructorOnStartup]
    static class ConditionInk
    {
        static float Edge(float x,float w=.047f)=>1.25f/(1+x*x/(w*w));
        static float Clip(float x,float bound)=>Mathf.Clamp01((bound-Mathf.Abs(x))*15);
        static float Diamond(float x,float y){
            float d=Mathf.Abs(x)*1.36f+Mathf.Abs(y);
            return Edge(d-.68f,.08f)+.42f*Edge(d-.68f,.20f)+1.4f*Edge(d,.18f);
        }
        static float Glass(float x,float y){
            float rim=Edge(Mathf.Abs(y)-.67f,.064f)*Clip(x,.68f);
            float body=Edge(Mathf.Abs(x)-.08f-.97f*y*y)*Clip(y,.7f);
            return rim+body+.45f*Edge(x,.14f)*Clip(y,.59f);
        }
        static float Link(float x,float y){
            float u=Mathf.Max(0,Mathf.Abs(x)-.35f);
            float r=Mathf.Sqrt(u*u+y*y);
            return Edge(r-.34f,.081f)+.34f*Edge(r-.34f,.21f);
        }
        static float Spike(float x,float y){
            float v=Mathf.Abs(x);
            return Edge(y-.98f*v+.5f,.095f)*Clip(x,.64f)+Edge(x,.06f)*Clip(y-.1f,.61f);
        }
        internal static readonly Material Focus=StatusInk.Bake(new Color(.31f,.96f,1f),Diamond,64),
            Drag=StatusInk.Bake(new Color(1f,.57f,.13f),Glass,64),
            Chains=StatusInk.Bake(new Color(1f,.66f,.23f),Link,64),
            Hex=StatusInk.Bake(new Color(1f,.19f,.57f),Spike,64),
            Haste=StatusInk.Bake(new Color(.18f,1f,.67f),(x,y)=>Edge(y+Mathf.Abs(x)-.33f,.11f)*Clip(x,.71f),64);
    }

    enum BoonSign { Star, Wing, Guard, Edge, Life, Mind, Veil }
    static BoonSign SignForBoon(string id)=>id switch{
        "flight" or "windWalk" or "levitate" or "longstrider" or "jump" or "expeditious" or "freedom" or
            "featherFall" or "waterWalk" or "spiderClimb"=>BoonSign.Wing,
        "barkskin" or "stoneskin" or "bladeWard" or "wardBond" or "faithShield" or "sanctuary" or
            "globe" or "sphereWard" or "energyWard" or "protectEvil" or "fireShield"=>BoonSign.Guard,
        "heroism" or "crusader" or "divineFavor" or "magicWeapon" or "shillelagh" or "trueStrike"=>BoonSign.Edge,
        "beacon" or "vitalityAura" or "lifeAura" or "purity" or "aid" or "feast"=>BoonSign.Life,
        "beastSense" or "mindBlank" or "magicAura" or "telepathicBond" or "nondetection"=>BoonSign.Mind,
        "invisibility" or "greaterInvis" or "blur" or "ethereal" or "meldStone" or "disguiseSelf" or "seeming" or "feignDeath"=>BoonSign.Veil,
        _=>BoonSign.Star
    };
    void BoonArrival(string id,int rank,bool audible){
        var sign=SignForBoon(id);
        var cue=sign switch{
            BoonSign.Wing=>BattleCue.Dash,BoonSign.Guard=>BattleCue.Raise,
            BoonSign.Mind=>BattleCue.Glimpse,BoonSign.Veil=>BattleCue.Refraction,
            _=>BattleCue.Grace
        };
        CombatFeedback.Play(cue,Caster.DrawPos,Caster.Map,audible);
        // Veils have a vanishing shimmer. Never leave a blessing over
        // the creature's former position after it disappears.
        if(rank>=3 && sign!=BoonSign.Veil && ShowMotion)
            Caster.Map.GetComponent<SpellBursts>().Blessing(Caster.DrawPos,rank);
    }
    void DrawBoonSign(){
        if(HasBoon("foresight")){DrawEyes();return;}
        // Favor the most recent live benefit. Layering a mark per spell
        // makes overlapping party buffs impossible to read at colony zoom.
        for(int i=boons.Count-1;i>=0;i--){
            var benefit=boons[i];
            if(!BenefitActive(benefit))continue;
            var sign=SignForBoon(benefit.id);
            if(sign==BoonSign.Veil)continue;
            float phase=(PowerTick+Caster.thingIDNumber*17)%180;
            float pulse=Mathf.Sin(phase*Mathf.PI/45f);
            var pos=Caster.DrawPos+new Vector3(-.55f,0,.45f+.05f*pulse);
            pos.y=AltitudeLayer.MoteOverheadLow.AltitudeFor();
            switch(sign){
                case BoonSign.Wing:
                    Stamp(pos,StatusInk.Wisp,.71f,.43f,23+8*pulse);
                    Stamp(pos-Vector3.forward*.11f,StatusInk.Wisp,.46f,.24f,17+8*pulse);
                    break;
                case BoonSign.Guard:
                    Stamp(pos,StatusInk.Armor,.49f,.57f);
                    Stamp(pos,StatusInk.Gold,.19f,.27f);
                    break;
                case BoonSign.Edge:Stamp(pos,StatusInk.Sword,.47f,.65f,-22+6*pulse);break;
                case BoonSign.Life:
                    Stamp(pos,StatusInk.Speed,.47f,.58f);
                    Stamp(pos,StatusInk.Speed,.37f,.32f,45f);
                    break;
                case BoonSign.Mind:Stamp(pos,StatusInk.Sigil,.51f,.51f,2*phase);break;
                default:Stamp(pos,StatusInk.Gold,.39f,.45f);break;
            }
            return;
        }
    }

    void DrawConditions(){
        // Do not ask every visible animal to evaluate boons, visibility or sight.
        int now=PowerTick;
        bool focus=!FocusFree;
        if(!focus && focusShatterUntil<=now && heldSignUntil<=now && blessEnd<=now &&
            chillEnd<=now && slowEnd<=now && blindEnd<=now && enfeebleEnd<=now &&
            baneEnd<=now && curseEnd<=now && !(spells?.grantedHasteUntil>now))return;
        if(!ShowMotion || WorldRendererUtility.WorldRendered || MeleeAppearance.Captured(Caster))return;
        var p=Caster.DrawPos+MeleeAppearance.BodyOffset(Caster);
        p.y=AltitudeLayer.MoteOverheadLow.AltitudeFor();
        // Bounded arguments prevent a late colony's clock from jittering the marks.
        int phase=(now+Caster.thingIDNumber*17)%360;
        float turn=phase*Mathf.Deg2Rad;
        float pulse=Mathf.Sin(3*turn);
        if(focus || focusShatterUntil>now){
            // Match the diamond on concentration commands. The mark belongs
            // above the caster even if a different pawn receives the benefit.
            var point=p+Vector3.forward*(1.05f+.045f*pulse);
            if(focus){
                Stamp(point,ConditionInk.Focus,.48f,.60f);
                for(int i=-1;i<=1;i+=2)
                    Stamp(point+Vector3.right*(i*(.20f+.036f*pulse)),StatusInk.Wisp,.31f,.13f,i*23f);
            }else{
                float u=(focusShatterUntil-now)/32f;
                float split=1f-u*u;
                Stamp(point,ConditionInk.Focus,.4f*u*u,.55f*u*u);
                for(int i=0;i<5;i++){
                    float a=i*72+23*split;
                    var shard=point+SpellBursts.Facing(a)*(.09f+.74f*split)-Vector3.forward*((1-u)*(1-u));
                    Stamp(shard,StatusInk.Fire,.19f*u,.55f*u,180+a);
                }
            }
        }
        if(heldSignUntil>now && Caster.stances.stunner.Stunned){
            // Interlock two bands around the torso. Leave the face and weapon clear.
            var waist=p-Vector3.forward*.10f;
            for(int side=-1;side<=1;side+=2){
                float angle=side*(64+3*pulse);
                var step=SpellBursts.Facing(angle)*.23f;
                for(int i=-2;i<=2;i++)
                    Stamp(waist+step*i,ConditionInk.Chains,.44f,i%2==0?.30f:.16f,90f+angle);
            }
            Stamp(waist,StatusInk.Flash,.31f,.42f);
        }
        if(slowEnd>now){
            var point=p+new Vector3(.58f,0,-.03f);
            float u=(phase%120)/120f;
            float angle=Mathf.SmoothStep(0f,180f,Mathf.Clamp01((u-.76f)*4.2f));
            Stamp(point,ConditionInk.Drag,.59f,.66f,angle);
            if(u<.76f)Stamp(point+Vector3.forward*(.13f-.34f*u),StatusInk.Flash,.15f,.15f);
            Stamp(p-Vector3.forward*.41f,StatusInk.Wisp,1.50f,.49f);
        }else if(chillEnd>now)Stamp(p-Vector3.forward*.32f,StatusInk.Wisp,1.18f,.48f);
        if(spells?.grantedHasteUntil>now && Hasted){
            var point=p+new Vector3(-.54f,0,-.15f);
            // Lift successive chevrons even on a standing beneficiary. Moving
            // afterimages continue to track real steps in the trail renderer.
            for(int i=0;i<3;i++){
                float u=((phase+i*15)%45)/45f;
                float size=.53f*Mathf.Sin(u*Mathf.PI);
                Stamp(point+Vector3.forward*(u*.57f-.23f),ConditionInk.Haste,size,size*.80f);
            }
        }
        if(blessEnd>now){
            var halo=p+Vector3.forward*(.64f+.04f*pulse);
            Stamp(halo,StatusInk.Halo,1.1f,.37f);
            for(int i=-1;i<=1;i++){
                float scale=i==0?.36f:.21f;
                Stamp(halo+new Vector3(i*.34f,0,i==0?.05f:0),StatusInk.Gold,scale,scale*1.3f,12*pulse);
            }
        }
        if(baneEnd>now || curseEnd>now || enfeebleEnd>now){
            var mark=p-Vector3.forward*.45f;
            for(int i=-1;i<=1;i++){
                float u=((phase+120+i*18)%60)/60f;
                float scale=.55f*Mathf.Sin(u*Mathf.PI);
                Stamp(mark+new Vector3(i*.37f,0,.24f-.42f*u),ConditionInk.Hex,scale,scale);
            }
        }
        if(blindEnd>now)Stamp(p+Vector3.forward*.57f,StatusInk.Sigil,.48f,.43f,phase*2f);
    }
}
