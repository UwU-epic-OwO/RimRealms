using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;
using UnityEngine;
using Unity.Collections;

namespace RimDND;

public sealed partial class SpellStructure
{
    internal string saying,guise="fey";
    internal Pawn listener;
    internal int when,imageDC;
    internal bool sprung;
    internal List<int> believers=new(),disbelievers=new(),retry=new();
    internal bool Landscape=>ward is "hallucinatoryTerrain" or "mirageArcane";
    void ExposeIllusion(){
        Scribe_Values.Look(ref saying,"rrWords");
        Scribe_Values.Look(ref guise,"rrGuise","fey");
        Scribe_Values.Look(ref when,"rrTrigger");
        Scribe_Values.Look(ref sprung,"rrSprung");
        Scribe_Values.Look(ref imageDC,"rrImageDC");
        Scribe_References.Look(ref listener,"rrListener");
        Scribe_Collections.Look(ref believers,"rrBelievers",LookMode.Value);
        Scribe_Collections.Look(ref disbelievers,"rrDisbelievers",LookMode.Value);
        Scribe_Collections.Look(ref retry,"rrRetries",LookMode.Value);
        believers??=new();disbelievers??=new();retry??=new();
    }
    static readonly string[] Triggers={"Hostiles","Visitors","Colonists","Anyone"};
    internal bool Responds(Pawn p)=>when switch{
        0=>p.HostileTo(Faction.OfPlayer),
        1=>p.Faction!=Faction.OfPlayer && !p.HostileTo(Faction.OfPlayer) && p.RaceProps.Humanlike,
        2=>p.IsFreeNonSlaveColonist,_=>true};
    public override IEnumerable<Gizmo> GetGizmos(){
        foreach(var g in base.GetGizmos())yield return g;
        Command_Action Button(string label,string description,Action use)=>new Command_Action{
            defaultLabel=DisplayText.Get(label),defaultDesc=DisplayText.Get(description),icon=DivineArt.Icon(69),groupable=false,action=use};
        if(ward=="guardsWards")yield return Button(trigger==0?"Ward · slow":"Ward · halt","Switch between a constant slowing field and a Wisdom save against immobilization every 6 seconds.",()=>trigger=1-trigger);
        if(ward=="magicMouth" || ward=="programmedIllusion" && !sprung)
            yield return Button("Trigger · "+Triggers[when],"Cycle through hostiles, visitors, colonists and anyone.",()=>when=(when+1)%4);
        if(ward=="programmedIllusion" && !sprung)
            yield return Button("Image · "+(guise=="simulacrum"?author?.LabelShort:guise),"Change the apparition’s appearance.",()=>guise=guise switch{"fey"=>"dragon","dragon"=>"fiend","fiend"=>"simulacrum",_=>"fey"});
        if(ward=="magicMouth"){
            yield return Button("Set message",saying??"Write the words this mouth will speak.",()=>Find.WindowStack.Add(new MouthText(this)));
            yield return Button(listener?.LabelShort??"Whole colony","Choose a listener. A personal message appears over the listener on this map.",()=>{
                var choices=new List<FloatMenuOption>{new(DisplayText.Get("Whole colony"),()=>listener=null)};
                foreach(var p in Map.mapPawns.FreeColonistsSpawned)choices.Add(new FloatMenuOption(p.LabelShort,()=>listener=p));
                Find.WindowStack.Add(ChoiceMenu.Create(choices));
            });
        }
        if(ward=="projectImage")yield return Button("Scout","Inspect the image’s visible foes.",()=>{
            if(!Spawned)return;
            var targets=Nearby(12).Where(p=>p.HostileTo(Faction.OfPlayer) && !p.IsPsychologicallyInvisible() &&
                p.GetComp<OriginComp>()?.HiddenFromSearch!=true).Select(p=>new FloatMenuOption(p.LabelShort,()=>CameraJumper.TryJumpAndSelect(p))).ToList();
            if(targets.Count==0)targets.Add(new FloatMenuOption(DisplayText.Get("All is quiet."),()=>{}));
            Find.WindowStack.Add(ChoiceMenu.Create(targets));
        });
    }
    internal Pawn[] Nearby(int radius)=>GenRadial.RadialDistinctThingsAround(Position,Map,radius,true).OfType<Pawn>()
        .Where(p=>p.Spawned && !p.Dead && !p.Downed && !p.Position.Fogged(Map) && GenSight.LineOfSight(Position,p.Position,Map,true)).ToArray();
    sealed class MouthText:Window{
        readonly SpellStructure rune;
        string words;
        public MouthText(SpellStructure a){rune=a;words=a.saying??"";doCloseX=true;forcePause=true;}
        public override Vector2 InitialSize=>new(510,170);
        public override void DoWindowContents(Rect rect){
            Widgets.Label(new Rect(0,0,400,28),DisplayText.Get("Magic Mouth · spoken message"));
            words=Widgets.TextField(new Rect(0,35,rect.width,34),words,100);
            if(Widgets.ButtonText(new Rect(0,83,160,32),DisplayText.Get("Bind message"))){
                rune.saying=words.Trim().Replace("<","").Replace(">","");
                Close();
            }
        }
    }
    public override void DrawGUIOverlay(){
        base.DrawGUIOverlay();
        if(!OriginComp.ImageSpell(ward) || Landscape || ward=="programmedIllusion" && !sprung)return;
        GenMapUI.DrawThingLabel(this,guise=="simulacrum"?author?.LabelShort??"Phantom":guise.CapitalizeFirst(),Color.cyan);
    }
}

