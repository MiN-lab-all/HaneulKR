using System;
using System.Text.RegularExpressions;

namespace WordBridge;

// Raw model inputs contain numeric masks. This object only requests another
// decoding attempt. It never changes a number, appends punctuation or supplies
// a word that wasn't predicted. The ordinary postprocessor still runs afterwards.
internal static class RetryPolicy
{
    static readonly Regex Negative=new(@"^(?:I |we |you |he |she |they |it |there )?(?:cannot|can't|couldn't|don't|didn't|won't|mustn't|wouldn't|wasn't|weren't|isn't|aren't|haven't|hasn't|never|will not|could not|did not|do not|does not|can not|must not|would not)\b",RegexOptions.CultureInvariant|RegexOptions.IgnoreCase);
    // Korean naturally rewords English negatives in idioms and tag questions.
    // An affirmative response to "don't mind" or "never seen" is not evidence
    // of lost negation. Catch obvious prohibitions and inability only.
    static readonly Regex Paraphrase=new(@"^(?:(?:I|we|you|he|she|they|it) )?(?:(?:don't|do not|does not|didn't|did not) (?:mind|doubt|worry|feel so good|know about|believe I|suppose|recall)|(?:can't|cannot|couldn't) (?:wait|help|believe|stand)|never (?:seen|thought|mind|know)|(?:isn't|aren't|won't|don't|wouldn't|couldn't|can't) (?:that|this|it|you|we|I|he|she))\b",RegexOptions.CultureInvariant|RegexOptions.IgnoreCase);
    static readonly Regex NegativeKo=new(@"않|못|없|아니|아닌|아냐|말아|말라|마라|마세요|지 마|그만|금지|싫|불가|모르|몰라|몰랐|면역|거절|필요 없|아직|잘못|부족|안 돼|(?:^| )안 |아닙|아닐|아닐까|아닙니다|불가능|금물|지 말|접어|안 해|진 마|걱정 마|모를|사양|별로|[좀 ]마[.!?]",RegexOptions.CultureInvariant);
    static readonly Regex Owe=new(@"^(?<subject>I|you) (?:still |already )?(?:owe|paid|lent|sold|gave) (?<who>me|you)\b",RegexOptions.CultureInvariant|RegexOptions.IgnoreCase);
    static readonly Regex Forward=new(@"(?:제가|내가|나는|난|저는|전) [^.!?\n]{0,24}(?:주[었면고]|줬|드리|드릴|건넸|빚|갚|팔았|빌려|냈)",RegexOptions.CultureInvariant);
    static readonly Regex Backward=new(@"(?:네가|그쪽이|너는|넌|자네가|당신이|손님이) [^.!?\n]{0,24}(?:주[었면고]|줬|주셨|주셔|건넸|빚|갚|팔았|빌려|냈)",RegexOptions.CultureInvariant);
    internal static bool Inverted(string source,string answer)
    {
        var m=Owe.Match(source);
        if(!m.Success)return false;
        bool toMe=m.Groups["who"].Value.Equals("me",StringComparison.OrdinalIgnoreCase);
        if(toMe!=m.Groups["subject"].Value.Equals("you",StringComparison.OrdinalIgnoreCase))return false;
        return toMe?Forward.IsMatch(answer):Backward.IsMatch(answer);
    }
    internal static bool Numeric(string source,string target)
    {
        if(!source.AsSpan().ContainsAnyInRange('0','9')&&!target.AsSpan().ContainsAnyInRange('0','9'))
            return source.AsSpan().Count('%')==target.AsSpan().Count('%');
        var a=SourceRules.Number.Match(source);
        var b=SourceRules.Number.Match(target);
        while(a.Success && b.Success){
            if(!a.ValueSpan.SequenceEqual(b.ValueSpan))return false;
            a=a.NextMatch();b=b.NextMatch();
        }
        return a.Success==b.Success;
    }
    internal static bool Request(ModelInput input,string answer)
    {
        if(string.IsNullOrWhiteSpace(answer))return true;
        if(!Numeric(input.Text,answer) || ProgressCount.Reversed(input.Text,answer))return true;
        if(input.Role is 4 or 5 or 9){
            // A request can be a natural question in Korean even with an English
            // period. A direct question must never silently become a statement.
            if(input.Text.Contains('?')&&!answer.Contains('?'))return true;
            if(Inverted(input.Text,answer))return true;
            if(Negative.IsMatch(input.Text)&&!NegativeKo.IsMatch(answer)&&!Paraphrase.IsMatch(input.Text))return true;
        }
        return false;
    }
    internal static bool Alternative(ModelInput input,string choice)
    {
        if(Request(input,choice) || choice.Length>Math.Max(24,input.Text.Length*3) ||
            choice.Length*6<input.Text.Length || choice.Contains('\n'))return false;
        if(choice.AsSpan().IndexOfAny("<>[]{}\\\uFFFD")>=0)return false;
        return MeaningCheck.FitsCurrent(input.Text,choice);
    }
}
