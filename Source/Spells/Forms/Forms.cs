using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;
using C=RimDND.PathClass;

namespace RimDND;

// Never replace Pawn.def. Health records, references, ideology, apparel and implants belong to the original body.
internal sealed class BodyForm : IExposable
{
    internal string id,source,provider;
    internal bool Valid=>Forms.Legal(source,id) && (provider==null ||
        string.Equals(provider,Forms.Provider(id),StringComparison.OrdinalIgnoreCase));
    internal Pawn author;
    internal int until,capacity,entryLife;
    internal float vitality;
    internal ThingDef race;
    internal Block scores;
    internal bool Poly=>source is "poly" or "truePoly";
    internal bool Focused=>source is not ("wild" or "innate");
    public BodyForm(){}
    public void ExposeData(){
        Scribe_Values.Look(ref id,"form");
        Scribe_Values.Look(ref provider,"provider");
        Scribe_Values.Look(ref source,"source");
        Scribe_References.Look(ref author,"author");
        Scribe_Values.Look(ref until,"until");
        Scribe_Values.Look(ref capacity,"capacity");
        Scribe_Values.Look(ref vitality,"remaining");
        Scribe_Values.Look(ref entryLife,"entryLife");
        if(Scribe.mode==LoadSaveMode.LoadingVars && entryLife<=0)
            entryLife=source=="shapechange"?(int)Math.Ceiling(vitality):capacity;
        if(Scribe.mode==LoadSaveMode.LoadingVars)race=Forms.Race(id);
    }
}

// A race can supply form stats independently of its native abilities and AI.
public sealed class FormProfile : DefModExtension
{
    public int vitality;
    public int wildRank;
    public bool beast=true;
    public bool canCast;
    public List<int> scores;
}

internal static partial class Forms
{
    // Minimum druid rank, base vitality. Moon druids learn the larger forms earlier.
    internal static readonly Dictionary<string,(int rank,int life)> Bodies=new(){
        ["Hare"]=(2,6),["Wolf_Timber"]=(2,28),["Muffalo"]=(2,44),["Cougar"]=(4,38),
        ["Bear_Grizzly"]=(6,58),["Warg"]=(6,46),["Rhinoceros"]=(8,78),
        ["Elephant"]=(10,90),["Megasloth"]=(12,104),["Thrumbo"]=(16,150),
        ["Human"]=(0,36),["Mist"]=(0,20)
    };
    static Forms(){
        foreach(var id in new[]{SkywyrmComp.Race,SkywyrmComp.Frost,SkywyrmComp.Storm,SkywyrmComp.Venom})
            if(Race(id)?.race?.AnyPawnKind!=null)Bodies[id]=(0,165);
        DiscoverBodies();
    }
    internal static int[] Scores(ThingDef def)=>MonsterProfile.For(def)?.Scores.ToArray()??def.GetModExtension<FormProfile>()?.scores?.ToArray()??OriginTemplates.Species(def)??Block.Tens;
    internal static ThingDef Race(string id)=>id==null || id=="Mist"?null:DefDatabase<ThingDef>.GetNamedSilentFail(id);
    internal static string Label(string id)=>id=="Mist"?"Mist":Race(id)?.LabelCap.ToString()??id;
    internal static float Speed(ThingDef race)=>race?.statBases?.Find(v=>v.stat==StatDefOf.MoveSpeed)?.value??4.6f;
    internal static bool IsWyrm(string id)=>id is SkywyrmComp.Race or SkywyrmComp.Frost or SkywyrmComp.Storm or SkywyrmComp.Venom;
    internal static bool Legal(string source,string id){
        if(id==null || !Bodies.ContainsKey(id))return false;
        if(IsWyrm(id))return source is "shapechange" or "truePoly";
        if(inferred.Contains(id) && RimDndMod.Settings.mappedFormsOnly)return false;
        if(kinds.ContainsKey(id) && RimDndMod.ExcludedRace(id))return false;
        if(source=="mistForm")return id=="Mist";
        if(Race(id)?.race==null)return false;
        return source switch{
            "wild" or "animalShapes"=>Bodies[id].rank>0 && Creatures.BeastForm(Race(id)),
            "poly"=>id!="Human" && Creatures.BeastForm(Race(id)),
            "alterSelf"=>id=="Human",
            "truePoly" or "shapechange" or "innate"=>true,
            _=>false
        };
    }
}

