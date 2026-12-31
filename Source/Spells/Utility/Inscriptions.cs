using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    int runeTrigger,storedTrigger;
    string runePayload,storedPayload;
    void ExposeInscription(){
        Scribe_Values.Look(ref runeTrigger,"rrRuneTrigger");
        Scribe_Values.Look(ref storedTrigger,"rrStoredTrigger");
        Scribe_Values.Look(ref runePayload,"rrRunePayload");
        Scribe_Values.Look(ref storedPayload,"rrStoredPayload");
    }
    static bool Inscription(string id)=>id is "glyph" or "symbol" or "contingency";
    bool CanStore(string spell)=>string.IsNullOrEmpty(spell) ||
        AvailablePage(SpellLists.Index(spell)) && Prepared(spell) && SlotsLeft(1)>0;
    void Inscribe(string id,int rank){
        bool personal=id=="contingency";
        string[] triggers=personal?new[]{"Heavy hit · 20+ damage","Any hostile hit","Hostile ranged hit"}:
            new[]{"First hostile creature","Two or more foes","Hostile spellcaster casting"};
        Find.WindowStack.Add(ChoiceMenu.Create(triggers.Select((trigger,index)=>new FloatMenuOption(DisplayText.Get(trigger),()=>{
            var choices=new List<FloatMenuOption>();
            void Add(string label,string payload=null){
                choices.Add(new FloatMenuOption(DisplayText.Get(label+(CanStore(payload)?"":" · prepare spell and keep a rank 1 slot")),!CanStore(payload)?null:()=>{
                    if(CastingSpell || !CanStore(payload))return;
                    runeTrigger=index;runePayload=payload;
                    if(personal)AimSpell(id,rank);else AimGround(id,rank);
                }));
            }
            if(personal){
                Add("Safeguard · 40 temporary HP");
                Add("Shield · absorb 60 damage for 6 seconds · +1 slot","shield");
            }else{
                Add(id=="symbol"?"Pain · 67 psychic and stun":"Radiance · 72 radiant");
                Add($"Magic Missile · {SpellBalance.Damage(id,21)} force to each foe · +1 slot","magicMissile");
                Add($"Thunderwave · {SpellBalance.Damage(id,24)} thunder to each foe · +1 slot","thunderwave");
            }
            Find.WindowStack.Add(ChoiceMenu.Create(choices,Pages[DivineIndex(id)].name));
        })).ToList(),Pages[DivineIndex(id)].name));
    }
    void SaveContingency(OriginComp t){
        t.storedTrigger=runeTrigger;t.storedPayload=runePayload;
        if(runePayload!=null)PaySlot(1);
    }
    bool MeetsSafeguard(DamageInfo hit)=>storedTrigger switch{1=>true,2=>hit.Def.isRanged,_=>hit.Amount>=20};
    void FireSafeguard(){
        if(storedPayload=="shield"){
            Ledger.shield=Math.Max(60,Shielded?Ledger.shield:0);
            Ledger.shieldUntil=Math.Max(PowerTick+360,Ledger.shieldUntil);
        }else GrantTemp(40,"Contingency",PowerTick+1800);
        storedPayload=null;storedTrigger=0;
    }
    static void FireRune(SpellStructure anchor,Pawn[] group){
        var enemies=group.Where(p=>!p.Downed && p.HostileTo(Faction.OfPlayer)).ToArray();
        if(enemies.Length==0 || anchor.trigger==1 && enemies.Length<2 ||
           anchor.trigger==2 && !enemies.Any(p=>p.GetComp<OriginComp>()?.CastingSpell==true))return;
        var source=anchor.author is {Destroyed:false,Dead:false} pawn?pawn:null;
        var payload=anchor.payload??anchor.ward;
        var signs=anchor.Map.GetComponent<SpellBursts>();
        signs.TriggerSeal(anchor);
        foreach(var victim in enemies){
            if(!victim.Spawned || victim.Dead)continue;
            var c=victim.GetComp<OriginComp>();
            if(payload=="magicMissile" && c?.Shielded==true)continue;
            int damage=payload switch{"magicMissile"=>21,"thunderwave"=>24,"symbol"=>48,_=>36};
            bool saved=payload!="magicMissile" && c?.RollSave(anchor.writer,anchor.writerName??"Ward",
                payload=="glyph"?Ability.DEX:Ability.CON,anchor.dc>0?anchor.dc:15,WardLabel(anchor.ward),spell:true)==true;
            damage=SaveDamage(victim,payload=="glyph"?Ability.DEX:Ability.CON,damage,saved);
            if(damage==0)continue;
            signs.RuneContact(anchor.Position,victim,payload);
            var def=payload is "magicMissile" or "thunderwave"?DamageDefOf.Blunt:RadiantDamage;
            using(TypedResistance.Spell(victim,source,def,payload=="glyph"?"sacred":payload))
                victim.TakeDamage(new DamageInfo(def,SpellBalance.Damage(anchor.ward,damage),.3f,-1,source));
            if(!saved && payload=="symbol" && victim.Spawned && !victim.Downed)victim.stances?.stunner.StunFor(240,source);
        }
        if(anchor.Spawned)anchor.Destroy();
    }
    bool CounterThreat(OriginComp foe,bool raider=false){
        if(foe?.CastingSpell!=true || foe.spells.release<=PowerTick+Warmup("magicalSilence",3))return false;
        var cast=foe.spells;
        bool ally=cast.target?.Faction==Caster.Faction;
        bool blast=Blast(cast.cast) || ZoneSpell(cast.cast) || StrikeSpell(cast.cast) && !StrikeSingle(cast.cast);
        if(raider)return RaidCounterThreat(cast,ally || blast || cast.objectTarget?.Faction==Caster.Faction);
        return Mode("magicalSilence") switch{
            AutoMode.Cautious=>cast.rank>=3 && (ally || blast),
            AutoMode.Balanced=>cast.rank>=1 && (ally || blast || cast.rank>=4),
            AutoMode.Eager=>true,_=>false
        };
    }
    // A reaction runs alongside a controller's warmup without replacing
    // its stance, target, release tick, metamagic or reserved spell slot.
    int nextCounterScan;
    bool CastingCounterReady(bool raider){
        const string id="magicalSilence";
        if(raider?!RaidReactionAvailable(id):!Delegated || !Auto(id,1,LastCastUse(id,3)))return false;
        if(CastProblem(id,3,releasing:true,automatic:true)!=null)return false;
        if(GiftCast(id,3,false)!=null)return true;
        // PayCast prefers Pact slots. Never take a slot owed to the primary.
        return PactAvailable(id,3)?PactLeft(3)>0:SlotsLeft(3)>0;
    }
    void TickCastingCounter(){
        var s=spells;
        if(s.counterTarget is Pawn foe){
            if(PowerTick<s.counterDue)return;
            s.counterTarget=null;
            if(foe.GetComp<OriginComp>() is not {CastingSpell:true} enemy ||
                enemy.spells.release!=s.counterCastEnd || enemy.spells.release<=PowerTick ||
                !CastingCounterReady(s.adventurerCast) || !DivineTarget("magicalSilence",foe,true) ||
                s.adventurerCast && !AdventurerFoe(foe))return;
            ResolveCounter(foe);
            return;
        }
        if(!s.adventurerCast && !Delegated || s.cast is "magicalSilence" or "rebuke" ||
            reactionUntil>PowerTick || PowerTick<nextCounterScan)return;
        nextCounterScan=PowerTick+5;
        if(s.release>PowerTick+Warmup("magicalSilence",3))CounterIncoming(s.adventurerCast);
    }
    void ResolveCounter(Pawn target){
        reactionUntil=PowerTick+360;
        bool stolen=StolenBy(target,3);
        int effective=CommitSpell("magicalSilence",3);
        if(!stolen)CastUtility("magicalSilence",target,effective);
    }
    bool CounterIncoming(bool raider=false){
        const string id="magicalSilence";
        if(CastingSpell){
            if(!CastingCounterReady(raider))return false;
        }else{
            if(!raider && (Mode(id)==AutoMode.Off || !Auto(id,1,LastCastUse(id,3))))return false;
            if(CastProblem(id,3,automatic:true)!=null)return false;
        }
        Pawn foe=null;
        int highest=int.MinValue;
        var pawns=Caster.Map.mapPawns;
        foreach(var p in raider?pawns.SpawnedPawnsInFaction(Faction.OfPlayer):pawns.AllPawnsSpawned){
            if(p==Caster || p.GetComp<OriginComp>() is not OriginComp source || !source.CastingSpell ||
                source.spells.rank<=highest || !p.HostileTo(Caster) || !CounterThreat(source,raider) || !DivineTarget(id,p,true) ||
                raider && !AdventurerFoe(p) || RaidReserved(p,id))continue;
            // A strict improvement preserves the original map-order tie break.
            foe=p;
            highest=source.spells.rank;
        }
        if(foe==null)return false;
        if(!CastingSpell)return raider?RaidCast(id,foe):BeginSpell(id,3,foe,true);
        spells.counterTarget=foe;
        spells.counterDue=PowerTick+Warmup(id,3);
        spells.counterCastEnd=foe.GetComp<OriginComp>().spells.release;
        return true;
    }
    static bool SealedArrival(Map map,IntVec3 cell)=>map.listerThings.ThingsOfDef(StructureDef("forbiddance"))
        .Any(t=>t is SpellStructure {ward:"forbiddance"} s && s.expires>PowerTick && s.Position.InHorDistOf(cell,8f));
    static void BreakLock(Building_Door door){
        foreach(var p in door.Map.mapPawns.FreeColonistsSpawned)
            if(p.GetComp<OriginComp>() is OriginComp c && c.lockedDoor==door)c.lockedDoor=null;
        door.Map.GetComponent<DoorSeals>().Refresh();
    }
    internal bool HasSeal=>lockedDoor!=null && lockExpires>PowerTick;
    internal Building_Door ActiveSeal(Map map)=>lockExpires>PowerTick && lockedDoor?.Map==map &&
        Caster.Map==map && Caster.IsFreeColonist ? lockedDoor : null;
}

