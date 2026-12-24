using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimDND;
public sealed partial class OriginComp
{
    // Hold IDs through the warmup. Never retain caravan pawns or faction references in saves.
    string sendingAddress;
    void ExposeSending()=>Scribe_Values.Look(ref sendingAddress,"rrSendingAddress");

    bool CanCallFaction(Faction f)=>Caster.Spawned && Caster.Faction==Faction.OfPlayer &&
        f!=null && !f.IsPlayer && f.def.humanlikeFaction && !f.temporary && !f.Hidden && !f.defeated &&
        !f.HostileTo(Caster.Faction) && f.leader is {Dead:false,Destroyed:false} && !Caster.WorkTagIsDisabled(WorkTags.Social);
    static bool CaravanContact(Pawn pawn)=>pawn!=null && !pawn.Dead && !pawn.Downed && pawn.IsFreeNonSlaveColonist &&
        !pawn.InMentalState && pawn.needs?.mood!=null;
    IEnumerable<Caravan> SendingCaravans()=>Find.WorldObjects.Caravans.Where(c=>c.Spawned && c.IsPlayerControlled &&
        c.PawnsListForReading.Any(CaravanContact));
    Faction AddressedFaction()=>Find.FactionManager.AllFactionsVisible.FirstOrDefault(f=>
        f.GetUniqueLoadID()==sendingAddress && CanCallFaction(f));
    Caravan AddressedCaravan()=>SendingCaravans().FirstOrDefault(c=>c.GetUniqueLoadID()==sendingAddress);
    bool CanSendRemote()=>sendingAddress!=null && Caster.Spawned && Caster.Faction==Faction.OfPlayer &&
        (AddressedFaction()!=null || AddressedCaravan()!=null);
    void AimSending(int rank){
        if(!Caster.Spawned || CastingSpell)return;
        sendingAddress=null;
        void Call(string address){
            if(!Caster.Spawned || CastingSpell)return;
            sendingAddress=address;
            if(!BeginSpell("sending",rank,Caster)){
                sendingAddress=null;
                Messages.Message(DisplayText.Get("Could not establish contact."),MessageTypeDefOf.RejectInput,false);
            }
        }
        var menu=new List<FloatMenuOption>();
        if(Caster.Map.mapPawns.AllPawnsSpawned.Any(p=>p!=Caster && ManualTarget("sending",p)))
            menu.Add(new FloatMenuOption(DisplayText.Get("Reassure a nearby ally"),()=>AimPrayer("sending",rank)));
        if(Caster.Faction==Faction.OfPlayer){
            foreach(var caravan in SendingCaravans()){
                int count=caravan.PawnsListForReading.Count(CaravanContact);
                menu.Add(new FloatMenuOption(DisplayText.Get($"Rally caravan · {caravan.LabelCap} · {count} travelers"),()=>Call(caravan.GetUniqueLoadID())));
            }
            foreach(var faction in Find.FactionManager.AllFactionsVisible.Where(CanCallFaction).OrderBy(f=>f.Name)){
                var settlement=Find.WorldObjects.Settlements.FirstOrDefault(s=>s.Spawned && s.Faction==faction);
                string place=settlement!=null?" · "+settlement.LabelCap:"";
                menu.Add(new FloatMenuOption(DisplayText.Get("Call "+faction.Name+place),()=>Call(faction.GetUniqueLoadID())));
            }
        }
        if(menu.Count==1)menu.Add(new FloatMenuOption(DisplayText.Get("No contacts or caravans in reach"),null));
        Find.WindowStack.Add(ChoiceMenu.Create(menu));
    }
    void SendRemote(){
        var faction=AddressedFaction();
        var caravan=faction==null?AddressedCaravan():null;
        sendingAddress=null;
        Cue(BattleCue.Grace);
        if(faction!=null){
            faction.TryOpenComms(Caster);
        }else if(caravan!=null){
            var travelers=caravan.PawnsListForReading.Where(CaravanContact).ToArray();
            foreach(var pawn in travelers)ShareJoy(pawn);
            var hurt=travelers.OrderBy(p=>p.health.summaryHealth.SummaryHealthPercent).First();
            Messages.Message(DisplayText.Get($"Sending · {caravan.LabelCap} · {travelers.Length} reassured · Lowest health {hurt.LabelShort} {hurt.health.summaryHealth.SummaryHealthPercent:P0}"),
                caravan,MessageTypeDefOf.PositiveEvent,false);
        }
    }
}
