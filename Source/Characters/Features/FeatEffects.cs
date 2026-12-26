using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using D=RimDND.DamageFamily;

namespace RimDND;

public sealed partial class OriginComp
{
    // Cooldowns are keyed by feat name. Changing equipment or retraining cannot reset one.
    Dictionary<string,int> featTimes;
    List<string> featDisabled;
    int concertEnd,runTick,nextTruesight;
    HashSet<int> seenIllusions;
    IntVec3 runStart;
    void ExposeFeatEffects(){
        Scribe_Collections.Look(ref featTimes,"rrFeatTimes",LookMode.Value,LookMode.Value);
        Scribe_Collections.Look(ref featDisabled,"rrFeatDisabled",LookMode.Value);
        Scribe_Values.Look(ref concertEnd,"rrConcertEnd");
    }
    int FeatDue(string name)=>featTimes?.GetValueOrDefault(name)??0;
    bool FeatOn(string name)=>build?.HasFeat(name)==true && featDisabled?.Contains(name)!=true;
    bool CanTriggerFeat(string name)=>FeatOn(name) && FeatDue(name)<=PowerTick;
    void StartFeat(string name,int ticks=360)=>(featTimes??=new())[name]=PowerTick+ticks;
    bool TriggerFeat(string name,int ticks=360){
        if(!CanTriggerFeat(name))return false;
        StartFeat(name,ticks);
        return true;
    }

    void TickFeatEffects(){
        TickCasterVision();
        if(concertEnd>0 && concertEnd<=PowerTick){concertEnd=0;Invalidate();}
        if(PowerTick>=nextTruesight && (FeatOn("Boon of Truesight") || build?.Selected("Witch Sight")==true) && !AutoPaused && PathReady){
            nextTruesight=PowerTick+360;
            RevealHidden(false);
        }
        if(FeatOn("Charger") && (runTick==0 || PowerTick-runTick>120 || !Caster.pather.Moving && runStart==Caster.Position)){
            runStart=Caster.Position;
            runTick=PowerTick;
        }
    }
    // Use the heaviest equipped torso piece. A vest under a coat cannot earn two armor tiers.
    int FeatArmorTier{
        get{
            if(Caster.apparel==null)return 0;
            float mass=-1;
            foreach(var item in Caster.apparel.WornApparel)
                if(BlocksDefense(item.def))mass=Math.Max(mass,item.GetStatValue(StatDefOf.Mass));
            return mass<0?0:mass<4?1:mass<8?2:3;
        }
    }
    bool HeavyFeatArmor=>FeatArmorTier==3;
    bool DimCell=>Caster.Spawned && ShadowDark(Caster.Position);
    double ExtraFeatFactor(string stat){
        if(!Active || LostTraining)return 1;
        if(stat=="MentalBreakThreshold" && PowerTick<concertEnd)return .65;
        if(stat=="MeleeCooldownFactor" && Build.HasFeat("Dual Wielder") && Caster.equipment?.Primary?.def.IsMeleeWeapon==true)return .75;
        if(stat is not ("MoveSpeed" or "MeleeDodgeChance"))return 1;
        bool moving=stat=="MoveSpeed";
        double factor=1;
        if(moving && Build.HasFeat("Lightly Armored") && FeatArmorTier==1)factor*=1.2;
        if(Build.HasFeat("Medium Armor Master") && FeatArmorTier==2)factor*=moving?1.15:1.3;
        return factor;
    }

