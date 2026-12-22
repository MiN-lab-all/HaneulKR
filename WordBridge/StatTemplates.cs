using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace WordBridge;

// A fully recognized line is required. Unknown targets or conditions defer to the caller.
internal static class StatTemplates
{
    private const string N = @"(?:[0-9]+(?:\.[0-9]+)?|\{[a-z0-9_]{1,32}(?::[a-z0-9.]+)?\})";
    private const string Amount = @"(?<n>\+?" + N + @"%?)";
    private const string Seconds = @"(?<t>" + N + @") (?<unit>seconds?|minutes?)";
    private const RegexOptions Opt = RegexOptions.CultureInvariant | RegexOptions.IgnoreCase;
    private static readonly Regex Leading = new("^"+Amount+@" (?<op>increased|decreased|reduced|more|less|additional|bonus) (?<m>.+)$",Opt);
    private static readonly Regex Plain = new(@"^(?<n>[+-]?"+N+@"%?) (?<m>.+)$",Opt);
    private static readonly Regex Verb = new(@"^(?<op>increases?|decreases?|reduces?|increased|decreased|reduced|boosts?) (?:your )?(?<m>.+?)(?: by "+Amount+@")?$",Opt);
    private static readonly Regex Passive = new(@"^(?:your )?(?<m>[a-z ,'-]{2,90}?) (?:(?:is|are) )?(?<op>increased|reduced|decreased|boosted)(?: by "+Amount+@")?$",Opt);
    private static readonly Regex Inherit = new(@"^(?:your )?(?<m>[a-z ,'-]{2,90}) by "+Amount+"$",Opt);
    private static readonly Regex Separators = new(@", (?:and |but )?| (?:and|but) ",Opt);
    private static readonly Regex Lists = new(@", (?:and )?| and ",Opt);
    private static readonly Regex SplitChange = new(@"^(?:[+-]?(?:\d|\{)|(?:increases?|decreases?|reduces?|increased|decreased|reduced|grants?|negates?|boosts?) |[a-z '-]+ by (?:[+\d]|\{))",Opt);
    private static readonly Regex Element = new(@"^(?<a>\{\d+\})(?: and (?<b>\{\d+\}))? elemental (?<type>damage and resistance|damage|resistances?)$",Opt);
    private static readonly Regex Duration = new(@" for "+Seconds+"$",Opt);
    private static readonly Regex Time = new(@"^(?<label>duration|cooldown|use time): "+Seconds+"$",Opt);
    private static readonly Regex Timer = new(@"^"+N+@" (?:second|minute)s? (?:duration|cooldown|total cooldown)$",Opt);
    private static readonly Regex Measure = new(@"^(?<label>reach|speed|pull velocity|duration|damage|defense|cooldown|range|knockback): "+Amount+@"(?<tile> tiles?)?$",Opt);
    private static readonly Regex Defense = new(@"^(?<op>ignores?|bypasses?|penetrates?|grants?|provides?) "+Amount+@" (?:points? of )?(?:enemy |the enemy's |the target's )?(?:defense|defence|armor)$",Opt);
    private static readonly Regex Restore = new(@"^(?:restores?|heals?|recovers?) (?<extra>an extra |extra )?"+Amount+@" (?<resource>life|health|hp|mana|mp)(?<per> per second| over time)?$",Opt);
    private static readonly Regex Regen = new(@"^(?:grants? )?(?<n>[+-]?"+N+@") ?(?<unit>HP|MP)/s (?<what>life|health|mana) regen(?:eration)?$",Opt);
    private static readonly Regex Chance = new(@"^(?:(?<actor>attacks|hits|critical strikes|melee attacks|ranged attacks|magic attacks) have (?:a )?)?"+Amount+@" chance (?:to |of )(?<what>.+)$",Opt);
    private static readonly Regex BuffTag = new(@"^\[(?:cebuff|cbuffplr|cbuff):[a-z0-9_./-]+\]$",Opt);
    private static readonly Regex Inflict = new(@"^(?<actor>attacks |hits |critical strikes |melee attacks |ranged attacks |magic attacks )?inflicts? (?<what>.+?)(?<hit> on hit| when used)?$",Opt);
    private static readonly Regex Immunity = new(@"^(?:grants? |gives? |provides? |you are )?(?<kind>immunity to|immune to|resistance to|resistance against) (?:the )?(?<what>.+)$",Opt);
    private static readonly Regex Deal = new(@"^(?:(?:you |your attacks )?(?<verb>take|deal|receive)|(?<enemy>enemies take|the target takes)) "+Amount+@" (?<op>less|more) (?<m>damage|knockback|melee damage|magic damage|ranged damage|summon damage)$",Opt);
    private static readonly Regex Health = new(@"^(?:when |while |if |when at |while at )(?<op>below|above|under|over) (?<n>"+N+@"%) (?:life|health|hp)$",Opt);
    private static readonly Regex WhenBuff = new(@"^(?:while you have |while affected by |while )(?<tag>\[(?:cebuff|cbuffplr|cbuff):[a-z0-9_./-]+\])(?: is active)?$",Opt);
    private static readonly Regex After = new(@" (?=(?:while|when|after|if|for each|per|on|upon|at night|during)(?: |$))",Opt);
    private static readonly Regex FireBlocks = new(@"^grants immunity to fire blocks and "+Seconds+@" of immunity to lava$",Opt);
    private static readonly Regex Flight = new(@"^grants "+Amount+@" additional seconds? of flight time$",Opt);
    private static readonly Regex Dodge = new(@"^after a successful dodge you must wait "+Seconds+@" before you can dodge again$",Opt);
    private static readonly Regex Period = new(@"^(?<type>buffs?|debuffs?) duration is "+Amount+@" (?<way>longer|shorter)$",Opt);
    private static readonly Regex Stealth = new(@"^stealth strikes only expend "+Amount+@" of your max(?:imum)? stealth$",Opt);
    private static readonly Regex OverTime = new(@"^(?<op>reduces?|increases?|decreases?) (?<m>damage over time taken|life regen|health regen|life regeneration) by "+Amount+@" HP/s$",Opt);
    private static readonly Regex Rotation = new(@"^increases (?<m>[a-z ]{1,55}) by (?<v>"+N+@"% / "+N+@"% / "+N+@"%) when cycling between different weapons$",Opt);
    private static readonly Regex Gain = new(@"^(?:grants?|provides?|you gain|gain) (?:an additional )?"+Amount+@" (?:bonus |additional )?(?<m>.+)$",Opt);
    private static readonly Regex Status = new(@"^(?<subject>stealth generates|mana regenerates|life regenerates|health regenerates) (?<n>"+N+@"%) (?<rate>faster|slower)$",Opt);
    private static readonly Regex Slot = new(@"^(?:needs?|requires?|uses?) (?<n>"+N+@") (?<what>minion|sentry) slots?$",Opt);
    private static readonly Regex Cool = new(@"^(?:(?:this|this effect) has a |has a )"+Seconds+@" cooldown$",Opt);

