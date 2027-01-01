using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using Verse;

namespace RimDND;

// Feature names, subclass choices and spell IDs also act as persistent keys.
// Localize only at RimRealms display boundaries, before measuring the text.
internal static class DisplayText
{
    const string Prefix="RRText_";
    static LoadedLanguage language;
    static int englishCount,activeCount;
    static readonly Dictionary<string,string> exact=new(StringComparer.Ordinal);
    static readonly Dictionary<string,string> cache=new(StringComparer.Ordinal);
    static readonly Dictionary<char,List<string>> phrases=new();
    static readonly Dictionary<string,List<Template>> formats=new();
    static readonly Regex placeholder=new(@"\{[0-9]+\}");
    static readonly Regex firstWord=new(@"[a-zA-Z]+");
    static readonly Regex spaces=new(@"[ \t]+");
    static string Normal(string text)=>spaces.Replace(text.Trim()," ");

    // Only fixed text is matched. Placeholders consume literal spans between
    // separators, never interpreting argument text as a format or a pattern.
    sealed class Template
    {
        readonly string[] segments;
        readonly string translated;
        readonly bool numbersOnly;
        internal readonly int LiteralLength;
        internal Template(string key,string translation){
            segments=placeholder.Split(key);
            numbersOnly=key=="{0} of {1}" || key=="{0} s" || key=="{0} seconds" ||
                key=="Rank {0}" || key=="Level {0}" || key=="{0} cells" || key=="{0}-cell radius";
            foreach(string part in segments)LiteralLength+=part.Length;
            translated=translation;
        }
        internal string Match(string text){
            if(!text.StartsWith(segments[0],StringComparison.Ordinal) ||
                !text.EndsWith(segments[^1],StringComparison.Ordinal))return null;
            int start=segments[0].Length;
            var args=new string[segments.Length-1];
            for(int i=1;i<segments.Length;i++){
                int end=i==args.Length?text.Length-segments[i].Length:text.IndexOf(segments[i],start,StringComparison.Ordinal);
                if(end<=start)return null;
                // A column, e.g. "24 cells · 4-cell radius", is not one argument.
                if(text.AsSpan(start,end-start).IndexOfAny('·','\n','/')>=0)return null;
                if(numbersOnly && !double.TryParse(text.AsSpan(start,end-start),out _))return null;
                args[i-1]=Simple(text.Substring(start,end-start));
                start=end+segments[i].Length;
            }
            return placeholder.Replace(translated,m=>int.TryParse(m.Value.AsSpan(1,m.Length-2),out int index) &&
                index<args.Length ? args[index] : m.Value);
        }
    }
    static IEnumerable<(string key,string text)> SourcePhrases(LoadedLanguage english){
        // The default language can have metadata but no keyed text. Never
        // force a global language reload or overwrite another mod's strings.
        bool hasPhrases=false;
        foreach(var id in english.keyedReplacements.Keys)
            if(id.StartsWith(Prefix,StringComparison.Ordinal)){hasPhrases=true;break;}
        if(hasPhrases){
            foreach(var pair in english.keyedReplacements)
                if(pair.Key.StartsWith(Prefix,StringComparison.Ordinal))yield return (pair.Key,pair.Value.value);
            yield break;
        }
        using var stream=typeof(DisplayText).Assembly.GetManifestResourceStream("RimRealms.Phrases");
        if(stream==null)yield break;
        using var reader=new StreamReader(stream);
        while(reader.ReadLine() is string key && reader.ReadLine() is string text)
            yield return (key,text.Replace("\\n","\n"));
    }
    static void Load(LoadedLanguage active,LoadedLanguage english){
        language=active;
        englishCount=english.keyedReplacements.Count;
        activeCount=active.keyedReplacements.Count;
        exact.Clear();cache.Clear();phrases.Clear();formats.Clear();
        foreach(var (id,text) in SourcePhrases(english)){
            if(!active.keyedReplacements.TryGetValue(id,out var replacement) ||
                string.IsNullOrWhiteSpace(replacement.value) || replacement.value==text)continue;
            string key=Normal(text);
            if(key.Length==0)continue;
            if(placeholder.IsMatch(key)){
                string token=key.StartsWith("{")?"":firstWord.Match(key).Value;
                if(!formats.TryGetValue(token,out var templates))formats[token]=templates=new();
                templates.Add(new Template(key,replacement.value));
                continue;
            }
            exact[key]=replacement.value;
            if(!phrases.TryGetValue(key[0],out var list))phrases[key[0]]=list=new();
            list.Add(key);
        }
        foreach(var list in phrases.Values)list.Sort((a,b)=>b.Length.CompareTo(a.Length));
        // "Rank {0} slots" must be preferred over "Rank {0}".
        foreach(var list in formats.Values)list.Sort((a,b)=>b.LiteralLength.CompareTo(a.LiteralLength));
    }
    static bool Word(char ch)=>ch is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or '_';
    static string Simple(string value){
        if(exact.TryGetValue(value,out string found))return found;
        StringBuilder result=null;
        int pending=0;
        for(int i=0;i<value.Length;i++){
            if(i>0 && Word(value[i-1]) || !phrases.TryGetValue(value[i],out var list))continue;
            foreach(string key in list){
                int end=i+key.Length;
                if(end>value.Length || end<value.Length && Word(value[end]) ||
                    string.CompareOrdinal(value,i,key,0,key.Length)!=0)continue;
                result??=new StringBuilder(value.Length);
                result.Append(value,pending,i-pending).Append(exact[key]);
                pending=end;i=end-1;break;
            }
        }
        return result==null?value:result.Append(value,pending,value.Length-pending).ToString();
    }
    static string Convert(string value){
        if(exact.TryGetValue(value,out string found))return found;
        string line=Normal(value);
        if(line.Length==0)return value;
        if(exact.TryGetValue(line,out found))return found;
        // Spell descriptions may consist of a fixed paragraph followed by
        // level-dependent figures. Match the complete paragraph first.
        if(line.Length>24 && phrases.TryGetValue(line[0],out var fragments))
            foreach(string prefix in fragments){
                if(prefix.Length<16)break;
                if(prefix.EndsWith(".") && line.Length>prefix.Length && line[prefix.Length]==' ' &&
                    line.StartsWith(prefix,StringComparison.Ordinal))
                    return exact[prefix]+" "+Get(line.Substring(prefix.Length+1));
            }
        string leading=firstWord.Match(line).Value;
        if(leading.Length>0 && formats.TryGetValue(leading,out var specific))
            foreach(var t in specific)if(t.Match(line) is string matched)return matched;
        if(formats.TryGetValue("",out var general))
            foreach(var t in general)if(t.Match(line) is string matched)return matched;
        if(value.Contains('\n'))return string.Join("\n",Array.ConvertAll(value.Split('\n'),Get));
        if(value.Contains('·'))return string.Join("  ·  ",Array.ConvertAll(value.Split('·'),part=>Get(part.Trim())));
        if(value.Contains(" / "))return string.Join(" / ",Array.ConvertAll(value.Split(" / "),part=>Get(part.Trim())));
        return Simple(line);
    }
    // Light and Divination each name both a spell and a specialization.
    internal static string School(string school)=>school=="Divination"?"RimRealms_DivinationSchool".Translate().ToString():Get(school);
    internal static string Specialization(PathClass path,string name)=>
        path==PathClass.Cleric && name=="Light"?"RimRealms_LightDomain".Translate().ToString():
        path!=PathClass.Wizard?Get(name):name switch{
            // These IDs name practitioners in English. Chinese lists the school
            // alongside the other four schools without changing NPC titles.
            "Conjurer"=>"RR_WizardConjurer".Translate().ToString(),
            "Enchanter"=>"RR_WizardEnchanter".Translate().ToString(),
            "Necromancer"=>"RR_WizardNecromancer".Translate().ToString(),
            "Transmuter"=>"RR_WizardTransmuter".Translate().ToString(),
            _=>School(name)
        };
    public static string Get(string text){
        if(string.IsNullOrEmpty(text))return text;
        var current=LanguageDatabase.activeLanguage;
        var english=LanguageDatabase.defaultLanguage;
        if(current==null || english==null || current==english)return text;
        // A mod can ask for UI text while keyed data is still being loaded.
        // Rebuild the fragment table when the language dictionaries fill in.
        if(current!=language || englishCount!=english.keyedReplacements.Count ||
            activeCount!=current.keyedReplacements.Count)Load(current,english);
        if(exact.Count==0 || text.Length>8192)return text;
        if(exact.TryGetValue(text,out string localized))return localized;
        if(cache.TryGetValue(text,out var hit))return hit;
        if(cache.Count>=2048)cache.Clear();
        var result=Convert(text);
        cache[text]=result;
        return result;
    }
}
