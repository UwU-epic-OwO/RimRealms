using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeAllPaths(Action<bool,string> check)
    {
        var savedBuild = build;
        var savedOrigin = origin;
        var paths = Enum.GetValues<PathClass>();
        var names = new HashSet<string>(Effects.All.Keys) { "WorkSpeedGlobal", "SmoothingSpeed" };
        names.UnionWith(Progression.Skills.SelectMany(Progression.TrainingStats).Select(pair=>pair.Key));
        foreach (var path in paths)
            foreach (var option in ClassCatalog.Options(path))
                foreach (var feature in ClassCatalog.For(path,option))
                    names.UnionWith(feature.Changes.Keys);

        var stats = new List<StatDef>();
        foreach (var name in names)
        {
            var stat = DefDatabase<StatDef>.GetNamedSilentFail(name);
            if (stat == null || !Registry.Affected.Contains(stat) || stat.parts?.OfType<ClassPart>().Count() != 1)
                throw new InvalidOperationException($"Missing stat or incorrect ClassPart registration: {name}");
            stats.Add(stat);
        }
        check(true,$"{stats.Count} stat defs and class parts registered");

        void TakeRank(PathClass path,string option,int index)
        {
            int rank = build.Rank(path)+1;
            var choices = build.AvailableTrainings(path);
            string training = build.NeedsTraining(path) ? choices[index % choices.Length] : "";
            string style = path == PathClass.Fighter && rank == 1 ? Progression.Styles[index % Progression.Styles.Length] : "";
            if (!build.Take(path,training,style,rank == 3 ? option : ""))
                throw new InvalidOperationException($"Rejected {path} {option} rank {rank}");
        }

        void Inspect(string context)
        {
            Invalidate();
            if (!Active || !CanAdvance || !Capped || Earned || build.Level != 20)
                throw new InvalidOperationException($"Invalid level cap state for {context}");
            var request = StatRequest.For(Caster);
            foreach (var stat in stats)
            {
                var value = stat.Worker.IsDisabledFor(Caster) ? 0f : Caster.GetStatValue(stat);
                float multiplier = 1;
                stat.parts.OfType<ClassPart>().Single().TransformValue(request,ref multiplier);
                string key = stat.defName;
                double expected = build.Factor(key)*HeroFactor(key)*PowerFactor(key)*PaladinFactor(key);
                if(key=="IncomingDamageFactor")expected=UnifiedIncomingDamageFactor;
                if (!float.IsFinite(value) || !float.IsFinite(multiplier) || multiplier <= 0 ||
                    Math.Abs(multiplier-expected) > .00001*Math.Max(1,expected))
                    throw new InvalidOperationException($"{context} {key}: value {value}, class multiplier {multiplier}, expected {expected}");
            }

            // Inspect the actual commands without triggering targeting, cooldowns or other gameplay.
            var trays = new HashSet<TrayKind>();
            var labels = new HashSet<string>();
            foreach (var gizmo in CompGetGizmosExtra())
            {
                if(gizmo is TrayCommand tray)trays.Add((TrayKind)tray.key);
                if (gizmo is not Command_Action cmd || cmd.action == null ||
                    string.IsNullOrWhiteSpace(cmd.defaultLabel) || string.IsNullOrWhiteSpace(cmd.defaultDesc) ||
                    !labels.Add(cmd.defaultLabel) || cmd.defaultLabel is "Choose class" or "Level up")
                    throw new InvalidOperationException($"Invalid or duplicate command for {context}: {gizmo}");
            }
            var commands=Actions().ToArray();
            if(commands.Any(a=>a.Use==null || string.IsNullOrWhiteSpace(a.Name) || string.IsNullOrWhiteSpace(a.Id) ||
                !trays.Contains(a.Kind)) || commands.Select(a=>a.Id).Distinct().Count()!=commands.Length)
                throw new InvalidOperationException($"Invalid commands in {context}: "+string.Join(", ",commands.Where(a=>a.Use==null || string.IsNullOrWhiteSpace(a.Name) || string.IsNullOrWhiteSpace(a.Id) || !trays.Contains(a.Kind) || commands.Count(b=>b.Id==a.Id)>1).Select(a=>a.Id+"/"+a.Kind).Take(10)));
            labels=commands.Select(a=>a.Name).ToHashSet();
            foreach (var path in HeroClasses)
            {
                bool unlocked = build.Rank(path) >= HeroUnlock(path) && HeroAvailable(path,build.Subclass(path));
                if(path==PathClass.Paladin){
                    if(labels.Contains("Lay on Hands · 5 points")!=unlocked || labels.Contains("Lay on Hands · 1 point")!=unlocked)
                        throw new InvalidOperationException($"{context}: incorrect Lay on Hands commands");
                    continue;
                }
                if (labels.Contains(HeroName(path)) != unlocked)
                    throw new InvalidOperationException($"{context}: incorrect availability of {HeroName(path)}");
            }
            if (labels.Contains("Action Surge") != (Fighter >= 2) || labels.Contains("Fire Bolt") != AvailablePage(0))
                throw new InvalidOperationException($"Incorrect Fighter or Wizard commands for {context}");
        }

        try
        {
            if(RimDndMod.Settings.mode!=WorldMode.Neutral)
            {
                origin=new Block {Kind="Test",Base=new[]{10,10,16,10,10,10}};
                origin.Combine();
                build=new Progression {XP=355000};
                TakeRank(PathClass.Fighter,"",0);
                TakeRank(PathClass.Wizard,"",0);
                var data=Read();
                double con=Effects.All["IncomingDamageFactor"].Value(data.Scores,data.Baseline);
                double shown=new ClassWindow(this).BaseResistance;
                float damage=1;
                var stat=DefDatabase<StatDef>.GetNamed("IncomingDamageFactor");
                stat.parts.OfType<AttributePart>().Single().TransformValue(StatRequest.For(Caster),ref damage);
                check(damage==1,"CON attribute part does not pre-apply IncomingDamageFactor");
                stat.parts.OfType<ClassPart>().Single().TransformValue(StatRequest.For(Caster),ref damage);
                double expectedFactor=50d/(50+build.HitPoints+con*build.Level);
                check(con==3 && Math.Abs(damage-expectedFactor)<.00001 && Math.Abs(damage-(1-shown))<.00001,
                    "CON 16 and Fighter / Wizard hit points apply once through unified vitality");
            }
            // Stat workers can initialize or update a pawn's origin on first read.
            origin = null;
            int count = 0;
            foreach (var path in paths)
            {
                int index = 0;
                foreach (string option in ClassCatalog.Options(path))
                {
                    build = new Progression { XP = 355000 };
                    for (int i=0; i<20; i++) TakeRank(path,option,index);
                    if (build.Subclass(path) != option || build.Rank(path) != 20)
                        throw new InvalidOperationException($"Wrong specialization for {path} {option}");
                    Inspect($"{path} {option}");
                    index++;
                    count++;
                }
            }
            int expected = ModsConfig.BiotechActive ? 74 : 73;
            check(count == expected,$"{expected} available subclasses at level 20 with live stats and commands");

            build = new Progression { XP = 355000 };
            foreach (var path in paths) TakeRank(path,"",0);
            foreach (var path in paths.Take(20 - paths.Length)) TakeRank(path,"",0);
            Inspect($"{paths.Length}-class build");
            check(paths.Length == 13 && build.Classes.Count() == paths.Length && build.Points == 0,
                "All 13 classes have commands, stats and class-specific advancement");
        }
        finally
        {
            build = savedBuild;
            origin = savedOrigin;
            Invalidate();
        }
    }
}