    void FeatRescue(SaveRoll roll){
        if(roll.Passed || !Ready || AutoPaused || roll.dc-roll.modifier-roll.proficiency-roll.die>10 ||
            !TriggerFeat("Boon of Fate",3600))return;
        roll.modifier+=10;
        roll.effect+=" · Fate";
        SpellBursts.AccentAt(Signature.Luck,Caster);
    }
    void FeatDefense(ref DamageInfo hit){
        if(!Active || LostTraining || hit.Amount<=0 || !hit.Def.ExternalViolenceFor(Caster))return;
        if(hit.Def.isExplosive && FeatOn("Shield Master") && PhysicalShield)hit.SetAmount(hit.Amount*.5f);
        if(TypedResistance.IsSpellImpact(Caster,hit) || hit.Def.armorCategory?.defName is not ("Sharp" or "Blunt"))return;
        if(!hit.Def.isExplosive && hit.Instigator is Pawn && (Build.Selected("Protector") || Build.Selected("Warden")) && TorsoArmor)
            hit.SetAmount(Math.Max(0,hit.Amount-Proficiency));
        if(Build.HasStyle("Defense") && TorsoArmor && !hit.Def.isExplosive)hit.SetAmount(hit.Amount*.95f);
        if(Build.HasFeat("Heavily Armored") && HeavyFeatArmor)hit.SetAmount(hit.Amount*.85f);
        if(Build.HasFeat("Moderately Armored") && FeatArmorTier==2)hit.SetAmount(hit.Amount*.88f);
        if(Build.HasFeat("Boon of the Night Spirit") && DimCell)hit.SetAmount(hit.Amount*.5f);
        if(hit.Def.isRanged || hit.Def.isExplosive || !FeatOn("Defensive Duelist") || AutoPaused || reactionUntil>PowerTick ||
            !PathReady || hit.Amount<10 || Caster.equipment?.Primary?.def.IsMeleeWeapon!=true ||
            hit.Instigator is not Pawn attacker || !attacker.Spawned || attacker.Map!=Caster.Map ||
            !attacker.HostileTo(Caster) || !attacker.Position.AdjacentTo8WayOrInside(Caster.Position))return;
        hit.SetAmount(Math.Max(0,hit.Amount-20));
        reactionUntil=PowerTick+360;
        Respond(Motion.Bind,attacker,glancing:hit.Amount>0);
        MartialLabel("Defensive Duelist");
    }
    D FeatElement(string key)=>Build.Grant(key) switch{
        "Fire"=>D.Fire,"Acid"=>D.Acid,"Cold"=>D.Cold,"Thunder"=>D.Thunder,"Lightning"=>D.Lightning,
        Progression.LegacyElements=>D.Fire|D.Acid|D.Cold|D.Thunder|D.Lightning,_=>D.Unknown
    };
    void FeatTyped(ref DamageInfo hit,D type,ref float factor){
        if(!Active || LostTraining || factor<=0)return;
        if(factor<1 && Build.HasFeat("Elemental Adept") && (type&FeatElement(Progression.AdeptKey))!=0)factor=1;
        if((type&D.Spell)!=0){
            int affinity=AffinityDamage(type);
            if(affinity>0)hit.SetAmount(hit.Amount+affinity);
            if(Build.HasFeat("Spell Sniper")){hit.SetIgnoreArmor(true);hit.SetAmount(hit.Amount*1.30f);}
        }else if(hit.Weapon?.IsWeapon==true && (type&(D.Bludgeoning|D.Piercing|D.Slashing))!=0 &&
            Build.HasFeat("Boon of Irresistible Offense")){
            hit.SetIgnoreArmor(true);
            factor=1;
        }
    }

    static readonly string[] combatFeats={"Savage Attacker","Tavern Brawler","Charger","Crusher","Grappler","Mage Slayer",
        "Piercer","Poisoner","Polearm Master","Sentinel","Shield Master","Slasher","Boon of Combat Prowess",
        "Boon of Fate","Defensive Duelist","War Caster"};
    void ExtraFeatHit(Pawn victim,ref DamageInfo hit,bool melee){
        bool weapon=hit.Weapon?.IsWeapon==true;
        var type=TypedResistance.Family(hit.Def);
        var enemy=victim.GetComp<OriginComp>();
        if(weapon){
            if(Build.HasFeat("Weapon Master"))hit.SetAmount(hit.Amount*1.2f);
            if(TriggerFeat("Boon of Combat Prowess")){
                hit.SetIgnoreArmor(true);
                hit.SetAmount(hit.Amount*2);
                Cue(BattleCue.Impact);
            }
            if(Build.HasFeat("Mounted Combatant") && (DragonRiding.Available ? DragonRiding.Riding(Caster) :
               Caster.Faction!=null && Caster.Map.mapPawns.SpawnedPawnsInFaction(Caster.Faction).Any(p=>p!=Caster && p.RaceProps.Animal && !p.Downed &&
                   p.Position.InHorDistOf(Caster.Position,3f))))hit.SetAmount(hit.Amount*1.25f);
            if(!melee && Build.HasFeat("Crossbow Expert") && Caster.Position.InHorDistOf(victim.Position,5f))hit.SetAmount(hit.Amount*1.25f);
            if(victim.RaceProps.IsFlesh && CanTriggerFeat("Poisoner")){
                float exposure=.12f*Math.Clamp(1-victim.GetStatValue(StatDefOf.ToxicResistance),0f,1f)*(enemy?.CloudkillFactor??1f);
                if(exposure>0){
                    StartFeat("Poisoner");
                    HealthUtility.AdjustSeverity(victim,HediffDefOf.ToxicBuildup,exposure);
                    if(!victim.Spawned || victim.Dead || victim.Downed)return;
                }
            }
        }
        if(type==D.Piercing && TriggerFeat("Piercer")){
            hit.SetIgnoreArmor(true);
            hit.SetAmount(hit.Amount*1.25f);
        }
        if(type==D.Slashing && TriggerFeat("Slasher"))victim.stances?.stagger.StaggerFor(240,.5f);
        if(!melee)return;
        if(TriggerFeat("Savage Attacker"))hit.SetAmount(hit.Amount*Rand.Range(1.25f,1.75f));
        bool push=type==D.Bludgeoning && TriggerFeat("Crusher");
        if(Caster.equipment?.Primary==null){
            if(TriggerFeat("Tavern Brawler")){hit.SetAmount(hit.Amount+8);push=true;}
            if(TriggerFeat("Grappler"))victim.GetComp<OriginComp>()?.ApplyControl(Condition.Grappled,180,Caster);
        }
        if(runTick>0 && PowerTick-runTick<=120 && (runStart-Caster.Position).LengthHorizontalSquared>=9 && TriggerFeat("Charger")){
            hit.SetAmount(hit.Amount+12);
            push=true;
        }
        if(FeatOn("Mage Slayer") && enemy!=null && !enemy.FocusFree && TriggerFeat("Mage Slayer")){
            hit.SetAmount(hit.Amount+12);
            victim.stances?.stagger.StaggerFor(120,.5f);
        }
        if(FeatOn("Shield Master") && PhysicalShield && TriggerFeat("Shield Master"))victim.stances?.stagger.StaggerFor(120,.35f);
        if(push && enemy!=null)ApplyBlow(enemy,"Push");
    }

