using System;
using System.Text.RegularExpressions;

namespace WordBridge;

// Never infer chronology from a dictionary or a numbered key. Only sibling
// segments of one display value have a reliable order. Ambiguous boundaries
// (speaker headers, scripts, blank lines, tags and UI labels) stop propagation.
internal static class AdjacentText
{
    static readonly RegexOptions Options=RegexOptions.None|RegexOptions.CultureInvariant;
    static readonly Regex Follow=new(@"^(?:it(?:['’]s)?|they(?:['’]re)?|its|their|these|those|this|that|then|he|she|his|her|them|instead|also|otherwise|however|while it|when it|if it|while they|when they|if they)\b|\b(?:it|them|him|her|its|their)\b",Options|RegexOptions.IgnoreCase);
    static readonly Regex Plain=new(@"^[A-Za-z][A-Za-z0-9 '\u2019,.!?%\-]{4,142}$",Options);
    static readonly Regex Fragment=new(@"[a-zA-Z]{2,}",Options);
    internal static string Select(int role,string preceding,string current)
    {
        if(role is KoreanRole.Name or KoreanRole.Menu || preceding==null || current.Length>165 || current.Length<4)return null;
        string prev=preceding.Trim();
        if(!Plain.IsMatch(prev) || !prev.Contains(' ') || !Fragment.IsMatch(prev))return null;
        if(current.Length==0 || current.TrimStart().StartsWith('-') || current.Contains(':') ||
           current.IndexOfAny(new[]{'[',']','{','}','<','>','\\','/','\n','\r','\t'})>=0)return null;
        return Follow.IsMatch(current)?prev:null;
    }
}
