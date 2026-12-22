using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace WordBridge;

// Narrow, high-confidence semantic guards on generated text only. Never invent
// a missing mechanic to repair a bad prediction. A failure is retried without
// previous-sentence context, or retained in English if no safe answer exists.
internal static class MeaningCheck
{
    static readonly RegexOptions O=RegexOptions.None|RegexOptions.IgnoreCase|RegexOptions.CultureInvariant;
    static readonly Regex NegativeResult=new(@"^(?:landing (?:a |an )?(?:critical )?hit|hitting (?:a target|an enemy|enemies)|taking damage|getting hit|being hit|blocking an attack|attacking|reloading|jumping|firing|moving|dodging) (?:does not|doesn't|won't|will not|cannot)\b",O);
    static readonly Regex Reversed=new(@"(?:적중|피격|받|입|맞|공격|발사|이동|점프|회피|재장전|방어)[가-힣 ]{0,9}지 (?:않으면|못하면)|빗나가면",O);
    static readonly Regex NegativeVerb=new(@"(?:않|없|불가|못|무효|비활성|방지|금지|차단|면역|무시|무관|필요 없|무소모)",O);
    static readonly Regex Limit=new(@"\b(?:pierces?|penetrates?|hits?|strike[sd]?|damages?) up to (?:[0-9]+|[a-z]+) (?:enemies|targets|foes)\b",O);
    static readonly Regex Locked=new(@"\b(?:unable to|cannot|can not|can't) (?:fire|shoot|attack) (?:while|at|when)\b",O);
    static readonly Regex Subject=new(@"\b(?:fire|shoot|attack|launch|firing|shooting|attacking)\b",O);
    static readonly Regex ActionKo=new(@"발사|공격|사격|쏘|쏠|쏘지|쏘아|방출",O);
    static readonly Regex HitReceived=new(@"\b(?:(?:taking|receiving|suffering|you (?:take|receive|suffer)) (?:a (?:critical |fatal |lethal |killing )?(?:hit|strike|blow)|(?:fatal|lethal) damage)|when struck|when hurt|on being hit|when you are hit|when taking damage|after being hit)\b",O);
    static readonly Regex HitGiven=new(@"\b(?:on hit|(?:landing|scoring|dealing) a (?:critical |fatal |lethal |killing )?(?:hit|strike|blow)|when hitting|after hitting|upon hitting|your attacks? hit|when you hit|hitting an enemy)\b",O);
    static readonly Regex ReceivedKo=new(@"피격|[맞입]으?면|받으?면|맞을|피해를? (?:받|입)|공격을? 받|공격당|(?:타격|치명타|일격)을? (?:받|입)",O);
    static readonly Regex GivenKo=new(@"적중 (?:시|할)|명중 시|적중하|명중하|적중시키|명중시키|치명타를? (?:가하|입히)|적을 맞히|공격을 맞히",O);
    static readonly Regex Absorb=new(@"\b(?:drains?|steals?) [0-9]+ (?:HP|life|health) (?:from|on)\b",O);
    static readonly Regex Immunity=new(@"\b(?:grants? |gains? |and )?(?:immunity|immune) to\b",O);
    static readonly Regex Discharge=new(@"\b(?:firing|shooting|attacking) (?:discharges|drains|consumes|empties)\b",O);
    internal static bool ReversedEffect(string source,string value)
    {
        if(NegativeResult.IsMatch(source) && (Reversed.IsMatch(value)||!NegativeVerb.IsMatch(value)))return true;
        if(Limit.IsMatch(source) && (value.Contains("최소")||value.Contains("명 이상")))return true;
        if(Locked.IsMatch(source) && (!ActionKo.IsMatch(value)||!NegativeVerb.IsMatch(value)))return true;
        // Only reject a reversal when one direction is explicit. A tooltip
        // containing both kinds of hit cannot be decided by a single keyword.
        if(HitReceived.IsMatch(source) && !HitGiven.IsMatch(source) && GivenKo.IsMatch(value)&&!ReceivedKo.IsMatch(value))return true;
        if(HitGiven.IsMatch(source) && !HitReceived.IsMatch(source) && (value.Contains("피격 시")||value.Contains("치명타를 받으")||value.Contains("치명타를 맞으"))&&!GivenKo.IsMatch(value))return true;
        if(Absorb.IsMatch(source)&&value.Contains("소모")&&!value.Contains("흡수"))return true;
        if(Immunity.IsMatch(source)&&value.Contains("무적 피해")&&!value.Contains("면역"))return true;
        if(Discharge.IsMatch(source)&&Patterns.IsMatch(value,"충전(?:되|됩|하|합|시|이 되|이 됩)")&&!Patterns.IsMatch(value,"방전|방출|비워|비웁|소모|소진|충전량이 (?:사라|줄|감소)"))return true;
        return false;
    }
    internal static bool FitsCurrent(string source,string value)
    {
        if(string.IsNullOrWhiteSpace(value)||!SourceRules.Korean.IsMatch(value))return false;
        if(source.Contains('?')!=value.Contains('?'))return false;
        if(Subject.IsMatch(source) && !ActionKo.IsMatch(value))return false;
        if(source.Contains("block",StringComparison.OrdinalIgnoreCase) &&
           Patterns.IsMatch(source,@"\b(?:through|beneath|solid) blocks?\b",O) &&
           !Patterns.IsMatch(value,"블록|벽|지형|타일",O))return false;
        if(!SourceRules.Number.Matches(source).Select(x=>x.Value).SequenceEqual(
            SourceRules.Number.Matches(value).Select(x=>x.Value)))return false;
        return !ReversedEffect(source,value) && !KoreanReview.Unsafe(source,value);
    }
}
