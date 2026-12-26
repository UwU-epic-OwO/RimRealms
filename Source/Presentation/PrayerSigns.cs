using RimWorld.Planet;
using UnityEngine;
using Verse;
using Ink=RimDND.OriginComp.StatusInk;
using static RimDND.OriginComp;

namespace RimDND;

public sealed partial class SpellBursts
{
    // Capture the visible destination before applying damage. A fatal hit can
    // despawn the target, but the effect still belongs at the point of impact.
    internal readonly record struct PrayerPoint(Map Map,Vector3 Position)
    {
        internal void Play(string id,bool applied=true,bool audible=true){
            if(Map==null || Map!=Find.CurrentMap || WorldRendererUtility.WorldRendered)return;
            BattleCue cue=!applied?BattleCue.Block:id switch{
                "armor" or "falseLife"=>BattleCue.Raise,
                "haste"=>BattleCue.Haste,
                "hold"=>BattleCue.Shackle,
                "enfeeble" or "drain" or "chill" or "blight" or "inflict"=>BattleCue.Curse,
                "lifePrayer" or "drainHeal"=>BattleCue.Heal,
                "food"=>BattleCue.Creation,
                _=>BattleCue.Grace
            };
            CombatFeedback.Play(cue,Position,Map,audible,particles:!applied || id is not ("armor" or "falseLife"));
            if(!applied || !Find.CameraDriver.CurrentViewRect.ExpandedBy(2).Contains(Position.ToIntVec3()))return;
            var fx=Map.GetComponent<SpellBursts>();
            switch(id){
                case "sacred":case "guiding":fx.Add(Kind.Radiance,Position,28);break;
                case "inflict":case "drain":case "blight":case "chill":fx.Add(Kind.Wither,Position,34);break;
                case "hold":fx.Add(Kind.Shackles,Position,49);break;
                case "guidance":case "bless":fx.Blessing(Position,1);break;
                case "deathWard":case "holyAura":fx.Blessing(Position,6);break;
            }
        }
    }

    internal static PrayerPoint PrayerAt(Pawn target)=>target?.GetComp<OriginComp>()?.ShowMotion==true
        ?new(target.Map,target.DrawPos):default;

    static void DrawPrayer(Part part,float t){
        var p=part.Point;
        float fade=1f-t, rise=Mathf.Sin(t*Mathf.PI);
        if(part.Type==Kind.Radiance){
            // The shaft retracts into the seal as the last rays sweep outward.
            Stamp(p+Vector3.forward*(1.16f*fade),Ink.Flash,.77f*fade,4.2f*fade);
            Stamp(p,Ink.Halo,2.5f*rise,1.19f*rise,8*fade);
            for(int i=0;i<5;i++){
                float a=72*i+18*t;
                Stamp(p+Facing(a)*(1.4f-t*.87f)*t*2,Ink.Gold,.18f*fade,.93f*fade,a);
            }
        }else if(part.Type==Kind.Wither){
            // Reverse the motion for a necrotic hit. Three sickles draw inward.
            for(int i=0;i<3;i++){
                float a=i*120+116*t;
                Stamp(p+Facing(a)*(1.32f*fade),Ink.Sickle,.57f*rise,1.02f*rise,a+60);
            }
        }else{
            for(int side=-1;side<=1;side+=2){
                float angle=side*(38+22*fade);
                Stamp(p+Vector3.right*(side*fade*fade*.66f),Ink.Grip,1.91f*rise,.39f*rise,angle);
            }
            Stamp(p,Ink.Armor,.52f*rise,.6f*rise);
        }
    }
}
