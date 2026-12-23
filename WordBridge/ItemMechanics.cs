using System;
using System.Text.RegularExpressions;
namespace WordBridge;

// Match whole clauses only. Active hits, damage taken, charge states and release are distinct.
// Numeric captures and placeholders are copied as text, never rounded or reordered.
internal static class ItemMechanics {
    static readonly RegexOptions O=RegexOptions.None|RegexOptions.CultureInvariant|RegexOptions.IgnoreCase;
    const string Num=@"(?:\d+(?:\.\d+)?|\{(?:\d{1,2}|[a-zA-Z_][a-zA-Z_0-9]{0,31})(?::[A-Za-z0-9.]+)?\})";
    const string Event=@"(?<event>on hit|on hitting an enemy|when hitting an enemy|when you hit an enemy|upon hitting an enemy|after hitting an enemy|on attack|when attacking|when you attack|when hit|when struck|when you are hit|when you take damage|after taking damage|upon taking damage|on taking damage|on kill|when you kill an enemy|after killing an enemy|upon killing an enemy|on a critical hit|on critical hit|on a critical strike|while charging|at full charge|once fully charged|when fully charged|while fully charged|when you stop firing at full charge|when you stop firing before fully charged|on release|when released|when you release the attack button|while firing|when you stop firing|while equipped|while held|while moving|while standing still|while airborne|while in the air|during the day|at night)";
    const string Stat=@"(?<stat>(?:melee |ranged |magic |summon |rogue )?(?:damage|critical strike chance|crit chance|attack speed)|movement speed|defense|armor penetration|life regeneration|mana regeneration|damage reduction|maximum life|maximum mana|knockback|damage taken|projectile speed|mana cost|minion damage|sentry damage|summon damage|charge speed|charge time|cooldown)";
    const string Duration=@"(?: for (?<seconds>"+Num+@") (?:seconds?|secs?))?";
    static readonly Regex Front=new("^"+Event+@",? (?<body>.+)$",O);
    static readonly Regex Back=new("^(?<body>.+?) "+Event+"$",O);
    static readonly Regex Effect=new(@"^(?:(?:you |the player )?(?:gain|gains|grants?|provides?) )?(?<amount>"+Num+@"%?) (?<direction>increased|decreased|reduced|more|less) "+Stat+Duration+"$",O);
    static readonly Regex Change=new("^(?:(?:your )?"+Stat+@" (?:is )?(?<direction>increases?|decreases?|increased|decreased|reduced) by |(?<direction>increases?|decreases?|reduces?) (?:your )?"+Stat+@" by )(?<amount>"+Num+@"%?)"+Duration+"$",O);
    static readonly Regex Heal=new(@"^(?:you )?(?:restores?|recover(?:s)?) (?<amount>"+Num+@"%?) (?:of (?:your )?)?(?<resource>life|health|mana|maximum life|max life|maximum health|max health|maximum mana|max mana)$",O);
    static readonly Regex Taken=new(@"^(?:you )?take (?<amount>"+Num+@")% (?<direction>less|more) damage"+Duration+"$",O);
    static readonly Regex HitChance=new(@"^(?:(?:you )?have a |(?:attacks? )?has a |there is a )?(?<chance>"+Num+@")% chance to (?:restore|recover) (?<amount>"+Num+@"%?) (?<resource>life|health|mana)$",O);
    static readonly Regex Cooldown=new(@"^(?:this effect )?(?:has a |has an? internal )?(?<seconds>"+Num+@")[ -]seconds? (?:internal )?cooldown$",O);
    static readonly Regex Stack=new(@"^(?:can stack|stacks) (?:up to|a maximum of) (?<limit>"+Num+@") times?$",O);
    static readonly Regex Pierce=new(@"^(?:the projectile |projectiles? |it )?(?:can )?pierces? (?:up to |at most )(?<limit>"+Num+@") (?:enemies|enemy) (?:when|while) fully charged$",O);
    static readonly Regex Ratio=new(@"^(?:hits? (?:have|has) a |(?:you have a )?)(?<a>"+Num+@") in (?<b>"+Num+@") chance (?<x>not to consume ammo|to conserve ammo|not to consume ammunition|to deal double damage|to deal triple damage|to critically strike)$",O);
    static readonly Regex AlwaysCrit=new(@"^(?:(?<who>this weapon|the projectile|this projectile|projectiles|attacks|your attacks|hits|it) )?(?<v>always (?:deals? (?:a )?critical (?:strikes?|hits?)|critically strikes?|crits?)|(?:can never|cannot|can't|never) (?:deal (?:a )?critical (?:strikes?|hits?)|critically strike|crit))$",O);
    static readonly Regex PercentChange=new(@"^(?:your )?(?<stat>attack speed|movement speed|damage|damage taken|projectile speed|defense|mana cost|cooldown) (?:is )?(?<dir>reduced|decreased|increased) to (?<n>"+Num+@")%(?: of (?:its|the) original (?:value|amount))?$",O);
    static readonly Regex Immunity=new(@"^(?<verb>grants? immunity to|makes you immune to|you are immune to|you are not immune to|does not grant immunity to) (?<what>knockback|fall damage|fire blocks|lava|poison|poisoned|bleeding|freezing|burning|fire|on fire|shadowflame|mutant fang|confusion|silence|stuns?|slows?)$",O);
    static readonly Regex ChargeAction=new(@"^(?<mouse>hold (?:down )?(?:left|right)[ -]click|hold (?:down )?the (?:left|right) mouse button) to charge(?: (?:the|your) (?<what>weapon|shot|attack|beam|bow))?(?:[,;] (?:then |and )?release to (?<action>fire|shoot|dash|attack))?$",O);
    static readonly Regex ChancePercent=new(@"^(?:(?:you have a |has a |attacks have a |hits have a ))?(?<n>"+Num+@")% chance (?<x>not to consume ammo|not to consume ammunition|to conserve ammo|to deal double damage|to deal triple damage|to critically strike)$",O);
    // Thresholds must retain strict versus inclusive comparisons. Only match at
    // the start of a line to preserve all numeric placeholder positions.
    static readonly Regex Threshold=new(@"^(?:while|when|if) (?:your )?(?<stat>life|health|mana|hp|mp) (?:is )?(?<cmp>below|under|less than|at most|at or below|above|over|more than|at least|at or above|exactly) (?<n>"+Num+@"%?)(?: of (?:your )?(?:max|maximum) (?:life|health|hp|mana|mp))?,? (?<body>.+)$",O);
    static readonly Regex Capacity=new(@"^(?:increases?|raises?) (?:your )?(?:max|maximum) (?:(?:number|amount) of )?(?<kind>minions|sentries|sentry turrets|minion slots|sentry slots) by (?<n>"+Num+@")$",O);
    static readonly Regex ManaStat=new(@"^increases? (?:your )?(?:maximum|max) mana by (?<n>"+Num+@") and (?:(?<r>"+Num+@")% reduced mana cost|reduces? (?:your )?mana cost by (?<r>"+Num+@")%)$",O);
    static readonly Regex BossRule=new(@"^(?:(?:you |it |this weapon )?(?:cannot|can't|can not|is unable to|are unable to|unable to) (?<act>fire|shoot|attack|be used|charge|dash|jump)|(?<act>attacking|firing|shooting|dashing|charging|jumping) is disabled) (?:while|if|when) (?<boss>a boss is alive|a boss is active|a boss is nearby|a boss is present|no bosses are alive|no bosses are active|no bosses are nearby|there are no bosses alive)$",O);
    static string When(string e)=>e switch{
        "on hit" or "on hitting an enemy" or "when hitting an enemy" or "when you hit an enemy" or "upon hitting an enemy"=>"적에게 공격이 적중하면 ",
        "after hitting an enemy"=>"적에게 공격이 적중한 후 ", "on attack" or "when attacking" or "when you attack"=>"공격 시 ",
        "when hit" or "when struck" or "when you are hit"=>"피격 시 ",
        "when you take damage" or "upon taking damage" or "on taking damage"=>"피해를 입으면 ","after taking damage"=>"피해를 입은 후 ",
        "on kill" or "when you kill an enemy" or "upon killing an enemy"=>"적을 처치하면 ","after killing an enemy"=>"적을 처치한 후 ",
        "on a critical hit" or "on critical hit" or "on a critical strike"=>"치명타가 적중하면 ",
        "while charging"=>"충전 중에는 ","at full charge" or "while fully charged"=>"완전히 충전된 상태에서는 ",
        "once fully charged" or "when fully charged"=>"완전히 충전되면 ",
        "when you stop firing at full charge"=>"완전히 충전된 상태에서 발사를 멈추면 ",
        "when you stop firing before fully charged"=>"완전히 충전되기 전에 발사를 멈추면 ",
        "on release" or "when released" or "when you release the attack button"=>"공격 버튼을 놓으면 ",
        "while firing"=>"발사 중에는 ","when you stop firing"=>"발사를 멈추면 ","while equipped"=>"장착 중에는 ",
        "while held"=>"손에 들고 있는 동안 ","while moving"=>"이동 중에는 ","while standing still"=>"가만히 서 있으면 ",
        "while airborne" or "while in the air"=>"공중에서는 ","during the day"=>"낮에는 ","at night"=>"밤에는 ",_=>null};
    static string Label(string v){
        string prefix="";
        foreach(var spec in new[]{"melee","ranged","magic","summon","rogue"})
            if(v.StartsWith(spec+" ",StringComparison.Ordinal)){
                prefix=spec switch{"melee"=>"근접 ","ranged"=>"원거리 ","magic"=>"마법 ","summon"=>"소환 ",_=>"로그 "};
                v=v[(spec.Length+1)..];break;
            }
        var what=v switch{
            "damage"=>"피해량","critical strike chance" or "crit chance"=>"치명타 확률","attack speed"=>"공격 속도","movement speed"=>"이동 속도",
            "defense"=>"방어력","armor penetration"=>"방어력 관통","life regeneration"=>"체력 재생량","mana regeneration"=>"마나 재생량",
            "damage reduction"=>"피해 감소율","maximum life"=>"최대 체력","maximum mana"=>"최대 마나","knockback"=>"넉백","damage taken"=>"받는 피해",
            "projectile speed"=>"투사체 속도","mana cost"=>"마나 소모량","minion damage"=>"소환수 피해량","sentry damage"=>"센트리 피해량",
            "charge speed"=>"충전 속도","charge time"=>"충전 시간","cooldown"=>"재사용 대기시간",_=>null};
        return what==null?null:prefix+what;
    }
    static string Recovery(Match m) {
        var r=m.Groups["resource"].Value.ToLowerInvariant();
        var v=m.Groups["amount"].Value;
        var name=r.EndsWith("mana",StringComparison.Ordinal)?"마나":"체력";
        if(r.StartsWith("max",StringComparison.Ordinal))
            return v.EndsWith('%')?"최대 "+name+"의 "+v+"를 회복합니다.":null;
        return name+WeaponText.Part(name,"을 ","를 ")+v+" 회복합니다.";
    }
    internal static bool UpdatedImmunity(string value) {
        const StringComparison ci=StringComparison.OrdinalIgnoreCase;
        return (value.Contains("immunity to",ci)||value.Contains("immune to",ci)) &&
            (value.Contains("on fire",ci)||value.Contains("shadowflame",ci)||value.Contains("mutant fang",ci)||value.Contains("poisoned",ci));
    }
    internal static string Translate(string text){
        if(text.Length is <6 or >220||text.Contains('\n')||text.Contains('\r'))return null;
        string s=text.EndsWith('.')?text[..^1]:text;
        if(s.EndsWith('!'))s=s[..^1];
        if(s.Equals("Your summons will focus struck enemies",StringComparison.OrdinalIgnoreCase)
            ||s.Equals("Your minions will focus struck enemies",StringComparison.OrdinalIgnoreCase))
            return "공격이 적중한 적을 소환수가 집중 공격합니다.";
        var m=Stack.Match(s);
        if(m.Success)return "최대 "+m.Groups["limit"].Value+"회 중첩됩니다.";
        m=Pierce.Match(s);
        if(m.Success)return "완전히 충전하면 최대 "+m.Groups["limit"].Value+"명의 적을 관통합니다.";
        m=Cooldown.Match(s);
        if(m.Success)return (s.Contains("internal",StringComparison.OrdinalIgnoreCase)?"내부 ":"")+"재사용 대기시간 "+m.Groups["seconds"].Value+"초";
        string condition="";
        var when=Front.Match(s);
        if(!when.Success)when=Back.Match(s);
        if(when.Success){
            condition=When(when.Groups["event"].Value.ToLowerInvariant());
            if(condition==null)return null;
            s=when.Groups["body"].Value;
        }
        else if(s.StartsWith("When ",StringComparison.OrdinalIgnoreCase)||s.StartsWith("While ",StringComparison.OrdinalIgnoreCase)||s.StartsWith("If ",StringComparison.OrdinalIgnoreCase)){
            m=Threshold.Match(s);
            if(m.Success){
                string kind=m.Groups["stat"].Value.ToLowerInvariant();
                string value=m.Groups["n"].Value;
                var bound=s[..m.Groups["body"].Index].Trim().TrimEnd(',').ToLowerInvariant();
                bool relative=bound.Contains(" of ",StringComparison.Ordinal);
                if(relative){
                    if(!value.EndsWith('%'))return null;
                    if((kind is "mana" or "mp")!=(bound.EndsWith(" mana")||bound.EndsWith(" mp")))return null;
                }
                string comparison=m.Groups["cmp"].Value.ToLowerInvariant() switch{
                    "below" or "under" or "less than"=>" 미만", "at most" or "at or below"=>" 이하",
                    "above" or "more than" or "over"=>" 초과", "at least" or "at or above"=>" 이상", _=>"" };
                string subject=kind is "mana" or "mp"?"마나가 ":"체력이 ";
                if(relative)subject+=kind is "mana" or "mp"?"최대 마나의 ":"최대 체력의 ";
                condition=subject+value+(comparison==" 초과" && value.EndsWith('%') ? "를 넘으면 " : comparison+"일 때 ");
                s=m.Groups["body"].Value;
            }
        }
        m=Capacity.Match(s);
        if(m.Success){
            var n=m.Groups["n"].Value;
            return condition+(m.Groups["kind"].Value.ToLowerInvariant() switch{
                "minion slots"=>"소환수 슬롯이 "+n+"칸 늘어납니다.",
                "sentry slots"=>"센트리 슬롯이 "+n+"칸 늘어납니다.",
                "minions"=>"소환수 한도가 "+n+"마리 늘어납니다.",
                _=>"센트리 설치 한도가 "+n+"개 늘어납니다."});
        }
        m=ManaStat.Match(s);
        if(m.Success)return condition+"최대 마나가 "+m.Groups["n"].Value+" 증가하고 마나 소모량이 "+m.Groups["r"].Value+"% 감소합니다.";
        m=BossRule.Match(s);
        if(m.Success&&condition.Length==0){
            string reason=m.Groups["boss"].Value.ToLowerInvariant() switch{
                "a boss is nearby"=>"근처에 보스가 있으면 ", "no bosses are nearby"=>"근처에 보스가 없으면 ",
                "a boss is alive"=>"살아 있는 보스가 있으면 ","no bosses are alive" or "there are no bosses alive"=>"살아 있는 보스가 없으면 ",
                "no bosses are active"=>"활성화된 보스가 없으면 ","a boss is active"=>"활성화된 보스가 있으면 ",_=>"보스가 있으면 "};
            string act=m.Groups["act"].Value.ToLowerInvariant() switch{
               "attack" or "attacking"=>"공격","fire" or "shoot" or "firing" or "shooting"=>"발사","dash" or "dashing"=>"돌진","charge" or "charging"=>"충전",
               "jump" or "jumping"=>"점프",_=>"사용"};
            return reason+act+"할 수 없습니다.";
        }
        m=AlwaysCrit.Match(s);
        if(m.Success){
            var who=m.Groups["who"].Value.ToLowerInvariant() switch{
                "the projectile" or "projectiles" or "this projectile"=>"투사체가 적중하면 ","this weapon"=>"이 무기로 공격하면 ","attacks" or "your attacks"=>"공격 시 ","hits"=>"적중 시 ",_=>""};
            return condition+who+(m.Groups["v"].Value.StartsWith("always",StringComparison.OrdinalIgnoreCase)?"항상 치명타가 발생합니다.":"치명타가 발생하지 않습니다.");
        }
        m=PercentChange.Match(s);
        if(m.Success){
            var stat=Label(m.Groups["stat"].Value.ToLowerInvariant());
            return condition+stat+WeaponText.Part(stat,"이 ","가 ")+"기존의 "+m.Groups["n"].Value+"%로 "+
                (m.Groups["dir"].Value.StartsWith("in",StringComparison.OrdinalIgnoreCase)?"증가":"감소")+"합니다.";
        }
        m=ChargeAction.Match(s);
        if(m.Success){
            var input=m.Groups["mouse"].Value.Contains("left",StringComparison.OrdinalIgnoreCase)?"좌클릭":"우클릭";
            string obj=m.Groups["what"].Value.ToLowerInvariant() switch{"shot"=>"탄환을 ","attack"=>"공격을 ","weapon"=>"무기를 ","beam"=>"광선을 ","bow"=>"활을 ",_=>""};
            var action=m.Groups["action"].Value.ToLowerInvariant() switch{"shoot" or "fire"=>"발사","dash"=>"돌진","attack"=>"공격",_=>""};
            return condition+input+"을 길게 누르면 "+obj+"충전"+(action==""?"합니다.":"하고, 놓으면 "+action+"합니다.");
        }
        m=Immunity.Match(s);
        if(m.Success){
            string effect=m.Groups["what"].Value.ToLowerInvariant() switch{
                "knockback"=>"넉백","fall damage"=>"낙하 피해","fire blocks"=>"뜨거운 블록의 피해","lava"=>"용암","poison"=>"독","bleeding"=>"출혈",
                "on fire"=>"불이야! 디버프","poisoned"=>"중독","shadowflame"=>"그림자불꽃","mutant fang"=>"돌연변이 송곳니",
                "freezing"=>"빙결","burning"=>"연소","fire"=>"불","confusion"=>"혼란","silence"=>"침묵","stun" or "stuns"=>"기절",_=>"둔화"};
            string verb=m.Groups["verb"].Value.ToLowerInvariant();
            return condition+effect+(verb=="does not grant immunity to"?" 면역을 부여하지 않습니다.":verb=="you are not immune to"?"에 면역이 없습니다.":"에 면역이 됩니다.");
        }
        m=Ratio.Match(s);
        if(!m.Success)m=ChancePercent.Match(s);
        if(m.Success){
            string chance=m.Groups["n"].Success?m.Groups["n"].Value+"%":m.Groups["a"].Value+"/"+m.Groups["b"].Value;
            string effect=m.Groups["x"].Value.ToLowerInvariant() switch{
                "to deal double damage"=>"두 배의 피해를 줍니다.","to deal triple damage"=>"세 배의 피해를 줍니다.",
                "to critically strike"=>"치명타가 발생합니다.",_=>"탄약을 소모하지 않습니다."};
            string trigger=s.StartsWith("Hits ",StringComparison.OrdinalIgnoreCase)||s.StartsWith("Hit ",StringComparison.OrdinalIgnoreCase)?"적중 시 ":s.StartsWith("Attacks ",StringComparison.OrdinalIgnoreCase)?"공격 시 ":"";
            return condition+trigger+chance+" 확률로 "+effect;
        }
        m=HitChance.Match(s);
        if(m.Success)return condition+m.Groups["chance"].Value+"% 확률로 "+Recovery(m);
        m=Heal.Match(s);
        if(m.Success){
            var restored=Recovery(m);
            return restored==null?null:condition+restored;
        }
        bool taken=false;
        m=Change.Match(s);
        if(!m.Success)m=Effect.Match(s);
        if(!m.Success){m=Taken.Match(s);taken=true;}
        if(!m.Success)return null;
        string label=taken?"받는 피해":Label(m.Groups["stat"].Value.ToLowerInvariant());
        if(label==null)return null;
        var amount=m.Groups["amount"].Value+(taken?"%":"");
        var dir=m.Groups["direction"].Value.ToLowerInvariant();
        string change=dir.StartsWith("increas",StringComparison.Ordinal)||dir=="more"?"증가":"감소";
        string time=m.Groups["seconds"].Value;
        if(condition.Length==0&&time.Length==0&&Effect.IsMatch(s))return label+" "+amount+" "+change;
        if(time.Length==0)return condition+label+WeaponText.Part(label,"이 ","가 ")+amount+" "+change+"합니다.";
        // Amount comes before duration in the source. Keep both values in that order.
        return condition+label+WeaponText.Part(label,"이 ","가 ")+amount+" "+change+"하며, "+time+"초 동안 지속됩니다.";
    }
}
