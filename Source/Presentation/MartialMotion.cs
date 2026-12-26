using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

internal enum Motion { Slip, Bind, Turn, Ambush, Hammer, Fury, Flurry, Palm, Guard, Thrust, Frenzy, Radiant, Counter }

public sealed partial class OriginComp
{
    // Never expose an invisible attacker by drawing a line back to them.
    internal bool ShowMotion=>VisibleStatus && !Veiled && !HiddenFromSearch;
    void Respond(Motion kind,Thing source=null,bool audible=true,bool glancing=false)=>
        SpellBursts.MotionAt(kind,Caster,source,audible,glancing);
    void Contact(Motion kind,Pawn victim)=>SpellBursts.MotionAt(kind,victim,Caster);
    void MartialLabel(string text,Color? tint=null,bool priority=false){
        if(!ShowMotion || WorldRendererUtility.WorldRendered ||
           !Find.CameraDriver.CurrentViewRect.ExpandedBy(1).Contains(Caster.Position))return;
        // Colored rolls and concentration warnings go before routine hit riders.
        Caster.Map.GetComponent<SpellBursts>().Caption(Caster,DisplayText.Get(text),tint,priority || tint.HasValue);
    }
}

public sealed partial class SpellBursts
{
    // Arrange short combat messages in screen space. World-space motes overlap
    // at low zoom, and their independent drift can cross even at high zoom.
    const int CaptionLimit=24, CaptionTicks=84;
    readonly record struct Note(Pawn Subject,Vector3 Position,string Text,int Tick,Color? Tint=null,bool Priority=false);
    readonly record struct Anchor(int PawnId,Vector2 At);
    readonly List<Note> notes=new();
    Rect[] occupied;
    Anchor[] anchors;

    internal void Caption(Pawn pawn,string text,Color? tint=null,bool priority=false){
        int now=GenTicks.TicksGame;
        for(int i=notes.Count-1;i>=0 && now-notes[i].Tick<=30;i--)
            if(notes[i].Subject==pawn && notes[i].Text==text && (notes[i].Priority || !priority))return;
        if(notes.Count==CaptionLimit){
            int discard=0;
            while(discard<notes.Count && notes[discard].Priority)discard++;
            if(discard==notes.Count && !priority)return;
            notes.RemoveAt(discard==notes.Count?0:discard);
        }
        notes.Add(new(pawn,pawn.DrawPos,text,now,tint,priority));
    }

    // A single pawn can have several riders on one attack. Keep a second
    // line for important outcomes and leave space for native combat motes.
    static bool RoomForCaption(Anchor[] visible,int count,int id,Vector2 point,bool priority){
        int same=0,near=0;
        for(int i=0;i<count;i++){
            if(visible[i].PawnId==id && ++same>=(priority?2:1))return false;
            var delta=visible[i].At-point;
            if(Mathf.Abs(delta.x)<90 && Mathf.Abs(delta.y)<58 && ++near>=(priority?4:2))return false;
        }
        return true;
    }

    static bool PlaceCaption(Rect[] used,int count,ref Rect cell){
        // Newest beside the pawn. Lift older labels up to three rows.
        for(int row=0;row<4 && cell.y>=0;row++){
            int j=0;
            while(j<count && !used[j].Overlaps(cell))j++;
            if(j==count){used[count]=cell;return true;}
            cell.y-=cell.height+1;
        }
        return false;
    }

