using System;
using System.Text.RegularExpressions;

namespace WordBridge;

// A condition in a shop, boss list or recipe is a prerequisite. Its prefix
// belongs to the predicate, never to the actor's localized display name.
internal static class ProgressState
{
    const RegexOptions O=RegexOptions.IgnoreCase|RegexOptions.CultureInvariant|RegexOptions.ExplicitCapture;
    static readonly Regex State=new(@"\A(?:(?<when>before|after|once|until|if|when|unless|only after|only before|only if) )?(?:the )?"+
        @"(?<actor>[^,\r\n;]{1,86}?) (?:(?<affirm>is|are|was|were|has been|have been)|(?<negative>is not|are not|was not|were not|has not been|have not been|hasn't been|haven't been|isn't|aren't|has yet to be|have yet to be|is yet to be|are yet to be)) "+
        @"(?<action>defeated|slain|killed|destroyed|unlocked|enabled|disabled)\z",O);
    static readonly Regex Clause=new(@"\A(?:before|after|once|until|if|when|unless|only|not|without|either|neither|as|since|while|then|and|or|no|never|now|all|every|during|for|each|they|you|he|she|we|i|it|this|that|these|those|why|how|where|what)\b",O);
    internal static string Resolve(string text,Func<string,string> lookup)
    {
        if(text is not { Length:>=8 and <=157 } || !text.EndsWith("ed",StringComparison.OrdinalIgnoreCase)
            && !text.EndsWith("slain",StringComparison.OrdinalIgnoreCase))return null;
        var m=State.Match(text);
        if(!m.Success)return null;
        string subject=m.Groups["actor"].Value;
        if(Clause.IsMatch(subject))return null;
        string term=lookup(subject);
        if(string.IsNullOrEmpty(term))return null;
        string action=m.Groups["action"].Value.ToLowerInvariant() switch {
            "enabled"=>"활성화","disabled"=>"비활성화","destroyed"=>"파괴","unlocked"=>"해금",_=>"처치"};
        string qualifier=m.Groups["when"].Value.ToLowerInvariant();
        if(m.Groups["negative"].Success){
            // Two negatives or an unusual temporal construction need the full translator.
            return qualifier switch {
                ""=>term+" "+action+"되지 않음",
                "if" or "when"=>term+" "+action+"되지 않은 경우",
                "only if"=>term+" "+action+"되지 않은 경우에만",_=>null};
        }
        return qualifier switch {
            ""=>term+" "+action+" 완료",
            "before"=>term+" "+action+" 전",
            "until"=>term+" "+action+" 전까지",
            "only before"=>term+" "+action+" 전에만",
            "only after"=>term+" "+action+" 후에만",
            "after" or "once"=>term+" "+action+" 후",
            "when"=>term+" "+action+" 시",
            "if"=>term+" "+action+" 시",
            "only if"=>term+" "+action+" 시에만",
            "unless"=>term+" "+action+"되지 않은 경우",_=>null
        };
    }
}
