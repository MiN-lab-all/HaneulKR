using System;
using System.Text.RegularExpressions;
using static WordBridge.CombatClause;

namespace WordBridge;

// Reaching a state, remaining in it and a manual action in that state
// are not interchangeable. Match a whole transition, including polarity.
internal static class ChargeCycle
{
    const string Button=@"(?:the )?(?:attack|fire|use) button|(?:the )?(?:left|right) mouse button";
    const string Release="(?<release>releasing (?<button>"+Button+@")|stopping (?:firing|charging)|releasing (?:the )?charge)";
    const string Phase=@"(?<phase>at full charge|while fully charged|when fully charged|before (?:reaching )?full charge|before (?:it is |the weapon is )?fully charged|while charging)";
    const string Thing=@"(?<subject>this weapon|the weapon|it)";
    const string Action=@"(?<action>fire|shoot|start firing|stop firing|start charging|stop charging|release (?:the |its )?charge|consume (?:the |its )?charge)";
    const string SwitchAction=@"(?<action>fires?|shoots?|starts? firing|stops? firing|starts? charging|stops? charging|releases? (?:the |its )?charge|consumes? (?:the |its )?charge)";
    const string Moment=@"(?:when|once|as soon as) (?:(?:it|the weapon|this weapon) is )?fully charged|(?:when|once|as soon as) (?:it|the weapon|this weapon) reaches full charge|at full charge|while charging|while fully charged";
    static readonly Regex Switch=Whole("(?:"+Thing+@" )?(?:(?<not>does not|doesn't|will not|won't) |will )?(?<auto>automatically )?"+SwitchAction+@" (?<moment>"+Moment+")");
    static readonly Regex Block=Whole(@"(?:you |"+Thing+@" )?(?<rule>cannot|can't|can not|is unable to|are unable to|can only|must not) "+Action+@" (?<window>while charging|at full charge|when fully charged|while fully charged|until (?:it is |the weapon is )?fully charged|before (?:it is |the weapon is )?fully charged|before reaching full charge|after reaching full charge|unless (?:it is |the weapon is )?fully charged)");
    static readonly Regex Early=Whole(Release+" "+Phase+@" (?<v>cancels|resets|interrupts|ends|does not cancel|does not reset|does not interrupt|does not end|doesn't cancel|doesn't reset|doesn't interrupt|doesn't end) (?<t>(?:the |your )?(?:attack|charge|effect|shot)|charging|firing)");
    static readonly Regex Hold=Whole(@"(?:(?<keep>hold|keep holding|release) (?<button>"+Button+@") to (?<verb>charge|start charging|keep charging|stop charging|cancel (?:the )?charge|fire|fire the weapon|release (?:the )?charge))");
    static readonly Regex Limit=Whole(@"(?:(?:this weapon|the weapon|it) )?(?:can )?(?<verb>charges?|holds? (?:its |the )?charge|stays? fully charged) for (?:up to |a maximum of )(?<n>"+Value+@") (?<unit>seconds?|minutes?)");
    static string G(Match m,string k)=>m.Groups[k].Value.ToLowerInvariant();
    static string ButtonName(string s)
    {
        if(Starts(s,"the "))s=s[4..];
        return s switch{
            "attack button"=>"공격 버튼","fire button"=>"발사 버튼","use button"=>"사용 버튼",
            "left mouse button"=>"마우스 왼쪽 버튼","right mouse button"=>"마우스 오른쪽 버튼",_=>null
        };
    }
    static string Act(string action)=>action switch{
        "fire" or "shoot"=>"발사","start firing"=>"발사를 시작","stop firing"=>"발사를 중단",
        "start charging"=>"충전을 시작","stop charging"=>"충전을 중단",
        "release charge" or "release the charge" or "release its charge"=>"충전한 에너지를 방출",
        "consume charge" or "consume the charge" or "consume its charge"=>"충전량을 소모",_=>null
    };
    static string When(string moment)
    {
        if(moment=="while charging")return "충전 중에는";
        if(moment is "while fully charged" or "at full charge")return "완전히 충전된 상태에서는";
        if(Starts(moment,"as soon as "))return "충전이 끝나자마자";
        return "완전히 충전되면";
    }

