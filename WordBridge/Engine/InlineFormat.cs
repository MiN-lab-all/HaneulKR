using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Linq;

namespace WordBridge;

// Keep the surrounding sentence intact when an icon or a printf argument is
// embedded in it. Control codes never reach the network. Full color wrappers
// are handled by the structured parser, whose inner text remains translatable.
internal sealed class InlineFormat
{
    static readonly Regex Atomic=new(TextTokens.Special+
        @"|\[(?:i(?:/[^:\]\r\n]+)?|image|item|centeritem|g|a|glyph|achieve|p|npc):[^\]\r\n]+\]",
        RegexOptions.None|RegexOptions.CultureInvariant);
    static readonly Regex Prose=new(@"[A-Za-z]{2,}",RegexOptions.None|RegexOptions.CultureInvariant);
    static readonly Regex Generated=new(@"\{H[0-7]\}",RegexOptions.None|RegexOptions.CultureInvariant);
    static readonly Regex Prefix=new(@"^[ \t]*(?:\[(?:i(?:/[^:\]\r\n]+)?|item|centeritem|npc):[^\]\r\n]+\][ \t]*)+",RegexOptions.CultureInvariant);
    static readonly Regex Counter=new(@"^(?:개|마리|명|회|번째|초|분|점|칸|발|배|원)(?=$|[ \t,.!?]|씩|(?:만|을|를|이|가|에|로|과|와|까지|으로|마다|입니다)(?:$|[ \t,.!?]))",RegexOptions.CultureInvariant);
    string prefix="";
    readonly List<string> tokens=new();
    internal string Masked {get;private set;}
    internal static InlineFormat Prepare(string line)
    {
        if(line.Length is <6 or >220 || line.AsSpan().IndexOfAny("[%<".AsSpan())<0 ||
           line.Contains("{H",StringComparison.Ordinal) || line.Contains("[c/",StringComparison.Ordinal) ||
           line.Contains("<color",StringComparison.Ordinal) || line.Contains("</",StringComparison.Ordinal))return null;
        // Leading item icons label the line. They are neither a quantity nor
        // an argument of a verb. Keep them completely outside the model.
        var lead=Prefix.Match(line);
        if(lead.Success)line=line[lead.Length..];
        var match=Atomic.Match(line);
        if(!match.Success)return null;
        var mask=new InlineFormat{prefix=lead.Value};
        if(match.Index==0 && !match.NextMatch().Success && match.Value[0]=='[')return null;
        string masked=Atomic.Replace(line,m=>{
            int i=mask.tokens.Count;
            if(i>=8)return m.Value;
            mask.tokens.Add(m.Value);
            return "{H"+(char)('0'+i)+"}";
        });
        if(masked.Length>165 || masked.AsSpan().IndexOfAny("[]<>\\%".AsSpan())>=0 && Atomic.IsMatch(masked) ||
           masked.IndexOfAny(new[]{'[',']','<','>','\\'})>=0 || !Prose.IsMatch(Generated.Replace(masked,"")))return null;
        mask.Masked=masked;
        return mask;
    }
    internal string Restore(string value)
    {
        if(string.IsNullOrEmpty(value)||value==Masked || !SourceRules.Korean.IsMatch(value))return null;
        var found=Generated.Matches(value);
        if(found.Count!=tokens.Count)return null;
        for(int i=0;i<tokens.Count;i++){
            var m=found[i];
            if(m.Value[2]!=(char)('0'+i))return null;
            // A numeric mask for an item icon cannot count creatures, seconds,
            // projectiles, or physical objects. Fall back to the markup parser.
            if(tokens[i][0]=='[' && Counter.IsMatch(value.AsSpan(m.Index+m.Length)))return null;
        }
        return prefix+Generated.Replace(value,m=>tokens[m.Value[2]-'0']);
    }
}
