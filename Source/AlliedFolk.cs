using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimDND;

// Match the provider and its actual race, never a pawn label or a xenotype name.
// No HAR assembly reference, and no changes to a provider's ThingDefs.
internal static class AlliedFolk
{
    internal static string Family(ThingDef race){
        string owner=race?.defName switch{
            "Ratkin"=>"Solaris.RatkinRaceMod","Milira_Race"=>"Ancot.MiliraRace",
            "Wolfein_Race"=>"MelonDove.WolfeinRace",_=>null
        };
        if(owner==null || !owner.Equals(race.modContentPack?.PackageIdPlayerFacing,StringComparison.OrdinalIgnoreCase))return null;
        return race.defName=="Ratkin"?"Ratkin":race.defName=="Milira_Race"?"Milira":"Wolfein";
    }
    internal static bool Known(string family)=>family is "Ratkin" or "Milira" or "Wolfein";
    internal static string Text(string family,string key)=>("RR_"+family+key).Translate().ToString();
}

public sealed partial class OriginComp
{
    int warrenEnd,howlEnd;
    internal bool HasAlliedEffects=>howlEnd>PowerTick || AlliedFolk.Family(Caster.def)!=null;
    internal double AlliedFactor(string stat){
        if(HasForm || !RimDndMod.Included(Caster))return 1;
        double factor=stat=="MeleeDamageFactor" && howlEnd>PowerTick?1.35:1;
        if(AlliedFolk.Family(Caster.def) is not string family)return factor;
        return factor*((family,stat) switch{
            ("Ratkin","MiningSpeed" or "PlantWorkSpeed")=>1.2,
            ("Ratkin","MoveSpeed") when warrenEnd>PowerTick=>1.75,
            ("Ratkin","IncomingDamageFactor") when warrenEnd>PowerTick=>.65,
            ("Milira","ResearchSpeed")=>1.2,
            ("Wolfein","MoveSpeed")=>1.08,
            _=>1
        });
    }
    static string FolkId(string family)=>family switch{
        "Ratkin"=>"warrenRun","Milira"=>"dawnMantle",_=>"packHowl"
    };
    bool FolkBusy(string family)=>family switch{
        "Ratkin"=>warrenEnd>PowerTick,"Milira"=>TempHP>=8*FolkUses,_=>howlEnd>PowerTick
    };
    CombatAction AlliedAction(string family){
        string id=FolkId(family);
        int n=Charges(id,FolkUses);
        return new CombatAction{
            Id=id,Name=AlliedFolk.Text(family,"Power"),Kind=TrayKind.Martial,
            Icon=family=="Ratkin"?FeatureArt.Haste:family=="Milira"?FeatureArt.Recovery:FeatureArt.Style,
            Description=AlliedFolk.Text(family,"Effect")+"\n"+ChargeForecast(id),
            Count=$"{n}/{FolkUses}",CanReserve=true,Policy=AlliedFolk.Text(family,"Auto"),
            Disabled=!HeritageReady?"Unavailable.":FolkBusy(family)?"Already active.":n==0?"No uses left.":null,
            Use=()=>UseAllied(family)
        };
    }
    void UseAllied(string family){
        if(!HeritageReady || AlliedFolk.Family(Caster.def)!=family || FolkBusy(family) ||
            !SpendCharge(FolkId(family),FolkUses))return;
        if(family=="Ratkin"){
            warrenEnd=PowerTick+360;
            Cue(BattleCue.Dash);
        }else if(family=="Milira"){
            GrantTemp(8*FolkUses,AlliedFolk.Text(family,"Power"),PowerTick+1800);
            Cue(BattleCue.Focus);
        }else{
            foreach(var p in Caster.Map.mapPawns.AllPawnsSpawned){
                if(p.Faction!=Caster.Faction || p.Downed || p.InMentalState || !p.Position.InHorDistOf(Caster.Position,8) ||
                    !GenSight.LineOfSight(Caster.Position,p.Position,Caster.Map) || p.GetComp<OriginComp>() is not {} c)continue;
                c.howlEnd=PowerTick+720;
                c.Invalidate();
            }
            howlEnd=PowerTick+720;
            Cue(BattleCue.Fury);
        }
        Invalidate();
    }
    void AutoAllied(string family){
        string id=FolkId(family);
        if(Mode(id)==AutoMode.Off || FolkBusy(family) || family=="Ratkin" && !Caster.pather.Moving ||
            family=="Milira" && TempHP>0)return;
        int n=Charges(id,FolkUses);
        if(n>0 && Auto(id,last:n==1) && SenseFoes(3+3*(int)Mode(id),false))UseAllied(family);
    }
}
