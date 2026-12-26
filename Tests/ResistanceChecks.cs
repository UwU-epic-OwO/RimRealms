using System;
using System.Linq;
using RimWorld;
using Verse;
using C = RimDND.PathClass;
using D = RimDND.DamageFamily;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeResistance(Action<bool,string> check)
    {
        var old=(build,heroUntil,poisonWardEnd);
        void Add(C path,string sub,int ranks)
        {
            for(int i=1;i<=ranks;i++){
                build.XP=build.Cost;
                string training=build.NeedsTraining(path)?build.AvailableTrainings(path).First():"";
                if(!build.Take(path,training,"",i==3?sub:""))
                    throw new InvalidOperationException($"Resistance setup failed for {path} {i}");
            }
        }
        float Hit(DamageDef def,string spell=null)
        {
            var hit=new DamageInfo(def,20);
            bool absorbed=false;
            using(spell==null?null:TypedResistance.Spell(Caster,null,def,spell))
                TypedDamage(ref hit,ref absorbed);
            return absorbed?0:hit.Amount;
        }
        try{
            build=new Progression();
            heroUntil=new();
            poisonWardEnd=0;
            ProbeMagicalDamage(check);
            if(ModsConfig.BiotechActive){
                var genes=new[]{"fiend","celestial","aberration"}.Select(id=>Caster.genes.AddGene(
                    DefDatabase<GeneDef>.GetNamed("RimRealms_"+id+"Blood"),true)).ToArray();
                try{
                    check(Hit(DamageDefOf.Burn)==10 && Hit(RadiantDamage,"spirits")==10 &&
                        Hit(NecroticDamage)==10 && Hit(DamageDefOf.Blunt,"mindLash")==10 &&
                        Hit(DamageDefOf.Bullet)==20,"Biotech ancestry resistances");
                    Add(C.Sorcerer,"Draconic",6);
                    check(Hit(DamageDefOf.Burn)==10,"Ancestry and class halve once");
                    build=new Progression();
                }finally{foreach(var gene in genes)Caster.genes.RemoveGene(gene);}
            }
            Add(C.Barbarian,"Wild Heart",3);
            check(Hit(DamageDefOf.Bullet)==20,"Inactive Bear has no protection");
            heroUntil[C.Barbarian]=PowerTick+60;
            check(Hit(DamageDefOf.Bullet)==10 && Hit(DamageDefOf.Burn)==10 &&
                Hit(DamageDefOf.Cut,"steel")==20,"Bear, bullets and force wounds");
            using(MagicalDamage.Impact(Caster,null,DamageDefOf.Bullet,true))
                check(Hit(DamageDefOf.Bullet)==10,"Rage still resists magical piercing");
            var custom=new DamageDef{defName="TestAcid",modExtensions=new(){new DamageFamilyExtension{family=D.Acid}}};
            check(TypedResistance.Family(custom)==D.Acid && Hit(RadiantDamage)==20,"Extension mapping and unmapped beam");
            Add(C.Sorcerer,"Draconic",6);
            build=Progression.Unpack(build.Pack());
            check(Hit(DamageDefOf.Burn,"bolt")==10 && Hit(DamageDefOf.Burn,"strike")==15,
                "Multiclass resistance after reload and mixed Flame Strike");
            heroUntil.Clear();
            build=new Progression();
            Add(C.Wizard,"Abjuration",14);
            check(Hit(RadiantDamage,"spirits")==10 && Hit(RadiantDamage)==20 &&
                Hit(DamageDefOf.Burn,"ray")==10 && Hit(DamageDefOf.Burn)==20,
                "Source-less pulse and projectile tags do not leak into vanilla hits");
            using(MagicalDamage.Impact(Caster,null,DamageDefOf.Bullet,true))
                check(Hit(DamageDefOf.Bullet)==20,"Spell Resistance does not halve enchanted weapon hits");
            poisonWardEnd=PowerTick+60;
            check(CloudkillFactor==1,"Toxic stat already includes poison ward");
            build=new Progression();
            Add(C.Druid,"Land",10);
            check(CloudkillFactor==0 && Protection().Factor(D.Poison)==0,
                "Poison immunity overrides resistance");
        }finally{
            (build,heroUntil,poisonWardEnd)=old;
        }
    }

    internal void ProbeOldBody(Action<bool,string> check){
        var torso=Caster.RaceProps.body.corePart;
        var wound=Caster.health.hediffSet.hediffs.OfType<Hediff_Injury>().First(h=>h.Part==torso);
        check(SetupControls.BodyHealth && recordedBodyPool==InternalVitality && Wizard==16,
            "Legacy opt-in and class restored, vitality "+recordedBodyPool);
        check(Math.Abs(wound.Severity/torso.def.GetMaxHealth(Caster)-8.36f/93f)<.002f,
            "Legacy torso wound preserved "+wound.Severity+" / "+torso.def.GetMaxHealth(Caster));
    }

    internal void ProbeBody(Action<bool,string> check,bool reload){
        var p=Caster;
        var set=p.health.hediffSet;
        var arm=set.GetNotMissingParts().First(b=>b.def.defName=="Arm");
        float Max()=>arm.def.GetMaxHealth(p);
        float Fraction()=>set.hediffs.OfType<Hediff_Injury>().Where(h=>h.Part==arm).Sum(h=>h.Severity)/Max();
        check(SetupControls.BodyHealth && !RimDndMod.Settings.newColonyHealth,"Save opts in independently of default");
        if(reload){
            check(Build.Level==1 && recordedBodyPool==InternalVitality && Math.Abs(Fraction()-.8f)<.01f &&
                !p.Dead && !set.PartIsMissing(arm),"Injured pawn after reload "+Fraction()+" of "+Max());
            return;
        }
        if(p.Drafted)p.drafter.Drafted=false;
        var scores=GeneratedScores().Scores.ToArray();
        void Change(Progression next){build=next;ApplySpent(origin);Invalidate();}
        Change(AdventurerDraft(C.Barbarian,20,false,scores));
        check(UnifiedIncomingDamageFactor==1 && Math.Abs(BodyMultiplierFor(p)-InternalVitality/50f)<.001f &&
            Math.Abs(CurrentVitality-InternalVitality)<=1,"One vitality multiplier, no extra resistance or spell scaling");
        var injury=(Hediff_Injury)HediffMaker.MakeHediff(HediffDefOf.Cut,p,arm);
        injury.Severity=Max()*.8f;
        p.health.AddHediff(injury,arm);
        float initial=Max();
        check(Fraction()>.79f && !p.Downed,"Injured Barbarian "+injury.Severity+" / "+initial);
        adventurerLevel=20;
        check(CommitRecruit(AdventurerDraft(C.Wizard,20,false,scores)),"Rebuild into Wizard");
        check(Max()<initial && Math.Abs(Fraction()-.8f)<.01f && !set.PartIsMissing(arm),"Wounded Wizard "+injury.Severity+" / "+Max());
        float prior=injury.Severity;
        check(HealWounds(p,1) && Math.Abs(prior-injury.Severity-BodyMultiplierFor(p))<.001f,"Scaled injury healing");
        injury.Severity=prior;
        Change(AdventurerDraft(C.Wizard,1,false,scores));
        check(prior>Max() && !p.Dead && !set.PartIsMissing(arm) && Math.Abs(Fraction()-.8f)<.01f,
            "Level loss "+injury.Severity+" / "+Max());
        Change(null);
        check(!p.Dead && !set.PartIsMissing(arm) && Math.Abs(Fraction()-.8f)<.01f,"Class removed "+injury.Severity+" / "+Max());
        Change(AdventurerDraft(C.Wizard,1,false,scores));
    }

    void ProbeTouchAndFocus(Action<bool,string> check){
        build=AdventurerDraft(C.Wizard,20,false,GeneratedScores().Scores);
        Invalidate();
        UnlockPages(new int[Pages.Length]);
        unprepared=new(Pages.Select(p=>p.id));toLearn=null;
        ResetPreparation();
        foreach(string id in new[]{"chill","drain","hold","haste","sun"}){
            int i=SpellLists.Index(id);
            if(PlanFor(i).Fit(i,true))unprepared.Remove(id);
            check(Prepared(id),"Prepared "+id);
        }
        var map=Caster.Map;
        var bear=PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed("Bear_Grizzly"));
        try{
            GenSpawn.Spawn(bear,GenAdj.CellsAdjacent8Way(Caster).First(c=>c.InBounds(map) && c.Standable(map) &&
                c.GetFirstPawn(map)==null && GenSight.LineOfSight(Caster.Position,c,map,true)),map);
            check(ManualTarget("chill",bear) && !AutoOffenseCandidate("chill",bear),"Manual wildlife selection stays separate from autocast");
            foreach(string area in new[]{"sun","strike","silence","flare"}){
                var picker=PrayerTargets(area);
                check(picker.CanTarget(new TargetInfo(Caster.Position,map)) && picker.CanTarget(bear) &&
                    !picker.CanTarget(Caster) && !AutoOffenseCandidate(area,bear),"Ground and deliberate neutral selection · "+area);
            }
            float before=bear.health.summaryHealth.SummaryHealthPercent;
            check(BeginGround("sun",8,Caster.Position) && ReleaseSpell() &&
                divineReady["sun"]>PowerTick && bear.health.summaryHealth.SummaryHealthPercent==before,
                "Sunburst resolves on ground without harming incidental neutrals");
            bear.mindState.enemyTarget=Caster;
            check(ManualTarget("chill",bear) && ManualTarget("drain",bear),"Retaliating wild animal can be targeted");
            bear.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.Manhunter,forced:true,forceWake:true,transitionSilently:true);
            foreach(string id in new[]{"chill","drain"}){
                int rank=Pages[SpellLists.Index(id)].rank;
                Caster.stances.SetStance(new Stance_Cooldown(120,bear,null));
                check(GenUI.TargetsAt(bear.DrawPos,PrayerTargets(id),true).FirstOrDefault().Thing==bear &&
                    GenUI.TargetsAt(bear.Position.ToVector3Shifted(),PrayerTargets(id),true).FirstOrDefault().Thing==bear,
                    "Vanilla cursor selects bear by sprite and cell · "+id);
                check(OrderCast(id,rank,bear) && spells.weaving,"Melee recovery allows "+id);
                check(ReleaseSpell(),"Touch spell resolves · "+id);
            }
            Caster.stances.SetStance(new Stance_Mobile());
            Ledger.hasteUntil=PowerTick+1200;Ledger.grantedHasteUntil=PowerTick+1200;Ledger.hasteSource=Caster;
            check(CastProblem("hold",2,automatic:true)!=null && CastProblem("hold",2)==null &&
                CastProblem("hold",2,true,true)!=null && Hasted,"Auto preserves focus through release");
            int clicks=0;
            var action=new CombatAction{Id="hold",Kind=TrayKind.Spells,Name="Hold Person",Description="Test",Use=()=>clicks++};
            MarkFocusAction(action);
            action.Use();
            check(clicks==0 && Hasted,"First manual click warns without breaking focus");
            action.Use();
            check(clicks==1,"Second click confirms the same replacement");
        }finally{
            if(!bear.Destroyed)bear.Destroy();
        }
    }
    internal void ProbeSupportSheet(Action<bool,string> check,Action<string> report){
        themeOverride=(int)SheetTheme.Vanilla;
        ProbeVitalitySheet();
        armorUntil=PowerTick+9000;
        guidanceUntil=PowerTick+900;
        blessEnd=PowerTick+1200;
        Invalidate();
        var rows=PowerLines(true,true);
        report(string.Join(" | ",rows.Select((line,i)=>DisplayText.Get(line)+" "+rows.Timer(i))));
        int armorRow=rows.FindIndex(line=>line=="Mage Armor");
        check(armorRow>=0 && rows.Timer(armorRow)=="RR_TempSeconds".Translate(150).ToString(),
            "Health lists Mage Armor duration separately in the active language");
        report(MageArmor.Ratings);
        bool chinese=GenCommandLine.CommandLineArgPassed("rrchinese");
        foreach(var lang in new[]{LanguageDatabase.defaultLanguage,LanguageDatabase.activeLanguage}){
            report(lang.folderName+" keys "+lang.keyedReplacements.Count+" Mage Armor "+
                (lang.keyedReplacements.TryGetValue("RRText_Mage_Armor_fcffa7ce6",out var entry)?entry.value:"missing"));
            foreach(var error in lang.loadErrors.Where(e=>e.Contains("RimRealms")).Take(3))report(error);
        }
        report(DisplayText.Get(Pages[1].detail));
        check(MageArmor.Ratings.Contains(chinese?"利器":"Sharp") &&
            DisplayText.Get(Pages[1].detail).Contains(chinese?"钢制板甲":"steel plate") &&
            rows.Any(line=>DisplayText.Get(line).Contains(chinese?"法师护甲":"Mage Armor")),
            "Mage Armor paragraph, active row and ratings use "+(chinese?"Simplified Chinese":"English"));
        check(rows.Count>=5 && !rows.Contains(MageArmor.Ratings),"Health rows count each protection once");
        var part=new ClassPart{parentStat=StatDefOf.MoveSpeed};
        var req=StatRequest.For(Caster);
        float value=1;
        part.TransformValue(req,ref value);
        var text=part.ExplanationPart(req);
        report(text);
        check(text!=null && text.Contains(DisplayText.Get("Haste")) && text.Contains("×"+value.ToString("0.####")),"Move speed source and gameplay multiplier agree");
        armorUntil=PowerTick;
        check(!PowerLines(true,true).Any(r=>r.StartsWith("Mage Armor")),"Expired armor disappears from Health");
        armorUntil=PowerTick+9000;
    }
    internal void ProbeVitalitySheet(){
        build=AdventurerDraft(C.Wizard,20,false,GeneratedScores().Scores);
        Invalidate();
        GrantTemp(16,"False Life",PowerTick+1800);
        Ledger.hasteUntil=PowerTick+720;Ledger.grantedHasteUntil=PowerTick+720;Ledger.hasteSource=Caster;
        CharacterSheet.Open(Caster,SheetPage.Scores);
    }
    internal void ProbeBalance(Action<bool,string> check){
        check(!SetupControls.BodyHealth,"Unmarked old save keeps resistance");
        var settings=RimDndMod.Settings;
        int oldPercent=settings.enemyLevelPercent,oldActivity=settings.enemyAbilityActivity,oldCap=settings.enemySpellCap;
        Pawn test=null;
        try{
            var saved=settings.Copy();
            saved.enemyLevelPercent=125;saved.enemyAbilityActivity=2;saved.enemySpellCap=3;
            string file=System.IO.Path.Combine(GenFilePaths.SaveDataFolderPath,"balance-options.xml");
            SafeSaver.Save(file,"BalanceProbe",()=>Scribe_Deep.Look(ref saved,"options"));
            Options loaded=null;
            Scribe.loader.InitLoading(file);
            try{Scribe_Deep.Look(ref loaded,"options");}finally{Scribe.loader.FinalizeLoading();}
            var applied=new Options();
            applied.Use(loaded.Copy());
            check(applied.enemyLevelPercent==125 && applied.enemyAbilityActivity==2 && applied.enemySpellCap==3,"Hostile settings survive Apply and XML reload");
            loaded.enemyLevelPercent=0;loaded.enemyAbilityActivity=-1;loaded.enemySpellCap=4;
            applied.Use(loaded);
            check(applied.enemyLevelPercent==100 && applied.enemyAbilityActivity==0 && applied.enemySpellCap==3,"Invalid options cannot silently enable killing words");
            settings.enemyLevelPercent=100;settings.enemyAbilityActivity=1;settings.enemySpellCap=9;
            foreach(var (id,raw) in new[]{("fireball",34),("shatter",22),("meteorSwarm",80),("daggers",14),
                ("prismWall",58),("magicMissile",7),("symbol",48),("wallFire",14),("disintegrate",88)}){
                string value=SpellBalance.Damage(id,raw).ToString();
                string detail=Pages[DivineIndex(id)].detail;
                check(detail.Contains(value) && DisplayText.Get(detail).Contains(value),"Spellbook damage · "+id);
            }
            check(DamageByRank("daggers").Contains("3 → 48") && DamageByRank("fireball").Contains("4 → 76")
                && StrikeHigher("acidArrow").Contains("3 → 39"),"Rounded damage by slot rank");
            if(LanguageDatabase.activeLanguage.folderName.StartsWith("ChineseSimplified")){
                check(DisplayText.Get("Extra Attack ×3")=="额外攻击 ×3" && DisplayText.Get("Extra Attack ×4")=="额外攻击 ×4",
                    "Simplified Chinese Fighter attack progression");
                for(int i=0;i<Pages.Length;i++){
                    string body=DisplayText.Get(SpellProse(i));
                    if(body.Contains("damage",StringComparison.OrdinalIgnoreCase))
                        throw new Exception("Untranslated damage for "+Pages[i].id+" "+body);
                }
                check(!"RR_SpellDamage".Translate(68).ToString().Contains("damage"),"Localized damage in spellbook and rank picker");
                check(DisplayText.Get(Pages[DivineIndex("fireball")].detail).Contains("火焰"),"Simplified Chinese Fireball");
            }
            check(SpellBalance.Percent(0)==100 && SpellBalance.Convert(3,34)==68 && SpellBalance.Convert(9,160)==200 &&
                SpellBalance.Convert(1,18)==50,"Spell conversion table matches documented rank examples");
            check(RaidLevels.ScaledLevel(10,75)==8 && RaidLevels.ScaledLevel(10,100)==10 &&
                RaidLevels.ScaledLevel(10,125)==13 && RaidLevels.ScaledLevel(10,150)==15 &&
                RaidLevels.ScaledLevel(20,150)==20 && RaidLevels.ScaledLevel(1,75)==1,
                "Enemy level scaling rounds and clamps to 1–20");
            settings.enemyAbilityActivity=0;int measured=RaidCastDelay(true);
            settings.enemyAbilityActivity=1;int standard=RaidCastDelay(true);
            settings.enemyAbilityActivity=2;int aggressive=RaidCastDelay(true);
            check(measured==540 && standard==180 && aggressive==60 && measured>standard && standard>aggressive,
                "Hostile cast pauses follow activity tier");
            settings.enemySpellCap=3;
            check(EnemySpellAllowed("hold") && EnemySpellAllowed("fireball") && !EnemySpellAllowed("pwk") &&
                !EnemySpellAllowed("disintegrate"),"Ranks 1–3 allow low magic and block high magic");
            settings.enemySpellCap=6;
            check(EnemySpellAllowed("disintegrate") && !EnemySpellAllowed("pwk"),
                "Ranks 1–6 allow mid magic but still block Power Word Kill");
            settings.enemySpellCap=9;
            check(EnemySpellAllowed("pwk"),"All ranks enable hostile Power Word Kill validation");

            int[] tens=Enumerable.Repeat(10,6).ToArray();
            foreach(C path in Enum.GetValues(typeof(C))){
                var draft=OriginComp.AdventurerDraft(path,20,path==C.Ranger||path==C.Rogue,tens);
                check(draft!=null && draft.Level==20 && draft.Points==0 && !draft.HasPending && draft.UnclaimedBoon==0,
                    "Complete level 20 "+path+" build spends all ASI and choices");
            }
            var rng=new System.Random(704);
            foreach(C path in Enum.GetValues(typeof(C))){
                for(int n=0;n<32;n++){
                    var scores=Enumerable.Range(0,6).Select(_=>Enumerable.Range(0,4).Select(k=>rng.Next(1,7)).OrderByDescending(v=>v).Take(3).Sum()).ToArray();
                    if(n==0)scores=new[]{17,11,11,20,20,20};
                    if(n==1)scores=new[]{19,18,19,11,13,17};
                    if(n==2)scores=new[]{21,21,21,21,21,21};
                    var draft=AdventurerDraft(path,20,n%2==1,scores,RaidSubclass(path,n));
                    if(draft==null || draft.HasPending || draft.Points>0 &&
                        Enumerable.Range(0,6).Any(i=>scores[i]+draft.Spent(i)<draft.AllocationCap(i)))
                        throw new Exception($"Incomplete {path} draft on {string.Join(",",scores)}");
                    if(Progression.Unpack(draft.Pack()).Pack()!=draft.Pack())throw new Exception("Unstable draft "+path);
                }
            }
            check(true,"384 rolled, high and saturated level-20 drafts spend every legal point and round-trip");
            check(SpellBalance.Damage("meteorSwarm",80)==100 && SpellBalance.Damage("ray",18)==41 &&
                SpellBalance.Damage("bolt",18)==18 && SpellBalance.Damage("psiStrike",18)==18 &&
                SpellBalance.Convert(1,0)==0 && SpellBalance.Convert(2,5)==12,"Per-hit conversion, midpoint rounding and unrelated abilities");
            var fighter=OriginComp.AdventurerDraft(C.Fighter,20,false,tens);
            check(fighter.Spent((int)Ability.STR)>0 && fighter.Spent((int)Ability.DEX)>0 && fighter.Spent((int)Ability.CON)>0,
                "Level 20 melee Fighter ASIs raise STR, DEX and CON");
            var wizard=OriginComp.AdventurerDraft(C.Wizard,20,false,tens);
            check(wizard.Spent((int)Ability.INT)>0 && wizard.Spent((int)Ability.CON)>0 &&
                wizard.HasFeat("Boon of Energy Resistance"),"Level 20 Wizard raises INT and CON and completes its boon");

            test=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                tile:Caster.Map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,
                mustBeCapableOfViolence:true,fixedBiologicalAge:25));
            GenSpawn.Spawn(test,CellFinder.RandomClosewalkCellNear(Caster.Position,Caster.Map,8),Caster.Map);
            var tc=test.GetComp<OriginComp>();
            float before=test.MarketValue;
            Caster.Map.wealthWatcher.ForceRecount();
            float wealthBefore=Caster.Map.wealthWatcher.WealthPawns;
            float storyBefore=Caster.Map.PlayerWealthForStoryteller;
            var data=tc.GeneratedScores();
            data.Scores[(int)Ability.CON]=16;
            check(Math.Abs(tc.UnifiedIncomingDamageFactor-50d/53)<.0001 && tc.CurrentVitality==
                ScaledVitality(null,16,test.HealthScale,test.health.summaryHealth.SummaryHealthPercent),"Unclassed CON applies to damage and power words");
            int current=tc.CurrentVitality;
            tc.GrantTemp(16,"False Life",PowerTick+1800);
            check(tc.CurrentVitality==current && tc.TempHP==16 && (!LanguageDatabase.activeLanguage.folderName.StartsWith("ChineseSimplified") ||
                tc.TempSummary.StartsWith("临时生命值 16/16") && !tc.TempSummary.Contains("False Life") && tc.TempSummary.EndsWith("秒")),
                "Temporary HP is localized and independent of vitality");
            float damage=1;
            var stat=StatDefOf.IncomingDamageFactor;
            var req=StatRequest.For(test);
            stat.parts.OfType<AttributePart>().Single().TransformValue(req,ref damage);
            stat.parts.OfType<ClassPart>().Single().TransformValue(req,ref damage);
            check(Math.Abs(damage-50d/53)<.0001,"Only one CON multiplier across the two stat parts");
            tc.build=OriginComp.AdventurerDraft(C.Fighter,20,false,tens);
            tc.Invalidate();
            Caster.Map.wealthWatcher.ForceRecount();
            float after=test.MarketValue;
            float wealthAfter=Caster.Map.wealthWatcher.WealthPawns;
            float contribution=1;
            StatDefOf.MarketValue.parts.OfType<ClassWealthPart>().Single().TransformValue(req,ref contribution);
            // MarketValue applies vanilla price rounding after the stat parts.
            check(contribution==2 && after>before,
                $"Level 20 friendly Fighter doubles pawn market value {before}->{after} active={tc.Active} host={test.HostFaction} quest={test.IsQuestLodger()} factor={tc.ClassWealthMultiplier} wealth={wealthAfter-wealthBefore}");
            check(wealthAfter>wealthBefore && Math.Abs((wealthAfter-wealthBefore)-(after-before))<2,
                "Class wealth reaches vanilla colony wealth used for raid points");
            if(Caster.Map.TreatAsPlayerHomeForThreatPoints && !Find.Storyteller.difficulty.fixedWealthMode)
                check(Math.Abs(Caster.Map.PlayerWealthForStoryteller-storyBefore-(wealthAfter-wealthBefore))<2,"Wealth reaches storyteller input");
            var prior=settings.mode;
            try{
                settings.mode=WorldMode.Neutral;
                check(Math.Abs(tc.UnifiedIncomingDamageFactor-50d/(50+tc.Build.HitPoints))<.0001 &&
                    tc.ClassWealthMultiplier==2,"Neutral suspends attributes only");
            }finally{settings.mode=prior;}
            check(tc.InternalVitality==50+tc.Build.HitPoints+60 && Math.Abs(tc.UnifiedIncomingDamageFactor-50d/tc.InternalVitality)<.00001 &&
                tc.VitalityTip.Contains(tc.CurrentVitality.ToString()) && !tc.VitalityTip.Contains("ERR"),
                "Unified vitality includes class hit points for a friendly pawn");
            check(ScaledVitality(null,8,1,1)==49 && ScaledVitality(null,16,1,1)==53 &&
                ScaledVitality(null,16,2,.5f)==53,"Unclassed vitality, scale and injuries");
            check(Progression.VitalityGain(C.Wizard,2,-5)==1 && Progression.VitalityGain(C.Fighter,2,3)==9,
                "Each class level gains its Constitution modifier with a minimum of one");
            check(Math.Abs(new ClassWindow(tc).BaseResistance-(1-tc.UnifiedIncomingDamageFactor))<.00001,
                "Planner resistance matches actual vitality");
            tc.ProbeTouchAndFocus(check);
        }finally{
            settings.enemyLevelPercent=oldPercent;settings.enemyAbilityActivity=oldActivity;settings.enemySpellCap=oldCap;
            if(test!=null){
                if(test.Spawned)test.Destroy();
                try{Find.CurrentMap?.wealthWatcher.ForceRecount();}catch{}
            }
        }
    }
}
