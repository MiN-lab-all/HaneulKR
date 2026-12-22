using System;
using System.Text.RegularExpressions;

namespace WordBridge;

internal static class DialogueMeaning
{
    const RegexOptions Flags=RegexOptions.CultureInvariant|RegexOptions.IgnoreCase;
    static readonly Regex Imperative=new(@"\A(?:(?:please|hey|now|just)[:,!]?\s+)?(?:don't|do not|never)\s+(?!you\b|we\b|I\b|they\b|he\b|she\b|it\b)[a-z]",Flags);
    static readonly Regex Prohibition=new(@"(?:하지|지|진|지는|지들|하지는|는) *(?:마|마라|마세요|마십시오|말거라|말게|말아|말아요|말아라|말도록|마시게|마시오|마시죠|말라고)(?:$|[.!?…~ ]|라고)",Flags);
    static readonly Regex Unknown=new(@"\A(?:I|we) (?:can't|cannot|can not) (?:quite |really |exactly )?(?:tell (?:if|whether|who|what|why|which|when|where|how)|figure out|make out|place|understand|remember|recall|work out|think of|decide)\b",Flags);
    static readonly Regex NotKnown=new(@"(?:모르|몰라|몰랐|모를|가늠이 안|짐작이 안|생각이 안|기억이 안|떠오르지 않)",Flags);
    static readonly Regex Suggest=new(@"\AWhy don't (?:you|we) (?:come back|go|try|take|bring|stop by|visit|check|have a look|talk to|ask|meet|leave|wait|rest|look around)\b[^.!?\r\n]*\?\z",Flags);
    static readonly Regex Proposal=new(@"(?:어때요|어떨까|어때|어떻겠어|어떻겠어요|어떠세요|어떻습니까|어떠냐|어떨까요|어떻겠느냐|어떻겠나|어떤가|어떨까나)\?\z",Flags);
    internal static bool NegativeRendered(string source,string korean)
    {
        if(source.Length>190 || korean.Length>300)return false;
        var s=source.Replace('’','\'');
        if(Imperative.IsMatch(s) && Prohibition.IsMatch(korean))return true;
        if(Unknown.IsMatch(s) && NotKnown.IsMatch(korean))return true;
        return Suggest.IsMatch(s) && Proposal.IsMatch(korean);
    }
}
