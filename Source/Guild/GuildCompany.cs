using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace RimDND;

[StaticConstructorOnStartup]
internal static class GuildCompany
{
    const string Id="RR_AdventurersGuild";
    internal static bool Member(Faction f)=>f?.def?.defName==Id;
    internal static Faction Existing=>Find.FactionManager.AllFactionsListForReading.FirstOrDefault(Member);
    internal static Faction Register(){
        var f=Existing;
        if(f!=null)return f;
        // Hidden factions never get a settlement. Older worlds register on first contact.
        Rand.PushState(Gen.HashCombineInt(GenTicks.TicksGame,17631));
        try{
            f=FactionGenerator.NewGeneratedFaction(new FactionGeneratorParms(DefDatabase<FactionDef>.GetNamed(Id),hidden:true));
            Find.FactionManager.Add(f);
        }finally{Rand.PopState();}
        return f;
    }
    static GuildCompany(){
        var h=new Harmony("rimrealms.guild");
        h.Patch(AccessTools.PropertyGetter(typeof(Faction),"HasGoodwill"),
            postfix:new HarmonyMethod(typeof(GuildCompany),nameof(Goodwill)));
        h.Patch(AccessTools.DeclaredMethod(typeof(IncidentWorker_RaidEnemy),"TryExecuteWorker"),
            postfix:new HarmonyMethod(typeof(GuildCompany),nameof(Respond)));
    }
    // Keep vanilla goodwill thresholds, messages, hostility and save ownership.
    static void Goodwill(Faction __instance,ref bool __result){
        if(!__result && Member(__instance))__result=true;
    }
    static void Respond(IncidentParms __0,bool __result){
        if(__result && __0.target is Map map && map.IsPlayerHome && !Member(__0.faction))
            GuildLedger.CurrentLedger?.Assist(map,__0.faction);
    }

    internal static PawnKindDef Kind(PathClass role,TechLevel? supplier)=>PawnKindDef.Named(supplier>=TechLevel.Industrial
        ?(role==PathClass.Ranger?"Mercenary_Gunner":"Mercenary_Slasher")
        :(role==PathClass.Ranger?"Tribal_Archer":"Tribal_Warrior"));

    internal static Pawn Spawn(Map map,IntVec3 cell,Faction faction,PathClass path,int level,bool equipped,string subclass=null,XenotypeDef lineage=null,TechLevel? supplier=null,PawnKindDef plannedKind=null,
        CompanyKind? kit=null,bool captain=false){
        var kind=plannedKind??Kind(path,supplier);
        var pawn=PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind,faction,tile:map.Tile,
            forcedXenotype:lineage,forceGenerateNewPawn:true,allowPregnant:false,mustBeCapableOfViolence:true,
            canGeneratePawnRelations:false,developmentalStages:DevelopmentalStage.Adult));

        if(equipped){
            if(pawn.equipment.Primary!=null)pawn.equipment.DestroyEquipment(pawn.equipment.Primary);
            var blade=path==PathClass.Paladin?"RR_DawnOath":"RR_Cinder";
            pawn.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(ThingDef.Named(blade)));
            pawn.apparel.Wear((Apparel)ThingMaker.MakeThing(ThingDef.Named("RR_Ward")),true);
        }
        bool issued=kit is CompanyKind.Gunners or CompanyKind.Thieves or CompanyKind.Tide;
        if(plannedKind!=null && level==0){
            if(issued)ContractKit.Issue(pawn,kit.Value,path,captain);
            GenSpawn.Spawn(pawn,cell,map);
            GuildUndead.Provision(pawn);
            return pawn;
        }
        if(pawn.GetComp<OriginComp>()?.MakeAdventurer(path,level,subclass,keepBody:plannedKind!=null)==true){
            if(issued)ContractKit.Issue(pawn,kit.Value,path,captain);
            else if(supplier.HasValue)pawn.GetComp<OriginComp>().FitNewAdventurer(destination:map,supplier:supplier);
            else GuildOutfit.Dress(pawn,map);
            GenSpawn.Spawn(pawn,cell,map);
            if(!equipped)GuildUndead.Provision(pawn);
            return pawn;
        }
        pawn.Destroy();
        return null;
    }

    internal static bool Dispatch(Map map,Faction guild,bool attack){
        if(!map.IsPlayerHome || attack!=guild.HostileTo(Faction.OfPlayer) ||
            !RCellFinder.TryFindRandomPawnEntryCell(out var edge,map,0f,false,
                c=>c.Standable(map) && !c.Roofed(map) && !c.ContainsStaticFire(map)))return false;
        int level=Math.Clamp(RaidLevels.For(map).party,3,20);
        var company=new List<Pawn>();
        foreach(var role in new[]{PathClass.Paladin,PathClass.Cleric,PathClass.Wizard}){
            var pawn=Spawn(map,CellFinder.RandomClosewalkCellNear(edge,map,6),guild,role,level,true);
            if(pawn!=null)company.Add(pawn);
        }
        if(company.Count==0)return false;
        LordJob job=attack?new LordJob_AssaultColony(guild,canKidnap:false,canSteal:false):
            new LordJob_AssistColony(guild,map.Center);
        LordMaker.MakeNewLord(guild,job,map,company);
        Find.LetterStack.ReceiveLetter("RR_Guild".Translate(),(attack?"RR_Retaliate":"RR_Reinforce").Translate(),
            attack?LetterDefOf.ThreatBig:LetterDefOf.PositiveEvent,company[0]);
        return true;
    }
}

