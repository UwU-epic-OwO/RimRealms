using UnityEngine;
using RimWorld.Planet;
using Verse;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

// Transient marks driven by a committed reaction, never by a toggle. An
// intervention on a saving throw shows the new chance. The die owns the result.
public sealed partial class SpellBursts
{
    // The player sees one expanding footprint, even if every nearby enemy
    // succeeds at a save. Existing LOS and eligibility still decide the victims.
    internal static void TechniqueArea(Pawn caster,string id,IntVec3 center,int radius,int element=0){
        if(caster.GetComp<OriginComp>()?.ShowMotion!=true || WorldRendererUtility.WorldRendered)return;
        var map=caster.Map;
        if(!center.InBounds(map) || center.Fogged(map))return;
        var (kind,cue)=id switch{
            "turnDead"=>(Kind.Voice,BattleCue.Flare),
            "dawnBurst"=>(Kind.Voice,BattleCue.Dawn),
            "abjureFoes"=>(Kind.Dread,BattleCue.Discord),
            "rootsOath"=>(Kind.Tangle,BattleCue.Shackle),
            "elementBurst" when element==1=>(Kind.IceShard,BattleCue.IceDouble),
            "elementBurst" when element==2=>(Kind.AcidDrop,BattleCue.Venom),
            _=>(Kind.Cinder,BattleCue.Detonate)
        };
        CombatFeedback.Play(cue,center.ToVector3Shifted(),map,particles:false);
        if(!Find.CameraDriver.CurrentViewRect.ExpandedBy(radius+1).Contains(center))return;
        using var cells=SpellGeometry.Preview();
        SpellGeometry.Disc(map,center,radius,buffer:cells.Cells);
        map.GetComponent<SpellBursts>().SeedDisc(kind,center,radius,cells.Cells,42,34,17,true);
    }

    // Rider contacts share one quiet effect per element. Keep the sounds of
    // ordinary weapon hits and preserve the active ability's own leading cue.
    internal static bool FeatureContact(Pawn victim,string id,string damage){
        Signature? kind=id switch{
            "dawnBurst" or "turnDead" or "elementBurst"=>null,
            "attunement" when damage=="AcidBurn"=>Signature.Acid,
            "attunement" when damage=="Frostbite"=>Signature.Rime,
            "attunement" or "elementalFury"=>Signature.Ember,
            "furyCold" or "seaWrath"=>Signature.Rime, "furyStorm"=>Signature.Thunder,
            "blessedStrike" or "pledgedStrike" or "smite" or "radiantStrike" or "divineSpark" or "starsArcher"=>Signature.Flash,
            "mercyHarm" or "drain"=>Signature.Wither,
            "mindLash" or "psiStrike" or "implosion"=>Signature.Mind,
            _=>null
        };
        if(kind.HasValue)AccentAt(kind.Value,victim,audible:false);
        return kind.HasValue || id is "dawnBurst" or "turnDead" or "elementBurst";
    }

    static BattleCue ReactionCue(Signature kind)=>kind switch{
        Signature.CounterSong or Signature.BladeSong=>BattleCue.Inspire,
        Signature.Tides or Signature.SpellThief or Signature.Fey=>BattleCue.Refraction,
        Signature.Aid or Signature.Luck or Signature.Legend=>BattleCue.Glimpse,
        Signature.Twist or Signature.Charm=>BattleCue.Discord,
        Signature.Majesty or Signature.Nimbus=>BattleCue.Flare,
        Signature.Indomitable or Signature.Intercede or Signature.Stone=>BattleCue.Bind,
        Signature.Stop=>BattleCue.Shackle, Signature.Smite=>BattleCue.Flare,
        Signature.Critical or Signature.Stun=>BattleCue.Hammer,Signature.Fatal=>BattleCue.Ambush,
        Signature.Mark=>BattleCue.Glimpse, Signature.PsychicBlade=>BattleCue.Turn, Signature.PsiStrike=>BattleCue.Block,
        Signature.Thunder=>BattleCue.Thunder, Signature.Ember=>BattleCue.Kindle,
        Signature.Rime=>BattleCue.Frost, Signature.Tumble=>BattleCue.Hammer,
        Signature.Marid=>BattleCue.Gale, Signature.Vengeance=>BattleCue.Roar,
        _=>BattleCue.Heal
    };

    bool VisibleSender(Pawn source,Pawn subject)=>source!=null && source.Map==map &&
        source.GetComp<OriginComp>()?.ShowMotion==true && !MeleeAppearance.Captured(source) &&
        GenSight.LineOfSight(source.Position,subject.Position,map,true);