    private static readonly Dictionary<string,string> Base = new(StringComparer.OrdinalIgnoreCase){
        ["damage dealt to enemies"]="적에게 주는 피해",["damage received"]="받는 피해",["damage from enemies"]="적에게 받는 피해",["life regeneration rate"]="체력 재생 속도",["max life regeneration"]="최대 체력 재생량",["mana regeneration rate"]="마나 재생 속도",["mana regen rate"]="마나 재생 속도",["max number of minion slots"]="최대 소환수 슬롯",["maximum number of minions"]="최대 소환수 수",["max number of sentry slots"]="최대 센트리 슬롯",["sentry slots"]="센트리 슬롯",["summon slots"]="소환수 슬롯",["mana costs"]="마나 소모량",["maximum hp and mana"]="최대 체력 및 최대 마나",["mana efficiency"]="마나 효율",["damage output"]="주는 피해",["incoming projectile damage"]="받는 투사체 피해",["crit rate"]="치명타 확률",["all damage types"]="모든 유형의 피해",["max health and mana"]="최대 체력 및 최대 마나",["damage to bosses"]="보스에게 주는 피해",["all critical strike chance"]="모든 공격의 치명타 확률",["all critical strike damage"]="모든 공격의 치명타 피해",["use speed"]="사용 속도",["melee attack damage"]="근접 공격 피해",["healing received"]="받는 회복량",["life steal"]="생명력 흡수",["lifesteal"]="생명력 흡수",["health regen rate"]="체력 재생 속도",["cooldown reduction"]="재사용 대기시간 감소율",["damage resistance to all attacks"]="모든 공격에 대한 피해 저항",["knockback resistance"]="넉백 저항",["chance to dodge"]="회피 확률",["ammo conservation"]="탄약 절약 확률",["ammo conservation chance"]="탄약 절약 확률",["weapon speed"]="무기 속도",["running speed"]="달리기 속도",["walk speed"]="걷기 속도",["run speed"]="달리기 속도",["swimming speed"]="수영 속도",["block placement speed"]="블록 설치 속도",["mining power"]="채굴 위력",["pickaxe power"]="곡괭이 위력",["pickup range"]="획득 범위",["item pickup range"]="아이템 획득 범위",["max stamina"]="최대 기력",["life regen rate"]="체력 재생 속도",["movement"]="이동 속도",["move speed"]="이동 속도",["casting speed"]="시전 속도",["projectile speed"]="투사체 속도",["non-bow ranged damage"]="활 이외의 원거리 무기 피해",["size"]="크기",["healing effectiveness"]="회복 효율",["the effectiveness of healing sources"]="회복 효과",["healing"]="회복량",["crit damage multiplier"]="치명타 피해 배율",["all damage"]="모든 피해",["damage dealt"]="주는 피해",["damage done"]="주는 피해",
        ["damage taken"]="받는 피해",["damage reduction"]="받는 피해 감소율",["damage resistance"]="피해 저항",
        ["damage taken from enemies"]="적에게 받는 피해",["incoming damage"]="받는 피해",
        ["critical strike chance"]="치명타 확률",["crit chance"]="치명타 확률",["critical chance"]="치명타 확률",["crit"]="치명타 확률",
        ["critical strike damage"]="치명타 피해",["critical damage"]="치명타 피해",["crit damage"]="치명타 피해",
        ["defence"]="방어력",["armor penetration"]="방어구 관통력",["armour penetration"]="방어구 관통력",
        ["defense damage taken"]="받는 방어력 손상",["defense damage"]="방어력 손상",["damage taken from debuffs"]="디버프로 받는 피해",
        ["damage over time"]="지속 피해",["damage over time taken"]="받는 지속 피해",["contact damage from enemies"]="적과 접촉 시 받는 피해",
        ["max health"]="최대 체력",["maximum health"]="최대 체력",["max hp"]="최대 체력",["maximum hp"]="최대 체력",
        ["piercing weapon effectiveness"]="관통 무기 효율",["other debuff damage"]="기타 디버프 피해",["regeneration"]="재생",
        ["duration to most harmful debuffs"]="대부분의 해로운 디버프 지속 시간",["damage dealt to enemies from debuffs"]="디버프로 적에게 주는 피해",
        ["maximum life"]="최대 체력",["maximum mana"]="최대 마나",["max life and mana"]="최대 체력 및 최대 마나",
        ["maximum life and mana"]="최대 체력 및 최대 마나",["hp"]="체력",["health"]="체력",["mp"]="마나",
        ["life regen"]="체력 재생",["health regeneration"]="체력 재생",["health regen"]="체력 재생",
        ["mana regen"]="마나 재생",["mana cost"]="마나 소모량",["mana usage"]="마나 소모량",["mana consumption"]="마나 소모량",
        ["mana overflow"]="마나 초과량",["ammo usage"]="탄약 소모량",["ammo consumption"]="탄약 소모량",
        ["energy regen"]="에너지 재생",["max number of minions"]="소환수 슬롯",["max minions"]="소환수 슬롯",
        ["max number of sentries"]="센트리 슬롯",["maximum sentries"]="센트리 슬롯",["max sentries"]="센트리 슬롯",
        ["minion capacity"]="소환수 한도",["sentry capacity"]="센트리 한도",["minion and sentry capacity"]="소환수 및 센트리 한도",
        ["minion slots"]="소환수 슬롯",["sentry slots"]="센트리 슬롯",["summon tag damage"]="소환 태그 피해",
        ["summon tag critical strike chance"]="소환 태그 치명타 확률",["minion knockback"]="소환수 넉백",
        ["melee speed"]="근접 공격 속도",["heavy melee speed"]="중량 근접 공격 속도",["whip range"]="채찍 사거리",["whip speed"]="채찍 공격 속도",["whip attack speed"]="채찍 공격 속도",
        ["projectile velocity"]="투사체 속도",["projectile size"]="투사체 크기",["firing speed"]="발사 속도",
        ["movement and jump speed"]="이동 및 점프 속도",["jump speed and height"]="점프 속도 및 높이",
        ["jump height"]="점프 높이",["jump speed"]="점프 속도",["fall speed"]="낙하 속도",["flight time"]="비행 시간",
        ["wing time"]="날개 비행 시간",["wing flight time"]="날개 비행 시간",["wing flight time and speed"]="날개 비행 시간 및 속도",
        ["flight speed"]="비행 속도",["running acceleration"]="달리기 가속도",["max run speed"]="최대 달리기 속도",
        ["max movement speed"]="최대 이동 속도",["maximum movement speed"]="최대 이동 속도",["max speed"]="최대 속도",
        ["movement acceleration"]="이동 가속도",["acceleration"]="가속도",["movement speed and acceleration"]="이동 속도 및 가속도",
        ["vertical speed"]="수직 속도",["dash velocity"]="돌진 속도",["dash cooldown"]="돌진 재사용 대기시간",
        ["cooldown"]="재사용 대기시간",["potion cooldown"]="물약 재사용 대기시간",["gravity"]="중력",
        ["buff duration"]="버프 지속 시간",["debuff duration"]="디버프 지속 시간",["mining speed"]="채굴 속도",
        ["luck"]="행운",["fishing power"]="낚시 위력",["enemy spawn rate"]="적 출현 빈도",["enemy spawn rates"]="적 출현 빈도",
        ["maximum stealth"]="최대 은신 수치",["max stealth"]="최대 은신 수치",["stealth generation"]="은신 수치 회복 속도",
        ["spirit extraction scale"]="영혼 추출 배율",["attack range"]="공격 범위",["dodge chance"]="회피 확률",
        ["length of invincibility"]="무적 지속 시간",["invincibility time"]="무적 시간",["reach"]="사거리",
        ["speed"]="속도",["pull velocity"]="당기는 속도",["duration"]="지속 시간",["range"]="범위",
        ["summon damage and crit chance"]="소환 피해 및 치명타 확률",["minion damage"]="소환수 피해",
        ["sentry damage"]="센트리 피해",["whip damage"]="채찍 피해",["ritual dagger damage"]="의식 단검 피해",
        ["damage for your current weapon class"]="현재 무기 계열의 피해",["health per second"]="초당 체력",
        ["enemy defense"]="적 방어력",["target's defense"]="대상의 방어력",["the target's defense"]="대상의 방어력"
    };
    private static readonly Dictionary<string,string> Schools = new(StringComparer.OrdinalIgnoreCase){
        ["melee"]="근접",["ranged"]="원거리",["magic"]="마법",["summon"]="소환",["rogue"]="로그",["ritual"]="의식",
        ["true melee"]="순수 근접",["heavy melee"]="중량 근접",["non-magic"]="마법 이외",["non-minion summon"]="소환수 이외의 소환",
        ["minion"]="소환수",["sentry"]="센트리",["arrow"]="화살",["bullet"]="총알",["whip"]="채찍",["attack"]="공격",
        ["stealth strike"]="은신 공격",["projectile"]="투사체",["weapon"]="무기",["non-weapon"]="무기 이외",
        ["contact"]="접촉",["fall"]="낙하",["explosive"]="폭발",["trap"]="함정",["throwing"]="투척",
        ["fire"]="화염",["cold"]="냉기",["heat"]="열기",["water"]="물",["electric"]="전기",["sickness"]="질병",["typeless"]="무속성"
    };
    private static readonly Dictionary<string,string> Effects = new(StringComparer.OrdinalIgnoreCase){
        ["knockback"]="넉백",["fall damage"]="낙하 피해",["fire blocks"]="불타는 블록",["lava"]="용암",
        ["stun"]="기절",["stunned"]="기절",["frostbite"]="동상",["cursed flames"]="저주받은 불꽃",["electrified"]="감전",["oiled"]="기름범벅",["slowed"]="둔화",["slowness"]="둔화",["confusion"]="혼란",["cursed"]="저주",["petrified"]="석화",["frozen!"]="빙결",["shadowflame"]="그림자불꽃",["brimstone flames"]="유황 불꽃",["hellfire"]="지옥불",["daybroken"]="태양의 불길",["holy flames"]="신성한 불꽃",["astral infection"]="아스트랄 감염",["plague"]="역병",["erosion"]="침식",["ironskin"]="철피부",["regeneration"]="재생",["swiftness"]="신속",["endurance"]="인내",["lifeforce"]="생명력",["rage"]="분노",["wrath"]="격노",["poison"]="독",["poisoned"]="중독",["venom"]="맹독",["bleeding"]="출혈",["burning"]="화상",
        ["on fire"]="불이야!",["on fire!"]="불이야!",["frostburn"]="서릿불",["frozen"]="빙결",["chilled"]="한기",
        ["cursed inferno"]="저주받은 불길",["ichor"]="이코르",["slow"]="둔화",["confused"]="혼란",
        ["darkness"]="암흑",["silenced"]="침묵",["weak"]="허약",["broken armor"]="갑옷 파괴",["webbed"]="거미줄 속박",
        ["suffocation"]="질식",["feral bite"]="야성의 물기",["mining explosives"]="채굴용 폭발물",
        ["fake hearts"]="가짜 하트",["the abandoned lab and wasteland water"]="버려진 연구소와 황무지의 물",
        ["abandoned lab and wasteland water"]="버려진 연구소와 황무지의 물",["cold attacks"]="냉기 공격",
        ["several debuffs"]="여러 디버프",["all debuffs"]="모든 디버프"
    };

