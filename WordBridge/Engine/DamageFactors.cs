using System;
using System.Text.RegularExpressions;

namespace WordBridge;

// Each clause has its own direction, amount and unit. Do not infer a target,
// multiply percentages, reorder slots, or parse part of an unrecognised clause.
internal static class DamageFactors
{
    const StringComparison CI=StringComparison.OrdinalIgnoreCase;
    const RegexOptions O=RegexOptions.CultureInvariant|RegexOptions.IgnoreCase|RegexOptions.ExplicitCapture;
    const string N=RuleLine.Amount;
    static readonly Regex Multiplier=new(@"\A(?:your )?(?<what>total damage|damage dealt|damage taken|outgoing damage|incoming damage) (?:is )?multiplied by "+N+@"x\z",O);
    static readonly Regex Verb=new(@"\Ayou (?<who>deal|take|receive) "+N+@"(?:x|% (?<direction>more|less)) damage\z",O);
    static readonly Regex Percent=new(@"\A(?:your )?(?<what>total damage|damage dealt|damage taken|outgoing damage|incoming damage) (?:is )?(?<change>increased|decreased|reduced) by "+N+@"%\z",O);
    static readonly Regex Connector=new(@",? (?:but|and) ",O);
    internal static bool Candidate(string s)=>s.Contains("damage",CI) &&
        (s.Contains("x damage",CI) || s.Contains("multiplied by",CI) ||
         (s.Contains('%') && (s.Contains("by ",CI) || s.Contains("more damage",CI) || s.Contains("less damage",CI))));

    readonly record struct Part(bool Incoming,bool Total,string Amount,string Change)
    {
        public string Subject=>Incoming?"받는 피해량":Total?"주는 총 피해량":"주는 피해량";
        public string ChangeTo=>Change==null?Amount+"배":Amount+"% "+Change;
        public string End=>Change==null?ChangeTo+"가 됩니다.":ChangeTo+"합니다.";
    }
    static Part? Parse(string s)
    {
        var m=Verb.Match(s);
        if(m.Success){
            string direction=m.Groups["direction"].Value;
            return new Part(!m.Groups["who"].Value.Equals("deal",CI),false,m.Groups["n"].Value,
                direction.Length==0?null:direction.Equals("more",CI)?"증가":"감소");
        }
        m=Multiplier.Match(s);
        if(!m.Success)m=Percent.Match(s);
        if(!m.Success)return null;
        string what=m.Groups["what"].Value,change=m.Groups["change"].Value;
        return new Part(what.Equals("damage taken",CI)||what.Equals("incoming damage",CI),
            what.Equals("total damage",CI),m.Groups["n"].Value,
            change.Length==0?null:change.Equals("increased",CI)?"증가":"감소");
    }
    internal static string Render(string s)
    {
        if(s.EndsWith(".",StringComparison.Ordinal))s=s[..^1];
        string prefix="";
        if(s.StartsWith("while ",CI)||s.StartsWith("during ",CI)){
            int stop=s.IndexOf(", ",StringComparison.Ordinal);
            if(stop<0||AbilityLimit.State(s[..stop]) is not string state)return null;
            prefix=state+" ";s=s[(stop+2)..];
        }
        string[] parts=Connector.Split(s,3);
        if(parts.Length>2 || Parse(parts[0]) is not Part first)return null;
        if(parts.Length==1)return prefix+first.Subject+"이 "+first.End;
        if(Parse(parts[1]) is not Part second || first.Incoming==second.Incoming)return null;
        string join=first.Change!=null?"하고 ":second.Change==null?", ":"가 되고 ";
        return prefix+first.Subject+(prefix.Length==0?"은 ":"이 ")+first.ChangeTo+join+second.Subject+"은 "+second.End;
    }
}
