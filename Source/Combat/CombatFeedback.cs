using System;
using RimWorld;
using Verse;
using Verse.Sound;
using UnityEngine;

namespace RimDND;

// Base damage before equipment, body part selection and vanilla injury resolution.
public sealed partial class OriginComp
{
    internal const int ShieldCapacity=48, RayDamage=18;
    int GuardDex => Math.Max(0,((Read()?.Scores[1]??10)-10)/2);
    int ParryPower => 3*PrecisionPower+2*GuardDex;
    int DeflectPower => 15+Build.Rank(PathClass.Monk)+GuardDex;
    static int ParryMinimum(float amount)=>amount>=20?1:amount>=12?2:amount>=5?3:4;
    int lastWardSound=-100;
    void Cue(BattleCue cue,bool audible=true)
    {
        if(Caster.Spawned)CombatFeedback.Play(cue,Caster.DrawPos,Caster.Map,audible);
    }
}

internal enum BattleCue { Focus,Kindle,Cast,Impact,Raise,Block,Break,Guard,Parry,Strike,Dash,Grace,Heal,Fury,Haste,Release,Frost,Storm,Venom,Forge,Creation,Freeze,Resume,Detonate,Curse,Prism,Ray,Refraction,IceDouble,ClockTick,ClockTock,Thunder,Drone,Reap,Vision,Exhale,Gale,FireStorm,Descent,FlameStrike,Dawn,Sunburst,Infall,Bombardment,Slip,Bind,Turn,Ambush,Hammer,Roar,Flurry,Unfold,Glimpse,Undertone,Temper,MeteorShard,Shackle,Drag,Sever,Inspire,Discord,Flare,Recover,Volley,Rend,Voltage,Knell,Rebirth,Sprout,RaiseWall,Oracle }