    private static readonly Dictionary<string,string> Conditions = new(StringComparer.OrdinalIgnoreCase) {
        ["on hit"]="적중 시",["on taking damage"]="피해를 받으면",["on critical hit"]="치명타 적중 시",
        ["after taking damage"]="피해를 받은 후",["after being hit"]="피격 후",["when hit"]="피격 시",
        ["when struck"]="피격 시",["when taking damage"]="피해를 받을 때",["upon taking damage"]="피해를 받으면",
        ["after dodging"]="회피 후",["after a stealth strike"]="은신 공격 후",["when swapping weapons"]="무기 교체 시",
        ["while moving"]="이동 중",["while running"]="달리는 중",["while standing still"]="가만히 있을 때",
        ["while stationary"]="가만히 있을 때",["while flying"]="비행 중",["while airborne"]="공중에 있을 때",
        ["while in the air"]="공중에 있을 때",["while falling"]="낙하 중",["while underwater"]="물속에서",
        ["while submerged in water"]="물속에 잠겨 있을 때",["while in any liquid"]="액체 속에서",
        ["while wet"]="젖어 있을 때",["while mounted"]="탈것 탑승 중",["while attacking"]="공격 중",
        ["when near a campfire"]="모닥불 근처에서",["while a boss is alive"]="보스가 살아 있을 때",
        ["when a boss is nearby"]="보스가 근처에 있을 때",["while a boss is present"]="보스가 있을 때",
        ["while at full health"]="체력이 가득 찼을 때",["when at full life"]="체력이 가득 찼을 때",
        ["when at full health"]="체력이 가득 찼을 때",["when at full hp"]="체력이 가득 찼을 때",
        ["while at full mana"]="마나가 가득 찼을 때",["while holding this item"]="이 아이템을 들고 있을 때",
        ["while this item is held"]="이 아이템을 들고 있을 때",["while equipped"]="장착 중",
        ["while active"]="활성화 중",["at night"]="밤에",["during the day"]="낮에",["during the night"]="밤에",
        ["while punching"]="주먹 공격 중",["while dashing"]="돌진 중",["after a critical strike"]="치명타 적중 후",
        ["for each summoned minion or sentry"]="소환된 소환수나 센트리 하나당",
        ["for each lodged missile"]="박힌 미사일 하나당",["per stack"]="중첩당"
    };
    internal static string Condition(string s) {
        if(Conditions.TryGetValue(s,out var value))return value;
        var match=Health.Match(s);
        if(match.Success)return "체력이 "+match.Groups["n"].Value+
            (match.Groups["op"].Value.ToLowerInvariant() is "under" or "below"?" 미만일 때":" 초과일 때");
        match=WhenBuff.Match(s);
        return match.Success?match.Groups["tag"].Value+" 효과가 활성화된 동안":null;
    }
    internal static string Metric(string raw) {
        string s=raw.ToLowerInvariant();
        if(Base.TryGetValue(s,out var known))return known;
        if(s is "damage" or "defense" or "movement speed" or "attack speed" or "life" or "mana" or "knockback" or
            "life regeneration" or "mana regeneration" or "max life" or "max mana")
            return Lexicon.Translate(s,"ko");
        if(s is "melee and magic damage" or "ranged and summon damage" or "melee and ranged damage" or
            "magic and summon damage" or "summon and ranged damage" or "melee and summon damage" or "ranged and magic damage"){
            var parts=s[..^7].Split(" and ");
            return Schools[parts[0]]+" 및 "+Schools[parts[1]]+" 피해";
        }
        if(s.Contains('{')){
            var m=Element.Match(raw);
            if(!m.Success)return null;
            return m.Groups["a"].Value+(m.Groups["b"].Success?" 및 "+m.Groups["b"].Value:"")+
                (m.Groups["type"].Value.ToLowerInvariant() switch {
                    "damage"=>" 속성 피해","damage and resistance"=>" 속성 피해 및 저항",_=>" 속성 저항"});
        }
        int space=s.IndexOf(' ');
        while(space>0){
            if(Schools.TryGetValue(s[..space],out var kind)){
                string tail=s[(space+1)..] switch {
                    "damage"=>"피해","speed"=>"속도","velocity"=>"속도","attack speed"=>"공격 속도",
                    "knockback"=>"넉백","attack range"=>"공격 범위","projectile velocity"=>"투사체 속도",
                    "firing speed"=>"발사 속도","armor penetration"=>"방어구 관통력","debuff damage"=>"디버프 피해",
                    "crit chance" or "critical strike chance" or "critical chance"=>"치명타 확률",
                    "critical damage" or "crit damage" or "critical strike damage"=>"치명타 피해",_=>null};
                if(tail!=null)return kind+" "+tail;
            }
            space=s.IndexOf(' ',space+1);
        }
        return null;
    }
    internal static string Terms(string raw,bool effect=false) {
        string One(string t) {
            if(!effect)return Metric(t);
            if(BuffTag.IsMatch(t))return t;
            return Effects.TryGetValue(t,out var debuff)?debuff:null;
        }
        var single=One(raw);
        if(single!=null)return single;
        string[] parts=Lists.Split(raw);
        if(parts.Length<2||parts.Length>6)return null;
        for(int i=0;i<parts.Length;i++) {
            parts[i]=One(parts[i]);
            if(parts[i]==null)return null;
        }
        return parts.Length==2?string.Join(" 및 ",parts):string.Join(", ",parts,0,parts.Length-1)+" 및 "+parts[^1];
    }
    private static string Change(string name,string number,string operation,bool amountFirst=false) {
        if(name==null || operation=="감소" && number.StartsWith('+'))return null;
        if(operation.Length==0)return name+" "+number;
        if(number.Length==0)return name+" "+operation;
        if(amountFirst&&name.Contains('{'))return number+"만큼 "+name+" "+operation;
        return name+" "+number+" "+operation;
    }
    private static string Direction(string op)=>op.ToLowerInvariant() switch {
        "increased" or "increases" or "increase" or "boosts" or "boost" or "boosted" or "additional" or "bonus" or "more" or "faster"=>"증가",
        "decreased" or "decreases" or "decrease" or "reduces" or "reduce" or "reduced" or "less" or "slower"=>"감소",
        _=>null
    };
    private static string Unit(string unit)=>unit.StartsWith("s",StringComparison.OrdinalIgnoreCase)?"초":"분";
    private static string Actor(string s)=>s.Trim().ToLowerInvariant() switch {
        "attacks"=>"공격 시 ","hits"=>"적중 시 ","critical strikes"=>"치명타 적중 시 ","melee attacks"=>"근접 공격 시 ",
        "ranged attacks"=>"원거리 공격 시 ","magic attacks"=>"마법 공격 시 ",_=>""
    };
    private static string Special(string s) {
        string known=s.ToLowerInvariant() switch {
            "negates fall damage" or "prevents fall damage"=>"낙하 피해 무효화",
            "grants night vision"=>"야간 시야 확보","grants the ability to swim"=>"수영 가능",
            "grants contact damage immunity"=>"접촉 피해 면역",
            "grants the ability to dash; dashing into an attack will cause you to dodge it"=>"돌진할 수 있으며 공격을 향해 돌진하면 해당 공격을 회피합니다",
            "grants invincibility and phases through walls during the dash"=>"돌진 중 무적 상태가 되며 벽을 통과합니다",
            "increases defense and ritual critical strike chance based on your current spirit level"=>"현재 영혼 레벨에 따라 방어력 및 의식 치명타 확률 증가",
            "reduces the darkness intensity of the abyss"=>"심연의 어둠 완화",
            "grants protection against low-level radiation"=>"저준위 방사선으로부터 보호",
            "reduces damage from touching lava"=>"용암 접촉 시 받는 피해 감소",
            "your summons will focus struck enemies"=>"소환수가 공격에 맞은 적을 집중 공격합니다",
            "your minions will focus struck enemies"=>"소환수가 공격에 맞은 적을 집중 공격합니다",
            "always critically strikes"=>"항상 치명타 적중",
            "always critically strikes, with critical strike chance increasing critical strike damage"=>"항상 치명타가 적중하며 치명타 확률에 따라 치명타 피해 증가",
            "increases efficiency of healing potions"=>"치유 물약 효율 증가",
            "increases pickup range for mana stars"=>"마나 별 획득 범위 증가",
            "you take more damage"=>"받는 피해 증가","you take less damage"=>"받는 피해 감소",
            "no life regeneration" or "no health regeneration"=>"체력 재생 불가",
            "no mana regeneration"=>"마나 재생 불가","losing life"=>"체력 감소 중",
            "increases damage done to burning enemies"=>"불타는 적에게 주는 피해 증가",
            "increases damage done to enemies inflicted with frostburn"=>"서릿불에 걸린 적에게 주는 피해 증가",
            "increases damage done to enemies inflicted with ichor or cursed inferno"=>"이코르나 저주받은 불길에 걸린 적에게 주는 피해 증가",
            "increases damage done to enemies inflicted with venom or poison"=>"맹독이나 독에 걸린 적에게 주는 피해 증가",
            "increases heavy melee speed on each third hit"=>"세 번째 적중마다 중량 근접 공격 속도 증가",
            "the target's defense is reduced"=>"대상의 방어력 감소",
            "decreases target's defense and drains life"=>"대상의 방어력을 낮추고 체력을 흡수합니다",
            "grants or improves the ability to dodge attacks"=>"공격 회피 능력을 부여하거나 강화합니다",
            "this weapon scales with the average of all your damage stats"=>"이 무기의 위력은 모든 피해 능력치의 평균에 비례합니다",
            "summons a support sentry"=>"지원 센트리를 소환합니다",
            "summons a sentry"=>"센트리를 소환합니다",_=>null
        };
        if(known!=null)return known;
        Match m=FireBlocks.Match(s);
        if(m.Success)return "불타는 블록 면역 및 용암 면역 "+m.Groups["t"].Value+Unit(m.Groups["unit"].Value)+" 부여";
        m=Flight.Match(s);
        if(m.Success&&!m.Groups["n"].Value.EndsWith('%'))return "비행 시간 "+m.Groups["n"].Value+"초 증가";
        m=Dodge.Match(s);
        if(m.Success)return "회피에 성공하면 "+m.Groups["t"].Value+Unit(m.Groups["unit"].Value)+" 후에 다시 회피할 수 있습니다";
        m=Period.Match(s);
        if(m.Success)return (m.Groups["type"].Value.StartsWith("d",StringComparison.OrdinalIgnoreCase)?"디버프":"버프")+
            " 지속 시간 "+m.Groups["n"].Value+(m.Groups["way"].Value.Equals("longer",StringComparison.OrdinalIgnoreCase)?" 증가":" 감소");
        m=Stealth.Match(s);
        if(m.Success&&m.Groups["n"].Value.EndsWith('%'))return "은신 공격 시 최대 은신 수치의 "+m.Groups["n"].Value+"만 소모";
        m=Rotation.Match(s);
        if(m.Success){
            var metric=Metric(m.Groups["m"].Value);
            if(metric!=null)return "여러 무기를 번갈아 사용하면 "+metric+" "+m.Groups["v"].Value+" 증가";
        }
        m=OverTime.Match(s);
        if(m.Success)return Change("초당 "+Metric(m.Groups["m"].Value),m.Groups["n"].Value,Direction(m.Groups["op"].Value));
        m=Regen.Match(s);
        if(m.Success){
            bool mana=m.Groups["unit"].Value.Equals("MP",StringComparison.OrdinalIgnoreCase);
            if(mana!=m.Groups["what"].Value.Equals("mana",StringComparison.OrdinalIgnoreCase))return null;
            return "초당 "+(mana?"마나":"체력")+" 재생량 "+m.Groups["n"].Value;
        }
        m=Measure.Match(s);
        if(m.Success){
            string metric=Metric(m.Groups["label"].Value);
            if(metric==null || m.Groups["tile"].Success && metric is not ("사거리" or "범위"))return null;
            return metric+": "+m.Groups["n"].Value+(m.Groups["tile"].Success?"타일":"");
        }
        m=Time.Match(s);
        if(m.Success)return (m.Groups["label"].Value.ToLowerInvariant() switch {"duration"=>"지속 시간","cooldown"=>"재사용 대기시간",_=>"사용 시간"})+
            ": "+m.Groups["t"].Value+Unit(m.Groups["unit"].Value);
        m=Cool.Match(s);
        if(m.Success)return "재사용 대기시간 "+m.Groups["t"].Value+Unit(m.Groups["unit"].Value);
        if(Timer.IsMatch(s)){
            var fields=s.Split(' ');
            return (fields[^1].Equals("duration",StringComparison.OrdinalIgnoreCase)?"지속 시간 ":fields.Length==4?"총 재사용 대기시간 ":"재사용 대기시간 ")+
                   fields[0]+Unit(fields[1]);
        }
        m=Slot.Match(s);
        if(m.Success)return (m.Groups["what"].Value.Equals("minion",StringComparison.OrdinalIgnoreCase)?"소환수":"센트리")+
            " 슬롯 "+m.Groups["n"].Value+(s.StartsWith("use",StringComparison.OrdinalIgnoreCase)?"칸 사용":"칸 필요");
        m=Defense.Match(s);
        if(m.Success) {
            string verb=m.Groups["op"].Value.ToLowerInvariant();
            bool grant=verb.StartsWith('g')||verb.StartsWith("prov",StringComparison.Ordinal);
            bool enemy=s.Contains("enemy",StringComparison.OrdinalIgnoreCase)||s.Contains("target",StringComparison.OrdinalIgnoreCase);
            if(grant&&enemy)return null;
            return (enemy?"적 ":"")+"방어력 "+m.Groups["n"].Value+(grant?" 부여":" 무시");
        }
        m=Restore.Match(s);
        if(m.Success)return (m.Groups["per"].Value.ToLowerInvariant() switch {" per second"=>"초당 "," over time"=>"시간에 걸쳐 ",_=>""})+
            (m.Groups["resource"].Value.ToLowerInvariant() is "mana" or "mp"?"마나 ":"체력 ")+m.Groups["n"].Value+
            (m.Groups["extra"].Success?" 추가":"")+" 회복";
        m=Gain.Match(s);
        if(m.Success) {
            var name=Terms(m.Groups["m"].Value);
            if(name!=null && name is not ("체력" or "마나" or "받는 피해"))
                return Change(name,m.Groups["n"].Value,"증가",true);
        }
        m=Immunity.Match(s);
        if(m.Success) {
            string effects=Terms(m.Groups["what"].Value,true);
            if(effects==null)return null;
            return effects+(m.Groups["kind"].Value.StartsWith("resistance",StringComparison.OrdinalIgnoreCase)?" 저항":" 면역");
        }
        m=Inflict.Match(s);
        if(m.Success){
            string effects=Terms(m.Groups["what"].Value,true);
            if(effects==null)return null;
            string actor=Actor(m.Groups["actor"].Value);
            return (m.Groups["hit"].Value.ToLowerInvariant() switch {
                " on hit" when actor==""||actor=="공격 시 "=>"적중 시 "," when used"=>"사용 시 ",_=>actor})+effects+" 부여";
        }
        m=Chance.Match(s);
        if(m.Success&&m.Groups["n"].Value.EndsWith('%')){
            string action=m.Groups["what"].Value;
            string effect=action.ToLowerInvariant() switch {
                "save ammo" or "not consume ammo" or "saving ammo"=>"탄약을 소모하지 않습니다",
                "not consume smelting ingredients"=>"제련 재료를 소모하지 않습니다",
                "ignore traps"=>"함정을 무시합니다","dodge attacks" or "dodge an attack"=>"공격을 회피합니다",
                "dodge"=>"회피합니다","deal double damage"=>"두 배의 피해를 줍니다",
                "critically strike"=>"치명타가 적중합니다",_=>null};
            if(effect==null&&action.StartsWith("inflict ",StringComparison.OrdinalIgnoreCase)){
                string status=Terms(action[8..],true);
                if(status!=null)effect=status+" 부여";
            }
            if(effect==null&&Restore.IsMatch(action))effect=Special(action);
            if(effect!=null)return Actor(m.Groups["actor"].Value)+m.Groups["n"].Value+" 확률로 "+effect;
        }
        m=Deal.Match(s);
        if(m.Success){
            string obj=Metric(m.Groups["m"].Value);
            if(obj==null)return null;
            bool deal=m.Groups["verb"].Value.Equals("deal",StringComparison.OrdinalIgnoreCase);
            string who=m.Groups["enemy"].Value.ToLowerInvariant() switch {"enemies take"=>"적이 받는 ","the target takes"=>"대상이 받는 ",_=>deal?"주는 ":"받는 "};
            return Change(who+obj,m.Groups["n"].Value,Direction(m.Groups["op"].Value));
        }
        m=Status.Match(s);
        if(m.Success){
            string subject=m.Groups["subject"].Value.ToLowerInvariant() switch{
                "stealth generates"=>"은신 수치 회복 속도","mana regenerates"=>"마나 재생 속도",_=>"체력 재생 속도"};
            return Change(subject,m.Groups["n"].Value,Direction(m.Groups["rate"].Value));
        }
        return null;
    }

