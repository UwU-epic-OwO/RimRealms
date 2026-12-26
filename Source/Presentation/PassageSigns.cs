using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

// Capture visible endpoints, plus the individual barriers crossed by Passwall.
// Never draw a trail through unseen rooms or hold a pawn past dismissal.
public sealed partial class SpellBursts
{
    enum PassageArt { Mist, Fold, Grove, Brass, Flame, Shade, Dawn, Ice, Door, Portal, Planes, Stone, Rope, Parcel, Pull }
    readonly record struct Passage(IntVec3 Cell,PassageArt Art,int Started,int Life,bool Closing,bool Grand,
        string Spirit=null,float Yaw=0,bool Barrier=false);
    const int PassageLimit=48;
    readonly List<Passage> passages=new();
    static PassageArt Motif(string id)=>id switch{
        "rrGiantGift" or "misty" or "phantom" or "unseen" or "familiar"=>PassageArt.Mist,
        "passwall"=>PassageArt.Stone,"ropeTrick"=>PassageArt.Rope,
        "telekinesis"=>PassageArt.Pull,"instantSummons" or "secretChest"=>PassageArt.Parcel,
        "door" or "greatGate"=>PassageArt.Door,"gate" or "circle"=>PassageArt.Portal,
        "planarShift" or "refugePlane" or "teleport"=>PassageArt.Planes,
        "warBond" or "earth" or "construct" or "steel"=>PassageArt.Brass,
        "treeStep" or "branches" or "beast" or "fey" or "insect" or "treeStride" or "viaPlants"=>PassageArt.Grove,
        "fiend" or "dragon"=>PassageArt.Flame,
        "shadowStep" or "soulBlink" or "animate" or "createUndead" or "aberration"=>PassageArt.Shade,
        "recallWord" or "celestial" or "steed" or "resurrection"=>PassageArt.Dawn,
        "simulacrum"=>PassageArt.Ice,
        _=>PassageArt.Fold
    };
    static BattleCue PassageCue(PassageArt art)=>art switch{
        PassageArt.Brass=>BattleCue.Forge,PassageArt.Flame=>BattleCue.Roar,
        PassageArt.Ice=>BattleCue.IceDouble,PassageArt.Shade=>BattleCue.Curse,
        PassageArt.Dawn=>BattleCue.Grace,PassageArt.Grove=>BattleCue.Heal,
        PassageArt.Stone=>BattleCue.RaiseWall,PassageArt.Parcel=>BattleCue.Temper,
        PassageArt.Pull=>BattleCue.Drag,PassageArt.Planes=>BattleCue.Unfold,
        _=>BattleCue.Refraction
    };
    internal static bool VisibleTraveller(Thing thing)=>thing?.Spawned==true &&
        (thing is not Pawn p || (p.GetComp<OriginComp>()?.ShowMotion??!p.IsPsychologicallyInvisible()));

    static void Sign(Map map,IntVec3 cell,string id,bool closing,bool audible,bool grand,bool summon=false,
        float yaw=0,bool barrier=false){
        if(map==null || map!=Find.CurrentMap || WorldRendererUtility.WorldRendered || !cell.InBounds(map) || cell.Fogged(map))return;
        var art=Motif(id);
        if(audible){
            var cue=!closing?(summon?SummonCue(id,art):id=="greatGate"?BattleCue.Unfold:PassageCue(art)):id switch{
                "refugePlane"=>BattleCue.Undertone,"circle"=>BattleCue.Refraction,"simulacrum"=>BattleCue.Break,_=>BattleCue.Release
            };
            CombatFeedback.Play(cue,cell.ToVector3Shifted(),map,particles:false);
        }
        if(!Find.CameraDriver.CurrentViewRect.ExpandedBy(3).Contains(cell))return;
        var list=map.GetComponent<SpellBursts>().passages;
        if(list.Count>=PassageLimit)return;
        int life=summon?(closing?34:grand?58:44):grand?58:art switch{
            PassageArt.Rope or PassageArt.Door=>49,PassageArt.Stone=>44,PassageArt.Mist=>28,_=>35
        };
        list.Add(new(cell,art,GenTicks.TicksGame,life,closing,grand,summon?id:null,yaw,barrier));
    }