public sealed class ChangedBody : Hediff
{
    public override bool ShouldRemove=>pawn?.GetComp<OriginComp>()?.NeedsFormLimits!=true;
    public override string LabelBase=>pawn?.GetComp<OriginComp>()?.FormTitle??base.LabelBase;
}

public sealed partial class OriginComp
{
    BodyForm form,underForm;
    Dictionary<string,int> formWork;
    string preferredWild;
    int changeReady;
    internal bool ChangingShape=>form?.source=="shapechange" && form.author==Caster && MaintainsForm(Caster);
    internal bool ChangeShape(string id){
        if(!ChangingShape || PowerTick<changeReady || Caster.stances?.stunner?.Stunned==true ||
           CastingSpell || id==form.id || !Forms.Legal("shapechange",id))return false;
        form.id=id;
        form.provider=Forms.Provider(id);
        form.race=Forms.Race(id);
        form.scores=null;
        form.capacity=Forms.Bodies[id].life;
        form.vitality=Math.Min(form.capacity,form.vitality);
        form.entryLife=(int)Math.Floor(form.vitality);
        changeReady=PowerTick+360;
        RefreshBody();
        SpellBursts.FormAt(Caster,form);
        return true;
    }
    internal int DisplayLife(string source,string id)=>source=="shapechange" && ChangingShape?
        Math.Min(CurrentVitality,Forms.Bodies[id].life):FormLife(source,id);
    internal bool HasForm=>form!=null;
    internal ThingDef FormRace=>form?.race;
    internal bool IsMist=>form?.id=="Mist";
    internal bool FormHumanoidBody=>FormRace?.race?.Humanlike==true;
    internal bool FormHumanlike=>HasForm?FormHumanoidBody:Caster.RaceProps.Humanlike;
    internal bool NeedsFormLimits=>HasForm && !FormHumanoidBody;
    internal bool FormSuppliesCasting=>FormHumanoidBody && !Caster.RaceProps.Humanlike ||
        form?.source is "innate" or "shapechange" && FormRace?.GetModExtension<FormProfile>()?.canCast==true;
    internal bool FormBlocksCasting=>NeedsFormLimits && !FormSuppliesCasting && !(form.source=="wild" && build?.Rank(C.Druid)>=18);
    internal bool LostTraining=>form?.Poly==true && !FormHumanoidBody || IsMist;
    internal string FormTitle=>!HasForm?null:Forms.Label(form.id)+"   ·   "+Math.Ceiling(form.vitality)+"/"+form.capacity+"   ·   "+Remaining(form.until);
    internal bool MoonShape=>build?.Subclass(C.Druid)=="Moon";
    internal int WildRank(string id)=>MoonShape?Math.Max(2,Forms.Bodies[id].rank-3):Forms.Bodies[id].rank;
    internal int FormLife(string source,string id)=>Forms.Bodies[id].life+(source=="wild"?Build.Rank(C.Druid)*(MoonShape?3:1):0);
    internal bool KnowsWild(string id)=>Forms.Legal("wild",id) && Build.Rank(C.Druid)>=WildRank(id);
    internal string WildDefault=>KnowsWild(preferredWild)?preferredWild:KnowsWild("Bear_Grizzly")?"Bear_Grizzly":"Wolf_Timber";
    internal void ChooseForm(string source,Action<string> chosen)=>Find.WindowStack.Add(new FormChoice(this,source,chosen));

