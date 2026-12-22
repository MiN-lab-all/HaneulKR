using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
namespace WordBridge;

// A clause is accepted only when its trigger, target, amount and effect are all accounted for.
// Keep numeric tokens in source order even when the natural Korean word order differs.
internal static class CombatLanguage {
    static readonly RegexOptions O=RegexOptions.CultureInvariant|RegexOptions.None|RegexOptions.IgnoreCase;
    const string N=@"(?:\d+(?:\.\d+)?|\{[A-Za-z0-9_]{1,28}(?::[-.0-9A-Za-z]+)?\})";
    const string Q=@"(?<n>"+N+@"%?)";
    const string Res=@"(?<r>life|health|hp|mana|mp|stealth|energy)";
    const string Op=@"(?<op>below|under|less than|above|over|more than|greater than|at least|at most|no more than|no less than|equal to or less than|equal to or greater than)";
    static readonly Regex Threshold=new(@"^(?:(?:if|when|while|once|at) )?(?:(?:your |the player's )?"+Res+@" (?:is |falls |drops |reaches |gets |goes |remains )?(?:at )?(?:"+Op+" )?"+Q+@"(?: or (?<end>less|below|higher|more|lower|above))?(?: of (?:its |your )?(?:max|maximum)(?: (?:health|life|mana|hp|mp))?)?|(?:(?:you are|you have|you're) )?(?:at )?(?:"+Op+" )?"+Q+@"(?: or (?<end>less|below|higher|more|lower|above))? (?:of (?:your )?)?(?:max(?:imum)? )?"+Res+@"(?: or (?<end>less|below|higher|more|lower|above))?)$",O);
    static readonly Regex Start=new(@"^(?<lead>when|on|while|upon|after|before|if|during|at|every|whenever|once|below|above|for every|for each|until)\s",O);
    static readonly Regex Timed=new(@"^(?:every|once every|once per|after|for|within) "+Q+@" (?<u>seconds?|minutes?|hours?|ticks?)$",O);
    static readonly Regex Duration=new(@" for (?<t>"+N+@") (?<u>seconds?|minutes?|ticks?)(?<cap>,? (?:stacking |stacks )?up to (?<count>"+N+@") (?:times|stacks))?$",O);
    static readonly Regex Prefix=new(@"^(?:(?:you|the player|your attacks|attacks|hits|critical strikes|melee attacks|magic attacks|ranged attacks|rogue attacks|summon attacks) )?(?:will )?(?:(?:have|has|there is|grants?) (?:an? )?)?"+Q+@" chance (?:to|of) (.+)$",O);
    static readonly Regex Heal=new(@"^(?:you |the player |it )?(?:will )?(?<verb>restores?|recovers?|regains?|heals?|regenerates?|replenishes?|gains?|loses?|lose|drains?|consumes?|costs?|uses?|spends?|returns?|healing|restoring|recovering) (?:you (?:for )?)?(?<up>up to )?"+Q+@" (?:of (?:your )?)?(?<max>max(?:imum)? |missing |remaining )?"+Res+@"(?: points?)?(?<per> per second| each second| every second| per hit| per attack| per enemy| over time| per use)?$",O);
    static readonly Regex Passive=new(@"^(?:your |the )?(?<m>[a-z '-]{2,46}) (?:is |are )?(?<verb>increased|decreased|lowered|reduced|boosted|raised|improved) by "+Q+"$",O);
    static readonly Regex Take=new(@"^(?<who>you |enemies |the target |the enemy |your attacks |the player |it )?(?:will )?(?<v>take|takes|taking|receive|receives|deal|deals|dealing|inflict|inflicts) "+Q+@" (?<what>(?:(?:extra|bonus|more|less|additional|increased|reduced) )?(?:[a-z -]+ )?damage)(?<over> per second| over time| per hit)?$",O);
    static readonly Regex ChanceStat=new(@"^(?:you |your |it )?(?:(?:gain|gains|grants|provides|increases|increases your|receive|gives|grants you) )?"+Q+@" (?<op>increased|more|bonus|additional|extra|reduced|less|decreased) (?<m>[a-z -]+)$",O);
    static readonly Regex Hit=new(@"^(?<actor>(?:your )?(?:(?:ranged|melee|magic|rogue|summon|critical) )?(?:attacks|hits|strikes) |this weapon |it )?(?:will )?(?<v>inflicts?|appl(?:y|ies)|causes?|grants?|gives?) (?:the )?['""‘“]?(?<what>.+?)['""’”]?(?: debuff| buff)?(?: (?:on|to) (?:hit enemies|enemies|the target|the enemy))?$",O);

