using System.Collections.Generic;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

public sealed partial class SpellBursts
{
    enum SealStage { Set, Fire, Fold, Contact }
    readonly record struct InscriptionMark(string Id,IntVec3 Cell,IntVec3 Center,SealStage Stage,
        int Anchor,int Start,int Life,IntVec3[] Rim=null);
    readonly List<InscriptionMark> seals=new();

    bool SealInView(IntVec3 cell,int padding=3)=>map==Find.CurrentMap && !WorldRendererUtility.WorldRendered &&
        cell.InBounds(map) && !cell.Fogged(map) && Find.CameraDriver.CurrentViewRect.ExpandedBy(padding).Contains(cell);

    // Separate the cast from the pieces. Four lights share one sound even
    // when some of their individual anchors are outside the camera.
    internal void SealSound(string id,IntVec3 center){
        var cue=id switch{
            "light"=>BattleCue.Glimpse,"daylight"=>BattleCue.Dawn,"dancingLights"=>BattleCue.Unfold,
            "continualFlame"=>BattleCue.Kindle,"windWall"=>BattleCue.Gale,"hallow"=>BattleCue.Grace,
            "tinyHut" or "sanctum"=>BattleCue.Raise,"alarm" or "magicMouth"=>BattleCue.Oracle,
            _ when ImageSpell(id)=>BattleCue.Refraction,_=>BattleCue.Bind
        };
        CombatFeedback.Play(cue,center.ToVector3Shifted(),map,particles:false);
    }

    internal void PlaceSeal(Thing anchor,string id,IntVec3 center){
        int radius=WardRadius(id);
        if(!SealInView(anchor.Position,3+radius))return;
        if(radius>0)TraceWard(id,center,radius);
        IntVec3[] rim=null;
        if(id is "tinyHut" or "windWall" or "hallucinatoryTerrain" or "mirageArcane")
            rim=SpellGeometry.Disc(map,center,radius,rim:true).ToArray();
        AddSeal(new(id,anchor.Position,center,SealStage.Set,anchor.thingIDNumber,GenTicks.TicksGame,
            id is "tinyHut" or "mirageArcane" or "daylight"?85:60,rim));
    }

    internal void TriggerSeal(SpellStructure anchor){
        string id=anchor.ward is "glyph" or "symbol"?anchor.payload??anchor.ward:anchor.ward;
        var cue=id switch{
            "glyph"=>BattleCue.Flare,"symbol"=>BattleCue.Knell,"thunderwave"=>BattleCue.Thunder,
            "magicMissile"=>BattleCue.Volley,"magicMouth"=>BattleCue.Inspire,
            "programmedIllusion"=>BattleCue.Refraction,_=>BattleCue.Discord
        };
        CombatFeedback.Play(cue,anchor.DrawPos,map,particles:false);
        if(!SealInView(anchor.Position,3+WardRadius(anchor.ward)))return;
        ForgetSeal(anchor.thingIDNumber);
        if(anchor.ward is "glyph" or "symbol")TraceWard(anchor.ward,anchor.Position,WardRadius(anchor.ward));
        AddSeal(new(id,anchor.Position,anchor.Position,SealStage.Fire,anchor.thingIDNumber,GenTicks.TicksGame,53));
    }

    internal void RuneContact(IntVec3 center,Pawn victim,string payload){
        if(!SealInView(victim.Position) || !VisiblePatient(victim))return;
        AddSeal(new(payload,victim.Position,center,SealStage.Contact,0,GenTicks.TicksGame,27));
    }

    internal void CloseSeal(SpellStructure anchor){
        string id=anchor.ward??(anchor.def.defName switch{
            "RimRealms_Structure_light"=>"light","RimRealms_Structure_daylight"=>"daylight",
            "RimRealms_Structure_continualFlame"=>"continualFlame","RimRealms_Structure_dancingLights"=>"dancingLights",
            _=>null
        });
        CloseSeal(anchor,id);
    }
    internal void CloseSeal(Thing anchor,string id){
        if(id==null)return;
        // An activated inscription consumes the building on the very same
        // tick. Keep its discharge, without adding a second collapse or cue.
        if(ForgetSeal(anchor.thingIDNumber) || !SealInView(anchor.Position))return;
        AddSeal(new(id,anchor.Position,anchor.Position,SealStage.Fold,anchor.thingIDNumber,GenTicks.TicksGame,32));
    }

    bool ForgetSeal(int anchor){
        for(int i=seals.Count-1;i>=0;i--){
            if(seals[i].Anchor!=anchor)continue;
            if(seals[i].Stage==SealStage.Fire && seals[i].Id is "glyph" or "symbol" or "thunderwave" or "magicMissile")
                return true;
            seals.RemoveAt(i);
        }
        return false;
    }