    static string LimitAction(Match m)
    {
        var verb=Act(G(m,"action"));if(verb==null)return null;
        string rule=G(m,"rule"),window=G(m,"window");
        bool only=rule=="can only";
        bool after=Starts(window,"after ");
        bool before=Starts(window,"until ")||Starts(window,"before ")||Starts(window,"unless ");
        if(only){
            if(Starts(window,"until ")||Starts(window,"unless "))return null;
            string phase=before?"완전히 충전되기 전에만":after?"완전히 충전된 뒤에만":
                window=="while charging"?"충전 중에만":"완전히 충전된 상태에서만";
            return phase+" "+verb+"할 수 있습니다.";
        }
        string start=before?"완전히 충전되기 전에는":after?"완전히 충전된 뒤에는":
            window=="at full charge"?"완전히 충전되면":When(window);
        return start+" "+verb+(rule=="must not"?"하면 안 됩니다.":"할 수 없습니다.");
    }
    static string Interruption(Match m)
    {
        string moment=G(m,"phase"),act=G(m,"release");
        string start=Starts(moment,"before ")?"완전히 충전되기 전에":moment=="while charging"?"충전 중에":"완전히 충전된 상태에서";
        string verb=G(m,"v");bool neg=Starts(verb,"does");
        string stop=m.Groups["button"].Success?ButtonName(G(m,"button"))+"을 놓"+(neg?"아도":"으면"):
            act=="stopping firing"?"발사를 멈추"+(neg?"어도":"면"):
            act=="stopping charging"?"충전을 멈추"+(neg?"어도":"면"):"충전한 에너지를 방출하"+(neg?"더라도":"면");
        string subject=G(m,"t");
        string obj=subject.EndsWith("attack",CI)?"공격이":subject.EndsWith("effect",CI)?"효과가":
            subject.EndsWith("shot",CI)||subject=="firing"?"발사가":"충전이";
        string effect=verb.Contains("interrupt")?"중단":verb.Contains("reset")?"초기화":
            verb.Contains("cancel")?(obj=="효과가"?"해제":"취소"):"종료";
        return start+" "+stop+" "+obj+" "+effect+(neg?"되지 않습니다.":"됩니다.");
    }

    internal static string Render(string text)
    {
        if(text.Length>155||!text.Contains("charg",CI))return null;
        Match m=Block.Match(text);
        if(m.Success)return LimitAction(m);
        m=Switch.Match(text);
        if(m.Success){
            string raw=G(m,"action");
            var pivot=raw.IndexOf(' ');if(pivot<0)pivot=raw.Length;
            bool finite=raw[pivot-1]=='s';
            string verb=Act(finite?raw.Remove(pivot-1,1):raw);
            if(verb==null)return null;
            if(!m.Groups["subject"].Success&&!m.Groups["auto"].Success&&!m.Groups["not"].Success&&!text.StartsWith("will ",CI)){
                // "Fire when fully charged" can be an instruction.
                if(!finite)return null;
            }
            return When(G(m,"moment"))+" "+(m.Groups["auto"].Success?"자동으로 ":"")+verb+(m.Groups["not"].Success?"하지 않습니다.":"합니다.");
        }
        m=Early.Match(text);
        if(m.Success)return Interruption(m);
        m=Hold.Match(text);
        if(m.Success){
            string action=G(m,"verb")switch{
                "charge"=>"충전합니다.","start charging"=>"충전을 시작합니다.","keep charging"=>"충전을 계속합니다.",
                "stop charging"=>"충전을 멈춥니다.","cancel charge" or "cancel the charge"=>"충전을 취소합니다.",
                "fire" or "fire the weapon"=>"발사합니다.",_=>"충전한 에너지를 방출합니다."
            };
            string trigger=G(m,"keep")=="release"?"을 놓으면 ":"을 길게 누르면 ";
            return ButtonName(G(m,"button"))+trigger+action;
        }
        m=Limit.Match(text);
        if(!m.Success)return null;
        string n=m.Groups["n"].Value+(Starts(G(m,"unit"),"second")?"초":"분");
        string ending=text.Contains("can ",CI)?"할 수 있습니다.":"합니다.";
        var name=G(m,"verb");
        return Starts(name,"hold")?"충전량을 최대 "+n+" 동안 유지"+ending:
            Starts(name,"stay")?"완전히 충전된 상태를 최대 "+n+" 동안 유지"+ending:"최대 "+n+" 동안 충전"+ending;
    }
}