    void ExposeForm(){
        if(Scribe.mode==LoadSaveMode.Saving && !HasForm && preferredWild==null && foldedWeapon==null && wyrmReady<=PowerTick)return;
        Scribe_Deep.Look(ref form,"rrActiveBody");
        Scribe_Deep.Look(ref underForm,"rrUnderlyingBody");
        if(Scribe.mode!=LoadSaveMode.Saving || formWork!=null)
            Scribe_Collections.Look(ref formWork,"rrFormWork",LookMode.Value,LookMode.Value);
        Scribe_Values.Look(ref preferredWild,"rrWildDefault");
        Scribe_Values.Look(ref wyrmReady,"rrShapeBreath");
        Scribe_Values.Look(ref changeReady,"rrChangeReady");
        ExposeFormCombat();
    }
    Block FormScores(){
        if(form.scores!=null)return form.scores;
        var original=ReadOriginal()??Block.Neutral;
        int[] template=IsMist?new[]{1,18,12,10,10,10}:FormHumanoidBody?Block.Tens:
            Forms.Scores(FormRace);
        var values=(int[])template.Clone();
        if(!form.Poly)Array.Copy(original.Scores,3,values,3,3);
        var block=new Block{Kind="Form",Base=values,Scores=values};
        if(Scribe.mode==LoadSaveMode.Inactive)form.scores=block;
        return block;
    }
    internal double FormFactor(string stat){
        if(!HasForm)return 1;
        if(MoonShape && form.source=="wild"){
            if(stat=="IncomingDamageFactor")return .92;
            if(stat=="PainShockThreshold")return 1.08;
            if(GroveRank>=6 && stat=="InjuryHealingFactor")return 1.2;
            if(GroveRank>=6 && stat=="MeleeDamageFactor")return GroveRank>=14?1.37:1.15;
            if(GroveRank>=10 && stat=="PawnTrapSpringChance")return .8;
            if(GroveRank>=14 && stat=="MeleeCooldownFactor")return .84;
        }
        if(stat=="MoveSpeed")return (MoonShape && form.source=="wild" && GroveRank>=10?1.14:1)*(IsMist?6.5:Forms.Speed(FormRace))/Math.Max(.1f,Forms.Speed(Caster.def));
        if(IsMist && stat=="PawnTrapSpringChance")return 0;
        return 1;
    }
    internal bool CanTakeForm(string source,string id)=>Forms.Legal(source,id) && Caster.Spawned && !Caster.Dead &&
        (!Caster.Downed || source is "poly" or "truePoly" or "mistForm") && Caster.RaceProps.IsFlesh && RimDndMod.Included(Caster) &&
        (!HasForm || form.source=="wild" && source is "poly" or "truePoly") &&
        (source!="wild" || KnowsWild(id));