    void AddSeal(InscriptionMark mark){
        if(seals.Count>=48)seals.RemoveAt(0);
        seals.Add(mark);
    }

    [StaticConstructorOnStartup]
    static class WardInk
    {
        static float Beam(float d)=>Mathf.Clamp01(1.4f-Mathf.Abs(d)*15);
        internal static readonly Material Eye=Ink.Bake(new Color(.52f,.9f,1f),(x,y)=>
            Mathf.Max(Beam(Mathf.Abs(y)-.5f*(1-x*x))*(1-x*x*x*x),Mathf.Clamp01(2-30*(x*x+y*y))),64);
        internal static readonly Material Roof=Ink.Bake(new Color(.55f,.9f,1f),(x,y)=>
            Beam(Mathf.Max(Mathf.Abs(x),y-.12f+Mathf.Abs(x)*.67f)-.68f)*Mathf.Clamp01(7*(.63f+y))+
            Beam(y+.55f)*Mathf.Clamp01(9*(.73f-Mathf.Abs(x))),64);
        internal static readonly Material Rune=Ink.Bake(new Color(1f,.36f,.17f),(x,y)=>
            Beam(Mathf.Abs(x)+Mathf.Abs(y)*.72f-.54f)+Beam(x)*Mathf.Clamp01(6*(.93f-Mathf.Abs(y))),64);
        internal static readonly Material Silk=Ink.Bake(new Color(.43f,.67f,1f),(x,y)=>
            Mathf.Clamp01(1-y*y)*(.34f+.81f*Beam(x+.36f*y*y))*Mathf.Clamp01(1-x*x),64);
    }

    // Walkable anchors remain distinguishable long after the cast finishes.
    internal static void DrawRune(Vector3 p,string id,int seed){
        p.y=AltitudeLayer.BuildingOnTop.AltitudeFor();
        float angle=(GenTicks.TicksGame%720)*.5f+seed%90;
        bool trap=id is "glyph" or "symbol" or "forbiddance" or "guardsWards";
        bool watch=id is "alarm" or "magicMouth" or "programmedIllusion" or "sanctum";
        var mark=trap?WardInk.Rune:watch?WardInk.Eye:id switch{
            "tinyHut"=>WardInk.Roof,"windWall"=>Ink.Wisp,"hallow"=>Ink.Gold,_=>Ink.Sickle
        };
        Stamp(p,trap || id=="hallow"?Ink.Halo:Ink.Sigil,1.32f,1.07f,angle);
        Stamp(p,mark,.82f,.82f);
    }

    void DrawSeals(bool visible){
        if(seals.Count==0)return;
        int now=GenTicks.TicksGame;
        var view=visible?Find.CameraDriver.CurrentViewRect.ExpandedBy(4):default;
        for(int i=seals.Count-1;i>=0;i--){
            var s=seals[i];
            int age=now-s.Start;
            if(age<0 || age>=s.Life){seals[i]=seals[^1];seals.RemoveAt(seals.Count-1);continue;}
            if(!visible || s.Cell.Fogged(map))continue;
            float t=age/(float)s.Life;
            var p=s.Cell.ToVector3Shifted();
            p.y=AltitudeLayer.MoteOverheadLow.AltitudeFor();
            if(s.Rim!=null)DrawPerimeter(s,p,t);
            if(view.Contains(s.Cell))DrawSealMark(s,p,t);
        }
    }

    void DrawPerimeter(InscriptionMark s,Vector3 center,float t){
        bool hut=s.Id=="tinyHut",wind=s.Id=="windWall";
        float f=Mathf.Sin(t*Mathf.PI);
        foreach(var cell in s.Rim){
            if(cell.Fogged(map))continue;
            var p=cell.ToVector3Shifted();
            p.y=center.y;
            var dir=p-center;
            float a=dir.AngleFlat();
            if(hut){
                // Curved ribs rise from the exposed perimeter to the keystone.
                float u=Mathf.SmoothStep(0,1,t);
                var rib=p-dir*u+Vector3.forward*(2.13f*Mathf.Sin(u*1.57f));
                Stamp(rib,WardInk.Silk,.78f*f,2.54f*f,a);
                Stamp(rib,Ink.Gold,.43f*f,.62f*f,a);
            }else if(wind){
                Stamp(p+Facing(a+90)*.36f*f,Ink.Wisp,2.4f*f,1.25f*f,a+15);
            }else{
                float wave=Mathf.Sin(11*t+a*.17f);
                Stamp(p+Vector3.forward*(.58f*wave),Ink.Wisp,2.1f*f,3.6f*f,32*wave);
            }
        }
    }