    // The map list is bounded. Never suppress the first visual of a different
    // technique because a neighbouring pawn just used their reaction.
    bool AcceptSignature(Signature kind,Pawn subject,Vector3 point,int now,ref bool audible){
        int heard=0,nearby=0;
        for(int i=accents.Count-1;i>=0;i--){
            var other=accents[i];
            int age=now-other.Start;
            if(age>8)break;
            if(age<0)continue;
            if(other.Subject==subject && other.Kind==kind && age<=3)return false;
            if(!other.Audible)continue;
            if((other.At-point).sqrMagnitude<=25f)nearby++;
            heard++;
        }
        if(heard>=4 || nearby>=2)audible=false;
        return true;
    }

    static void DrawReaction(Signature kind,Vector3 p,Vector3 from,float t,float pulse){
        float fade=1-t;
        var top=p+Vector3.forward*.94f;
        switch(kind){
            case Signature.CounterSong:case Signature.Aid:case Signature.Tides:
            case Signature.Luck:case Signature.Indomitable:case Signature.SpellThief:
            case Signature.Twist:case Signature.Charm:case Signature.Fey:
                // Twin stars converge, cross and break away over the recipient.
                // Stolen charges instead fall inward from the interrupted source.
                bool steal=kind==Signature.SpellThief;
                bool charm=kind is Signature.Charm or Signature.Fey;
                var star=kind switch{
                    Signature.CounterSong=>Motifs.Tune,Signature.SpellThief=>Ink.Sigil,
                    Signature.Tides=>Ink.Speed, Signature.Twist=>Ink.Fear,
                    Signature.Charm=>Ink.Charm,Signature.Fey=>Ink.Daze,_=>Ink.Gold
                };
                var destination=steal?p:top;
                float f=Mathf.SmoothStep(0,1,t*1.9f);
                var center=Vector3.Lerp(from,destination,f);
                for(int side=-1;side<=1;side+=2){
                    var q=center+Facing(90+t*244)*(.52f*side*fade);
                    q.z+=.4f*Mathf.Sin(Mathf.PI*f);
                    Stamp(q,star,.59f*pulse,.66f*pulse,side*17);
                }
                if(t>.45f)Stamp(destination,charm||steal?Ink.Sigil:Ink.Halo,pulse,pulse,t*122);
                if(kind==Signature.Indomitable)Stamp(p+Vector3.forward*t,Motifs.Push,1.7f*pulse,.83f*pulse);
                break;
            case Signature.Opportunity:case Signature.Polearm:case Signature.WarCast:
                // A short opening marker on the attacker. No wound or weapon
                // graphic. The native melee verb can still miss.
                float yaw=(from-p).sqrMagnitude<.01f?0:(from-p).AngleFlat();
                for(int i=0;i<(kind==Signature.Polearm?2:1);i++){
                    var q=p+Facing(yaw)*(.48f+.54f*t-.27f*i);
                    Stamp(q,kind==Signature.WarCast?Ink.Sigil:Motifs.Push,.78f*pulse,.52f*pulse,yaw);
                }
                break;
            case Signature.Mark:
                DrawQuarry(p,.43f+.83f*fade,pulse);
                break;
            case Signature.Critical:case Signature.Fatal:
                bool fatal=kind==Signature.Fatal;
                for(int side=-1;side<=1;side+=2){
                    var q=p+Facing(45*side)*(.3f*fade);
                    Stamp(q,fatal?Ink.Sickle:Ink.Gold,.53f*pulse,(fatal?2.7f:1.92f)*pulse,45*side);
                }
                break;
            case Signature.PsiStrike:
                for(int i=0;i<3;i++){
                    var size=2.8f*Mathf.Clamp01(fade-.15f*i);
                    Stamp(p,Ink.Sigil,size,size,t*134+i*22);
                }
                break;
            case Signature.PsychicBlade:
                float direction=(from-p).sqrMagnitude<.01f?45:(p-from).AngleFlat();
                Stamp(p+Facing(direction)*(t-.56f),Ink.Sickle,.62f*pulse,2.12f*pulse,direction);
                break;
            case Signature.Stun:
                for(int i=0;i<4;i++){
                    var q=Facing(i*90+t*240);
                    q.z*=.32f;
                    Stamp(top+q*.55f,Ink.Gold,.44f*pulse,.58f*pulse,t*90);
                }
                break;
            case Signature.Smite:
                float fall=Mathf.Min(t*3,1f);
                var qBlade=p+Vector3.forward*(.78f+(1-fall)*2.4f);
                Stamp(qBlade,Ink.Sword,.83f*pulse,2.6f*pulse,180);
                if(fall>=1)Stamp(p,Ink.Gold,3.3f*pulse,1.45f*pulse);
                break;
            case Signature.Stop:case Signature.Tumble:
                var feet=p-Vector3.forward*.42f;
                Stamp(feet,Ink.Grip,2*pulse,.63f*pulse);
                Stamp(feet+Vector3.forward*fade,Ink.Down,1.12f*pulse,.85f*pulse);
                break;
            case Signature.Majesty:case Signature.Intercede:case Signature.Stone:case Signature.BladeSong:
                // An adjacent protector braces on the near edge of the victim.
                var guard=kind==Signature.Intercede?Vector3.Lerp(p,from,.38f):p;
                Stamp(guard,kind==Signature.Stone?Ink.Halo:Ink.Armor,2.1f*pulse,2.1f*pulse,60*t);
                for(int i=-2;i<=2;i++){
                    var q=guard+Facing(32*i)*(.67f+.25f*t);
                    var token=kind switch{
                        Signature.BladeSong=>Motifs.Tune,Signature.Majesty=>Ink.Gold,
                        Signature.Intercede=>Ink.Arc,_=>Motifs.Push
                    };
                    Stamp(q,token,.41f*pulse,.74f*pulse,32*i);
                }
                break;
            case Signature.Rime:case Signature.Thunder:case Signature.Ember:case Signature.Acid:case Signature.Wither:
                bool fire=kind==Signature.Ember;
                for(int i=0;i<7;i++){
                    float b=i*360f/7;
                    var q=p+Facing(b)*(.25f+t*(kind==Signature.Thunder?1.45f:.7f));
                    if(fire)q.z+=.6f*t;
                    Stamp(q,kind switch{Signature.Ember=>Ink.Fire,Signature.Acid=>Ink.Life,Signature.Wither=>Ink.Sickle,_=>Ink.Arc},
                        kind==Signature.Acid?.53f*fade:fire?.42f*fade:.2f*fade,.85f*pulse,
                        fire?12*i-36:kind==Signature.Thunder?b+90:b);
                }
                break;
            default:
                DrawOath(kind,p,t,pulse);
                break;
        }
    }

