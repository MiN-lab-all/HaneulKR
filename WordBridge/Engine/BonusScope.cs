using System;
using System.Text.RegularExpressions;

namespace WordBridge;

// A modifier can multiply the bonus alone. Never widen it to the total stat.
// These forms consume a whole effect line. Incomplete clauses go to the normal
// translator, as do ambiguous "next attack is doubled" effects.
internal static class BonusScope
{
    const StringComparison CI=StringComparison.OrdinalIgnoreCase;
    const RegexOptions Opt=RegexOptions.CultureInvariant|RegexOptions.IgnoreCase|RegexOptions.ExplicitCapture;
    const string Change=@"(?<change>doubles?|triples?|halves?|increases?|reduces?|decreases?) ";
    const string Stat=@"(?<stat>defen[cs]e|damage|critical (?:strike|hit) chance|crit chance|critical (?:strike|hit) damage|attack speed|movement speed|max(?:imum)? (?:life|health|mana)|armor penetration|knockback)";
    const string Category=@"(?:(?<type>heavy melee|melee|ranged|magic|summon|throwing) )?";
    const string Origin=@"(?<origin>heavy weapons?|melee weapons?|ranged weapons?|magic weapons?|shields?|accessories|armor|armour|buffs|potions|equipment|minions|summons)";
    const string Restriction=@"(?: (?:(?<source>from|granted by|provided by|gained from) (?<verb>using |wearing |holding |equipping )?|while (?<during>using |holding |wearing ))(?:a |an |your )?"+Origin+@")?";
    const string Amount=@"(?: by "+RuleLine.Amount+@"(?<percent>%?))?";
    const string At=@"(?:(?<at>on hit|on kill|when hit|when you hit an enemy|when hit by an enemy|when you take damage|after taking damage|after killing an enemy|after a critical hit|on critical hit|on a critical hit),? )?";
    const string End=@"\.?\z";
    // Keep construction off the common path of a small mod.
    static class Rules
    {
        internal static readonly Regex Scale=new(@"\A"+At+Change+@"(?:(?:the|your) )?(?:(?<bonus>bonus|additional|extra) "+Stat+@"|"+Stat+@" (?<bonus>bonus)|"+Stat+@")"+Restriction+Amount+End,Opt);
        internal static readonly Regex Once=new(@"\A"+At+Change+@"(?:the )?(?<stat>damage and (?:crit|crit chance|critical strike chance|critical strike damage)|damage|critical strike chance|crit chance|critical hit chance|critical strike damage|critical hit damage|knockback|armor penetration) (?:of|for) (?:your |the )?next "+Category+@"(?<action>attack|hit|strike|shot)"+Amount+End,Opt);
        internal static readonly Regex More=new(@"\A"+At+@"(?:your |the )?next "+Category+@"(?<action>attack|hit|strike|shot) (?:deals?|will deal) "+RuleLine.Amount+@"(?<percent>%?) (?<direction>more|less|additional|extra|bonus) damage"+End,Opt);
        internal static readonly Regex Dual=new(@"\A(?<tempo>temporarily |significantly |greatly )?(?<change>increases?|reduces?|decreases?) (?:regular|normal) and heavy melee (?:attack )?speed(?: (?<after>after taking damage|when hit|on hit))?"+End,Opt);
        internal static readonly Regex Status=new(@"\A(?:your )?(?:(?<element>\{(?:[0-9]{1,3}|[A-Z_][A-Z_0-9]{0,39})\}) elemental |"+Category+@")(?<weapon>weapons|attacks|projectiles) (?:(?:have a |have an? (?<percentChance>"+RuleLine.Amount+@"%) )chance to |can )(?<effect>soak|poison|freeze|stun|slow|burn|blind|confuse) (?<target>enemies|foes|targets|the target)"+End,Opt);
    }
    internal static bool Candidate(string s)=>s.Contains("bonus",CI)||s.Contains("next ",CI)||s.Contains("additional ",CI)||s.Contains("extra ",CI)||
        s.Contains("heavy melee",CI)||s.StartsWith("doubl",CI)||s.StartsWith("tripl",CI)||s.StartsWith("halv",CI)||
        ((s.Contains("increas",CI)||s.Contains("decreas",CI)||s.Contains("reduc",CI)) &&
         (s.StartsWith("on ",CI)||s.StartsWith("after ",CI)||s.StartsWith("when ",CI)||s.Contains(" from ",CI)||
          s.Contains(" while ",CI)||s.Contains(" granted by ",CI)||s.Contains(" provided by ",CI)))||
        s.Contains("chance to ",CI)||s.Contains(" can ",CI)||s.Contains(" double",CI)||s.Contains(" triple",CI)||s.Contains(" halve",CI);
    static string Trigger(string t)=>t switch{
        "when hit"=>"피격 시 ", "when hit by an enemy"=>"적에게 맞으면 ",
        "on hit"=>"적중 시 ", "when you hit an enemy"=>"적을 맞히면 ",
        "on critical hit" or "on a critical hit"=>"치명타 적중 시 ", "after a critical hit"=>"치명타 적중 후 ",
        "on kill"=>"처치 시 ", "after killing an enemy"=>"적을 처치한 후 ",
        "when you take damage"=>"피해를 입으면 ", "after taking damage"=>"피해를 입은 후 ", _=>""
    };
    static string Kind(string t)=>t switch{
        "melee"=>"근접 ", "heavy melee"=>"중량 근접 ", "ranged"=>"원거리 ", "magic"=>"마법 ",
        "summon"=>"소환 ", "throwing"=>"투척 ", _=>""
    };
    static string Unit(string s)=>s switch{
        "defense" or "defence"=>"방어력","damage"=>"피해량",
        "crit chance" or "critical strike chance" or "critical hit chance"=>"치명타 확률",
        "critical strike damage" or "critical hit damage"=>"치명타 피해량",
        "attack speed"=>"공격 속도","movement speed"=>"이동 속도",
        "max mana" or "maximum mana"=>"최대 마나","armor penetration"=>"방어력 관통",
        "knockback"=>"넉백","damage and critical strike damage"=>"피해량과 치명타 피해량",
        "damage and crit" or "damage and crit chance" or "damage and critical strike chance"=>"피해량과 치명타 확률",
        _=>"최대 생명력"
    };
    static string Subject(string stat)=>stat+(stat.EndsWith("도",CI)||stat.EndsWith("나",CI)||stat.EndsWith("스",CI)?"가":"이");
    static string By(string word,string number,string percent)
    {
        bool value=number.Length>0;
        if(word.StartsWith("doubl",CI))return value?null:"두 배가 됩니다.";
        if(word.StartsWith("tripl",CI))return value?null:"세 배가 됩니다.";
        if(word.StartsWith("halv",CI))return value?null:"절반으로 줄어듭니다.";
        return (value?number+percent+" ":"")+(word.StartsWith("increas",CI)?"증가합니다.":"감소합니다.");
    }
    static string Source(string name,string verb,bool during,bool dealt)
    {
        if(name=="")return "";
        string origin=name switch{
            "heavy weapon" or "heavy weapons"=>"중무기","melee weapon" or "melee weapons"=>"근접 무기",
            "ranged weapon" or "ranged weapons"=>"원거리 무기","magic weapon" or "magic weapons"=>"마법 무기",
            "shield" or "shields"=>"방패","accessories"=>"장신구","armor" or "armour"=>"방어구",
            "buffs"=>"버프","potions"=>"포션","equipment"=>"장비","minions"=>"소환수",_=>"소환물"
        };
        if(dealt)return origin+"의 ";
        bool final=origin is "소환물" or "포션";
        if(verb=="")return origin+(final?"으로 얻는 ":"로 얻는 ");
        string what=origin+(final?"을 ":"를 ");
        if(verb=="holding ")return what+(during?"들고 있는 동안 ":"들었을 때 얻는 ");
        string action=verb switch{"using "=>"사용","wearing "=>"착용",_=>"장착"};
        return what+action+(during?"하는 동안 ":"할 때 얻는 ");
    }
    static string Next(string type,string action,bool subject)
    {
        string part=action switch{
            "shot"=>subject?"사격은 ":"사격의 ",
            "strike"=>subject?"일격은 ":"일격의 ",
            _=>subject?"공격은 ":"공격의 "
        };
        if(action=="hit")return "다음에 적중하는 "+Kind(type)+(subject?"공격은 ":"공격의 ");
        return "다음 "+Kind(type)+part;
    }
    internal static string Render(string s)
    {
        var m=Rules.Scale.Match(s);
        string G(string name)=>m.Groups[name].Value.ToLowerInvariant();
        string AmountWord()=>By(G("change"),m.Groups["n"].Value,G("percent"));
        if(m.Success){
            string effect=AmountWord();if(effect==null)return null;
            if(G("bonus")=="" && G("origin")=="" && G("at")=="" && !s.StartsWith("doubl",CI) && !s.StartsWith("tripl",CI) && !s.StartsWith("halv",CI))return null;
            bool during=G("during")!="";
            bool gained=G("bonus")!="";
            bool contributor=!gained && G("source")=="from" && G("verb")=="" &&
                (G("stat") is "damage" or "knockback" or "critical strike damage" or "critical hit damage");
            string source=Source(G("origin"),during?G("during"):G("verb"),during,contributor);
            string scope=Unit(G("stat"));
            if(gained)scope=scope.StartsWith("최대 ",CI)?scope+" 보너스":"추가 "+scope;
            return Trigger(G("at"))+source+Subject(scope)+" "+effect;
        }
        if(s.Contains("next ",CI)){
            m=Rules.Once.Match(s);
            if(m.Success){
                string effect=AmountWord();if(effect==null)return null;
                return Trigger(G("at"))+Next(G("type"),G("action"),false)+Subject(Unit(G("stat")))+" "+effect;
            }
            m=Rules.More.Match(s);
            if(m.Success){
                string what=G("direction")=="less"?"덜 줍니다.":"더 줍니다.";
                string n=m.Groups["n"].Value+G("percent");
                return Trigger(G("at"))+Next(G("type"),G("action"),true)+"피해를 "+n+" "+what;
            }
        }
        if(s.Contains("heavy melee",CI)){
            m=Rules.Dual.Match(s);
            if(m.Success)return Trigger(G("after"))+"일반 근접 공격과 중량 근접 공격의 속도가 "+
                (G("tempo") switch{"temporarily "=>"일시적으로 ",""=>"",_=>"크게 "})+AmountWord();
        }
        m=Rules.Status.Match(s);
        if(!m.Success)return null;
        string how=G("weapon") switch{"weapons"=>"무기로 공격하면 ","projectiles"=>"투사체는 ",_=>"공격은 "};
        string freq=m.Groups["percentChance"].Value;
        string target=G("target") is "targets" or "the target"?"대상":"적";
        var (certain,possible)=G("effect") switch{
            "soak"=>("에게 흠뻑 젖음 효과를 부여합니다.","에게 흠뻑 젖음 효과를 부여할 수 있습니다."),
            "poison"=>("을 중독시킵니다.","을 중독시킬 수 있습니다."),
            "stun"=>("을 기절시킵니다.","을 기절시킬 수 있습니다."),
            "freeze"=>("을 얼립니다.","을 얼릴 수 있습니다."),
            "slow"=>("을 둔화시킵니다.","을 둔화시킬 수 있습니다."),
            "burn"=>("에게 불을 붙입니다.","에게 불을 붙일 수 있습니다."),
            "blind"=>("을 실명시킵니다.","을 실명시킬 수 있습니다."),
            _=>("을 혼란에 빠뜨립니다.","을 혼란에 빠뜨릴 수 있습니다.")
        };
        bool can=s.Contains(" can ",CI);
        string odds=can?"":freq!=""?freq+" 확률로 ":"일정 확률로 ";
        string kind=G("element")!=""?m.Groups["element"].Value+" 속성 ":Kind(G("type"));
        return kind+how+odds+target+(can?possible:certain);
    }
}