public sealed partial class GuildLedger
{
    int retaliation,aidReady;
    void ExposeDiplomacy(){
        Scribe_Values.Look(ref retaliation,"retaliation");
        Scribe_Values.Look(ref aidReady,"aidReady");
    }
    internal void Assist(Map map,Faction enemy){
        if(Now<aidReady || GuildCompany.Existing is not Faction f || f.PlayerRelationKind!=FactionRelationKind.Ally ||
            enemy==null || !enemy.HostileTo(f))return;
        if(GuildCompany.Dispatch(map,f,false))aidReady=Now+3*60000;
    }
    void DiplomacyTick(){
        var guild=GuildCompany.Existing;
        if(guild==null || !guild.HostileTo(Faction.OfPlayer)){retaliation=0;return;}
        if(retaliation==0)retaliation=Now+60000;
        if(Now<retaliation || !Find.Storyteller.difficulty.allowViolentQuests)return;
        var home=Find.RandomSurfacePlayerHomeMap;
        if(home!=null && GuildCompany.Dispatch(home,guild,true))retaliation=Now+10*60000;
    }
    internal bool Denounce(){
        var f=GuildCompany.Register();
        if(f.HostileTo(Faction.OfPlayer) || stage is GuildStage.Travel or GuildStage.Assault or GuildStage.Return or GuildStage.Claim)return false;
        if(!f.TryAffectGoodwillWith(Faction.OfPlayer,-200))return false;
        Decline();
        DiplomacyTick();
        return true;
    }
    internal bool Tribute(Thing board){
        if(!GuildAccess.Usable(board))return false;
        var f=GuildCompany.Register();
        if(f.PlayerGoodwill>=100)return false;
        var stacks=board.Map.listerThings.ThingsOfDef(ThingDefOf.Silver)
            .Where(s=>s.Position.InHorDistOf(board.Position,5) && !s.IsForbidden(Faction.OfPlayer) && !s.Position.Fogged(board.Map))
            .OrderBy(s=>s.Position.DistanceToSquared(board.Position)).ToList();
        int left=300;
        if(stacks.Sum(s=>s.stackCount)<left || !f.TryAffectGoodwillWith(Faction.OfPlayer,20))return false;
        foreach(var s in stacks){
            int n=Math.Min(left,s.stackCount);
            s.SplitOff(n).Destroy();
            left-=n;
            if(left==0)break;
        }
        if(!f.HostileTo(Faction.OfPlayer))retaliation=0;
        return true;
    }
}