    private static string Clause(string s,ref string carry) {
        bool permanent=s.StartsWith("permanently ",StringComparison.OrdinalIgnoreCase);
        if(permanent)s=s[12..];
        string prefix=permanent?"영구적으로 ":"";
        string special=Special(s);
        if(special!=null){carry=null;return prefix+special;}
        var match=Leading.Match(s);
        bool amountFirst=match.Success;
        if(!match.Success)match=Verb.Match(s);
        if(!match.Success)match=Passive.Match(s);
        if(match.Success){
            string op=Direction(match.Groups["op"].Value);
            string name=Terms(match.Groups["m"].Value);
            if(name==null||op==null)return null;
            string value=match.Groups["n"].Value;
            carry=value.Length>0&&s.Contains(" by ",StringComparison.OrdinalIgnoreCase)?op:null;
            string result=Change(name,value,op,amountFirst);
            return result==null?null:prefix+result;
        }
        if(carry!=null){
            match=Inherit.Match(s);
            if(match.Success){
                string result=Change(Terms(match.Groups["m"].Value),match.Groups["n"].Value,carry);
                return result==null?null:prefix+result;
            }
        }
        carry=null;
        match=Plain.Match(s);
        if(!match.Success)return null;
        string stat=Terms(match.Groups["m"].Value);
        if(stat==null)return null;
        string n=match.Groups["n"].Value;
        if(n.Contains('{')&&stat.Contains('{'))return null;
        return prefix+stat+" "+n;
    }
    private static string Chain(string input) {
        string carry=null;
        string complete=Clause(input,ref carry);
        if(complete!=null)return complete;
        carry=null;
        int start=0;
        string result=null;
        foreach(Match split in Separators.Matches(input)){
            int next=split.Index+split.Length;
            if(!SplitChange.IsMatch(input[next..]))continue;
            var part=Clause(input[start..split.Index],ref carry);
            if(part==null)return null;
            result=result==null?part:result+", "+part;
            start=next;
        }
        if(start==0)return null;
        var last=Clause(input[start..],ref carry);
        return last==null?null:result+", "+last;
    }
    private static readonly (string,string)[] Events={
        ("hitting an enemy ","적을 맞히면 "),("taking damage ","피해를 받으면 "),("taking a hit ","피격 시 "),
        ("upon being hit ","피격 시 "),("on hit ","적중 시 "),("when hit ","피격 시 ")
    };
    private static string Single(string input) {
        string pre="";
        int comma=input.IndexOf(", ",StringComparison.Ordinal);
        if(comma>0){
            string when=Condition(input[..comma]);
            if(when!=null){ pre=when+" ";input=input[(comma+2)..]; }
        }
        foreach(var pair in Events){
            if(input.StartsWith(pair.Item1,StringComparison.OrdinalIgnoreCase)){
                pre+=pair.Item2;
                input=input[pair.Item1.Length..];
                break;
            }
        }
        string post="";
        var duration=Duration.Match(input);
        if(duration.Success){
            post=" ("+duration.Groups["t"].Value+Unit(duration.Groups["unit"].Value)+" 동안)";
            input=input[..duration.Index];
        }
        var result=Chain(input);
        if(result!=null)return pre+result+post;
        foreach(Match m in After.Matches(input)){
            string when=Condition(input[(m.Index+1)..]);
            if(when==null)continue;
            string stem=input[..m.Index];
            result=Chain(stem);
            if(result!=null){
                if(when=="적중 시"&&result.StartsWith("공격 시 ",StringComparison.Ordinal))result=result[5..];
                // A trailing quantitative condition must not reorder placeholders.
                bool tagged=when.Contains('{')||when.Contains('[')||when.Contains('%');
                return tagged?pre+result+" ("+when+")"+post:pre+when+" "+result+post;
            }
        }
        return null;
    }
    internal static string Translate(string text) {
        if(string.IsNullOrWhiteSpace(text)||text.Length>300||text.Contains('\n')||text.Contains('\r')||
            text.Contains('\\')||text.Contains('\t'))return null;
        string s=text.Trim();
        int start=text.Length-text.TrimStart().Length;
        if(s.StartsWith("[c/",StringComparison.Ordinal)&&s.EndsWith(']')&&s.IndexOf(']')==s.Length-1){
            int colon=s.IndexOf(':');
            if(colon!=9)return null;
            for(int i=3;i<9;i++)if(!char.IsAsciiHexDigit(s[i]))return null;
            start+=colon+1;s=s[(colon+1)..^1];
        }
        if(s.Length<4)return null;
        if(s[0]=='•'||s.StartsWith("- ",StringComparison.Ordinal)||s.StartsWith("* ",StringComparison.Ordinal)){
            int skip=s.Length-s[1..].TrimStart().Length;
            s=s[skip..];start+=skip;
        }
        if(s.EndsWith('.'))s=s[..^1];
        if(s.Length<4)return null;
        string result=Single(s);
        if(string.IsNullOrEmpty(result))return null;
        return text[..start]+result+text[(start+s.Length)..];
    }
}

