using System;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeBarkskin(Action<bool,string> check){
        var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
            tile:Caster.Map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,fixedBiologicalAge:25));
        GenSpawn.Spawn(p,CellFinder.RandomClosewalkCellNear(Caster.Position,Caster.Map,7),Caster.Map);
        try{
            p.apparel.DestroyAll();
            var c=p.GetComp<OriginComp>();
            var torso=p.RaceProps.body.corePart;
            var head=p.RaceProps.body.AllParts.First(b=>b.def==BodyPartDefOf.Head);
            var sharp=StatDefOf.ArmorRating_Sharp;
            float rating=Barkskin.Rating(sharp);
            var ce=ExtendedArmor.Enabled;
            float Skin(BodyPartRecord part,float original=0)=>Barkskin.Floor(p,part,sharp,original,ce);
            check(Skin(torso)==0,"No skin armor before Barkskin");
            c.CastBoon("barkskin",p,2);
            check(c.BarkskinActive && c.BoonFactor("IncomingDamageFactor")==1 &&
                c.BoonFactor("StaggerDurationFactor")==.5,"Barkskin replaces general damage resistance");
            check(rating>0 && Skin(torso)==rating && Skin(head)==rating && Skin(head,rating+1)==rating+1,
                "Skin floor preserves stronger natural protection");
            if(ce){
                var type=AccessTools.TypeByName("CombatExtended.ArmorUtilityCE");
                var direct=AccessTools.DeclaredMethod(type,"GetAfterArmorDamage");
                var ambient=AccessTools.DeclaredMethod(type,"GetAmbientPostArmorDamage");
                float Cut(float ap){
                    var hit=new DamageInfo(DamageDefOf.Cut,24,ap,-1,Caster,torso);
                    return ((DamageInfo)direct.Invoke(null,new object[]{hit,p,torso,false,false,false})).Amount;
                }
                check(Cut(.01f)<Cut(20f*rating),"CE skin checks penetration");
                check((float)ambient.Invoke(null,new object[]{36f,0f,StatDefOf.ArmorRating_Heat,p,torso})<36f,
                    "CE ambient heat checks Barkskin");
            }else{
                float Cut(float ap){
                    var cut=DamageDefOf.Cut;
                    return ArmorUtility.GetPostArmorDamage(p,24,ap,torso,ref cut,out _,out _);
                }
                check(Enumerable.Range(0,100).Any(i=>Cut(0)<24) && Cut(20*rating)==24,
                    "Vanilla skin checks penetration");
            }
            var plate=(Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_PlateArmor"),ThingDefOf.Plasteel);
            p.apparel.Wear(plate);
            check(Skin(torso)==0 && Skin(head)==rating,"Better armor suppresses the floor only where worn");
            foreach(var b in c.boons)if(b.id=="barkskin")b.end=PowerTick;
            check(!c.BarkskinActive && Skin(head)==0,"Barkskin expires without leaving armor behind");
            if(RimDndMod.Settings.mode!=WorldMode.Neutral){
                c.build=new Progression{XP=355000};
                for(int i=1;i<=3;i++)
                    if(!c.build.Take(PathClass.Sorcerer,c.build.NeedsTraining(PathClass.Sorcerer)?
                        c.build.AvailableTrainings(PathClass.Sorcerer)[0]:"","",i==3?"Draconic":""))
                        throw new Exception("Draconic training "+i);
                c.heroUntil=new(){[PathClass.Sorcerer]=PowerTick+600};
                float Scales(int cha){
                    c.origin=new Block{Kind="Test",Base=new[]{10,10,10,10,10,cha}};
                    c.origin.Combine();c.Invalidate();
                    return Skin(head)/rating;
                }
                check(Math.Abs(Scales(10)-.7f)<.001f && Math.Abs(Scales(20)-1.2f)<.001f,"Draconic armor follows Charisma");
                c.CastBoon("barkskin",p,2);
                check(Math.Abs(Scales(10)-1f)<.001f && Math.Abs(Scales(20)-1.2f)<.001f,"Only the stronger skin applies");
            }
        }finally{if(!p.Destroyed)p.Destroy();}
    }
}