    public override void MapComponentOnGUI(){
        if(notes.Count==0 || map!=Find.CurrentMap || WorldRendererUtility.WorldRendered ||
            Event.current.type!=EventType.Repaint)return;
        var font=Text.Font;
        var anchor=Text.Anchor;
        var color=GUI.color;
        try{
            Text.Font=GameFont.Tiny;
            Text.Anchor=TextAnchor.MiddleCenter;
            int count=0;
            occupied??=new Rect[CaptionLimit];
            anchors??=new Anchor[CaptionLimit];
            for(int pass=0;pass<2;pass++)
            for(int i=notes.Count-1;i>=0;i--){
                var n=notes[i];
                if(n.Priority!=(pass==0))continue;
                int age=GenTicks.TicksGame-n.Tick;
                if(age<0 || age>=CaptionTicks || n.Subject.Map!=map || MeleeAppearance.Captured(n.Subject) ||
                    n.Subject.GetComp<OriginComp>()?.ShowMotion!=true || n.Position.ToIntVec3().Fogged(map))continue;
                var point=UI.MapToUIPosition(n.Position);
                if(point.x<0 || point.x>UI.screenWidth || point.y<0 || point.y>UI.screenHeight)continue;
                if(!RoomForCaption(anchors,count,n.Subject.thingIDNumber,point,n.Priority))continue;
                var size=Text.CalcSize(n.Text);
                float width=size.x+8,height=size.y+2;
                // Keep room for the focus diamond and native headgear at high zoom.
                float top=UI.MapToUIPosition(n.Position+Vector3.forward*1.62f).y;
                var r=new Rect(Mathf.Clamp(point.x-width*.5f,0,UI.screenWidth-width),
                    Mathf.Min(top,point.y-32)-height-age*.12f,width,height);
                if(!PlaceCaption(occupied,count,ref r))continue;
                anchors[count++]=new(n.Subject.thingIDNumber,point);
                float alpha=Mathf.Clamp01((CaptionTicks-age)/30f);
                Widgets.DrawBoxSolid(r,new Color(.05f,.04f,.03f,.68f*alpha));
                var tint=n.Tint??new Color(1,.95f,.82f);
                tint.a*=alpha;
                GUI.color=tint;
                Widgets.Label(r,n.Text);
                GUI.color=color;
            }
        }finally{Text.Font=font;Text.Anchor=anchor;GUI.color=color;}
    }

    // An event marks an exchange, not a second damage event. It owns no jobs,
    // saved deadlines or pawn offsets. Pause freezes the motion on its current frame.
    readonly record struct Exchange(Motion Kind,Pawn Pawn,Vector3 Point,float Angle,int Tick,int Life,bool Audible,bool Glancing,bool Compact=false);
    readonly List<Exchange> exchanges=new();
    internal int LiveExchanges=>exchanges.Count;

    // AngleFlat, pawn rotations and Stamp use north as zero yaw. Verse's
    // FromAngleFlat uses east as zero, so convert before placing accents.
    internal static Vector3 Facing(float yaw)=>Vector3Utility.FromAngleFlat(yaw-90f);

    // Keep a slot for a defensive response in a crowded melee. Suppressing
    // an accent never suppresses a different rider's shape on the same hit.
    bool AcceptExchange(Motion kind,Pawn subject,int now,ref bool audible){
        if(exchanges.Count>=48)return false;
        var point=subject.DrawPos;
        int heard=0,nearby=0;
        for(int i=exchanges.Count-1;i>=0;i--){
            var recent=exchanges[i];
            int age=now-recent.Tick;
            if(age>8)break;
            if(age<0)continue;
            if(recent.Pawn==subject && recent.Kind==kind && age<=6)return false;
            if(!recent.Audible)continue;
            if(age==0 && recent.Pawn==subject)audible=false;
            if((recent.Point-point).sqrMagnitude<=25f)nearby++;
            heard++;
        }
        bool defense=kind is Motion.Bind or Motion.Turn or Motion.Slip;
        if(heard>=(defense?4:3) || nearby>=(defense?3:2))audible=false;
        return true;
    }

