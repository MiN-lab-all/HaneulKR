using System;
using System.Text.RegularExpressions;
using static WordBridge.EffectSyntax;

namespace WordBridge;

// In "takes more damage from X", X is not the subject. Resolve the passive
// and active forms separately, with no guessing when one side is unknown.
internal static class EffectSource
{
    const string Party=@"(?:enemies|the enemy|bosses|targets|the target|players|allies|nearby allies|nearby enemies|you|(?:your )?(?:minions|sentries|summons)|traps|projectiles|arrows|spells|attacks|the last enemy to damage you|the last enemy you hit|nearby players|shielded bosses|burning enemies|poisoned enemies|frozen enemies|stunned enemies|marked targets|marked enemies|targets caught in (?:a|the) (?:net|trap|web)|enemies caught in (?:a|the) (?:net|trap|web))";
    const string Damage=@"(?:(?<amt>"+Count+@"%?) )?(?<delta>more|extra|additional|bonus|less|reduced|increased) damage";
    static class Rules
    {
        internal static readonly Regex Incoming=Whole(Start+@"(?:(?<to>"+Party+@") )?(?:takes?|receives?|suffers?) "+Damage+@" from (?<from>"+Party+@")(?<only> only)?"+Limit);
        internal static readonly Regex Outgoing=Whole(Start+@"(?:(?<from>"+Party+@") )?(?:deals?|inflicts?) "+Damage+@" to (?<to>"+Party+@")(?<only> only)?"+Limit);
        internal static readonly Regex Leech=Whole(Start+@"(?:you )?(?<change>recover|restore|heal for) (?<amt>"+Count+@"%) of (?:the )?damage (?<from>your minions|your sentries|your summons|you) deal(?: to (?<to>"+Party+@"))?"+Limit);
        internal static readonly Regex Both=Whole(Start+@"(?:you )?(?<first>take|deal) (?<a>"+Count+@"%?) (?<one>more|less) damage(?:,)? (?:but|and) (?<second>take|deal) (?<b>"+Count+@"%?) (?<two>more|less) damage"+Limit);
        internal static readonly Regex Explosion=Whole(Start+@"(?:(?:your|the) )?(?<what>(?:(?:ice|fire|magic|light|frost|poison|shadow|lightning)(?:-infused)? )?(?:orbs?|arrows?|bolts?|bullets?|bombs?|spells?|projectiles?|shots?|rockets?|stars?|grenades?)) (?:creates?|causes?|triggers?|produces?) (?<attr>larger|bigger|smaller|stronger|weaker|more|fewer|additional) explosions"+Limit);
        internal static readonly Regex Contact=Whole(@"(?:the )?enemies (?:that|who) (?<attack>hit you|damage you|you hit|you damage) are (?<status>chilled|poisoned|slowed|frozen|stunned|silenced|blinded|set on fire)"+Timer+@",? but you are not");
        internal static readonly Regex OnTargets=Whole(@"(?:your )?"+OptionalType+@"(?<kind>attacks|weapons|projectiles) (?<neg>cannot|can no longer|can|always) inflict (?<tag>\[(?:c?buff|c?debuff|cebuff):[A-Za-z0-9_./-]{1,72}\]) on (?<target>targets|enemies|bosses) (?<op>below|above|at or below|at or above) (?<amt>"+Count+@"%) (?:life|health)");
    }
    static string Name(string noun)=>noun switch{
        "enemies"or"the enemy"=>"적","bosses"=>"보스","targets"or"the target"=>"대상","players"=>"플레이어","nearby players"=>"주변 플레이어",
        "marked targets"=>"표식이 있는 대상","marked enemies"=>"표식이 있는 적",
        "targets caught in the trap"or"targets caught in a trap"=>"함정에 걸린 대상","targets caught in the net"or"targets caught in a net"=>"그물에 걸린 대상",
        "targets caught in the web"or"targets caught in a web"=>"거미줄에 걸린 대상","enemies caught in the net"or"enemies caught in a net"=>"그물에 걸린 적",
        "enemies caught in the trap"or"enemies caught in a trap"=>"함정에 걸린 적","enemies caught in the web"or"enemies caught in a web"=>"거미줄에 걸린 적",
        "allies"=>"아군","nearby allies"=>"주변 아군","nearby enemies"=>"주변 적","you"=>"플레이어",
        "minions"=>"소환수","your minions"=>"자신의 소환수","sentries"=>"센트리","your sentries"=>"자신의 센트리",
        "summons"=>"소환수","your summons"=>"자신의 소환수","traps"=>"함정","projectiles"=>"투사체",
        "arrows"=>"화살","spells"=>"주문","attacks"=>"공격","the last enemy to damage you"=>"마지막으로 플레이어에게 피해를 준 적",
        "the last enemy you hit"=>"플레이어가 마지막으로 맞힌 적","shielded bosses"=>"보호막이 있는 보스",
        "burning enemies"=>"불이 붙은 적","poisoned enemies"=>"중독된 적","frozen enemies"=>"얼어붙은 적","stunned enemies"=>"기절한 적",
        ""=>"",_=>null
    };
    static bool ObjectSource(string name)=>name is "함정"or"투사체"or"화살"or"주문"or"공격";
    static string Relation(string noun,string other)
    {
        if(noun=="")return "";
        if(noun.StartsWith("자신의 ",StringComparison.Ordinal) && other!="" && other!="플레이어")noun="플레이어의 "+noun[4..];
        return noun;
    }
    static string Delta(bool less)=>less?"감소":"증가";
    static string Amount(string n)=>n.Length==0?"":n+" ";
    static string Compare(Match m,bool incoming)
    {
        string a=Name(Word(m,"from")),b=Name(Word(m,"to"));
        string time=When(m);
        if(a==null||b==null||time==null||a==b)return null;
        string from=Relation(a,b),to=Relation(b,a);
        string only=Has(m,"only")?"만":"";
        string n=Raw(m,"amt");
        bool less=Word(m,"delta") is "less" or "reduced";
        string who=incoming?to:from;
        string prefix=time+(who==""?"":Subject(who)+" ");
        if(incoming)prefix+=(ObjectSource(from)?By(from)+"부터":from+"에게서")+" 받는 ";
        else prefix+=to+(ObjectSource(to)?"에":"에게")+" 주는 ";
        return prefix+(only==""?"피해가 ":"피해만 ")+Amount(n)+Delta(less)+"합니다.";
    }
    static string ObjectName(string value)
    {
        int sep=value.IndexOf(' ');
        string element=sep==-1?"":value[..sep];
        string head=element.Replace("-infused","",StringComparison.Ordinal) switch{
            "ice"=>"얼음","fire"=>"불","magic"=>"마력","light"=>"빛","frost"=>"서리","poison"=>"독",
            "shadow"=>"그림자","lightning"=>"번개",_=>""
        };
        string tail=value[(sep+1)..].TrimEnd('s')switch{
            "orb"=>"구체","arrow"=>"화살","bolt"=>"볼트","bullet"=>"총알","bomb"=>"폭탄","spell"=>"주문","projectile"=>"투사체",
            "shot"=>"사격","rocket"=>"로켓","star"=>"별","grenade"=>"수류탄",_=>null
        };
        if(tail==null)return null;
        return (head==""?"":element.EndsWith("-infused",StringComparison.Ordinal)?Subject(head)+" 깃든 ":head+" ")+tail;
    }
    internal static string Resolve(string s)
    {
        var m=Rules.Incoming.Match(s);
        if(m.Success)return Compare(m,true);
        m=Rules.Outgoing.Match(s);
        if(m.Success)return Compare(m,false);
        string W(string n)=>Word(m,n);
        string R(string n)=>Raw(m,n);
        m=Rules.Leech.Match(s);
        if(m.Success&&When(m) is string t){
            string a=Name(W("from")),b=Name(W("to"));
            if(a==null||b==null||a==b)return null;
            return t+(a=="플레이어"?"":Subject(a)+" ")+(b==""?"":b+(ObjectSource(b)?"에 ":"에게 "))+
                "준 피해의 "+R("amt")+"만큼 회복합니다.";
        }
        m=Rules.Both.Match(s);
        if(m.Success&&W("first")!=W("second")&&When(m) is string moment){
            string Hit(string role)=>role=="take"?"받는 피해":"주는 피해";
            return moment+Hit(W("first"))+"가 "+R("a")+" "+Delta(W("one")=="less")+"하고, "+
                Hit(W("second"))+"가 "+R("b")+" "+Delta(W("two")=="less")+"합니다.";
        }
        m=Rules.Explosion.Match(s);
        if(m.Success&&When(m) is string time && ObjectName(W("what")) is string source){
            string effect=W("attr") switch{
                "larger" or "bigger"=>"더 큰 폭발을 일으킵니다.","smaller"=>"더 작은 폭발을 일으킵니다.",
                "stronger"=>"더 강한 폭발을 일으킵니다.","weaker"=>"더 약한 폭발을 일으킵니다.",
                "more"=>"더 많은 폭발을 일으킵니다.","fewer"=>"일으키는 폭발 횟수가 줄어듭니다.",_=>"추가 폭발을 일으킵니다."
            };
            return time + (W("attr")=="fewer"?Subject(source):Topic(source))+" "+effect;
        }
        m=Rules.Contact.Match(s);
        if(m.Success){
            string target=W("attack")switch{
                "hit you"=>"플레이어를 맞힌 적","damage you"=>"플레이어에게 피해를 준 적",
                "you hit"=>"플레이어가 맞힌 적",_=>"플레이어가 피해를 준 적"
            };
            string state=W("status")switch{
                "chilled"=>"오한","poisoned"=>"중독","slowed"=>"둔화","frozen"=>"빙결","stunned"=>"기절",
                "silenced"=>"침묵","blinded"=>"실명",_=>"화상"
            };
            return target+"은 "+Duration(m)+state+" 상태가 되지만, 플레이어는 "+state+" 상태가 되지 않습니다.";
        }
        m=Rules.OnTargets.Match(s);
        if(!m.Success)return null;
        string item=W("kind")switch{"attacks"=>"공격","weapons"=>"무기",_=>"투사체"};
        string op=W("op")switch{"below"=>"미만","above"=>"초과","at or below"=>"이하",_=>"이상"};
        string dest=Name(W("target"));
        string action=W("neg")switch{"cannot"=>"부여할 수 없습니다.","can no longer"=>"더 이상 부여할 수 없습니다.",
            "can"=>"부여할 수 있습니다.",_=>"항상 부여합니다."};
        return Attacks(W("class"))+item+"의 "+R("tag")+" 효과를 생명력이 "+R("amt")+" "+op+"인 "+dest+"에게 "+action;
    }
}