    internal static void DrawQuarry(Vector3 p,float radius,float size){
        p.y=AltitudeLayer.MoteOverhead.AltitudeFor();
        for(int i=0;i<4;i++){
            var q=p+Facing(i*90)*radius;
            Stamp(q,Motifs.Push,.42f*size,.38f*size,i*90+180);
        }
    }

    [StaticConstructorOnStartup]
    static class OathArt
    {
        // A pair of curved leaf blades. Taper both ends and keep the vein
        // brighter so individual leaves stay legible at ordinary map zoom.
        internal static readonly Material Leaf=Ink.Bake(new Color(.35f,1f,.33f),(x,y)=>{
            float blade=Mathf.Max(0,1-y*y);
            float d=Mathf.Abs(x+.18f*blade);
            return Mathf.Clamp01((blade*.68f-d)*10)*(.77f+.83f*Mathf.Clamp01(1-7*d));
        },48);
    }

    static void DrawOath(Signature kind,Vector3 p,float t,float pulse){
        float rise=Mathf.SmoothStep(0,1,Mathf.Min(1,t*3));
        var center=p+Vector3.forward*(.8f*rise-.4f);
        if(kind==Signature.Vengeance){
            for(int side=-1;side<=1;side+=2)
                for(int i=0;i<5;i++){
                    float b=(33+i*11)*side;
                    var q=center+Facing(b)*(.65f+i*.16f)*rise;
                    Stamp(q,Ink.Sword,.33f*pulse,(2.34f-i*.23f)*pulse,b);
                }
        }else if(kind==Signature.Elder){
            // The oath grows like a laurel, leaving the pawn visible between
            // the branches. The restraint icon would read as a debuff here.
            for(int side=-1;side<=1;side+=2)
                for(int i=0;i<6;i++){
                    float u=(i+.5f)/6;
                    float bud=Mathf.SmoothStep(0,1,(t*3-u)*2)*pulse;
                    if(bud<=.01f)continue;
                    float arc=side*(154-133*u);
                    var leaf=center+Facing(arc)*(1.12f+.25f*rise);
                    Stamp(leaf,OathArt.Leaf,.62f*bud,1.13f*bud,arc-side*(65+13*Mathf.Cos(i+t*6)));
                }
        }else{
            var mark=kind switch{
                Signature.Marid=>Ink.Wisp,
                Signature.Legend=>Motifs.Push, _=>Ink.Flash
            };
            for(int i=0;i<10;i++){
                float b=i*36+t*78;
                var q=p+Facing(b)*(.42f+rise*.94f);
                Stamp(q,mark,.72f*pulse,(kind==Signature.Nimbus?2.46f:1.36f)*pulse,
                    kind==Signature.Marid?b+90:b);
            }
        }
        Stamp(center,kind==Signature.Marid?Ink.Shield:Ink.Halo,2*pulse,2*pulse,120*t);
    }
}