    internal static void MotionAt(Motion kind,Pawn subject,Thing other=null,bool audible=true,bool glancing=false){
        if(subject?.Spawned!=true || subject.Map!=Find.CurrentMap || WorldRendererUtility.WorldRendered ||
           subject.GetComp<OriginComp>()?.ShowMotion!=true ||
           !Find.CameraDriver.CurrentViewRect.ExpandedBy(2).Contains(subject.Position) ||
           MeleeAppearance.Captured(subject))return;
        var map=subject.Map;
        var fx=map.GetComponent<SpellBursts>();
        int now=GenTicks.TicksGame;
        if(!fx.AcceptExchange(kind,subject,now,ref audible))return;
        bool known=other!=null && other.Spawned && other.Map==map && !other.Position.Fogged(map) &&
            (other is not Pawn p || p.GetComp<OriginComp>()?.ShowMotion==true && !MeleeAppearance.Captured(p));
        var pos=subject.DrawPos;
        float angle=known && other.Position!=subject.Position?(other.DrawPos-pos).AngleFlat():subject.Rotation.AsAngle;
        int life=kind switch{Motion.Fury=>49,Motion.Palm=>42,Motion.Flurry=>23,
            Motion.Thrust or Motion.Frenzy or Motion.Counter=>16,Motion.Radiant=>21,_=>29};
        bool compact=MeleeAppearance.HasSwing(subject) || known && other is Pawn fighter && MeleeAppearance.HasSwing(fighter);
        fx.exchanges.Add(new(kind,subject,pos,angle,now,life,audible,glancing,compact));
        bool contact=kind is Motion.Flurry or Motion.Palm or Motion.Hammer or Motion.Ambush or Motion.Frenzy or Motion.Radiant;
        if(!contact || known && other is Pawn){
            var actor=contact?(Pawn)other:subject;
            MartialPose.Begin(kind,actor,Facing(angle)*(contact?-1:1),known?(other.DrawPos-pos).MagnitudeHorizontal():1,now);
        }
        if(!audible)return;
        var cue=kind switch{
            Motion.Slip or Motion.Thrust=>BattleCue.Slip,
            Motion.Bind=>BattleCue.Bind,Motion.Turn=>BattleCue.Turn,
            Motion.Hammer or Motion.Palm=>BattleCue.Hammer,
            Motion.Fury=>BattleCue.Roar,Motion.Ambush=>BattleCue.Ambush,
            Motion.Frenzy=>BattleCue.Flurry,Motion.Radiant=>BattleCue.Turn,Motion.Counter=>BattleCue.Bind,
            Motion.Guard=>BattleCue.Guard,_=>BattleCue.Flurry
        };
        CombatFeedback.Play(cue,pos,map);
    }

    [StaticConstructorOnStartup]
    static class Steel
    {
        // A hard leading edge, soft fringe and tapered tips. Bake once, never per frame.
        static float Sweep(float x,float y){
            float width=Mathf.Max(0,1-x*x);
            float d=(y+.48f-1.18f*x*x)/(.026f+.107f*width);
            return (1.8f/(1+d*d)+.32f/(1+d*d*.06f))*Mathf.Min(1,width*3.4f);
        }
        static float Edge(float x,float y)=>Mathf.Clamp01((1-y*y)*2.5f)/(1+140*x*x);
        internal static readonly Material Wind=Ink.Bake(new Color(.22f,1f,.93f),Sweep),
            Blade=Ink.Bake(new Color(1,.86f,.47f),Sweep),
            Vein=Ink.Bake(new Color(.99f,.21f,.07f),Sweep),
            Ghost=Ink.Bake(new Color(.78f,.55f,1),Sweep),
            EdgeLight=Ink.Bake(new Color(1,.98f,.85f),Edge);
        internal static readonly Color[] Shadow={new(.3f,1f,.89f,.68f),new(.23f,.73f,1f,.5f),new(.59f,.37f,1f,.35f),new(.57f,.33f,.94f,.19f)};
    }