    static void DrawSealMark(InscriptionMark s,Vector3 p,float t){
        bool fire=s.Stage==SealStage.Fire,closing=s.Stage==SealStage.Fold;
        float u=closing?1-t:t,f=Mathf.Sin(t*Mathf.PI);
        if(s.Stage==SealStage.Contact){
            if(s.Id=="guardsWards"){
                Stamp(p-Vector3.forward*.38f,Ink.Grip,1.33f*f,.93f*f);
                return;
            }
            var from=s.Center.ToVector3Shifted();
            from.y=p.y;
            if(s.Id=="magicMissile"){
                var axis=p-from;
                for(int i=-1;i<=1;i++){
                    var q=Vector3.Lerp(from,p,Mathf.Min(1,3*t))+Facing(axis.AngleFlat()+90)*(.46f*i*Mathf.Sin(Mathf.PI*Mathf.Min(1,3*t)));
                    Stamp(q,Ink.Arc,.52f*f,1.51f*f,axis.AngleFlat());
                }
            }
            Stamp(p,s.Id=="symbol"?Ink.Daze:s.Id=="thunderwave"?Ink.Shield:Ink.Flash,1.54f*f,2.22f*f);
            return;
        }
        if(s.Id is "light" or "dancingLights" or "daylight" or "continualFlame"){
            bool gold=s.Id is "daylight" or "continualFlame";
            if(s.Id=="dancingLights"){
                var from=s.Center.ToVector3Shifted();
                from.y=p.y;
                var side=Facing((p-from).AngleFlat()+90);
                for(int n=0;n<6;n++){
                    float v=Mathf.Clamp01(u*1.8f-n*.062f);
                    var q=Vector3.Lerp(from,p,v)+side*(.7f*Mathf.Sin(v*Mathf.PI));
                    Stamp(q,Ink.Wisp,1.28f*f,.97f*f,n*30);
                }
            }
            int count=s.Id=="daylight"?16:6;
            for(int n=0;n<count;n++){
                float a=n*360f/count+u*98;
                var tip=p+Facing(a)*((count==16?2.72f:1.20f)*u);
                Stamp(tip,gold?Ink.Gold:WorkInk.Shard,.42f*f,(count==16?2.48f:.82f)*f,a);
            }
            return;
        }
        if(ImageSpell(s.Id) && (s.Id!="programmedIllusion" || fire)){
            float size=s.Id is "majorImage" or "mirageArcane"?1.5f:1f;
            for(int side=-1;side<=1;side+=2)for(int j=0;j<8;j++){
                float v=Mathf.Clamp01(1.38f*u-.055f*j);
                float a=side*(54+v*124);
                var q=p+Facing(a)*size*(.63f+1.24f*Mathf.Sin(v*Mathf.PI));
                q.z+=size*(1.42f*v-.67f);
                Stamp(q,j%2==0?WardInk.Silk:WorkInk.Shard,(.59f-.045f*j)*f,1.29f*f,a+40*side);
            }
            Stamp(p-Vector3.forward*.45f,Ink.Sigil,2.6f*f*size,.84f*f*size,u*12);
            return;
        }
        if(s.Id is "alarm" or "magicMouth" or "programmedIllusion" or "sanctum"){
            var eye=p+Vector3.forward*(.63f+u);
            Stamp(eye,WardInk.Eye,2.55f*f,2.19f*f);
            if(fire)for(int j=0;j<3;j++){
                float v=Mathf.Clamp01(1.65f*t-j*.29f);
                Stamp(eye,Ink.Shield,5f*v,2.73f*v*(1-v));
            }
            return;
        }
        if(s.Id is "tinyHut" or "windWall" or "hallow"){
            Stamp(p+Vector3.forward*1.52f*u,s.Id=="tinyHut"?WardInk.Roof:s.Id=="hallow"?Ink.Gold:Ink.Wisp,
                2.7f*f,2.7f*f,0);
            Stamp(p,Ink.Halo,2.75f*f,1.15f*f);
            return;
        }
        Stamp(p,WardInk.Rune,1.49f*f,2.64f*f);
        for(int n=0;n<8;n++){
            float a=n*45+u*88;
            var tip=p+Facing(a)*(fire?2.1f*u:1.55f*(1-u));
            Stamp(tip,s.Id=="symbol"?Ink.Daze:fire?Ink.Gold:WorkInk.Thread,.36f*f,(fire?1.77f:.91f)*f,a);
        }
    }
}