    static readonly Regex Tail=new(@" (?=(?:when|after|on|while|upon|if|at|during|per|every|against|below|above|for each|for every) )",O);
    static readonly Regex End=new(@"^(?<tr>on hit|when hit|when struck|upon being hit|upon hitting an enemy|when hitting an enemy|when you take damage|on taking damage|when taking damage|after being hit|on critical hit|when you are hit|after taking damage|when hurt|when you are hurt|at night|while moving|while standing still|during the day|while equipped|while in combat|on a critical hit|when attacking|on kill|when killing an enemy|on enemy hit|when used) (.+)$",O);
    static readonly Regex Chg=new(@"^(?:(?:this (?:weapon|item|accessory)|you|it) )?(?:will )?(?:gain|grants?|gives?|provides?|receive|increases?(?: your)?) (?:an? )?(?:additional |extra )?"+Q+@" (?<m>[a-z ]+)$",O);
    static readonly Regex Key=new(@"^(?:(?<verb>press|hold|holding|pressing|release|tap|double tap|use|click|releasing) )?(?<key><left>|<right>|\[(?:[A-Za-z_0-9]+)\]|\{\d+\}|(?:right|left)[ -]click|shift|alt|ctrl)(?: (?:to|will|for)|[:,]) (?<a>.+)$",O);
    static readonly Regex Cool=new(@"^(?:(?:this (?:ability|effect|attack|skill)|it) (?:has (?:an? )?|can (?:only )?(?:occur|activate|trigger|be used) (?:once )?every )|(?:has |with )?(?:an? )?|cooldown:? )"+Q+@"[ -](?<u>seconds?|minutes?|ticks?|s)(?: cooldown| cooldown period| of cooldown| cooldown time)?$",O);
    static readonly Regex Stack=new(@"^(?:(?:this (?:buff|effect)|it) )?(?:can )?(?:stacks?|stacking) up to "+Q+@" (?:times|stacks)$",O);
    static readonly Regex ListOf=new(@"^(?:combination of |combines (?:the effects of )?)(.+) (?:buffs|potions)$",O);
    static readonly Dictionary<string,string> actions=new(StringComparer.OrdinalIgnoreCase){
      ["consume ammo"]="탄약 소모",["not consume ammunition"]="탄약을 소모하지 않음",["not consume mana"]="마나를 소모하지 않음",
      ["not consume ammo"]="탄약을 소모하지 않음",["not consume arrows"]="화살을 소모하지 않음",["save ammo"]="탄약을 소모하지 않음",
      ["deal double damage"]="두 배의 피해를 줌",["dodge an attack"]="공격 회피",["dodge attacks"]="공격 회피",
      ["become immune"]="면역 획득",["ignore defense"]="방어력 무시",["gain immunity"]="면역 획득",["gain a shield"]="보호막 획득",
      ["fire"]="발사",["fire a projectile"]="투사체 발사",["fire a homing projectile"]="유도 투사체 발사",["shoot"]="발사",
      ["dash"]="돌진",["attack"]="공격",["charge"]="충전",["charge up"]="충전",["release"]="해제",["use"]="사용",
      ["charge the weapon"]="무기 충전",["open"]="열기",["open the menu"]="메뉴 열기",["open menu"]="메뉴 열기",["cancel"]="취소",
      ["toggle"]="전환",["switch modes"]="모드 변경",["change modes"]="모드 변경",["cycle modes"]="다음 모드로 전환",
      ["switch ammo"]="탄약 전환",["reload"]="재장전",["teleport"]="순간이동",["teleport to the cursor"]="커서 위치로 순간이동",
      ["block"]="방어",["parry"]="받아넘기기",["activate"]="활성화",["deactivate"]="비활성화",["interact"]="상호작용",
      ["show details"]="상세 정보 표시",["view details"]="상세 정보 보기",["view recipes"]="제작법 보기",["show more info"]="추가 정보 표시",
      ["use the alternate attack"]="보조 공격 사용",["swap weapons"]="무기 교체",["change ammo"]="탄약 변경",["detonate"]="폭발시키기",
      ["zoom in"]="확대",["zoom out"]="축소",["reset"]="초기화",["reset to default"]="기본값으로 초기화",["change firing modes"]="발사 방식 변경",
      ["recycle this item"]="이 아이템 재활용",["open the gate"]="관문 열기",["open the chest"]="상자 열기",["show tooltips"]="툴팁 표시",["hide tooltips"]="툴팁 숨기기",
      ["gain a stack"]="중첩 획득",["summon a minion"]="소환수 소환",["become invisible"]="투명 상태가 됨",["spawn a heart"]="하트 생성",
      ["deal a critical strike"]="치명타 적중",["critically strike"]="치명타 적중",["ignore enemy defense"]="적 방어력 무시",
      ["you cannot move"]="이동 불가",["you cannot attack"]="공격 불가",["you cannot heal"]="회복 불가",["you cannot die"]="죽지 않음",
      ["does not stack"]="중첩되지 않음",["cannot stack"]="중첩 불가",["does not consume ammo"]="탄약을 소모하지 않음",
      ["does not consume mana"]="마나를 소모하지 않음",["does not consume ammunition"]="탄약을 소모하지 않음",
      ["cannot deal critical strikes"]="치명타 발생 불가",["cannot crit"]="치명타 발생 불가",["cannot be used"]="사용 불가",
      ["cannot be reforged"]="재련 불가",["cannot be crafted"]="제작 불가",["cannot be sold"]="판매 불가",["cannot be stacked"]="중첩 불가",
      ["cannot be placed"]="설치 불가",["cannot be consumed"]="소모 불가",["only usable at night"]="밤에만 사용 가능",
      ["cannot be used at night"]="밤에는 사용할 수 없습니다",["cannot be used during the day"]="낮에는 사용할 수 없습니다",
      ["cannot be used in combat"]="전투 중에는 사용할 수 없습니다",["cannot be used during boss fights"]="보스전 중에는 사용할 수 없습니다",
      ["cannot be used while a boss is alive"]="보스가 살아 있는 동안에는 사용할 수 없습니다",["can only be used in hardmode"]="하드모드에서만 사용 가능"
    };
    static readonly Dictionary<string,string> triggers=new(StringComparer.OrdinalIgnoreCase) {
      ["on attack"]="공격 시",["on getting hit"]="피격 시",["upon killing an enemy"]="적 처치 시",["when you defeat an enemy"]="적 처치 시",["when you kill a boss"]="보스 처치 시",
      ["before taking damage"]="피해를 받기 전",["when blocking"]="방어 시",["after dodging"]="회피 후",["upon dodging"]="회피 시",["when taking damage"]="피해를 받으면",
      ["when you hit an enemy"]="적을 맞히면",["when an enemy is hit"]="적에게 적중 시",["on hitting an enemy"]="적을 맞히면",
      ["when hitting enemies"]="적에게 적중 시",["on enemy hit"]="적에게 적중 시",["upon hitting an enemy"]="적을 맞히면",
      ["hitting enemies"]="적에게 적중 시",["hitting an enemy"]="적중 시",["when you are hit"]="피격 시",["when you get hit"]="피격 시",
      ["when you take damage"]="피해를 받으면",["when you are hurt"]="피격 시",["when hurt"]="피격 시",["upon being hit"]="피격 시",
      ["if you are hit"]="피격 시",["on being hit"]="피격 시",["while taking damage"]="피해를 받는 동안",["when you deal damage"]="피해를 주면",
      ["on a critical hit"]="치명타 적중 시",["on crit"]="치명타 적중 시",["after a critical hit"]="치명타 적중 후",
      ["on critical strike"]="치명타 적중 시",["on a critical strike"]="치명타 적중 시",["on a successful hit"]="적중 시",
      ["on kill"]="적 처치 시",["after killing an enemy"]="적 처치 후",["when an enemy is killed"]="적이 죽으면",
      ["when killing an enemy"]="적 처치 시",["when you kill an enemy"]="적 처치 시",["on enemy kill"]="적 처치 시",
      ["after defeating an enemy"]="적 처치 후",["after killing a boss"]="보스 처치 후",["when used"]="사용 시",["on use"]="사용 시",
      ["while equipped"]="장착 중",["when equipped"]="장착 시",["while held"]="들고 있는 동안",["while in combat"]="전투 중",
      ["while not in combat"]="비전투 중",["while out of combat"]="비전투 중",["while not moving"]="정지 상태일 때",
      ["while not moving horizontally"]="수평으로 이동하지 않을 때",["while on the ground"]="지상에 있을 때",["while in water"]="물속에서",
      ["at full health"]="체력이 가득 차 있을 때",["at full life"]="체력이 가득 차 있을 때",["at full mana"]="마나가 가득 차 있을 때",
      ["while at full health"]="체력이 가득 차 있을 때",["while at full life"]="체력이 가득 차 있을 때",["while at full mana"]="마나가 가득 차 있을 때",
      ["per enemy hit"]="적 하나를 맞힐 때마다",["per hit"]="적중할 때마다",["on each hit"]="적중할 때마다",
      ["while attacking"]="공격 중",["when attacking"]="공격 시",["while a boss is alive"]="보스가 살아 있는 동안",
      ["during boss fights"]="보스전 중",["during a boss fight"]="보스전 중",["during the night"]="밤에",["at daytime"]="낮에",
      ["during daytime"]="낮에",["while in the inventory"]="소지 중",["while in your inventory"]="소지 중",
      ["after dashing"]="돌진 후",["while dashing"]="돌진 중",["while not mounted"]="탈것에 타지 않았을 때",
      ["while not wet"]="물에 젖지 않았을 때",["in hardmode"]="하드모드에서",["when enabled"]="켰을 때",["when disabled"]="껐을 때"
    };
    static string Unit(string s)=>s.ToLowerInvariant() switch { "s" or "second" or "seconds"=>"초","minute" or "minutes"=>"분","hour" or "hours"=>"시간",_=>"틱"};
    static string Resource(string s)=>s.ToLowerInvariant() switch { "mana" or "mp"=>"마나","energy"=>"에너지","stealth"=>"은신 수치",_=>"체력"};
    static string When(string s) {
        if(triggers.TryGetValue(s,out string t))return t;
        var m=Threshold.Match(s);
        if(m.Success){
            var n=m.Groups["n"].Value;
            string rel=m.Groups["op"].Value.ToLowerInvariant() switch {
                "below" or "under" or "less than"=>"미만","above" or "over" or "more than" or "greater than"=>"초과",
                "at least" or "no less than" or "equal to or greater than"=>"이상",
                "at most" or "no more than" or "equal to or less than"=>"이하",_=>""};
            if(m.Groups["end"].Success){
                if(rel.Length>0)return null;
                rel=m.Groups["end"].Value.ToLowerInvariant() is "below" or "less" or "lower"?"이하":"이상";
            }
            if(rel=="")return null;
            var who=Resource(m.Groups["r"].Value);bool crossing=Patterns.IsMatch(s,@"\b(?:drops|falls|goes|gets)\b",O);
            return who+(who=="체력"?"이 ":"가 ")+n+" "+rel+(crossing?"이 되면":"일 때");
        }
        m=Timed.Match(s);
        if(m.Success && !m.Groups["n"].Value.EndsWith('%')){
            string amount=m.Groups["n"].Value+Unit(m.Groups["u"].Value);
            return amount+(s.Split(' ')[0].ToLowerInvariant() switch {"after"=>" 후","for"=>" 동안","within"=>" 이내","once"=>"마다 한 번",_=>"마다"});
        }
        return StatTemplates.Condition(s);
    }
    static string Effect(string input,int depth=0) {
        if(depth>3 || input.Length<3)return null;
        int every=input.IndexOf(" every ",StringComparison.OrdinalIgnoreCase);
        if(every>0&&When(input[(every+1)..]) is string interval && Effect(input[..every],depth+1) is string recurring)
            return recurring+" ("+interval+")";
        string s=input.TrimEnd('.');
        var existing=depth>0 || s.Length<input.Length ? StatTemplates.Translate(s):null;
        if(existing!=null)return existing;
        if(actions.TryGetValue(s,out var action))return action;
        var m=Prefix.Match(s);
        if(m.Success&&m.Groups["n"].Value.EndsWith('%')){
            string act=Effect(m.Groups[1].Value,depth+1);
            if(act!=null){
                var actor=s.ToLowerInvariant().Split(' ')[0] switch {"attacks"=>"공격 시 ","hits"=>"적중 시 ","critical"=>"치명타 적중 시 ","ranged"=>"원거리 공격 시 ","melee"=>"근접 공격 시 ","magic"=>"마법 공격 시 ","summon"=>"소환 공격 시 ","rogue"=>"로그 공격 시 ","your"=>"공격 시 ",_=>""};
                return actor+m.Groups["n"].Value+" 확률로 "+act;
            }
        }
        m=Heal.Match(s);
        if(m.Success){
            var amount=m.Groups["n"].Value;
            string which=Resource(m.Groups["r"].Value);
            var per=m.Groups["per"].Value.ToLowerInvariant() switch {
              " per second" or " each second" or " every second"=>"초당 "," per hit"=>"적중할 때마다 "," per attack"=>"공격할 때마다 "," per enemy"=>"적 하나당 "," over time"=>"시간에 걸쳐 "," per use"=>"사용할 때마다 ",_=>""};
            var verb=m.Groups["verb"].Value.ToLowerInvariant() switch {
              "gain" or "gains"=>"증가","lose" or "loses"=>"감소","drain" or "drains"=>"흡수","consume" or "consumes" or "cost" or "costs" or "use" or "uses" or "spend" or "spends"=>"소모",_=>"회복"};
            string max=m.Groups["max"].Value.ToLowerInvariant() switch {"missing "=>"잃은 ","remaining "=>"남은 ",""=>"",_=>"최대 "};
            return per+max+which+(max!=""&&amount.EndsWith('%')?"의 ":" ")+(m.Groups["up"].Success?"최대 ":"")+amount+" "+verb;
        }
        m=Hit.Match(s);
        if(m.Success) {
            var what=StatTemplates.Terms(m.Groups["what"].Value,true);
            if(what!=null){
                string actor=m.Groups["actor"].Value.ToLowerInvariant().Replace("your ","").Trim() switch {
                 "melee attacks"=>"근접 공격 시 ","magic attacks"=>"마법 공격 시 ","ranged attacks"=>"원거리 공격 시 ","rogue attacks"=>"로그 공격 시 ","summon attacks"=>"소환 공격 시 ","critical strikes" or "critical hits"=>"치명타 적중 시 ","attacks"=>"공격 시 ","hits" or "strikes"=>"적중 시 ",_=>""};
                return actor+what+" 부여";
            }
        }
        m=Take.Match(s);
        if(m.Success){
            string what=m.Groups["what"].Value.ToLowerInvariant();
            string first=what.Split(' ')[0];
            string sign=first switch {"more" or "increased" or "extra" or "additional" or "bonus"=>" 증가","less" or "reduced"=>" 감소",_=>""};
            var term=StatTemplates.Metric(sign!=""?what[(first.Length+1)..]:what);
            if(term!=null){
                bool enemy=m.Groups["who"].Value.ToLowerInvariant() is "enemies " or "the target " or "the enemy ";
                bool deal=m.Groups["v"].Value.ToLowerInvariant() is "deal" or "deals" or "inflict" or "inflicts" or "dealing";
                string period=m.Groups["over"].Value.ToLowerInvariant() switch {" per second"=>"초당 "," over time"=>"시간에 걸쳐 "," per hit"=>"적중할 때마다 ",_=>""};
                return period+(enemy?"적이 ":"")+(deal?"주는 ":"받는 ")+term+" "+m.Groups["n"].Value+sign;
            }
        }
        m=ChanceStat.Match(s);
        if(!m.Success)m=Passive.Match(s);
        if(!m.Success)m=Chg.Match(s);
        if(m.Success && StatTemplates.Terms(m.Groups["m"].Value) is string stat){
            var less=(m.Groups["op"].Value+m.Groups["verb"].Value).ToLowerInvariant() is "reduced" or "less" or "decreased" or "lowered";
            return stat+" "+m.Groups["n"].Value+(less?" 감소":" 증가");
        }
        m=Cool.Match(s);
        if(m.Success&&!m.Groups["n"].Value.EndsWith('%') && (s.Contains("cooldown",StringComparison.OrdinalIgnoreCase)||s.Contains("every ",StringComparison.OrdinalIgnoreCase)))
            return (s.Contains("every ",StringComparison.OrdinalIgnoreCase)?"발동 간격 ":"재사용 대기시간 ")+m.Groups["n"].Value+Unit(m.Groups["u"].Value);
        m=Stack.Match(s);
        if(m.Success&&!m.Groups["n"].Value.EndsWith('%'))return "최대 "+m.Groups["n"].Value+"회 중첩";
        return null;
    }
    static string Parse(string s){
        if(s.Contains("stack",StringComparison.OrdinalIgnoreCase)){
            var stack=Patterns.Match(s,@"^(?:(?:this (?:effect|buff|bonus|debuff)|it) )?(?:does not|cannot|can't|won't|will not|doesn't) stack(?: (?:with|alongside) (.+))?$",O);
            if(stack.Success){
                if(!stack.Groups[1].Success)return "중첩되지 않습니다";
                var t=stack.Groups[1].Value;
                var nm=t.ToLowerInvariant() switch {"itself"=>"같은 효과","other buffs"=>"다른 버프","other effects"=>"다른 효과","other debuffs"=>"다른 디버프","similar effects"=>"비슷한 효과","other bonuses"=>"다른 보너스","other accessories"=>"다른 장신구","other potions"=>"다른 물약","other shields"=>"다른 방패","other weapons"=>"다른 무기","other sources"=>"다른 출처의 효과","other armor sets"=>"다른 방어구 세트","other damage bonuses"=>"다른 피해 보너스","other healing effects"=>"다른 회복 효과","other minions"=>"다른 소환수","other copies"=>"동일한 아이템","other speed boosts"=>"다른 속도 증가 효과",_=>StatTemplates.Terms(t,true)??ContextKorean.Noun(t)};
                if(nm!=null)return nm+WeaponText.Part(nm,"과","와")+" 중첩되지 않습니다";
            }
        }
        var key=Key.Match(s);
        if(key.Success){
            var trigger=KeyText(key.Groups["key"].Value,key.Groups["verb"].Value);
            var x=key.Groups["a"].Value;
            var act=actions.GetValueOrDefault(x)??Effect(x)??Phrasebook.Short(x);
            if(act!=null)return trigger+" — "+act;
        }
        var d=Duration.Match(s);
        string end="";
        if(d.Success) {
            end=" ("+d.Groups["t"].Value+Unit(d.Groups["u"].Value)+" 동안"+(d.Groups["count"].Success?", 최대 "+d.Groups["count"].Value+"회 중첩":"")+")";
            s=s[..d.Index];
        }
        var combo=ListOf.Match(s);
        if(combo.Success && StatTemplates.Terms(combo.Groups[1].Value.Replace(" & "," and "),true) is string labels)
            return labels+(s.EndsWith("buffs",StringComparison.OrdinalIgnoreCase)?" 버프 조합":" 물약 조합")+end;
        if(Threshold.IsMatch(s)&&Patterns.IsMatch(s,@"^(?:life|health|mana|hp|mp|stealth|energy) is ",O)&&When(s) is string test)
            return test.Replace("일 때","입니다")+end;
        if(Start.IsMatch(s)){
            int i=s.IndexOf(", ",StringComparison.Ordinal);
            if(i>0 && When(s[..i]) is string condition && Effect(s[(i+2)..],1) is string conditional)
                return condition+" "+conditional+end;
            var prefix=End.Match(s);
            if(prefix.Success && When(prefix.Groups["tr"].Value) is string t && Effect(prefix.Groups[1].Value,1) is string act)
                return t+" "+act+end;
        }
        foreach(Match split in Tail.Matches(s)){
            var condition=When(s[(split.Index+1)..]);
            if(condition==null)continue;
            string effect=Effect(s[..split.Index],1);
            if(effect==null)continue;
            return (Patterns.IsMatch(condition,@"[\d{%]")?effect+" ("+condition+")":condition+" "+effect)+end;
        }
        if(end==""&&(s.StartsWith("When ",StringComparison.OrdinalIgnoreCase)||s.StartsWith("On ",StringComparison.OrdinalIgnoreCase)||s.StartsWith("While ",StringComparison.OrdinalIgnoreCase))&&When(s) is string triggerText)return triggerText;
        var simple=Effect(s,end==""?0:1);
        return simple==null?null:simple+end;
    }
    internal static string KeyText(string input,string action) {
        var key=input.ToLowerInvariant() switch {"right click" or "right-click"=>"우클릭","left click" or "left-click"=>"좌클릭",_=>input};
        return key+(action.ToLowerInvariant() switch {"hold" or "holding"=>" 길게 누르기","release" or "releasing"=>" 떼기","double tap"=>" 두 번 누르기","press" or "pressing" or "tap"=>" 누르기",_=>""});
    }
    internal static string Translate(string raw) {
        if(raw.Length is <4 or >240 || raw.IndexOf(' ')<0 || raw.Contains('\n'))return null;
        var s=raw.Trim().TrimEnd('.','!');
        if(s.Length<4)return null;
        string v=Parse(s);
        if(v==null)return null;
        int a=raw.Length-raw.TrimStart().Length;
        return raw[..a]+v+raw[(a+s.Length)..];
    }
}
