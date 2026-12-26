using System;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal bool CanGrantDevXP=>Prefs.DevMode && Active && CanAdvance && !Capped && !LostTraining;

    // The XP bank is separate from today's work and combat totals. Never spend
    // points or choose a class on behalf of the player, even in developer mode.
    static int CreditDevXP(Progression plan,int amount)
    {
        if(amount<=0 || plan.Level<1 || plan.Level>=20)return 0;
        int remaining=Experience.Total(20)-Experience.Total(plan.Level)-plan.XP;
        int grant=Math.Min(amount,Math.Max(remaining,0));
        plan.XP+=grant;
        return grant;
    }

    internal int GrantDevXP(int amount)=>CanGrantDevXP?CreditDevXP(Build,amount):0;

    internal Gizmo DeveloperXP()
    {
        if(!CanGrantDevXP)return null;
        var targets=TraySelection().Where(c=>c.CanGrantDevXP).ToArray();
        if(targets.FirstOrDefault()!=this)return null;
        return new Command_Action
        {
            defaultLabel=DisplayText.Get("DEV: Add XP"),
            defaultDesc=DisplayText.Get("Grant experience to selected classed colonists. Choose their levels in the class planner."),
            icon=FeatureArt.Atlas,iconTexCoords=FeatureArt.UV(FeatureArt.ASI),
            action=()=>Find.WindowStack.Add(new DeveloperXPWindow(targets))
        };
    }

    sealed class DeveloperXPWindow : Window
    {
        readonly OriginComp[] targets;
        string input="300";
        public DeveloperXPWindow(OriginComp[] targets)
        {
            this.targets=targets;
            forcePause=true;
            absorbInputAroundWindow=true;
            doCloseX=true;
            closeOnAccept=false;
        }

        public override Vector2 InitialSize=>new(470,270);
        public override void DoWindowContents(Rect r)
        {
            float w=r.width,half=(w-10)/2;
            string who=targets.Length==1?targets[0].Caster.LabelShortCap.ToString():$"{targets.Length} colonists";
            Widgets.Label(new Rect(0,0,w-30,30),DisplayText.Get("DEV: Add XP  ·  "+who));
            Widgets.Label(new Rect(0,32,w,52),DisplayText.Get("Each colonist receives up to the XP needed for level 20. Choose each new level in the class planner."));
            if(Widgets.ButtonText(new Rect(0,88,half,36),DisplayText.Get("Enough for next level")))Apply(null);
            if(Widgets.ButtonText(new Rect(half+10,88,half,36),DisplayText.Get("Enough for level 20")))Apply(int.MaxValue);
            if(Widgets.ButtonText(new Rect(0,132,half,36),DisplayText.Get("+1,000 XP")))Apply(1000);
            if(Widgets.ButtonText(new Rect(half+10,132,half,36),DisplayText.Get("+10,000 XP")))Apply(10000);
            input=Widgets.TextField(new Rect(0,180,half,36),input);
            if(int.TryParse(input,out int amount) && amount>0)
            {
                if(Widgets.ButtonText(new Rect(half+10,180,half,36),DisplayText.Get("Add custom XP")))Apply(amount);
            }
            else Widgets.Label(new Rect(half+10,186,half,30),DisplayText.Get("Enter a positive whole number."));
        }

        void Apply(int? amount)
        {
            int count=0;
            long total=0;
            foreach(var target in targets)
            {
                int granted=target.GrantDevXP(amount??(target.Build.Cost-target.Build.XP));
                if(granted==0)continue;
                count++;
                total+=granted;
            }
            string result=count==0?DisplayText.Get("No XP needed for that level."):
                (count==1?"RR_GrantXPToOne":"RR_GrantXPToMany").Translate(total.ToString("N0"),count).ToString();
            Messages.Message(result,MessageTypeDefOf.NeutralEvent,false);
            Close();
        }
    }
}
