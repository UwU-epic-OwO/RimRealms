using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeAlphaPowers(Action<bool,string> check){
        if(!ModsConfig.IsActive("sarg.alphaanimals"))return;
        var p=Caster;
        int ready=wyrmReady,change=changeReady;
        var map=p.Map;
        var cell=GenRadial.RadialCellsAround(p.Position,12,false).First(c=>c.DistanceToSquared(p.Position)>=9 &&
            c.InBounds(map) && c.Standable(map) && !c.Fogged(map) && c.GetFirstPawn(map)==null &&
            GenSight.LineOfSight(p.Position,c,map,true));
        try{
            foreach(var (id,ticks) in new[]{("AA_EngorgedTentacularAberration",40),("AA_Behemoth",60),("AA_UnblinkingEye",100)}){
                if(!ResolveTransformation("shapechange",p,id)){check(false,"Enter "+id);continue;}
                var hp=form.vitality;
                form.vitality-=3;
                TickAlphaForm(ticks);
                check(form.vitality==hp-2 && AlphaPowerFor(FormRace)!=null,"Borrowed vitality only "+id);
                TickAlphaForm(1000);
                check(form.vitality==hp,"Natural recovery cap "+id);
                EndForm();
            }
            if(ResolveTransformation("shapechange",p,"Hare")){
                form.vitality=4;
                changeReady=0;
                check(ChangeShape("AA_Behemoth"),"Enter behemoth after injury");
                form.vitality=2;
                TickAlphaForm(1000);
                check(form.vitality==4,"Changing bodies cannot regenerate earlier damage");
                EndForm();
            }else check(false,"Enter hare");
            foreach(string id in new[]{"AA_UnblinkingEye","AA_Mantrap","AA_GreenGoo","AA_RedGoo"}){
                var foe=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDef.Named("Muffalo"),TestFormEnemy(),
                    tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,fixedBiologicalAge:5f));
                try{
                    GenSpawn.Spawn(foe,cell,map);
                    p.stances.SetStance(new Stance_Mobile());
                    wyrmReady=0;
                    var entered=ResolveTransformation("truePoly",p,id);
                    var shot=AlphaShot(AlphaBody(FormRace));
                    check(entered && AlphaReady(shot) && AlphaTarget(shot,foe),
                        "Valid hostile for "+id);
                    check(entered && AlphaFormCommand()!=null &&
                        !AlphaFormAttack(p) && AlphaFormAttack(foe),"Borrowed ranged attack "+id);
                    if(id is "AA_GreenGoo" or "AA_RedGoo")
                        check(foe.Dead || foe.health.hediffSet.HasHediff(HediffDefOf.ToxicBuildup),"Venom delivered "+id);
                    p.stances.SetStance(new Stance_Mobile());
                    check(wyrmReady==PowerTick+360 && !AlphaFormAttack(foe),"Shared cooldown "+id);
                }finally{
                    EndForm();
                    if(foe.Spawned)foe.DeSpawn();
                }
            }
            check(AssumeInnateForm("AA_UnblinkingEye",600) && AlphaFormCommand()==null,"Innate form cannot inherit caster commands");
        }finally{
            ClearForms();
            wyrmReady=ready;
            changeReady=change;
            p.stances.SetStance(new Stance_Mobile());
        }
    }
}