    // For innate monster transformations the caller supplies its own duration and resource policy.
    public bool AssumeInnateForm(string id,int ticks)=>StartForm("innate",id,Caster,ticks);
    internal bool StartForm(string source,string id,Pawn author,int durationTicks){
        if(durationTicks<=0 || !CanTakeForm(source,id) || author==null || !author.Spawned || author.Map!=Caster.Map || author.Dead)return false;
        if(PathIs(C.Druid,3,"Stars"))circleEnd=0;
        int life=FormLife(source,id);
        underForm=form;
        form=new BodyForm{id=id,provider=Forms.Provider(id),source=source,author=author,race=Forms.Race(id),capacity=life,vitality=life,entryLife=life,
            until=PowerTick+Math.Min(int.MaxValue-PowerTick,durationTicks)};
        if(source=="wild")preferredWild=id;
        if(source=="shapechange")changeReady=PowerTick+360;
        if(NeedsFormLimits || form.Poly)CancelCast();
        if(LostTraining)ClearMartialMap();
        if(form.Poly || IsMist)EndRage();
        if(author!=Caster && (form.Poly || IsMist))EndConcentration();
        RefreshBody();
        SpellBursts.FormAt(Caster,form);
        return true;
    }
    internal bool CanDismissForm=>HasForm && (form.author==Caster || !form.Poly && form.author?.Faction==Caster.Faction);
    public void DismissForm(){if(CanDismissForm)EndForm();}
    internal void EndForm()=>LeaveBody(false);
    internal void ClearForms(){
        if(underForm!=null){
            heroUntil?.Remove(C.Druid);
            (heroReady??=new())[C.Druid]=PowerTick+360;
        }
        underForm=null;
        LeaveBody(true);
    }
    void LeaveBody(bool silent){
        if(!HasForm)return;
        var old=form;
        form=underForm?.until>PowerTick && underForm.Valid?underForm:null;
        underForm=null;
        if(old.Focused)old.author?.GetComp<OriginComp>()?.ForgetForm(Caster);
        if(old.source=="wild"){
            heroUntil?.Remove(C.Druid);
            (heroReady??=new())[C.Druid]=PowerTick+360;
        }
        RefreshBody();
        if(!silent && Caster.Spawned && !Caster.Dead)SpellBursts.FormAt(Caster,old,true);
    }
    // Adding the marker tells vanilla to zero every disabled priority. In
    // checkbox mode GetPriority reports 3 even for a saved manual priority of 1.
    // Read the underlying values only on entry, then use the normal setter on exit.
    void RememberFormWork(HediffDef marker){
        var settings=Caster.workSettings;
        if(settings?.Initialized!=true || formWork!=null)return;
        var priorities=HarmonyLib.AccessTools.Field(typeof(Pawn_WorkSettings),"priorities")
            ?.GetValue(settings) as DefMap<WorkTypeDef,int>;
        var tags=marker.stages[0].disabledWorkTags;
        foreach(var work in DefDatabase<WorkTypeDef>.AllDefsListForReading){
            if((work.workTags & tags)==0 || Caster.WorkTypeIsDisabled(work))continue;
            int value=priorities?[work]??settings.GetPriority(work);
            if(value>0)(formWork??=new())[work.defName]=value;
        }
    }
    void RestoreFormWork(){
        if(formWork==null)return;
        var settings=Caster.workSettings;
        if(settings?.Initialized==true)
            foreach(var entry in formWork){
                var work=DefDatabase<WorkTypeDef>.GetNamedSilentFail(entry.Key);
                if(work!=null && !Caster.WorkTypeIsDisabled(work) && !settings.WorkIsActive(work))
                    settings.SetPriority(work,entry.Value);
            }
        formWork=null;
    }
    void RefreshBody(){
        Invalidate();
        trayKinds=null;
        if(Caster.health!=null && !Caster.Dead){
            var def=DefDatabase<HediffDef>.GetNamed(IsMist?"RimRealms_MistBody":"RimRealms_ChangedBody");
            var other=DefDatabase<HediffDef>.GetNamed(!IsMist?"RimRealms_MistBody":"RimRealms_ChangedBody");
            if(Caster.health.hediffSet.GetFirstHediffOfDef(other) is Hediff obsolete)Caster.health.RemoveHediff(obsolete);
            var marker=Caster.health.hediffSet.GetFirstHediffOfDef(def);
            if(NeedsFormLimits && marker==null){
                RememberFormWork(def);
                Caster.health.AddHediff(def);
            }
            else if(!NeedsFormLimits && marker!=null)Caster.health.RemoveHediff(marker);
            Caster.Notify_DisabledWorkTypesChanged();
            if(!NeedsFormLimits)RestoreFormWork();
        }
        if(NeedsFormLimits && Caster.Spawned && Caster.CurJob?.workGiverDef!=null)
            Caster.jobs.EndCurrentJob(JobCondition.InterruptForced);
        RefreshFormCombat();
        RefreshFormVisual();
    }
    public override void PostSpawnSetup(bool respawningAfterLoad){
        base.PostSpawnSetup(respawningAfterLoad);
        FitOnArrival(respawningAfterLoad);
        TrackDouble();
        RegisterSilence();
        if(!respawningAfterLoad && SetupControls.BodyHealth)SyncBody();
        if(lockedDoor!=null)Caster.Map.GetComponent<DoorSeals>().Track(this);
        RegisterShelter();
        if(!HasForm)return;
        if(underForm!=null && (underForm.source!="wild" || !underForm.Valid)){
            underForm=null;
            heroUntil?.Remove(C.Druid);
        }
        if(Caster.Dead || Caster.Downed)ClearForms();
        else if(!form.Valid)LeaveBody(true);
        else RefreshBody();
    }
    void TickForm(){
        if(!HasForm)return;
        if(Caster.Downed || Caster.Dead){ClearForms();return;}
        if(form.until<=PowerTick || form.Focused && form.author?.GetComp<OriginComp>()?.MaintainsForm(Caster)!=true){
            EndForm();return;
        }
        TickFormCombat();
    }
    // Forms catch wound damage before the original body can lose a part. Excess continues as one original hit.
    void FormHit(ref DamageInfo hit,ref bool absorbed){
        if(absorbed || !HasForm || hit.Amount<=0 || !hit.Def.harmsHealth || hit.Def.execution || hit.Def.consideredHelpful)return;
        float left=hit.Amount;
        while(left>0 && HasForm){
            float damage=Math.Min(left,form.vitality);
            left-=damage;
            form.vitality-=damage;
            if(form.vitality<=0)EndForm();
        }
        if(left>0){hit.SetAmount(left);return;}
        absorbed=true;
        if(build?.Level>0){CheckMarkDamage(hit.Amount);CheckConcentration(hit.Amount);}
    }
    public override string CompInspectStringExtra()=>InspectWithClass(ConditionSummary());
}