public sealed partial class OriginComp
{
    SpellStructure focusedImage;
    bool Misleading=>controlId=="mislead" && focusedImage?.Spawned==true && Caster.LastAttackTargetTick<=focusedImage.alert;
    internal static bool ImageSpell(string id)=>id is "minorIllusion" or "silentImage" or "majorImage" or "mislead" or "programmedIllusion" or "projectImage" or "hallucinatoryTerrain" or "mirageArcane";
    void CreateImage(SpellStructure a){
        a.imageDC=SpellDC(a.ward);
        a.guise=a.ward switch{
            "minorIllusion"=>"fey","silentImage"=>"fiend","majorImage"=>"dragon",
            _=>"simulacrum"
        };
        if(ControlConcentration(a.ward)){
            EndConcentration();
            focusedImage=a;
            controlId=a.ward;
            controlEnd=a.expires;
            if(a.ward=="mislead"){a.alert=Caster.LastAttackTargetTick;CancelEnemyAim();}
        }
    }
    static void PulseImage(SpellStructure a){
        var id=a.ward;
        int now=PowerTick,radius=WardRadius(id);
        var map=a.Map;
        if(id=="projectImage")foreach(var cell in GenRadial.RadialCellsAround(a.Position,radius,true))
            if(cell.InBounds(map) && cell.Fogged(map) && GenSight.LineOfSight(a.Position,cell,map,true))map.fogGrid.Unfog(cell);
        var group=a.Nearby(a.Landscape?radius+7:radius);
        if(id=="magicMouth"){
            if(a.alert>now)return;
            var found=group.FirstOrDefault(a.Responds);
            if(found==null)return;
            string words=string.IsNullOrWhiteSpace(a.saying)?found.LabelShortCap+" approaches.":a.saying+" · "+found.LabelShort;
            if(a.listener==null)Messages.Message(DisplayText.Get("Magic Mouth · "+words),found,MessageTypeDefOf.NeutralEvent,false);
            else if(a.listener.Spawned && a.listener.Map==map)MoteMaker.ThrowText(a.listener.DrawPos,map,DisplayText.Get(words));
            else return;
            map.GetComponent<SpellBursts>().TriggerSeal(a);
            a.alert=now+1800;
            return;
        }
        if(id=="programmedIllusion" && !a.sprung){
            if(!group.Any(a.Responds))return;
            a.sprung=true;a.expires=now+1800;
            map.GetComponent<SpellBursts>().TriggerSeal(a);
        }
        if(a.Landscape){
            for(int i=0;i<10;i++)FleckMaker.ThrowDustPuff((a.Position+GenRadial.RadialPattern[Rand.Range(0,GenRadial.NumCellsInRadius(radius))]).ToVector3Shifted(),map,1.5f);
        }else FleckMaker.ThrowMicroSparks(a.DrawPos,map);
        int limit=id switch{"minorIllusion"=>1,"majorImage"=>5,_=>int.MaxValue};
        foreach(var p in group){
            if(!p.HostileTo(Faction.OfPlayer) || p.InMentalState || p.GetComp<OriginComp>() is not OriginComp target ||
                target.OraclePierces || !p.health.capacities.CapableOf(PawnCapacityDefOf.Sight))continue;
            int key=p.thingIDNumber;
            if(a.disbelievers.Contains(key))continue;
            int i=a.believers.IndexOf(key);
            if(i<0 || now>=a.retry[i]){
                if(target.RollSave(a.author?.thingIDNumber??0,a.author?.LabelShort??"Phantom",SaveAbility(id)??Ability.INT,a.imageDC,WardLabel(id),i>=0,spell:true)){
                    a.disbelievers.Add(key);
                    if(i>=0){a.believers.RemoveAt(i);a.retry.RemoveAt(i);}
                    continue;
                }
                if(i<0){a.believers.Add(key);a.retry.Add(now+target.RetryTicks);}
                else a.retry[i]=now+target.RetryTicks;
            }
            if(a.Landscape){
                if(!p.Position.InHorDistOf(a.Position,radius))continue;
                p.stances?.stagger.StaggerFor(75,.5f);
                if(id=="mirageArcane")target.blindEnd=Math.Max(target.blindEnd,now+75);
            }else if(!p.stances.FullBodyBusy && p.TryStartAttack(a)){
                if(--limit==0)break;
            }
            if(!a.Spawned)return;
        }
    }
}
