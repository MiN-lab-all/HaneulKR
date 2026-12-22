using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace WordBridge;

// Each independent English line must match a complete form, with the same
// semantic slot types, signs and positions. Never predict the icon's name,
// a keyboard binding, or a buff ID. The normal validator runs after restoration.
internal static class EquipmentLines
{
    static readonly Regex Parts=new(@"\[(?:i(?:/[^:\]\r\n]+)?|item|cbuff):[^\]\r\n]+\]|\[c/[a-fA-F0-9]{6}:|\[[A-Z][A-Z_0-9]{1,32}\]|\]|[+]?\d+(?:\.\d+)?%?",RegexOptions.CultureInvariant);
    static readonly Regex Marker=new(@"@[A-Z]+@",RegexOptions.CultureInvariant);
    static readonly Regex Rows=new(@"\r\n|[\r\n]|\\n",RegexOptions.CultureInvariant);
    static string TypeOf(string s)
    {
        if(s[0]==']')return "@E@";
        if(s[0]!='[')return s.EndsWith('%')?s[0]=='+'?"@PA@":"@P@":s[0]=='+'?"@NA@":"@N@";
        if(s.StartsWith("[c/",StringComparison.Ordinal))return "@C@";
        if(s.StartsWith("[cbuff:",StringComparison.Ordinal))return "@B@";
        return s.Contains(':')?"@I@":"@K@";
    }
    internal static string Line(string raw)
    {
        if(raw.Length is <4 or >640 || raw.Contains('@'))return null;
        string s=raw.Trim();
        if(s.Length==0)return raw;
        var data=new List<string>();
        var shape=Parts.Replace(s,m=>{data.Add(m.Value);return TypeOf(m.Value);});
        if(data.Count>16 || !EquipmentData.Forms.TryGetValue(SourceRules.Id("gear.1",shape),out var output))return null;
        int index=0;
        bool ok=true;
        string line=Marker.Replace(output,m=>{
            if(index>=data.Count||TypeOf(data[index])!=m.Value){ok=false;return "";}
            return data[index++];
        });
        if(!ok||index!=data.Count)return null;
        int off=raw.Length-raw.TrimStart().Length;
        return raw[..off]+line+raw[(off+s.Length)..];
    }
    internal static string Match(string key,string raw)
    {
        bool summon=raw.StartsWith("Spawn",StringComparison.Ordinal) ||
            key.Contains(".Summon",StringComparison.Ordinal);
        if(!summon && (!raw.Contains("[i",StringComparison.Ordinal)||
           !(key.Contains(".Items.",StringComparison.Ordinal)||key.EndsWith("Tooltip",StringComparison.Ordinal))))return null;
        var outText=new System.Text.StringBuilder();
        int offset=0;
        for(var br=Rows.Match(raw);;br=br.NextMatch()){
            int end=br.Success?br.Index:raw.Length;
            string row=raw[offset..end];
            if(!string.IsNullOrWhiteSpace(row)){
                var result=Line(row);
                if(result==null)return null;
                outText.Append(result);
            }else outText.Append(row);
            if(!br.Success)break;
            outText.Append(br.Value);
            offset=end+br.Length;
        }
        return outText.ToString();
    }
}