// No gameplay timers or charges live here. Each cue uses Core assets, including on a DLC-free install.
internal static partial class CombatFeedback
{
    static readonly Color Ice=new(.25f,.84f,1f),Gold=new(1f,.78f,.24f),Ember=new(1f,.29f,.05f),
        Mint=new(.22f,1f,.65f),Violet=new(.71f,.5f,1f);
    internal static (string sound,Color tint,float size,int sparks,float volume,float pitch) Style(BattleCue cue)=>cue switch {
        BattleCue.Rebirth=>("RimRealms_Rebirth",Gold,0,0,1,1),
        BattleCue.Sprout=>("RimRealms_Sprout",Mint,0,0,1,1),
        BattleCue.RaiseWall=>("RimRealms_RaiseWall",Gold,0,0,1,1),
        BattleCue.Oracle=>("RimRealms_Oracle",Violet,0,0,1,1),
        BattleCue.Volley=>("RimRealms_Volley",Violet,0,0,1,1),
        BattleCue.Rend=>("RimRealms_Rend",Mint,0,0,1,1),
        BattleCue.Voltage=>("RimRealms_Voltage",Ice,0,0,1,1),
        BattleCue.Knell=>("RimRealms_Knell",Violet,0,0,1,1),
        BattleCue.Shackle=>("RimRealms_Shackle",Ice,0,0,1,1),
        BattleCue.Drag=>("RimRealms_Drag",Violet,0,0,1,1),
        BattleCue.Sever=>("RimRealms_Sever",Violet,0,0,1,1),
        BattleCue.Inspire=>("RimRealms_Inspire",Gold,0,0,1,1),
        BattleCue.Discord=>("RimRealms_Discord",Ember,0,0,1,1),
        BattleCue.Flare=>("RimRealms_Flare",Gold,0,0,1,1),
        BattleCue.Recover=>("RimRealms_Recover",Mint,0,0,1,1),
        BattleCue.Unfold=>("RimRealms_Unfold",Violet,0,0,1,1),
        BattleCue.Glimpse=>("RimRealms_Glimpse",Gold,0,0,1,1),
        BattleCue.Undertone=>("RimRealms_Undertone",Mint,0,0,1,1),
        BattleCue.Temper=>("RimRealms_Temper",Ice,0,0,1,1),
        BattleCue.Gale=>("RimRealms_Gale",Gold,0,0,1f,1f),
        BattleCue.FireStorm=>("RimRealms_FireStorm",Gold,0,0,1f,1f),
        BattleCue.Descent=>("RimRealms_Descent",Gold,0,0,1f,1f),
        BattleCue.FlameStrike=>("RimRealms_FlameStrike",Gold,0,0,1f,1f),
        BattleCue.Dawn=>("RimRealms_Dawn",Gold,0,0,1f,1f),
        BattleCue.Sunburst=>("RimRealms_Sunburst",Gold,0,0,1f,1f),
        BattleCue.Reap=>("RimRealms_Reap",Violet,0,0,1f,1f),
        BattleCue.Vision=>("RimRealms_Vision",Violet,0,0,1f,1f),
        BattleCue.Exhale=>("RimRealms_Exhale",Ember,0,0,1f,1f),
        BattleCue.Drone=>("RimRealms_Pendulum",Ice,0,0,.8f,1f),
        BattleCue.ClockTick=>("RimRealms_Tick",Ice,.3f,0,1f,1f),
        BattleCue.ClockTock=>("RimRealms_Tick",Ice,.3f,0,1f,.87f),
        BattleCue.Thunder=>("RimRealms_Thunder",Ice,1.55f,14,.87f,1f),
        BattleCue.Refraction=>("RimRealms_Refraction",Ice,1.18f,7,.67f,1f),
        BattleCue.IceDouble=>("RimRealms_IceDouble",Ice,1.68f,14,.85f,1f),
        BattleCue.Forge=>("RimRealms_Forge",Gold,1.35f,9,.8f,.86f),
        BattleCue.Creation=>("EnergyShield_Reset",Violet,1.25f,9,.56f,.77f),
        BattleCue.Freeze=>("RimRealms_Still",Ice,1.85f,16,1f,1f),
        BattleCue.Resume=>("RimRealms_Unwind",Ice,1.35f,10,1f,1f),
        BattleCue.Slip=>("RimRealms_Slip",Mint,0,0,1f,1f),
        BattleCue.Bind=>("RimRealms_Bind",Gold,0,0,1f,1f),
        BattleCue.Turn=>("RimRealms_Turn",Ice,0,0,1f,1f),
        BattleCue.Ambush=>("RimRealms_Ambush",Violet,0,0,1f,1f),
        BattleCue.Hammer=>("RimRealms_Hammer",Ember,0,0,1f,1f),
        BattleCue.Roar=>("RimRealms_Roar",Ember,0,0,1f,1f),
        BattleCue.Flurry=>("RimRealms_Flurry",Mint,0,0,1f,1f),
        BattleCue.Infall=>("RimRealms_Infall",Ember,0,0,1f,1f),
        BattleCue.MeteorShard=>("RimRealms_MeteorShard",Ember,0,0,1f,1f),
        BattleCue.Bombardment=>("RimRealms_Bombardment",Ember,0,0,1f,1f),
        BattleCue.Detonate=>("Explosion_Bomb",Ember,3.6f,23,.88f,.72f),
        BattleCue.Curse=>("RimRealms_Blight",new Color(.83f,.27f,.93f),1.25f,8,1f,1f),
        BattleCue.Prism=>("RimRealms_Refraction",Violet,1.45f,12,.7f,1.15f),
        BattleCue.Ray=>("FireSpew_Resolve",Ember,1.73f,12,.68f,.93f),
        BattleCue.Frost=>("EnergyShield_Reset",Ice,1.15f,10,.57f,1.18f),
        BattleCue.Storm=>("EnergyShield_Broken",Violet,1.35f,13,.65f,1.2f),
        BattleCue.Venom=>("FireSpew_Resolve",new Color(.57f,.95f,.23f),1.12f,9,.54f,.75f),
        BattleCue.Release=>("RimRealms_Unravel",Violet,.6f,3,1f,1f),
        BattleCue.Focus=>("RimRealms_Gather",Violet,.6f,3,1f,1f),
        BattleCue.Kindle=>("Power_OnSmall",Ember,.85f,7,.34f,.86f),
        BattleCue.Cast=>("FireSpew_Resolve",Ember,1.55f,8,.69f,1.14f),
        BattleCue.Impact=>("Explosion_Flame",Ember,1.8f,10,.42f,1.32f),
        BattleCue.Raise=>("RimRealms_Aegis",Ice,1.75f,12,1f,1f),
        BattleCue.Block=>("RimRealms_Repel",Ice,1.2f,6,1f,1f),
        BattleCue.Break=>("RimRealms_Fracture",Ice,1.9f,14,1f,1f),
        BattleCue.Guard=>("Interact_ChargeRifle",Gold,.65f,4,.4f,1.22f),
        BattleCue.Parry=>("Deflect_Metal",Gold,1.7f,13,1f,.9f),
        BattleCue.Strike=>("MeleeMiss_BionicPunch",Gold,1.3f,7,.72f,1.15f),
        BattleCue.Dash=>("Pawn_MeleeDodge",Mint,1.1f,5,.72f,1.1f),
        BattleCue.Grace=>("RimRealms_Benediction",Gold,1.6f,10,1f,1f),
        BattleCue.Heal=>("RimRealms_Mend",Mint,1.2f,7,1f,1f),
        BattleCue.Fury=>("Longjump_Jump",new Color(1f,.09f,.06f),1.9f,12,.78f,.73f),
        BattleCue.Haste=>("RimRealms_Rush",Violet,1.6f,9,1f,1f),
        _=>("Power_OffSmall",Violet,.6f,3,.32f,1.1f)
    };

