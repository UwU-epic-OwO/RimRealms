using System;
using System.Linq;
using RimWorld;
using Verse;
using UnityEngine;

namespace RimDND;

public sealed partial class OriginComp
{
    int poisonWardEnd;
    internal bool PoisonWard => poisonWardEnd > PowerTick;

    // Only explicitly supported Core conditions are eligible. A mod's negative
    // mood, genes, dependencies and medical records aren't generic debuffs.
    static bool Acute(Hediff h) => h.def.defName is
        "FoodPoisoning" or "ToxicBuildup" or "WoundInfection" or "Flu" or "Animal_Flu" or
        "Plague" or "Animal_Plague" or "Malaria" or "SleepingSickness" or "GutWorms" or
        "MuscleParasites" or "LungRot" or "Blindness" or "HearingLoss";
    static bool Lasting(Hediff h) => h.def.defName is
        "BadBack" or "Frail" or "Cataract" or "Dementia" or "Alzheimers" or "Asthma" or
        "HeartArteryBlockage" or "Carcinoma" or "Hypothermia" or "Heatstroke";
    static bool Remedy(string id,Hediff h)
    {
        if(h.def.defName=="RR_Contagion")return id is "antidote" or "restore" or "heal" or "massHeal";
        if(h is Hediff_MissingPart || Hardware(h) || h.def.modContentPack?.IsCoreMod!=true ||
            h.Part!=null && !NaturalPath(h.pawn.health.hediffSet,h.Part))return false;
        if(h is Hediff_Injury scar)
            return id=="greater" && scar.Part!=null && scar.def.injuryProps!=null &&
                scar.def.everCurableByItem && scar.IsPermanent();
        return id switch{
            "antidote"=>h.def.defName is "FoodPoisoning" or "ToxicBuildup",
            "restore"=>Acute(h),
            "greater"=>Lasting(h),
            "heal" or "massHeal"=>Acute(h) || h.def.defName=="BloodLoss",
            _=>false
        };
    }

    static Hediff[] Remedies(string id,Pawn p)=>p.health.hediffSet.hediffs
        .Where(h=>Remedy(id,h)).OrderByDescending(h=>h.IsLethal || h.IsAnyStageLifeThreatening())
        .ThenByDescending(h=>h.Severity).ThenBy(h=>h.loadID).ToArray();

    static void ClearRemedies(string id,Pawn p)
    {
        foreach(var h in Remedies(id,p))
            if(p.health.hediffSet.hediffs.Contains(h) && Remedy(id,h))p.health.RemoveHediff(h);
    }

    // The targeter shows exactly one intended treatment. Anchor that choice by
    // load ID so another doctor finishing it cannot silently redirect a cast.
    void AimRemedy(string id,int rank)
    {
        Pawn last=null;
        int selected=-1;
        var targets=new TargetingParameters{
            canTargetSelf=true,canTargetPawns=true,canTargetBuildings=false,
            validator=t=>ManualTarget(id,t.Thing)
        };
        TargetSpell(id,targets,t=>{
            if(t.Thing is Pawn p)OrderCast(id,rank,p,remedy:p==last?selected:-1);
        },t=>{
            if(t.Thing is not Pawn p || !ManualTarget(id,p))return;
            var options=Remedies(id,p);
            if(options.Length==0)return;
            int i=last==p?Array.FindIndex(options,h=>h.loadID==selected):-1;
            if(i<0)i=0;
            if(options.Length>1 && Event.current.type==EventType.KeyDown && Event.current.keyCode==KeyCode.Tab){
                i=(i+1)%options.Length;
                Event.current.Use();
            }
            last=p;
            var h=options[i];
            selected=h.loadID;
            string part=h.Part==null?"":" · "+h.Part.Label;
            string hint=options.Length>1?$"   {i+1}/{options.Length}  [Tab]":"";
            GenUI.DrawMouseAttachment(null,"RR_TreatCondition".Translate(h.Label.ToString()+part+hint));
        });
    }
}

// A normal stat part keeps fallout and venom on the vanilla resistance path.
public sealed class PoisonWardPart : StatPart
{
    bool Applies(StatRequest req)=>req.Thing is Pawn p && RimDndMod.Included(p) &&
        p.GetComp<OriginComp>()?.PoisonWard==true;
    public override void TransformValue(StatRequest req,ref float val){
        if(Applies(req) && val<1f)val+=(1f-val)*.5f;
    }
    public override string ExplanationPart(StatRequest req)=>Applies(req)?"Protection from Poison   ×50% remaining exposure":null;
}
