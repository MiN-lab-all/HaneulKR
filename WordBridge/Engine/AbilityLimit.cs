using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace WordBridge;

// A ban on "attack or use items" applies to two actions. Never share a
// translated object between them, or extend the ban through an exception.
internal static class AbilityLimit
{
    static readonly Dictionary<string,string> States=new(StringComparer.OrdinalIgnoreCase){
        ["while active"]="활성화된 동안에는",["while inactive"]="비활성화된 동안에는",
        ["while this effect is active"]="이 효과가 지속되는 동안에는",
        ["while this buff is active"]="이 버프가 지속되는 동안에는",
        ["while this debuff is active"]="이 디버프가 지속되는 동안에는",
        ["while charging"]="충전 중에는",["while fully charged"]="완전히 충전된 상태에서는",
        ["while reloading"]="재장전 중에는",["while firing"]="발사 중에는",
        ["while moving"]="이동 중에는",
        ["while stationary"]="가만히 있을 때는",["while standing still"]="가만히 서 있을 때는",
        ["while airborne"]="공중에 있을 때는",["while in the air"]="공중에 있을 때는",
        ["while on the ground"]="지면에 있을 때는",
        ["while mounted"]="탈것에 타고 있을 때는",["while flying"]="비행 중에는",
        ["while invisible"]="투명한 상태에서는",["while on cooldown"]="재사용 대기시간 중에는",
        ["during the cooldown"]="재사용 대기시간 중에는",["while stunned"]="기절한 동안에는",
        ["while frozen"]="얼어붙은 동안에는",["while underwater"]="물속에서는",
        ["while dashing"]="돌진 중에는",["while blocking"]="방어 중에는",
        ["while dodging"]="회피 중에는",["while attacking"]="공격 중에는"
    };
    // Head forms all end in 하다. The element before 하다 is kept separately,
    // so the first "하거나" cannot scope over the object of the second verb.
    static readonly Dictionary<string,string> Actions=new(StringComparer.OrdinalIgnoreCase){
        ["attack"]="공격",["move"]="이동",["fire"]="발사",["shoot"]="발사",
        ["jump"]="점프",["double jump"]="이중 점프",["fly"]="비행",["dodge"]="회피",
        ["dash"]="돌진",["teleport"]="순간이동",["sprint"]="전력 질주",
        ["reload"]="재장전",["build"]="건설",["mine"]="채굴",["fish"]="낚시",
        ["use items"]="아이템을 사용",["use any items"]="어떤 아이템도 사용",
        ["use weapons"]="무기를 사용",["use tools"]="도구를 사용",["use potions"]="포션을 사용",
        ["use healing potions"]="치유 포션을 사용",["use mounts"]="탈것을 사용",
        ["use accessories"]="장신구를 사용",["use skills"]="스킬을 사용",
        ["use abilities"]="능력을 사용",["use grappling hooks"]="갈고리를 사용",
        ["use magic"]="마법을 사용",["cast spells"]="주문을 시전",
        ["switch weapons"]="무기를 교체",["switch items"]="아이템을 교체",
        ["interact with NPCs"]="NPC와 상호작용",["interact with objects"]="물체와 상호작용",
        ["break blocks"]="블록을 파괴",["place blocks"]="블록을 설치",
        ["perform other actions"]="다른 행동을 취",["use other items"]="다른 아이템을 사용"
    };
    static readonly Dictionary<string,string> Targets=new(StringComparer.OrdinalIgnoreCase){
        ["bosses"]="보스",["players"]="플레이어",["other players"]="다른 플레이어",
        ["enemies"]="적",["critters"]="생물",["town NPCs"]="마을 NPC",
        ["friendly NPCs"]="우호적인 NPC",["undead enemies"]="언데드 적",
        ["flying enemies"]="비행하는 적",["boss minions"]="보스의 하수인",
        ["enemies immune to knockback"]="넉백에 면역인 적"
    };
    const RegexOptions O=RegexOptions.CultureInvariant|RegexOptions.IgnoreCase|RegexOptions.ExplicitCapture;
    static readonly Regex Restriction=new(@"\A(?:(?<prefix>(?:while|during) [a-z ]{2,40}?),? )?(?:you )?(?:cannot|can't|can’t|can not|are unable to|unable to) (?<a>[a-z ]{2,28}) or (?<b>[a-z ]{2,28}?)(?: (?<suffix>(?:while|during) [a-z ]{2,40}))?\.?\z",O);
    static readonly Regex Exclusion=new(@"\A(?:(?<effect>this effect) )?(?<mode>does not work|doesn't work|doesn’t work|only works|works only) (?:against|on) (?<target>[a-z ]{2,36})\.?\z",O);
    static readonly Regex Drain=new(@"\A(?:consumes|costs|uses) "+RuleLine.Amount+@" mana per second (?<s>while (?:active|charging|firing))\.?\z",O);

    internal static string State(string s)=>States.TryGetValue(s,out var phrase)?phrase:null;
    internal static bool Candidate(string s)=>s.Contains(" or ",StringComparison.OrdinalIgnoreCase) ||
        s.Contains("work",StringComparison.OrdinalIgnoreCase)||s.Contains("mana per second",StringComparison.OrdinalIgnoreCase);

    internal static string Render(string s)
    {
        if(s.Length>156)return null;
        if(s.Contains(" or ",StringComparison.OrdinalIgnoreCase)){
            var m=Restriction.Match(s);
            if(!m.Success || m.Groups["prefix"].Success && m.Groups["suffix"].Success)return null;
            string state=m.Groups["prefix"].Value+m.Groups["suffix"].Value;
            string start="";
            if(state.Length>0){
                if(!States.TryGetValue(state,out string meaning))return null;
                start=meaning+" ";
            }
            if(!Actions.TryGetValue(m.Groups["a"].Value,out string a)||
               !Actions.TryGetValue(m.Groups["b"].Value,out string b)||a==b)return null;
            if(a=="어떤 아이템도 사용")return null;
            return start+a+"하거나 "+b+"할 수 없습니다.";
        }
        if(s.Contains("mana per second",StringComparison.OrdinalIgnoreCase)){
            var m=Drain.Match(s);
            if(m.Success && States.TryGetValue(m.Groups["s"].Value,out string prefix))
                return prefix+" 초당 마나를 "+m.Groups["n"].Value+" 소모합니다.";
        }
        var x=Exclusion.Match(s);
        if(!x.Success||!Targets.TryGetValue(x.Groups["target"].Value,out string target))return null;
        bool only=x.Groups["mode"].Value.Contains("only",StringComparison.OrdinalIgnoreCase);
        if(x.Groups["effect"].Success)return "이 효과는 "+target+(only?"에게만 적용됩니다.":"에게 적용되지 않습니다.");
        return target+(only?"에게만 효과가 있습니다.":"에게는 효과가 없습니다.");
    }
}