    internal static void Manifest(Thing body,string id,bool closing=false,bool audible=true){
        if(VisibleTraveller(body))
            Sign(body.Map,body.Position,id,closing,audible,id is "dragon" or "celestial" or "fiend" or "resurrection" or "createUndead",
                IsSummonSign(id));
    }
    internal static void Cross(Map map,IntVec3 from,IntVec3 to,string id,bool audible){
        if(map==null || map!=Find.CurrentMap || WorldRendererUtility.WorldRendered || from==to ||
            !from.InBounds(map) || !to.InBounds(map))return;
        bool grand=audible && id is "teleport" or "greatGate" or "planarShift" or "viaPlants";
        var delta=to-from;
        float yaw=new Vector3(delta.x,0,delta.z).AngleFlat();
        Sign(map,from,id,true,false,grand,yaw:yaw);
        Sign(map,to,id,false,audible,grand,yaw:yaw);
        if(id!="passwall" || delta.x!=0 && delta.z!=0)return;
        var step=new IntVec3(System.Math.Sign(delta.x),0,System.Math.Sign(delta.z));
        int distance=System.Math.Abs(delta.x)+System.Math.Abs(delta.z);
        for(int i=1;i<distance;i++){
            var c=from+step*i;
            if(!c.Fogged(map) && PasswallBarrier(c.GetEdifice(map)))
                Sign(map,c,id,false,false,false,yaw:yaw,barrier:true);
        }
    }
    internal static void GatePair(Map map,IntVec3 near,IntVec3 far,bool closing=false){
        Sign(map,near,"gate",closing,false,true);
        Sign(map,far,"gate",closing,true,true);
    }
    internal static void CircleAt(Map map,IntVec3 cell,bool closing=false)=>Sign(map,cell,"circle",closing,true,true);
    internal static void PhaseOut(Map map,IntVec3 cell,bool audible)=>Sign(map,cell,"refugePlane",true,audible,audible);

    void DrawPassages(bool visible){
        if(passages.Count==0)return;
        int now=GenTicks.TicksGame;
        var view=visible?Find.CameraDriver.CurrentViewRect.ExpandedBy(3):default;
        for(int i=passages.Count-1;i>=0;i--){
            var sign=passages[i];
            int age=now-sign.Started;
            if(age<0 || age>=sign.Life){
                passages[i]=passages[passages.Count-1];
                passages.RemoveAt(passages.Count-1);
            }else if(visible && view.Contains(sign.Cell) && !sign.Cell.Fogged(map)){
                DrawPassage(sign,(float)age/sign.Life);
            }
        }
    }
    static void DrawPassage(Passage sign,float t){
        var p=sign.Cell.ToVector3Shifted();
        p.y=AltitudeLayer.MoteOverheadLow.AltitudeFor();
        if(sign.Spirit!=null){
            DrawCalling(p,sign,t);
            return;
        }
        float phase=sign.Closing?1f-t:t;
        float glow=Mathf.Sin(Mathf.PI*t);
        float size=sign.Grand?1.45f:1f;
        float spread=(.35f+.88f*phase)*size;
        float spin=phase*114f;
        if(DrawRift(p,sign,t,phase,glow,size))return;
        bool gold=sign.Art is PassageArt.Dawn or PassageArt.Brass or PassageArt.Flame;
        var seal=gold?Ink.Halo:sign.Art==PassageArt.Grove?Ink.Life:Ink.Sigil;
        var spark=sign.Art switch{
            PassageArt.Brass=>Ink.Sword,PassageArt.Flame=>Ink.Fire,PassageArt.Shade=>Ink.Daze,
            PassageArt.Dawn=>Ink.Gold,PassageArt.Grove=>Ink.Sickle,_=>Ink.Arc
        };
        var basePoint=p+Vector3.back*.34f;
        Stamp(basePoint,seal,2*spread,spread*glow,0f);
        if(sign.Grand)Stamp(basePoint,seal,2.54f*spread,1.22f*spread*glow,-5f);
        int count=sign.Grand?10:6;
        for(int i=0;i<count;i++){
            float a=i*360f/count+spin;
            var delta=Facing(a);
            delta.z*=.52f;
            bool shatter=sign.Closing && sign.Art==PassageArt.Ice;
            var star=basePoint+delta*(shatter?1.97f*t:spread);
            star.z+=(shatter?glow:phase)*size*(i%2==0?.65f:1.25f);
            Stamp(star,spark,.33f*glow,.88f*glow,sign.Art==PassageArt.Grove?a:20f*delta.x);
        }
        if(sign.Art is PassageArt.Fold or PassageArt.Ice)
            Stamp(p,Ink.Shield,1.3f*glow,2.46f*glow,phase*12f-6f);
    }
}
