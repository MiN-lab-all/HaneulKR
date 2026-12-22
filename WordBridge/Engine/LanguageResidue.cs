using System;
using System.Text.RegularExpressions;

namespace WordBridge;

// A diagnostic only. A run of ordinary English in a Korean result is worth
// checking. Names, authors, code and music titles are not evidence of a failure.
// This flag is never used to substitute or discard text on its own.
internal static class LanguageResidue
{
    static readonly Regex Strip=new(
        @"(?:https?://|www\.)\S+|\{[^{}\r\n]*\}|<[^>\r\n]+>|\[c/(?:[a-zA-Z0-9]+|\{[^{}]+\}):|\[[a-zA-Z]+(?:/[^]:\r\n]+)?:[^\]\r\n]*\]|[A-Za-z_][A-Za-z_0-9]*(?:[/\\_.][A-Za-z_0-9]+)+|\\[nrt]",
        RegexOptions.CultureInvariant);
    // Do not concatenate text across punctuation, line breaks or icons.
    static bool Plain(string s)
    {
        int count=0,ordinary=0;
        for(int i=0;i<s.Length;){
            char ch=s[i];
            if(!char.IsAsciiLetter(ch)){
                if(ch is not (' ' or '\t' or ',' or '-'))count=ordinary=0;
                i++;
                continue;
            }
            int start=i++;
            while(i<s.Length && (char.IsAsciiLetter(s[i])||s[i] is '\'' or '’' or '-'))i++;
            var token=s.AsSpan(start,i-start);
            if(token.Length>=2 && char.IsAsciiLetterLower(token[0]))ordinary++;
            count++;
            if(count>=4 && ordinary>=2)return true;
        }
        return false;
    }
    internal static bool Candidate(string key,string answer)
    {
        if(answer==null || answer.Length<9 || answer.AsSpan().IndexOfAnyInRange('a','z')<0)return false;
        if(key.Contains("MusicBox",StringComparison.OrdinalIgnoreCase) ||
           key.Contains("MusicDisplay",StringComparison.OrdinalIgnoreCase) ||
           key.Contains(".Credits.",StringComparison.OrdinalIgnoreCase) ||
           key.Contains(".Authors.",StringComparison.OrdinalIgnoreCase))return false;
        if(answer.AsSpan().IndexOfAny("[{<\\/_.")>=0)answer=Strip.Replace(answer,"|");
        return Plain(answer);
    }
}
