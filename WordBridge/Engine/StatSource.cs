using System.Text.RegularExpressions;
using static WordBridge.EffectSyntax;

namespace WordBridge;

// Stat scope is immutable during rendering. Only scale the selected source's
// contribution; a "total" cannot also have a source.
internal static class StatSource
{
    const string Change=@"(?<change>double[sd]?|triple[sd]?|halve[sd]?|increase[sd]?|reduce[sd]?|decrease[sd]?)";
    const string Stat=@"(?<stat>defen[cs]e|armo[u]?r|damage|movement speed|attack speed|healing|flight time|jump speed|jump height|knockback|critical strike chance|critical strike damage|mana regeneration|life regeneration|thorns damage|ranged damage|melee damage|magic damage|summon damage|heavy melee damage|maximum life|maximum mana)";
    const string Source=@"(?<source>shields?|banners?|accessories|charms?|rings?|potions?|food|buffs?|minions|sentries|feathers?|wings|boots|armo[u]?r|equipment|this set|this item|sprinting|jumping|gliding|heavy melee weapons?|heavy weapons?|melee weapons?|ranged weapons?|magic weapons?)";
    const string Origin=@"(?: (?<relation>from|gained from|granted by|provided by|added by|you gain from|you get from) (?:a |an |the |your |each )?"+Source+@")?";
    const string Quantity=@"(?: by (?<amount>"+Count+@"%?))?";
    const string Noun=@"(?:(?:the|your) )?(?:(?<bonus>bonus|extra|additional) "+Stat+"|"+Stat+@" (?<bonus>bonus)|(?<total>total) "+Stat+"|"+Stat+@")"+Origin;
    static class Rules
    {
        internal static readonly Regex Scale=Whole(Start+Change+" "+Noun+Quantity+Timer+Limit);
        internal static readonly Regex Passive=Whole(Start+Noun+@" (?:is|will be) "+Change+Quantity+Timer+Limit);
        internal static readonly Regex Convert=Whole(Start+@"converts? (?<factor>half|"+Count+@"%) of (?:the |your )?(?<bonus>bonus )?"+Stat+Origin+@" (?:to|into) (?<new>"+AttackType+@" damage|defen[cs]e|healing|knockback|movement speed|attack speed)"+Limit);
        internal static readonly Regex Per=Whole(@"for (?:each|every) (?<thing>empty accessory slot|empty armor slot|accessory equipped|nearby enemy|nearby ally|active minion|active sentry), (?:add|adds) "+Number+@" to "+Noun+Timer);
        internal static readonly Regex Trigger=Whole(@"(?<event>gliding|blocking|sprinting|dodging|moving|jumping|falling|flying|taking damage|landing a hit|landing a critical hit|equipping a second charm|equipping a second ring|every (?:second|third|fourth|fifth) (?:parry|hit|attack|kill)) "+Change+@" (?:(?<that>this bonus|that bonus)|"+Noun+")"+Quantity+Timer);
    }
    static string Term(string s)=>s switch{
        "defense"or"defence"or"armor"or"armour"=>"방어력","damage"=>"피해량","movement speed"=>"이동 속도",
        "attack speed"=>"공격 속도","healing"=>"회복량","flight time"=>"비행 시간","jump speed"=>"점프 속도",
        "jump height"=>"점프 높이","knockback"=>"넉백","critical strike chance"=>"치명타 확률",
        "critical strike damage"=>"치명타 피해량","mana regeneration"=>"마나 재생량","life regeneration"=>"생명력 재생량",
        "thorns damage"=>"가시 피해량","maximum life"=>"최대 생명력","maximum mana"=>"최대 마나",
        _=>s.EndsWith(" damage",System.StringComparison.Ordinal)&&Attacks(s[..^7]) is string t?t+"피해량":null
    };
    static string Equipment(string s)=>s switch{
        "shield" or "shields"=>"방패","banner" or "banners"=>"깃발","accessories"=>"장신구","charm" or "charms"=>"부적",
        "ring" or "rings"=>"반지","potion" or "potions"=>"포션","food"=>"음식","buff" or "buffs"=>"버프",
        "minions"=>"소환수","sentries"=>"센트리","feather" or "feathers"=>"깃털","wings"=>"날개","boots"=>"장화",
        "armor"or"armour"=>"방어구","equipment"=>"장비","this set"=>"이 세트","this item"=>"이 아이템",
        "heavy weapon"or"heavy weapons"=>"중무기","sprinting"=>"질주","jumping"=>"점프","gliding"=>"활공",
        _=>s.TrimEnd('s').EndsWith(" weapon",System.StringComparison.Ordinal)&&
            Attacks(s.TrimEnd('s')[..^7]) is string t?t+"무기":null
    };
    static string Event(string s)
    {
        if(s.StartsWith("every ",System.StringComparison.Ordinal)){
            var p=s.Split(' ');
            string nth=p[1]switch{"second"=>"두","third"=>"세","fourth"=>"네",_=>"다섯"};
            return (p[2]switch{"parry"=>"공격을 "+nth+" 번 쳐낼","hit"=>"공격이 "+nth+" 번 적중할","attack"=>nth+" 번 공격할",_=>"적을 "+nth+" 번 처치할"})+" 때마다 ";
        }
        return s switch{
            "gliding"=>"활공하면 ","blocking"=>"공격을 막으면 ","sprinting"=>"질주하면 ","dodging"=>"회피하면 ","moving"=>"이동하면 ",
            "jumping"=>"점프하면 ","falling"=>"떨어지면 ","flying"=>"비행하면 ","taking damage"=>"피해를 받으면 ",
            "landing a hit"=>"공격이 적중하면 ","landing a critical hit"=>"치명타가 적중하면 ",
            "equipping a second charm"=>"두 번째 부적을 장착하면 ","equipping a second ring"=>"두 번째 반지를 장착하면 ",_=>null
        };
    }
    static string Describe(Match m)
    {
        if(Has(m,"that"))return "이 보너스";
        string stat=Term(Word(m,"stat"));if(stat==null)return null;
        if(Has(m,"total"))return Has(m,"source")?null:"총 "+stat;
        if(!Has(m,"source"))return (Has(m,"bonus")?"추가 ":"")+stat;
        var source=Equipment(Word(m,"source"));if(source==null)return null;
        if(m.Value.Contains(" each "+Raw(m,"source"),CI))source="각 "+source;
        if(!Has(m,"bonus")&&Word(m,"relation")=="from"&&
            Word(m,"stat").EndsWith("damage",System.StringComparison.Ordinal))return null;
        bool add=Has(m,"bonus")||Word(m,"relation")=="added by";
        return By(source) + " 얻는 "+(add?"추가 ":"")+stat;
    }
    static string ChangeText(Match m)
    {
        string change=Word(m,"change").TrimEnd('s','d');
        string n=Raw(m,"amount");
        if(change is "double"or"triple"or"halve"){
            if(n!="")return null;
            return change switch{"double"=>"두 배가 됩니다.","triple"=>"세 배가 됩니다.",_=>"절반이 됩니다."};
        }
        return (n!=""?n+" ":"")+(change=="increase"?"증가합니다.":"감소합니다.");
    }
    internal static string Resolve(string s)
    {
        Match m=Rules.Scale.Match(s);
        if(!m.Success)m=Rules.Passive.Match(s);
        if(!m.Success)m=Rules.Trigger.Match(s);
        if(m.Success){
            string when=Has(m,"event")?Event(Word(m,"event")):When(m);
            string stat=Describe(m),change=ChangeText(m);
            if(when==null||stat==null||change==null)return null;
            if(Has(m,"amount")&&Has(m,"dur"))return null;
            return when+Duration(m)+Subject(stat)+" "+change;
        }
        m=Rules.Convert.Match(s);
        if(m.Success && Describe(m)is string src && Term(Word(m,"new"))is string target && When(m)is string at){
            string amount=Word(m,"factor")=="half"?"절반을 ":Raw(m,"factor")+"를 ";
            return at+src+"의 "+amount+By(target)+" 전환합니다.";
        }
        m=Rules.Per.Match(s);
        if(!m.Success||Describe(m)is not string what)return null;
        string each=Word(m,"thing")switch{
            "empty accessory slot"=>"빈 장신구 슬롯 하나당 ","empty armor slot"=>"빈 방어구 슬롯 하나당 ",
            "accessory equipped"=>"장착한 장신구 하나당 ","nearby enemy"=>"주변 적 한 명당 ","nearby ally"=>"주변 아군 한 명당 ",
            "active minion"=>"소환 중인 소환수 하나당 ",_=>"설치한 센트리 하나당 "
        };
        return each+Subject(what)+" "+Raw(m,"value")+" 증가합니다."+(Has(m,"dur")?" "+Duration(m)+"지속됩니다.":"");
    }
}