    static readonly string[] commandFeats={"Boon of Dimensional Travel","Telekinetic",
        "Musician","Inspiring Leader","Boon of Spell Recall","Boon of Truesight"};
    int RecallRank(){
        if(spells!=null)
            for(int i=4;i>=1;i--)if(spells.Used(i)>0)return i;
        return 0;
    }
    string FeatUnavailable(string name){
        if(!PathReady || !Build.HasFeat(name))return "Unavailable";
        if(FeatDue(name)>PowerTick)return "Ready in "+Remaining(FeatDue(name));
        if(name=="Boon of Spell Recall" && !Build.HasSharedSlots)return "Retrain this boon to replace it. You have no shared spell slots.";
        if(name=="Boon of Spell Recall" && RecallRank()==0)return "No eligible spent slot";
        if(name is "Musician" or "Inspiring Leader" && Silenced)return "Silenced";
        if(name=="Telekinetic" && Caster.WorkTagIsDisabled(WorkTags.Violent))return "Incapable of violence";
        return null;
    }
    IEnumerable<CombatAction> ExtraFeatCommands(){
        foreach(string name in combatFeats){
            if(!Build.HasFeat(name))continue;
            bool reaction=name is "Boon of Fate" or "War Caster" or "Defensive Duelist" or "Polearm Master" or "Sentinel";
            int due=name is "War Caster" or "Defensive Duelist" or "Polearm Master" or "Sentinel"?reactionUntil:FeatDue(name);
            yield return new CombatAction{
                Id="trigger"+name.Replace(" ",""),Name=name,Description=ClassCatalog.Choice(name).Description,
                Kind=reaction?TrayKind.Reactions:TrayKind.Martial,Icon=FeatureArt.FeatIcon(name),
                Toggle=true,CanAuto=false,Count=!FeatOn(name)?"Off":name=="Shield Master" && !PhysicalShield?"No shield":due>PowerTick?Remaining(due):"On",
                Use=()=>{featDisabled??=new();if(!featDisabled.Remove(name))featDisabled.Add(name);}
            };
        }
        const string sight="Boon of Truesight";
        if(Build.HasFeat(sight))yield return new CombatAction{
            Id="truesightWatch",Name="Truesight watch",CanAuto=false,Toggle=true,Kind=TrayKind.Martial,Icon=FeatureArt.Boon,
            Description="Scan every 6 seconds, even while undrafted. Pausing automation stops the watch. You can still scan manually.",
            Count=!FeatOn(sight)?"Off":AutoPaused?"Paused":"On",
            Use=()=>{featDisabled??=new();if(!featDisabled.Remove(sight))featDisabled.Add(sight);else nextTruesight=0;}
        };
        foreach(string name in commandFeats){
            if(!Build.HasFeat(name))continue;
            int due=FeatDue(name);
            yield return new CombatAction{
                Id="use"+name.Replace(" ",""),Name=name,Description=ClassCatalog.Choice(name).Description,
                Kind=TrayKind.Martial,Icon=FeatureArt.FeatIcon(name),CanAuto=false,
                Count=due>PowerTick?Remaining(due):"Ready",Disabled=FeatUnavailable(name),Use=()=>UseFeat(name)
            };
        }
    }
    void UseFeat(string name){
        if(FeatUnavailable(name)!=null)return;
        switch(name){
            case "Boon of Dimensional Travel":{
                const int range=12;
                bool Open(IntVec3 c)=>Caster.Spawned && Caster.Position.InHorDistOf(c,range) && GroundTarget("misty",c);
                Find.Targeter.BeginTargeting(new TargetingParameters{
                    canTargetLocations=true,canTargetPawns=false,canTargetBuildings=false,validator=t=>Open(t.Cell)
                },t=>{
                    if(FeatUnavailable(name)!=null || !Open(t.Cell))return;
                    StartFeat(name,360);
                    Transport(Caster,t.Cell);
                },t=>{if(Caster.Spawned)GenDraw.DrawRadiusRing(Caster.Position,range);});
                break;
            }
            case "Telekinetic":{
                int range=10;
                bool Legal(Pawn p)=>Caster.Spawned && p is {Spawned:true,Downed:false,Dead:false} && p.Map==Caster.Map &&
                    !p.Position.Fogged(p.Map) && !p.IsPsychologicallyInvisible() && p.HostileTo(Caster) &&
                    InSight(Caster,p,range) && p.GetComp<OriginComp>()!=null;
                Find.Targeter.BeginTargeting(new TargetingParameters{
                    canTargetPawns=true,canTargetBuildings=false,validator=t=>Legal(t.Thing as Pawn)
                },t=>{
                    if(FeatUnavailable(name)!=null || t.Thing is not Pawn p || !Legal(p))return;
                    StartFeat(name);
                    Cue(BattleCue.Focus);
                    ApplyBlow(p.GetComp<OriginComp>(),"Forceful");
                },t=>{if(Caster.Spawned)GenDraw.DrawRadiusRing(Caster.Position,range);});
                break;
            }
            case "Musician":case "Inspiring Leader":
                if(Caster.Faction==null)return;
                bool affected=false;
                foreach(var p in Caster.Map.mapPawns.SpawnedPawnsInFaction(Caster.Faction))
                    if(InSight(Caster,p,10) && p.GetComp<OriginComp>() is OriginComp ally && ally.Ready){
                        if(name=="Musician")ally.concertEnd=PowerTick+3600;
                        else if(!ally.GrantTemp(SpeechPoints,"Inspiring Leader",PowerTick+1800))continue;
                        affected=true;
                        ally.Invalidate();
                        ally.Cue(BattleCue.Grace,p==Caster);
                    }
                if(affected)StartFeat(name,SlotDay/4);
                break;
            case "Boon of Spell Recall":{
                int rank=RecallRank();
                var timers=spells.returns[rank];
                timers.RemoveAt(timers.Count-1);
                StartFeat(name,3600);
                MoteMaker.ThrowText(Caster.DrawPos,Caster.Map,DisplayText.Get($"+1 rank {rank} slot"));
                Cue(BattleCue.Grace);
                break;
            }
            case "Boon of Truesight":
                StartFeat(name);
                RevealHidden(true);
                break;
        }
    }
    // Manual scans repeat the true-form labels on demand. Watch only announces a new contact.
    // This transient set holds no pawn references and drops entries when they go out of sight.
    int RevealHidden(bool manual,IntVec3? projection=null,Pawn observer=null){
        HashSet<int> current=new();
        foreach(var p in Caster.Map.mapPawns.AllPawnsSpawned.ToArray()){
            if(!p.Spawned || p.Position.Fogged(Caster.Map) || (projection.HasValue?!p.Position.InHorDistOf(projection.Value,24):!InSight(observer??Caster,p,16)))continue;
            var subject=p.GetComp<OriginComp>();
            bool invisible=p.IsPsychologicallyInvisible();
            bool veiled=subject?.Controlled(Condition.Veiled)==true;
            bool shifted=subject?.HasForm==true;
            bool infected=ModsConfig.AnomalyActive && HediffDefOf.MetalhorrorImplant!=null &&
                p.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.MetalhorrorImplant) is {Visible:false};
            if(!invisible && !veiled && !shifted && !infected)continue;
            current.Add(p.thingIDNumber);
            if(veiled){subject.cloakEnd=0;subject.Invalidate();}
            if(invisible)InvisibilityUtility.GetInvisibilityComp(p)?.DisruptInvisibility();
            if(infected)MetalhorrorUtility.Detect(p,"Truesight","A metalhorror is hiding inside "+p.LabelShort+".",1f);
            if((manual || seenIllusions?.Contains(p.thingIDNumber)!=true) && (invisible || shifted || veiled))
                MoteMaker.ThrowText(p.DrawPos,p.Map,DisplayText.Get(shifted?"True form · "+p.def.LabelCap:"Revealed"));
        }
        seenIllusions=current;
        if(manual){
            Cue(BattleCue.Focus);
            if(current.Count==0)MoteMaker.ThrowText(Caster.DrawPos,Caster.Map,DisplayText.Get("Nothing hidden"));
        }
        return current.Count;
    }
}