// PawnCanOpen also runs in PathGridDoorsBlockedJob. Publish only door identities
// and ward centers. Worker threads must never query MapPawns or listerThings.
public sealed class DoorSeals : MapComponent
{
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Map,DoorSeals> active=new();
    readonly List<OriginComp> casters=new();
    readonly List<SpellStructure> wards=new();
    readonly List<(Building_Door door,IntVec3 center)> pending=new();
    volatile (Building_Door door,IntVec3 center)[] snapshot=Array.Empty<(Building_Door,IntVec3)>();
    public DoorSeals(Map map):base(map){}
    internal void Track(OriginComp caster){
        if(!casters.Contains(caster))casters.Add(caster);
        Refresh();
    }
    internal void Track(SpellStructure ward){
        if(!wards.Contains(ward))wards.Add(ward);
        Refresh();
    }
    internal void Forget(OriginComp caster){
        if(casters.Remove(caster))Refresh();
    }
    internal void Forget(SpellStructure ward){
        if(wards.Remove(ward))Refresh();
    }
    public override void MapComponentTick(){
        if(casters.Count!=0 || wards.Count!=0)Refresh();
    }
    internal void Refresh(){
        pending.Clear();
        for(int i=casters.Count-1;i>=0;i--){
            var c=casters[i];
            if(c.parent.Map!=map || !c.HasSeal)casters.RemoveAt(i);
            else if(c.ActiveSeal(map) is Building_Door door)pending.Add((door,default));
        }
        for(int i=wards.Count-1;i>=0;i--){
            var w=wards[i];
            if(w.Map!=map || w.expires<=GenTicks.TicksGame)wards.RemoveAt(i);
            else pending.Add((null,w.Position));
        }
        var old=snapshot;
        if(old.Length==pending.Count){
            int i=0;
            while(i<old.Length && old[i]==pending[i])i++;
            if(i==old.Length)return;
        }
        snapshot=pending.ToArray();
        if(pending.Count==0)active.Remove(map);
        else if(old.Length==0)active.Add(map,this);
    }
    internal static bool Locked(Building_Door door){
        var map=door.Map;
        if(map==null || !active.TryGetValue(map,out var seals) || door.Faction!=Faction.OfPlayer)return false;
        foreach(var seal in seals.snapshot)
            if(seal.door!=null ? seal.door==door : seal.center.InHorDistOf(door.Position,5f))return true;
        return false;
    }
}

[StaticConstructorOnStartup]
static class RuneDoors
{
    static RuneDoors(){
        new Harmony("rimrealms.lock").Patch(AccessTools.Method(typeof(Building_Door),"PawnCanOpen",new[]{typeof(Pawn)}),
            postfix:new HarmonyMethod(typeof(RuneDoors),nameof(Filter)));
    }
    internal static void Filter(Building_Door __instance,Pawn __0,ref bool __result){
        if(__result && __0!=null && __0.Faction!=Faction.OfPlayer && DoorSeals.Locked(__instance))__result=false;
    }
}