    // Keep streaks short so an intercepted bolt never appears to burn through cover.
    internal static void Trail(Vector3 from,Vector3 to,Map map,bool ray)
    {
        if(map==null || map!=Find.CurrentMap || !Find.CameraDriver.CurrentViewRect.Contains(from.ToIntVec3()) ||
            !from.ToIntVec3().InBounds(map) || from.ToIntVec3().Fogged(map))return;
        var delta=to-from;
        if(delta.sqrMagnitude<.001f)return;
        if(ray)Stripe(map,from,delta.AngleFlat(),.14f,delta.magnitude*3.1f,Gold);
        Stripe(map,from+delta*.5f,delta.AngleFlat(),ray?.33f:.48f,delta.magnitude*(ray?3.8f:2.2f),new Color(1f,.33f,.06f,.85f));
    }
    static void Stripe(Map map,Vector3 pos,float angle,float width,float length,Color color)
    {
        var data=FleckMaker.GetDataStatic(pos,map,FleckDefOf.LightningGlow,1f);
        data.exactScale=new Vector3(width,1f,length);
        data.rotation=angle;
        data.instanceColor=color;
        map.flecks.CreateFleck(data);
    }

    // A smoke probe can timestamp the actual requests for a synchronized review.
    // Without a partial implementation this call is removed by the compiler.
    static partial void TraceCue(BattleCue cue,float volume,float pitch);
    internal static int SoundSequence {get;private set;}
    internal static void Play(BattleCue cue,Vector3 pos,Map map,bool audible=true,bool particles=true,float gain=1f)
    {
        if(map==null || map!=Find.CurrentMap || !pos.ToIntVec3().InBounds(map) || pos.ToIntVec3().Fogged(map))return;
        var s=Style(cue);
        Rand.PushState(GenTicks.TicksGame*397 ^ pos.GetHashCode() ^ (int)cue);
        try {
            if(audible && DefDatabase<SoundDef>.GetNamedSilentFail(s.sound) is SoundDef sound){
                var info=SoundInfo.InMap(new TargetInfo(pos.ToIntVec3(),map));
                // Local pools (for example ray impacts) already attenuate
                // their own secondary hits. Avoid multiplying two reductions.
                float mix=map.GetComponent<SpellBursts>().CueGain(cue,pos.ToIntVec3());
                info.volumeFactor=s.volume*(gain<1f?Mathf.Min(gain,mix):gain*mix);
                info.pitchFactor=cue==BattleCue.MeteorShard ? .82f+.055f*((pos.ToIntVec3().x*5+pos.ToIntVec3().z*3)%8) : s.pitch;
                if(cue is not (BattleCue.Focus or BattleCue.Release))SoundSequence++;
                sound.PlayOneShot(info);
                TraceCue(cue,info.volumeFactor,info.pitchFactor);
            }
            if(!particles || !Find.CameraDriver.CurrentViewRect.ExpandedBy(2).Contains(pos.ToIntVec3()))return;
            if(s.size<=0)return;
            if(cue is BattleCue.ClockTick or BattleCue.ClockTock)return;
            if(cue is BattleCue.Refraction or BattleCue.IceDouble)
                map.GetComponent<SpellBursts>().Refract(pos,cue==BattleCue.IceDouble);
            if(cue is BattleCue.Heal or BattleCue.Impact or BattleCue.Cast or BattleCue.Ray or BattleCue.Forge or BattleCue.Creation or BattleCue.Curse)
                map.GetComponent<SpellBursts>().Pulse(cue,pos);
            var glow=FleckMaker.GetDataStatic(pos,map,FleckDefOf.LightningGlow,s.size);
            glow.instanceColor=s.tint;
            map.flecks.CreateFleck(glow);
            bool inward=cue is BattleCue.Focus or BattleCue.Kindle or BattleCue.Guard;
            // Bless and Haste can pulse on a whole group. A lens on every pawn
            // magnifies faces and hides the individual halos and speed marks.
            if(s.size>=1.5f && cue is not (BattleCue.Grace or BattleCue.Haste))
                FleckMaker.Static(pos,map,FleckDefOf.PsycastAreaEffect,.85f);
            if(cue==BattleCue.Parry){
                Stripe(map,pos,48,.27f,3.2f,Gold);
                Stripe(map,pos,-48,.27f,3.2f,Color.white);
            }
            bool ward=cue is BattleCue.Raise or BattleCue.Block or BattleCue.Break;
            for(int i=0;i<s.sparks;i++){
                float angle=360f*i/s.sparks;
                var dir=Vector3Utility.FromAngleFlat(angle);
                if(ward)Stripe(map,pos+dir*.72f,angle+90,.2f,1.25f,Ice);
                var spark=FleckMaker.GetDataStatic(pos+dir*(inward ? .92f : .12f),map,FleckDefOf.MicroSparksFast,.68f);
                spark.instanceColor=s.tint;
                spark.velocityAngle=angle+(inward?180:0);
                spark.velocitySpeed=inward?1.65f:s.size*(i%2==0?1.45f:.95f);
                map.flecks.CreateFleck(spark);
            }
        }
        finally {Rand.PopState();}
    }
}
