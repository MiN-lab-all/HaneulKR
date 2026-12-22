using System;
using System.Text.RegularExpressions;

namespace WordBridge;

// Two speech-only residuals share the base network. Prefer the second for
// multi-sentence dialogue, transfers between people and formal threats.
// These are features of the text, never a mod ID or a test-string lookup.
internal static class DialoguePolicy
{
    const RegexOptions C=RegexOptions.CultureInvariant;
    static readonly Regex End=new(@"(?<=[.!?]) +(?=[A-Za-z0-9가-힣])",C);
    static readonly Regex Recipient=new(@"\b(?:give|gives|giving|gave|given|take|takes|taking|took|taken|bring|brings|bringing|brought|lent|lend|lends|lending|borrow(?:s|ed|ing)?|owe[sd]?|owing|paid|pay|pays|paying|buy|buys|buying|bought|sell|sells|selling|sold|return(?:s|ed|ing)?)\b",C|RegexOptions.IgnoreCase);
    static readonly Regex Proper=new(@"\w [A-Z][a-z]{2,}\b",C);
    static readonly Regex Title=new(@"주인님|손님|선생님|오빠|형님|할아버지|아가씨|용사님|폐하|주군|공주님|왕자님|대장님|누나|나리",C);
    static readonly Regex TitleSource=new(@"\b(?:master|guest|customer|teacher|sir|lady|madam|brother|sister|grandpa|grandfather|hero|champion|majesty|lord|prince|princess|captain|commander|chief|boss)\b",C|RegexOptions.IgnoreCase);
    static readonly Regex Prohibition=new(@"^(?:please[ ,]+)?(?:don't|do not|never) (?:let|touch|take|open|leave|sell|buy|give|drink|press|steal|move|enter|use|eat|tell|say|bring|try|call|forget|trust|go|follow|turn|cross|wait|look|throw|ask|drop|put|pass|wake|disturb|break|stand)\b",C|RegexOptions.IgnoreCase);
    static readonly Regex DoNot=new(@"지 *(?:말|마|않|못)|지[는도] *(?:말|마)|진 *(?:마|말)|금지|안 돼|안 됩|안 된다|면 안|지 않도록|잊지|마세요|말라|말도록|하지 말",C);

    // Check scope per sentence, so the speaker's promise cannot be mistaken
    // for a request in the following sentence. These checks can only decline
    // a specialist prediction. They never edit the predicted words.
    static readonly Regex Promise=new(@"^(?:I|We)(?:'ll| will| promise(?: that)? (?:I'll|I will|we'll|we will)| am going to| are going to) [a-z]",C|RegexOptions.IgnoreCase);
    static readonly Regex Order=new(@"(?:주세요|해 줘|해 둬|해 놔|해 봐|[가오하세려두]세요|십시오|해라|거라|오너라|도록 해)[.!…~]*$",C);
    static readonly Regex NotOne=new(@"\b(?:not|isn't|wasn't|aren't|weren't) the one(?:s)? (?:who|that|to)\b",C|RegexOptions.IgnoreCase);
    static readonly Regex NotOnly=new(@"(?:만|뿐)(?:이|은|인 게)? (?:아니|아닌|아냐|아닙|아닐)",C);
    static readonly Regex ReportedPast=new(@"\b(?:claim(?:ed|s)?|swears?|swore|says?|said|insist(?:s|ed)?|told me) (?:that )?(?:I|we|they|she|he|you) (?:saw|met|found|gave|bought|killed|lost|took|broke|ate|stole|heard|sold|sent|left|won|paid|taught|opened|closed)\b",C|RegexOptions.IgnoreCase);
    static readonly Regex Future=new(@"겠다고|겠다는|[갈할볼될줄낼] 거라고",C);
    static readonly Regex Noise=new(@"^[a-z]{1,10}-[a-z]{1,14}!+$",C|RegexOptions.IgnoreCase);

    internal static int Select(ModelInput input)
    {
        var s=input.Text;
        if(input.Role is not (4 or 5 or 9) || s==null || s.Length is <3 or >185 ||
           !string.IsNullOrEmpty(input.Previous) || s.AsSpan().IndexOfAny("\"[]<>\\{}\n\r\t“”")>=0)return 0;
        if(s.Contains(';') || (!s.Contains(' ') && Noise.IsMatch(s)))return 0;
        if(input.Role==9 || End.IsMatch(s) || Proper.IsMatch(s) || Recipient.IsMatch(s))return 3;
        return 2;
    }

    internal static bool Accept(ModelInput input,string answer)
    {
        if(!RetryPolicy.Alternative(input,answer))return false;
        string s=input.Text;
        if(Title.IsMatch(answer) && !TitleSource.IsMatch(s))return false;
        if(Prohibition.IsMatch(s.Replace('’','\'')) && !DoNot.IsMatch(answer))return false;
        if(s.AsSpan().Count('?')!=answer.AsSpan().Count('?'))return false;
        var lines=End.Split(s);
        if(lines.Length>1 && !SpeechLines.Sound(lines,answer))return false;
        var reply=End.Split(answer);
        if(lines.Length!=reply.Length)return false;
        for(int i=0;i<lines.Length;i++){
            string original=lines[i].Replace('’','\'');
            string clause=reply[i];
            if(Promise.IsMatch(original) && Order.IsMatch(clause))return false;
            if(NotOne.IsMatch(original) && NotOnly.IsMatch(clause))return false;
            if(ReportedPast.IsMatch(original) && Future.IsMatch(clause))return false;
            int register=SpeechRegister.Register(clause);
            if(input.Role==4 ? register==5 : register==4)return false;
        }
        return true;
    }
}