    void DrawExchanges(bool visible){
        if(exchanges.Count==0 && notes.Count==0)return;
        int now=GenTicks.TicksGame;
        for(int i=notes.Count-1;i>=0;i--){
            int age=now-notes[i].Tick;
            if(age<0 || age>=CaptionTicks || notes[i].Subject.Map!=map)notes.RemoveAt(i);
        }
        for(int i=exchanges.Count-1;i>=0;i--){
            var e=exchanges[i];
            int age=now-e.Tick;
            if(age>=e.Life || age<0 || !e.Pawn.Spawned || e.Pawn.Map!=map){
                exchanges.RemoveAt(i);
                continue;
            }
            if(!visible)continue;
            var cell=e.Point.ToIntVec3();
            if(!cell.InBounds(map) || cell.Fogged(map) || e.Pawn.GetComp<OriginComp>() is not OriginComp comp ||
                !comp.ShowMotion || MeleeAppearance.Captured(e.Pawn) || (e.Pawn.DrawPos-e.Point).sqrMagnitude>6.25f){
                exchanges.RemoveAt(i);
                continue;
            }
            if(!Find.CameraDriver.CurrentViewRect.ExpandedBy(2).Contains(cell))continue;
            float t=(float)age/e.Life, fade=1-t, pop=Mathf.Sin(Mathf.PI*Mathf.Pow(t,.67f));
            float a=e.Angle;
            var axis=Facing(a);
            var side=new Vector3(axis.z,0,-axis.x);
            var pt=e.Point;
            if(e.Compact){
                // Follow a small recoil, never a teleport or a dash to another
                // cell. The actor pose is applied separately by the pawn renderer.
                var point=e.Pawn.DrawPos+MeleeAppearance.BodyOffset(e.Pawn);
                var at=point.ToIntVec3();
                if((point-pt).sqrMagnitude<=1.44f && at.InBounds(map) && !at.Fogged(map) &&
                    (at==cell || GenSight.LineOfSight(cell,at,map,true)))pt=point;
            }
            pt.y=AltitudeLayer.MoteOverhead.AltitudeFor();
            switch(e.Kind){
                case Motion.Slip:
                    // A glancing cut and a lateral recoil. The original stays visible and takes half damage.
                    if(!e.Compact && !comp.HasForm && comp.PortraitSource==null && !e.Pawn.Downed &&
                       (e.Pawn.DrawPos-e.Point).sqrMagnitude<1.44f){
                        for(int k=2;k>=0;k--){
                            var echo=e.Point+side*((.46f+k*.33f)*pop)-axis*(.17f*pop);
                            var c=echo.ToIntVec3();
                            if(!c.InBounds(map) || c.Fogged(map) || !c.Standable(map) ||
                               !GenSight.LineOfSight(e.Point.ToIntVec3(),c,map,true))continue;
                            echo.y-=.016f+.003f*k;
                            SpellPortrait.Draw(e.Pawn,echo,e.Pawn.Rotation,Steel.Shadow[Mathf.Min(3,k+(int)(t*3))]);
                        }
                    }
                    if(e.Compact){
                        // Dodge streaks keep an animator's moving hands and
                        // weapon on its only real body.
                        for(int k=1;k<=2;k++)
                            Stamp(pt+side*pop*(.36f*k)-axis*(k*.17f),Steel.Wind,.93f*fade,.41f*pop,a-90);
                    }
                    Stamp(pt-axis*(t-.23f)*1.7f,Steel.EdgeLight,.31f*fade,1.96f*fade,a);
                    Stamp(pt+side*pop*.75f,Steel.Wind,1.69f*fade,.63f*pop,a-90);
                    break;
                case Motion.Bind:
                case Motion.Turn:
                    bool parry=e.Kind==Motion.Bind;
                    var guard=pt+axis*(.43f+.19f*pop);
                    if(parry){
                        bool armed=e.Pawn.equipment?.Primary!=null;
                        float length=(e.Compact || armed ? .89f : 1.46f)*fade;
                        Stamp(guard,Steel.EdgeLight,.76f*fade,length,a+53-16*t);
                        Stamp(guard,Steel.EdgeLight,.76f*fade,length,a-53+16*t);
                    }else{
                        Stamp(guard+side*t,Steel.Wind,2.12f*fade,1.09f*fade,a+145+93*t);
                        Stamp(guard+side*t*.8f,Steel.Wind,1.69f*fade,.7f*fade,a+180+93*t);
                    }
                    // A broken arc with an inward streak means some damage
                    // passed the guard. A full stop fans sparks outwards.
                    float flash=(e.Glancing?.76f:1.35f)*fade;
                    Stamp(guard,parry?Ink.Gold:Ink.Speed,flash,flash);
                    if(e.Glancing)Stamp(guard-axis*(1.3f*t),Steel.EdgeLight,.39f*fade,1.45f*fade,a);
                    for(int k=-3;k<=3;k++){
                        if(e.Glancing && k>0)continue;
                        float b=a+k*29;
                        Stamp(guard+Facing(b)*(1.55f*(1-fade*fade)),parry?Ink.Gold:Ink.Speed,.16f*fade,.65f*fade,b);
                    }
                    break;
                case Motion.Fury:
                case Motion.Hammer:
                    bool rage=e.Kind==Motion.Fury;
                    float radius=(rage?1.26f:.91f)*(1-fade*fade*fade);
                    for(int k=0;k<8;k++){
                        float b=45*k+13;
                        var pos=pt+Facing(b)*radius;
                        if(rage)pos.z+=t*.68f;
                        Stamp(pos,Ink.Rage,.49f*fade,(k%2==0?1.2f:.8f)*fade,rage?15-k*4:b);
                    }
                    for(int k=-1;k<=1;k+=2)
                        Stamp(pt+side*(k*radius*.64f),Steel.Vein,1.89f*fade,1.05f*pop,a-90*k);
                    if(!rage)Stamp(pt,Steel.EdgeLight,.79f*fade,2.24f*fade,a+14);
                    break;
                case Motion.Ambush:
                    Stamp(pt+side*(t-.27f),Steel.Ghost,(e.Compact?1.28f:2.46f)*fade,.93f*fade,a+52+43*t);
                    Stamp(pt,Steel.EdgeLight,.72f*fade,(e.Compact?1.24f:2.56f)*fade,a+54);
                    Stamp(pt,Ink.Daze,.94f*fade,.94f*fade);
                    break;
                case Motion.Guard:
                case Motion.Palm:
                    bool palm=e.Kind==Motion.Palm;
                    for(int k=0;k<3;k++){
                        float b=120*k+t*130;
                        Stamp(pt+Facing(b)*(palm?1.22f*fade:.78f),palm?Steel.Ghost:Steel.Blade,
                            1.43f*fade,.7f*fade,b+180);
                    }
                    if(palm)Stamp(pt,Ink.Daze,1.26f*pop,1.26f*pop);
                    break;
                case Motion.Thrust:
                    Stamp(pt-axis*(.72f*fade),Steel.EdgeLight,.52f*fade,1.8f*fade,a);
                    break;
                case Motion.Counter:
                    if(e.Compact){
                        // A short gold and violet wake behind the avenger.
                        // The melee provider owns the swing and any contact.
                        var wake=pt-axis*(.31f+.27f*fade);
                        Stamp(wake,Steel.Blade,.93f*fade,.54f*pop,a);
                        Stamp(wake-axis*.26f,Steel.Ghost,.68f*fade,.41f*pop,a);
                        break;
                    }
                    // A counter was launched. Show a return arc on the avenger
                    // even if the weapon later misses or the victim blocks it.
                    Stamp(pt+axis*(.52f+.31f*pop),Steel.Blade,1.87f*fade,.94f*pop,a+140+80*t);
                    Stamp(pt+axis*(.74f*pop),Steel.Ghost,1.17f*fade,.61f*pop,a+140+80*t);
                    break;
                case Motion.Frenzy:
                case Motion.Radiant:
                    // A single contact flares, with no follow-up blade or projectile.
                    bool holy=e.Kind==Motion.Radiant;
                    var contact=pt+axis*.29f;
                    for(int k=0;k<5;k++){
                        float b=holy?72*k+18:a+110+35*k;
                        var spark=contact+Facing(b)*(.17f+.64f*(1-fade*fade));
                        Stamp(spark,holy?Ink.Gold:Ink.Rage,.21f*fade,.86f*fade,b);
                    }
                    if(holy)Stamp(contact,Ink.Halo,1.28f*pop,1.28f*pop,a+95*t);
                    else if(!e.Compact)Stamp(contact,Steel.Vein,1.33f*fade,.54f*pop,a+180);
                    break;
                case Motion.Flurry:
                    for(int k=0;k<3;k++){
                        float u=(age-2-7*k)/7f;
                        if(u<0 || u>=1)continue;
                        // Three short contacts just ahead of the alternating fists.
                        var strike=pt+side*(k==1?-.095f:.14f)+axis*(.25f-.27f*u);
                        if(!e.Compact)Stamp(strike,Steel.Wind,.62f*(1-u),.42f*(1-u),a+(k-1)*27);
                        Stamp(strike,Ink.Speed,.32f*(1-u),.73f*(1-u),a);
                    }
                    break;
            }
        }
    }
}
