using System;
using System.Text.RegularExpressions;

namespace WordBridge;

internal static class SpeechLines
{
    static readonly Regex Ending=new(@"(?<=[.!?]) +(?=[가-힣A-Za-z'""‘“])",RegexOptions.CultureInvariant);
    static readonly Regex Neg=new(@"\b(?:not|never|no one|don't|won't|cannot|can't|didn't|wasn't|weren't|aren't|isn't|couldn't|wouldn't|haven't|hasn't)\b",RegexOptions.CultureInvariant|RegexOptions.IgnoreCase);
    static readonly Regex Negative=new(@"않|못|없|아니|아닌|아냐|말아|말라|마라|마세요|지 마|그만|금지|싫|불가|모르|몰라|몰랐|면역|거절|필요 없|아직|잘못|부족|안 돼|(?:^| )안 |아닙|아닐|불가능|금물|지 말|접어|안 해|진 마|걱정 마|사양|별로|관심 없",RegexOptions.CultureInvariant);
    static readonly Regex Fragment=new(@"\b(?:X|I\.V\.|Mr|Mrs|Ms|Dr|Jr|St|Capt|Ltd|Prof)\.|\.\.\.|[<>\\/\[\]{}_$#]|[A-Z][A-Z]{1,}\b",RegexOptions.CultureInvariant);
    internal static bool Eligible(string source)=>source.Length<=162 && !Fragment.IsMatch(source);
    internal static bool Sound(string[] original,string answer)
    {
        string[] output=Ending.Split(answer);
        if(output.Length!=original.Length)return false;
        for(int i=0;i<original.Length;i++){
            var s=original[i];var y=output[i];
            if(y.Length*6<s.Length || !SourceRules.Korean.IsMatch(y) || !RetryPolicy.Numeric(s,y))return false;
            if(s.Contains('?')!=y.Contains('?') || (s.EndsWith('!')&&!y.EndsWith('!')))return false;
            if(Neg.IsMatch(s) && !Negative.IsMatch(y) && !DialogueMeaning.NegativeRendered(s,y))return false;
            if(MeaningCheck.ReversedEffect(s,y))return false;
            if(i>0 && string.Equals(y,output[i-1],StringComparison.Ordinal)&&!string.Equals(s,original[i-1],StringComparison.Ordinal))return false;
        }
        return true;
    }
}
