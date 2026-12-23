using System;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Linq;
namespace WordBridge;

// Resolve only unambiguous, same-mod display names outside tags. Record conflicts explicitly.
// Context is local to one run. Do not modify a reviewed line or the user's own translations.
internal sealed class TooltipContext {
    static readonly RegexOptions O=Patterns.Compile|RegexOptions.CultureInvariant;
    static readonly Regex Label=new(@"^Mods\.([A-Za-z0-9_]+)\.(?:Items|NPCs|Projectiles|Buffs|Mounts|Tiles|Walls|Biomes|Abilities|Skills)\..+\.DisplayName$",O);
    static readonly Regex Name=new(@"^[A-Z][a-zA-Z'-]+(?: (?:of |of the |the |and )?[A-Z][a-zA-Z'-]+){1,4}$",O);
    static readonly Regex Hangul=new(@"^[가-힣][가-힣 ·'-]{1,60}$",O);
    // Single words can be ambiguous in prose ("Can", "The", "Power").
    // They may fill an explicit noun slot, never a free-text substitution.
    static readonly Regex Single=new(@"^(?:[A-Z][A-Za-z'-]{2,42}|(?:[A-Z]\.){2,6} [A-Z][A-Za-z'-]{1,28})$",O);
    static readonly Regex Dotted=new(@"^(?:[A-Z]\.){2,6} [가-힣][가-힣 ·'-]{1,48}$",O);
    static readonly Regex Ignore=new(TextTokens.Special+@"|\{[^{}\r\n]*\}|\[[^:\]\r\n]+:[^\]\r\n]*\]|<[^>\r\n]+>|[A-Za-z0-9_]+(?:[./\\][A-Za-z0-9_-]+)+",O);
    static readonly Regex Word=new(@"(?<![a-zA-Z0-9_.])(?:[A-Z][a-zA-Z'-]+)(?: (?:of |of the |the |and )?[A-Z][a-zA-Z'-]+){1,4}(?![a-zA-Z0-9_])",O);
    static readonly Regex SafeUse=new(@"\.(?:Tooltip|Description|Dialogue|Chat|Lore|Help|Bestiary|SetBonus|SpawnInfo|Tips)(?:\.|$)",O);
    readonly Dictionary<string,Dictionary<string,string>> byMod=new(StringComparer.Ordinal);
    internal void Add(string key,string text,Func<string,string> vetted) {
        if(text==null || text.Length is <3 or >64 || !key.EndsWith(".DisplayName",StringComparison.Ordinal))return;
        var m=Label.Match(key);
        bool single=Single.IsMatch(text);
        if(!m.Success || !(single||Name.IsMatch(text)) || text.StartsWith("The ",StringComparison.Ordinal))return;
        string val=vetted(key)??GameTerms.Translate(key,text);
        if(val==null||!Hangul.IsMatch(val)&&!(Dotted.IsMatch(val)&&text.StartsWith(val[..val.IndexOf(' ')],StringComparison.Ordinal)))return;
        string mod=m.Groups[1].Value;
        if(!byMod.TryGetValue(mod,out var names))byMod[mod]=names=new(StringComparer.Ordinal);
        if(names.TryGetValue(text,out var prev) && prev!=val)names[text]=null;
        else names[text]=val;
    }
    // Calculated only during the single-threaded scan, after all names were registered.
    readonly Dictionary<(string Owner,bool Current),string> signatures=new();
    internal string Signature(string owner,bool current=true){
        if(!byMod.TryGetValue(owner,out var names))return "";
        if(!signatures.TryGetValue((owner,current),out var result)){
            var rows=new System.Text.StringBuilder();
            foreach(var pair in names.OrderBy(k=>k.Key,StringComparer.Ordinal)){
                string key=pair.Key,value=pair.Value;
                if(!current && !CommunityTerms.PriorCacheRow(key,ref value))continue;
                rows.Append(key.Length).Append(':').Append(key).Append(value?.Length??-1).Append(':').Append(value);
            }
            signatures[(owner,current)]=result=rows.Length==0?"":SourceRules.Id(owner,rows.ToString());
        }
        return result;
    }
    // Exact English names only. A collision in this mod's display names is stored
    // as null so that quest requirements can fall back to the normal translator.
    internal string QuestName(string owner,string phrase)=>
        byMod.TryGetValue(owner,out var names) && names.TryGetValue(phrase,out var found) ? found : null;
    // Distinguish a missing term from an ambiguous one. Only a missing
    // term is allowed to fall back to the independent common-noun list.
    internal bool Registered(string owner,string text,out string translation)
    {
        translation=null;
        return owner!=null && byMod.TryGetValue(owner,out var names) && names.TryGetValue(text,out translation);
    }
    // Do this before translating a sentence. Waiting until afterwards loses
    // a name if the network interprets it as ordinary words. A marker must
    // survive the numeric and slot checks before it can be restored.
    internal string MarkNames(string owner,string phrase,Func<string,string> mark)
    {
        if(string.IsNullOrEmpty(owner) || !phrase.Contains(' ') ||
           !byMod.TryGetValue(owner,out var names))return phrase;
        return Word.Replace(phrase,m=>{
            var word=m.Value;
            if(names.TryGetValue(word,out var label))return label==null?word:mark(label);
            if(word.StartsWith("The ",StringComparison.Ordinal) &&
               names.TryGetValue(word[4..],out label) && label!=null)return mark(label);
            return word;
        });
    }
    internal string Resolve(string key,string original,string value){
        if(value==null||!SafeUse.IsMatch(key)||value.Length<4||!value.Contains(' ')||!Word.IsMatch(value))return value;
        if(!byMod.TryGetValue(key.Split('.',3)[1],out var names))return value;
        var protectedSpans=Ignore.Matches(value);
        var result=Word.Replace(value,m=>{
            if(protectedSpans.Any(t=>t.Index<m.Index+m.Length&&t.Index+t.Length>m.Index))return m.Value;
            if(!original.Contains(m.Value,StringComparison.Ordinal)||!names.TryGetValue(m.Value,out var v)||v==null)return m.Value;
            return v;
        });
        return result;
    }
    static readonly Regex Scene=new(@"^(?:this |the |an? )?(?:weapon|bow|staff|gun|you|it|blade|laser|cannon|rifle|wand|crossbow|sword)?\s*(?:fire[sd]?|throw[sn]?|shoots?|emits?|release[sd]?|launch(?:es)?|charges?|when .{1,76}, (?:fire|shoot|launch|release)s?)\b",O|RegexOptions.IgnoreCase);
    static readonly Regex Refer=new(@"^(?:it |they |this projectile |the projectiles? |these projectiles )(?<tail>pierces? .+|explodes? on impact|(?:is|are) not affected by gravity|pass(?:es)? through walls|bounces? off walls|homes? in on (?:nearby )?enemies|ignores? gravity|cannot pierce enemies|cannot penetrate walls|(?:does|do) not pierce enemies|cannot pass through walls)$",O|RegexOptions.IgnoreCase);
    // Inspect the whole tooltip first. An empty separator or a new topic clears the antecedent.
    internal static string[] Link(string text) {
        if(text.Length>4096 || !text.Contains('\n'))return null;
        string[] lines=text.Split('\n');
        string[] fixes=null;
        string subject=null;
        for(int i=0;i<lines.Length;i++){
            string line=lines[i].Trim().TrimEnd('.');
            var m=Refer.Match(line);
            if(m.Success && subject!=null){
                string tail=m.Groups["tail"].Value;
                string ko=tail.ToLowerInvariant() switch {
                    "explode on impact" or "explodes on impact"=>"충돌하면 폭발합니다.","are not affected by gravity" or "ignore gravity" or "is not affected by gravity" or "ignores gravity"=>"중력의 영향을 받지 않습니다.",
                    "pass through walls" or "passes through walls"=>"벽을 통과합니다.","bounce off walls" or "bounces off walls"=>"벽에 튕깁니다.","home in on nearby enemies" or "homes in on nearby enemies"=>"주변 적을 추적합니다.",
                    "home in on enemies" or "homes in on enemies"=>"적을 추적합니다.","do not pierce enemies" or "cannot pierce enemies" or "does not pierce enemies"=>"적을 관통하지 못합니다.",
                    "cannot pass through walls" or "cannot penetrate walls"=>"벽을 통과하지 못합니다.",_=>null};
                string value=ko==null?WeaponText.Line(subject+" "+tail):ko;
                if(value!=null){
                    fixes??=new string[lines.Length];
                    int a=lines[i].Length-lines[i].TrimStart().Length;
                    fixes[i]=lines[i][..a]+value+lines[i][lines[i].TrimEnd().Length..].TrimEnd('\r');
                }
            } else {
                subject=null;
                if(Scene.IsMatch(line) && (WeaponText.Line(line)!=null||SituationKorean.Phrase(line)!=null)){
                    var obj=Patterns.Match(line,@"\b(beam|ray|arrow|bullet|projectile|laser|javelin|bolt|spear|fireball)s?\b",RegexOptions.IgnoreCase);
                    if(obj.Success)subject=obj.Groups[1].Value;
                }
            }
        }
        return fixes;
    }
}
