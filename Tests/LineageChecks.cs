using System;
using System.Linq;
using Verse;
using RimWorld;
namespace RimDND;
public sealed partial class OriginComp
{
    internal void CheckLineage(Action<bool,string> check,Action<string> log){
        string family=HeritageName;
        var menu=Actions().ToArray();
        log("Heritage "+family+" "+string.Join(" ",menu.Select(a=>a.Id)));
        check((menu.Length>0 || family=="Dragonborn" && Caster.abilities.AllAbilitiesForReading.Count(a=>a.def.defName=="FireSpew")==1) && menu.GroupBy(a=>a.Id).All(g=>g.Count()==1),"Unclassed actions "+family);
        if(LineageBook)_=new Spellbook(this);
        foreach(var option in OptionsForFamily(family)){
            chosenFamily=family;chosenPath=option;
            if(family=="Dragonborn" && !ExternalHeritage){
                bool line=option is "Blue" or "Black" or "Silver" or "Brass";
                check(BreathReach==(line?12:9) && ReplacesFire==(option!="Red") &&
                    Actions().Count(a=>a.Id==BreathWeapon)==(option=="Red"?0:1) &&
                    DragonBody.InBreath(new IntVec3(5,0,0),new IntVec3(4,0,2),BreathReach==12)!=line,
                    "Breath source and shape "+option);
            }
            check(HeritageText(family,option).Length>0 && HasHeritage(family) && Lineage(family)==option,
                "Lineage "+family+" "+option);
            if(LineageBook){
                var innate=Pages.Where(p=>LineageSpell(p.id)).ToArray();
                var ids=Actions().Select(a=>a.Id).ToArray();
                log("Innate "+option+" "+string.Join(" ",ids));
                check(innate.Length>0 && innate.All(p=>AvailablePage(SpellLists.Index(p.id)) && Prepared(p.id) && ids.Contains(p.id)),
                    "Unclassed spell tray "+option);
            }
        }
        chosenPath=chosenFamily=null;
        if(family=="Aasimar"){
            var aim=GenRadial.RadialCellsAround(Caster.Position,StructureRange("light"),false).First(c=>StructureAim("light",c));
            check(BeginGround("light",0,aim),"Begin unclassed Light");
            spells.release=PowerTick;
            TickSpells(1);
            check(aim.GetThingList(Caster.Map).Any(t=>t.def==StructureDef("light")),"Unclassed Light places a lamp");
        }
        if(family=="Human")check(ChoosePath(family,"Scholar") && !ChoosePath(family,"Scout") && FolkFactor("ResearchSpeed")==1.2,"One human vocation");
        if(family=="Orc"){
            menu.First(a=>a.Id=="adrenalineRush").Use();
            check(Charges("adrenalineRush",2)==1 && FolkFactor("MoveSpeed")==2,"Unclassed Adrenaline Rush");
        }
        if(family=="Dwarf"){
            menu.First(a=>a.Id=="stonecunning").Use();
            check(FolkFactor("MiningSpeed")==2,"Stonecunning");
        }
        if(family=="Dragonborn")check(ChoosePath(family,"Blue") && ReplacesFire &&
            Caster.abilities.AllAbilitiesForReading.First(a=>a.def.defName=="FireSpew").GetGizmos().Count()==0 &&
            Actions().Count(a=>a.Id=="rrBreathWeapon")==1 && Protection().Factor(DamageFamily.Lightning)==.5f &&
            Protection().Factor(DamageFamily.Fire)==1f,"One blue breath, matching defense");
        if(family=="Dragonborn" && !ExternalHeritage){
            var previous=(origin,build);
            try{
                int dc=BreathDC;
                check(dc==10+SaveMod(Ability.CON) && BreathPower==12 &&
                    Actions().Single(a=>a.Id==BreathWeapon).Description.Contains(dc.ToString()),"Unclassed breath uses CON and displays DC");
                build=new Progression{XP=355000};
                for(int i=1;i<=5;i++)
                    if(!build.Take(PathClass.Ranger,build.NeedsTraining(PathClass.Ranger)?build.AvailableTrainings(PathClass.Ranger)[0]:"",
                        "",i==3?"Beast Master":""))throw new Exception("Dragonborn training "+i);
                Invalidate();
                check(BreathDC==dc+1 && BreathPower==18 && SaveDamage(Caster,Ability.DEX,BreathPower,true)==9 &&
                    SaveDamage(Caster,Ability.DEX,BreathPower,false)==18,"Breath proficiency and half damage at level 5");
                if(RimDndMod.Settings.mode!=WorldMode.Neutral){
                    origin=new Block{Kind="Test",Base=new[]{10,10,16,10,10,10}};
                    origin.Combine();Invalidate();
                    check(BreathDC==14,"Constitution raises breath DC");
                }
            }finally{
                (origin,build)=previous;
                Invalidate();
            }
        }
        if(family=="Tiefling")check(ChoosePath(family,"Abyssal") && Protection().Factor(DamageFamily.Poison)==.5f,"Abyssal resistance");
        if(family is "Elf" or "Goliath" or "Aasimar"){
            TrainRanger(5);
            if(family=="Elf")check(LineageSpell("misty") && GiftCast("misty",2,true)!=null && GiftCast("misty",2,true)==null,"One innate Misty Step");
            if(family=="Goliath"){
                Actions().First(a=>a.Id=="rrGiantSize").Use();
                check(GiantScale>1 && GiantFactor("MeleeDamageFactor")>1,"Large Form at 5");
            }
            if(family=="Aasimar"){
                var revelation=Actions().First(a=>a.Id=="rrRevelation");
                check(revelation.Disabled==null,"Celestial Revelation available · "+revelation.Disabled);
                revelation.Use();
                check(Actions().Any(a=>a.Id=="rrSkyFlight"),"Celestial Revelation");
            }
        }
    }
}
