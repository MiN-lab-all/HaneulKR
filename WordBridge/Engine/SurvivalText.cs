using System;
using System.Text.RegularExpressions;

namespace WordBridge;

// Only resolve a complete condition/result pair in an equipment or status line.
// "Fatal" describes the outcome; "critical" is a combat statistic. A successful
// attack by the wearer must never stand in for the wearer being hit.
internal static class SurvivalText
{
    const RegexOptions O=RegexOptions.CultureInvariant|RegexOptions.IgnoreCase|RegexOptions.ExplicitCapture;
    const string Amount=RuleLine.Amount;
    const string Fatal=@"(?:(?:a (?:fatal|lethal|killing) (?:hit|blow|strike))|(?:fatal|lethal) damage)";
    const string Vital=@"(?:HP|health|life)";
    const string Restored=@"(?:(?<percent>%)(?: of)? (?:your )?(?:(?:max|maximum) )"+Vital+"| "+Vital+")";
    const string Incoming=@"(?:(?:when|if) you (?:take|receive|suffer)|(?:upon|on|when) (?:taking|receiving|suffering)) "+Fatal;
    const string Drink=@"automatically (?:uses?|drinks?|consumes?) (?:a )?(?:healing|health) potion";
    // No signs, units, leading text, multiple sentences or crowd control
    // identifiers may be swallowed by a partial expression.
    static class Life
    {
        internal static readonly Regex Revive=new(@"\A(?:taking|receiving|suffering) "+Fatal+
            @" (?:revives|resurrects) you (?:to|with|at) "+Amount+Restored+@"\.?\z",O);
        internal static readonly Regex ComeBack=new(@"\A"+Incoming+@",? (?:you (?:will )?(?:revive|come back to life|are (?:revived|resurrected))|revive|resurrects you) (?:to|with|at) "+
            Amount+Restored+@"\.?\z",O);
        internal static readonly Regex StayAlive=new(@"\A(?:(?:allows?|lets?) you (?:to )?)?(?:temporarily survive "+Fatal+
            @"|survive "+Fatal+@" (?:temporarily|for a short time))\.?\z",O);
        internal static readonly Regex Grace=new(@"\A(?:(?:allows?|lets?) you (?:to )?)?survive "+Fatal+
            @" for (?<limit>up to )?"+Amount+@" (?:seconds?|secs?)\.?\z",O);
        internal static readonly Regex Delay=new(@"\A(?:grants|gives)(?: you)? (?<limit>up to )?"+Amount+@" seconds? of life before (?:imminent )?death\.?\z",O);
        internal static readonly Regex Potion=new(@"\A(?:"+Drink+" "+Incoming+"|"+Incoming+@",? "+Drink+@")\.?\z",O);
        internal static readonly Regex Resist=new(@"\A(?:prevents?|avoids?) death (?:from|on) "+Fatal+
            @" and (?:restores?|heals?) (?:you )?(?<to>to )?"+Amount+Restored+@"\.?\z",O);
        internal static readonly Regex Trigger=new(@"\A(?:(?<receive>(?:taking|receiving|suffering) (?:a critical (?:hit|strike)|"+Fatal+@"))|(?<give>(?:landing|dealing|scoring) a critical (?:hit|strike))) "+
            @"(?<heal>restores|heals you for|recovers) "+Amount+Restored+@"\.?\z",O);
    }
    static string AmountOf(Match m)=>m.Groups["percent"].Success?"최대 생명력의 "+m.Groups["n"].Value+"%":"생명력 "+m.Groups["n"].Value;
    static string Remaining(Match m)=>m.Groups["percent"].Success?AmountOf(m)+"로":"생명력이 "+m.Groups["n"].Value+"인 상태로";
    static string Seconds(Match m)=>(m.Groups["limit"].Success?"최대 ":"")+m.Groups["n"].Value+"초";
    internal static string Render(string s)
    {
        var m=Life.Revive.Match(s);
        if(!m.Success)m=Life.ComeBack.Match(s);
        if(m.Success)return "죽음에 이르는 피해를 받으면 "+Remaining(m)+" 부활합니다.";
        if(Life.StayAlive.IsMatch(s))return "죽음에 이르는 피해를 받아도 잠시 더 살아남습니다.";
        m=Life.Grace.Match(s);
        if(m.Success)return "죽음에 이르는 피해를 받아도 "+Seconds(m)+" 동안 더 살아남습니다.";
        m=Life.Delay.Match(s);
        if(m.Success)return Seconds(m)+" 동안 버틴 뒤 사망합니다.";
        if(Life.Potion.IsMatch(s))return "죽음에 이르는 피해를 받으면 자동으로 치유 포션을 사용합니다.";
        m=Life.Resist.Match(s);
        if(m.Success)return "죽음에 이르는 피해를 받아도 살아남아 "+AmountOf(m)+(m.Groups["to"].Success?"까지 회복합니다.":"만큼 회복합니다.");
        m=Life.Trigger.Match(s);
        if(!m.Success)return null;
        string condition=m.Groups["give"].Success?"치명타를 적중시키면 ":
            m.Groups["receive"].Value.Contains("critical",StringComparison.OrdinalIgnoreCase)?"치명타를 받으면 ":"죽음에 이르는 피해를 받으면 ";
        return condition+AmountOf(m)+"만큼 회복합니다.";
    }
}
