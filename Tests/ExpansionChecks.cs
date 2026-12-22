using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    // Run on the disposable recruit only, never on the player's colonist.
    void ProbeWizardSchools(Action<bool,string> check){
        void Study(string path,int level=16){
            build=AdventurerDraft(C.Wizard,level,false,null,path);
            usedCharges=null;
            spells=null;
            ResetPreparation();
            Invalidate();
        }
        Study("Conjurer");
        var start=Caster.Position;
        var cell=Arrivals(start,8,false).First(p=>CanTranspose(p));
        Transpose(cell);
        check(Caster.Position==cell && Charges("xwStep",2)==1 && !CanTranspose(cell),"Transposition validates destination and spends once");
        Transpose(start);
        check(Caster.Position==start && Charges("xwStep",2)==0,"Transposition returns and exhausts charges");
        sustainedSpells=new(){"construct"};
        try{
            if(!CallSpirit("construct"))throw new InvalidOperationException("Could not call test construct");
            var first=Spirit("construct");
            var echo=spiritsBound.Single(p=>p!=first);
            PaySummon("construct",4,first);
            check(first.Sustained && !echo.Sustained && HeldSlots(4)==1 && first.GetComp<OriginComp>()?.TempHP==30,
                "Reinforced construct and temporary echo hold one slot");
            echo.Dissolve();
            check(Spirit("construct")==first && HeldSlots(4)==1,"Echo dismissal preserves original bond");
            first.Dissolve();
            check(Spirit("construct")==null && HeldSlots(4)==0 && spells.Used(4)==1,"Original dismissal starts one recovery timer");
        }finally{
            foreach(var p in spiritsBound?.ToArray()??Array.Empty<SummonedPawn>())p.Dissolve();
            sustainedSpells=null;
        }
        Study("Transmuter");
        check(SaveTrained(Ability.CON) && WizardFactor("MoveSpeed")==1.3f && GiftCast("poly",4,true)!=null &&
            GiftCast("poly",4,false)==null && AlwaysReady(SpellLists.Index("alterSelf")),"Stone and Polymorph daily use");
        stone=DamageFamily.Fire;
        check(Protection().Factor(DamageFamily.Fire)==.5f && WizardFactor("MoveSpeed")==1f,"Stone switches from movement to fire resistance");
        Study("Necromancer");
        check(GiftCast("animate",3,true)!=null && GiftCast("animate",3,false)==null && Protection().Factor(DamageFamily.Necrotic)==.5f,
            "Necromancer resistance and daily Animate Dead");
        Study("Enchanter");
        SpendCharge("xwCharm",1);
        PayCast("hold",2);
        check(Charges("xwCharm",1)==1 && TalentWarmup("hold",100)==75,"Enchantment restores Instinctive Charm and casts faster");
        var opponents=new List<Pawn>();
        try{
            foreach(var place in Arrivals(start,4,false).Where(p=>p.GetFirstPawn(Caster.Map)==null &&
                GenSight.LineOfSight(start,p,Caster.Map,true)).OrderBy(p=>p.DistanceToSquared(start)).Take(2).ToArray()){
                var enemy=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Pirate,Faction.OfPirates,
                    tile:Caster.Map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false));
                opponents.Add(enemy);
                GenSpawn.Spawn(enemy,place,Caster.Map);
            }
            check(opponents.Count==2 && SplitHold(opponents[0])==opponents[1],"Split Enchantment finds a second hostile Hold Person target");
            if(opponents.Count==2){
                opponents[1].SetFaction(Faction.OfPlayer);
                check(SplitHold(opponents[0])==null,"Split Enchantment excludes a newly recruited ally");
                Study("Conjurer");
                var ally=opponents[1];
                var destination=ally.Position;
                Transpose(ally);
                check(ally.Position==start && Caster.Position==destination,"Benign Transposition swaps with a colony ally");
            }
        }finally{
            foreach(var p in opponents)if(!p.Destroyed)p.Destroy();
        }
        Study("Bladesinger");
        Caster.equipment.DestroyAllEquipment();
        Caster.apparel.DestroyAll();
        check(!StartSong(),"Bladesong requires a melee weapon");
        Caster.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("MeleeWeapon_Knife"),ThingDefOf.Steel));
        check(StartSong() && Singing && Build.Attacks==2,"Bladesong starts with a blade and grants Extra Attack");
        PayCast("bolt",0);
        var hit=new DamageInfo(DamageDefOf.Cut,10);
        SongStrike(ref hit);
        float firstHit=hit.Amount;
        hit.SetAmount(10);
        SongStrike(ref hit);
        check(firstHit-hit.Amount==10,"Bladesong cantrip empowers only one hit");
        Caster.equipment.DestroyAllEquipment();
        TickExpansionWizard();
        check(!Singing && songUntil==0,"Losing the blade cancels the song");
    }

    // Use the real recruit commit on a disposable pawn. This keeps the subject's
    // spellbook, stat rolls, equipment, pending choices and combat timers intact.
    internal void ProbeExpansion(Action<bool,string> check){
        var tracks=new (C path,string branch,string action,int unlock)[]{
            (C.Bard,"College of the Moon","xdMoon",3),
            (C.Bard,"College of Spirits","xdHealer",3),
            (C.Cleric,"Knowledge","xdKnowledge",3),
            (C.Cleric,"Grave","xdGrave",3),
            (C.Cleric,"Arcana","xdArcana",3),
            (C.Fighter,"Banneret","xmbanner",3),
            (C.Fighter,"Arcane Archer","xmShot",3),
            (C.Monk,"Warrior of the Mystic Arts","xmPalm",3),
            (C.Paladin,"Oath of the Noble Genies","xmEfreet",3),
            (C.Ranger,"Winter Walker","xmwarden",3),
            (C.Ranger,"Hollow Warden","xmwarden",3),
            (C.Rogue,"Scion of the Three","xoVow",3),
            (C.Rogue,"Phantom","xoGhost",13),
            (C.Sorcerer,"Spellfire","xoFlare",3),
            (C.Sorcerer,"Shadow","xoHound",6),
            (C.Warlock,"Undead","xoDread",3),
            (C.Warlock,"Vestige","xoRelic",3),
            (C.Wizard,"Conjurer","xwStep",3),
            (C.Wizard,"Enchanter","xwGaze",3),
            (C.Wizard,"Necromancer","xwHarvest",10),
            (C.Wizard,"Transmuter","xwStone",3),
            (C.Wizard,"Bladesinger","xwSong",3)
        };
        int[] Ranks(C path)=>path switch{
            C.Bard=>new[]{3,6,14}, C.Cleric=>new[]{3,6,17},
            C.Fighter=>new[]{3,7,10,15,18}, C.Monk=>new[]{3,6,11,17},
            C.Paladin=>new[]{3,7,15,20}, C.Ranger=>new[]{3,7,11,15},
            C.Rogue=>new[]{3,9,13,17}, C.Sorcerer=>new[]{3,6,14,18},
            C.Warlock or C.Wizard=>new[]{3,6,10,14},
            _=>throw new InvalidOperationException("Unknown expansion class "+path)
        };
        var map=Caster.Map;
        var pawn=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Pirate,Faction.OfPirates,
            tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,
            mustBeCapableOfViolence:true,fixedBiologicalAge:25));
        try{
            var c=pawn.GetComp<OriginComp>();
            if(!c.MakeAdventurer(C.Fighter,20,"Champion"))
                throw new InvalidOperationException("Failed to create expansion recruit");
            GenSpawn.Spawn(pawn,Arrivals(Caster.Position,15,false).First(cell=>cell.GetFirstPawn(map)==null),map);
            pawn.SetFaction(Faction.OfPlayer);
            string prior=c.Build.Pack();
            foreach(var (path,branch,action,unlock) in tracks){
                var features=ClassCatalog.For(path,branch).Where(f=>f.Subclass==branch).ToArray();
                if(!features.Select(f=>f.Rank).Distinct().OrderBy(n=>n).SequenceEqual(Ranks(path)) ||
                    features.Any(f=>f.Reserved || string.IsNullOrWhiteSpace(f.Name) || string.IsNullOrWhiteSpace(f.Description)))
                    throw new InvalidOperationException("Incomplete expansion features for "+branch);

                for(int n=1;n<=20;n++){
                    string context=$"{path} / {branch} rank {n}";
                    var draft=AdventurerDraft(path,n,true,null,branch);
                    if(draft==null)throw new InvalidOperationException("Cannot draft "+context);
                    string packed=draft.Pack();
                    var restored=Progression.Unpack(packed);
                    if(restored.Pack()!=packed || restored.Rank(path)!=n || restored.HasPending ||
                       (n<3?!string.IsNullOrEmpty(restored.Subclass(path)):restored.Subclass(path)!=branch))
                        throw new InvalidOperationException("Expansion save mismatch at "+context);

                    c.spells=new SpellState();
                    c.unprepared=null;
                    c.toLearn=null;
                    c.usedCharges=null;
                    c.heroUntil=null;
                    c.heroReady=null;
                    c.ResetPreparation();
                    if(n==20){
                        // Replay the same pre-rebuild snapshot for each destination.
                        c.build=Progression.Unpack(prior);
                        c.adventurerLevel=20;
                        if(!c.CommitRecruit(restored) || c.HasRecruitRebuild || c.Build.Pack()!=packed || c.CommitRecruit(restored))
                            throw new InvalidOperationException("Recruit rebuild mismatch at "+context);
                    }else c.build=restored;
                    c.Invalidate();
                    foreach(int rank in Ranks(path))
                        if(c.PathIs(path,rank,branch)!=(n>=rank))
                            throw new InvalidOperationException($"Incorrect feature gate {rank} at {context}");
                    var ids=new HashSet<string>();
                    foreach(var a in c.Actions())
                        if(string.IsNullOrWhiteSpace(a.Id) || !ids.Add(a.Id))
                            throw new InvalidOperationException($"Missing or duplicate command ID '{a.Id}' at {context}");
                    bool expected=n>=unlock && !(action=="xoVow" && n>=17);
                    if(ids.Contains(action)!=expected)
                        throw new InvalidOperationException($"Incorrect command gate for {action} at {context}");
                    void Additional(string id,string owner,int rank){
                        if(ids.Contains(id)!=(branch==owner && n>=rank))
                            throw new InvalidOperationException($"Incorrect command gate for {id} at {context}");
                    }
                    Additional("xwSplit","Conjurer",14);
                    Additional("xwCharm","Enchanter",10);
                    Additional("xwMend","Transmuter",14);
                    Additional("xwDefense","Bladesinger",10);
                    Additional("xdAvenger","College of Spirits",3);
                    Additional("xmmystic","Warrior of the Mystic Arts",3);
                }
            }
            c.ProbeWizardSchools(check);
            check(true,$"Expansion · {tracks.Length} recruitment rebuilds, {tracks.Length*20} rank and save checks, unique command IDs");
        }finally{
            if(!pawn.Destroyed)pawn.Destroy();
        }
    }
}
