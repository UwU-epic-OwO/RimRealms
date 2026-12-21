using System;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using static RimDND.ClassWindow;
using C=RimDND.PathClass;

namespace RimDND;

internal sealed partial class CharacterSheet
{
    Vector2 animalScroll;
    string beastFilter="";
    void DrawCompanion(Rect area){
        float x=area.x,y=area.y,w=area.width,h=area.height;
        float split=x+w*.52f,l=split-x-16,r=w-l-38,right=split+22;
        var beast=comp.Companion;
        int rank=comp.Build.Rank(C.Ranger);
        void ActionLine(Rect line,string name,string reason,Action use){
            if(reason==null){
                if(Tab(line,name,false,true))use();
            }else{
                Label(line,name,Style.Muted,false,Mid);
                TooltipHandler.TipRegion(line,DisplayText.Get(reason));
            }
        }
        string Cost()=>comp.CompanionCost switch{0=>"Free", -1=>"No slots",var n=>"Rank "+n+" slot"};
        void Portrait(Pawn animal,Rect rect){
            if(animal.Spawned && !animal.Dead)
                GUI.DrawTexture(rect,PortraitsCache.Get(animal,new Vector2(160,160),Rot4.South,cameraZoom:1.2f));
            else Widgets.ThingIcon(rect,animal.def);
        }
        Label(new(x,y,l,33),beast==null?"Choose a companion":"Primal companion",Gold,true);
        OverviewRule(x,y+37,l);
        if(beast==null){
            var problem=comp.CallProblem;
            ActionLine(new(x,y+46,l,36),"Call spirit wolf   ·   "+Cost(),problem,()=>comp.CallCompanion());
            Label(new(x,y+84,l,26),problem??"Lasts until dismissed or defeated. No upkeep.",problem==null?Paper:Style.Muted);
            Label(new(x,y+119,119,29),"Colony animals",Gold);
            TooltipHandler.TipRegion(new Rect(x+125,y+119,l-125,29),DisplayText.Get("Search by animal name or species."));
            beastFilter=Widgets.TextField(new Rect(x+125,y+119,l-125,29),beastFilter,48);
            var animals=pawn.Map.mapPawns.SpawnedPawnsInFaction(pawn.Faction)
                .Where(p=>comp.CanBond(p) && (p.LabelShort+" "+p.def.label).IndexOf(beastFilter,StringComparison.OrdinalIgnoreCase)>=0)
                .OrderByDescending(p=>pawn.relations?.DirectRelationExists(PawnRelationDefOf.Bond,p)==true)
                .ThenBy(p=>p.LabelShort).ToList();
            var view=new Rect(x,y+156,l,h-156);
            if(animals.Count==0){
                Label(view,comp.BondProblem??"No eligible animals found.",Style.Muted,false,TextAnchor.UpperLeft);
            }else{
                var list=new Rect(0,0,l-18,animals.Count*60);
                Widgets.BeginScrollView(view,ref animalScroll,list);
                try{
                    for(int i=0;i<animals.Count;i++){
                        float top=i*60;
                        if(top+58<animalScroll.y || top>animalScroll.y+view.height)continue;
                        var candidate=animals[i];
                        var row=new Rect(0,top,list.width,57);
                        if(Mouse.IsOver(row))OverviewWash(row,Style.Selected);
                        Portrait(candidate,new(0,top,55,55));
                        Label(new(60,top,list.width-140,27),candidate.LabelShortCap,Paper);
                        bool bonded=pawn.relations?.DirectRelationExists(PawnRelationDefOf.Bond,candidate)==true;
                        Label(new(60,top+25,list.width-135,24),candidate.def.LabelCap+(bonded?" · Bonded":""),Style.Muted);
                        if(Tab(new(list.width-72,top+9,72,35),"Bond",false,true))comp.BondAnimal(candidate);
                    }
                }finally{Widgets.EndScrollView();}
            }
        }else{
            bool local=beast.Spawned && beast.Map==pawn.Map;
            bool spirit=beast is SummonedPawn;
            string state=beast.Dead?"Fallen":beast.GetCaravan()!=null?"In caravan":!local?"Away":beast.Downed?"Downed":
                beast.Drafted?"Drafted":beast.InMentalState?"Mental break":beast.CurJob?.def?.label??"Resting";
            Portrait(beast,new(x,y+46,102,102));
            Label(new(x+110,y+46,l-110,35),beast.LabelShortCap,Paper,true);
            Label(new(x+110,y+83,l-110,26),beast.def.LabelCap,Gold);
            Label(new(x+110,y+111,l-110,26),state.CapitalizeFirst(),Style.Muted);
            if(!beast.Dead){
                float hp=beast.health.summaryHealth.SummaryHealthPercent;
                Label(new(x,y+150,l,26),$"Health    {hp:P0}",Paper);
                OverviewWash(new(x,y+180,l,5),Style.Row);
                OverviewWash(new(x,y+180,l*Mathf.Clamp01(hp),5),Gold);
                ActionLine(new(x,y+202,l*.48f,35),"Select",local?null:"On another map",()=>{
                    Find.Selector.ClearSelection();Find.Selector.Select(beast);CameraJumper.TryJump(beast);
                });
                ActionLine(new(x+l*.52f,y+202,l*.48f,35),comp.Assist?"Assist   ·   On":"Assist   ·   Off",null,comp.ChangeAssist);
                Label(new(x,y+242,l,27),comp.AutoPaused?"Automation paused":"Use Martial for Attack and Heel.",Style.Muted);
                if(h>=370)Label(new(x,y+271,l,26),local && beast.Position.InHorDistOf(pawn.Position,12)
                    ?"Within guarding range":"Outside guarding range",Style.Muted);
            }else{
                ActionLine(new(x,y+166,l,38),"Revive   ·   "+Cost(),comp.ReviveProblem,()=>comp.ReviveCompanion());
                Label(new(x,y+209,l,28),comp.ReviveProblem??"Revive your companion beside its body.",Style.Muted);
            }
            ActionLine(new(x,y+h-46,l,37),spirit?"Dismiss spirit":"Release bond",
                comp.BondProblem??(spirit && !local?"Return to the same map first":null),
                ()=>Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(spirit?
                    "Dismiss this spirit? The next call costs a spell slot.":
                    "Release the Ranger bond? The animal keeps its training and relationships.",()=>comp.ReleaseCompanion(beast))));
        }
        Label(new(right,y,r,33),$"Beast Master   ·   {rank}",Gold,true);
        OverviewRule(right,y+37,r);
        void Benefit(int level,string title,string text){
            int index=level switch{3=>0,7=>1,11=>2,_=>3};
            float stride=(h-48)/4,top=y+46+index*stride;
            Color ink=rank>=level?Gold:Style.Muted;
            Label(new(right,top,38,30),level.ToString(),ink,true,Mid);
            Label(new(right+45,top,r-45,28),title,ink);
            GUI.color=rank>=level?Paper:Style.Muted;
            Text.WordWrap=true;
            Widgets.Label(new Rect(right+45,top+27,r-45,stride-25),DisplayText.Get(text));
            Text.WordWrap=false;GUI.color=Color.white;
        }
        Benefit(3,"Primal Companion",$"+{3*rank}% melee damage. Take 20% less attack damage within 12 cells of a ready Ranger.");
        Benefit(7,"Exceptional Training","Move 25% faster. The Ranger trains animals more reliably.");
        Benefit(11,"Bestial Fury","Recover from melee attacks in half the usual time.");
        Benefit(15,"Share Spells","Share Cure Wounds, Healing Word, Heal and Death Ward in sight within 12 cells.");
    }
}
