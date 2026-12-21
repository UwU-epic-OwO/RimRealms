using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using UnityEngine;

namespace RimDND;

// Keep the victim still without changing stun immunity or overwriting a Sequester.
public sealed partial class StillTime
{
    internal const int ExecutionTicks=54;
    sealed class Sentence : IExposable {
        internal Pawn victim,author;
        internal int due;
        public Sentence(){}
        public void ExposeData(){
            Scribe_References.Look(ref victim,"victim");
            Scribe_References.Look(ref author,"author");
            Scribe_Values.Look(ref due,"due");
        }
    }
    List<Sentence> sentences;
    void ExposeSentences(){
        if(Scribe.mode==LoadSaveMode.Saving && sentences==null)return;
        Scribe_Collections.Look(ref sentences,"rrSentences",LookMode.Deep);
        if(Scribe.mode!=LoadSaveMode.PostLoadInit || sentences==null)return;
        sentences.RemoveAll(s=>s?.victim==null);
        foreach(var s in sentences)LockUntil(s.due);
    }
    void LockUntil(int due){
        ClockHooks.RequireTickFilter();
        latest=Math.Max(latest,due+1);
    }
    bool Condemned(Pawn victim){
        foreach(var s in sentences)if(s.victim==victim)return true;
        return false;
    }
    internal void Condemn(Pawn victim,Pawn author){
        sentences??=new();
        if(Condemned(victim))return;
        int due=GenTicks.TicksGame+ExecutionTicks;
        LockUntil(due);
        sentences.Add(new Sentence{victim=victim,author=author,due=due});
        CombatFeedback.Play(BattleCue.Reap,victim.DrawPos,map);
    }
    internal void FinishSentences(int now){
        for(int i=sentences.Count-1;i>=0;i--){
            var s=sentences[i];
            var p=s.victim;
            if(p==null || p.Dead || p.Destroyed){sentences.RemoveAt(i);continue;}
            if(now<s.due)continue;
            sentences.RemoveAt(i);
            p.GetComp<OriginComp>()?.Reap(s.author);
        }
        if(sentences.Count==0)sentences=null;
    }
    void DrawSentences(){
        foreach(var s in sentences){
            var p=s.victim;
            if(p?.Spawned!=true || p.Map!=map || p.Dead || p.Position.Fogged(map) || p.IsPsychologicallyInvisible())continue;
            UltimateArt.Scythe(p.DrawPos,Mathf.Clamp01(1-(s.due-GenTicks.TicksGame)/(float)ExecutionTicks));
        }
    }
}

public sealed partial class OriginComp
{
    internal void Reap(Pawn author){
        // Vitality was evaluated at release. A new ward can still intercept the blow.
        if(deathEnd>PowerTick){
            deathEnd=0;
            if(Caster.Spawned)Cue(BattleCue.Block);
            return;
        }
        if(Caster.Spawned)Caster.Map.GetComponent<SpellBursts>().Cut(Caster.DrawPos);
        ClearForms();
        Caster.Kill(new DamageInfo(NecroticDamage,100,0,-1,author));
    }
    int visionBloom;
    void OpenEyes(){
        visionBloom=PowerTick+210;
        Cue(BattleCue.Vision);
    }
    void DrawEyes(){
        UltimateArt.Eyes(Caster.DrawPos,PowerTick,visionBloom-PowerTick);
    }
}
