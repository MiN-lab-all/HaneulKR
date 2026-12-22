using System.Text.RegularExpressions;
using static WordBridge.EffectSyntax;

namespace WordBridge;

// Effects on an already afflicted target are distinct from preventing a new
// application. Preserve the direction of travel and the owner of damage.
internal static class StateEffect
{
    const string Status=@"(?<status>burns?|bleeding|poison|poisoning|chill|frost|freezing|silence|stuns?|curses?|fire|acid|magic|fall|lava|cold|contact)";
    const string Flight=@"(?<what>arrows?|bullets?|projectiles?|bolts?|shots?|fireballs?|spells?)";
    const string State=@"(?<state>immune|vulnerable|still vulnerable|not immune|no longer immune|still immune)";
    static class Rules
    {
        internal static readonly Regex Hazard=Whole(Start+@"(?:you )?(?<aux>can still|can no longer|cannot|can't|do not|don't|still) take "+Status+@" damage"+Limit);
        internal static readonly Regex Immune=Whole(Start+@"(?:(?:you are|you become|grants?|makes you) )?"+State+" to "+Status+@"(?<harm> damage)?"+Limit);
        internal static readonly Regex Facing=Whole(Start+@"(?<change>halves?|doubles?|triples?|increases?|reduces?) (?:(?:the |your )?damage (?:you take|taken)|incoming damage) from (?<direction>behind|above|below|the front|the sides?)"+@"(?: by "+Number+@")?"+Limit);
        internal static readonly Regex Hits=Whole(@"(?:(?<reflected>reflected|deflected|returning|outgoing|friendly|hostile) "+Flight+@"|(?<pronoun>they)) (?<aux>no longer|still|cannot|can still|can no longer|do not|will not) (?<verb>hurt|damage|stun|poison|slow|knock) (?<target>allies|players|enemies|bosses|you|teammates)(?<back> back)?");
        internal static readonly Regex Prevent=Whole(@"(?<act>standing|swimming|moving) in (?<medium>honey|water|lava|shimmer) (?:prevents|blocks) new "+Status);
        internal static readonly Regex Existing=Whole(@"(?:it|this|this effect) (?<not>does not|doesn't|cannot|will not) (?:put out|extinguish|remove|cure|clear) (?:an? )?existing (?<effect>flames|burns|poison|poisoning|bleeding|debuffs|buffs|curses)");
        internal static readonly Regex Direction=Whole(@"(?<action>slows?|stuns?|freezes?|poisons?|burns?|blinds?|silences?) (?<to>enemies|targets) hit by (?:the |a )?(?<dir>returning|outgoing) (?<obj>blades?|arrows?|boomerangs?|projectiles?|shots?|spears?|axes?),? not (?:the )?(?<except>returning|outgoing) (?:one|ones)");
        internal static readonly Regex Reactive=Whole(@"(?:you )?(?<verb>gain|gains|lose|loses|recover|restore) (?<thing>a shield|a barrier|a stack|one stack|"+Count+@" (?:life|mana|energy|stamina|health)) when (?<who>a nearby ally|an ally|a nearby enemy|an enemy|you) (?:take|takes|suffers) (?<ratio>more than|less than|at least|at most) "+Number+@" damage(?<single> in (?:one|a single) hit)?");
        internal static readonly Regex Expire=Whole(@"(?:the|this|your) (?<item>effect|buff|debuff|bonus|shield|charge|barrier|mark) (?:expires|disappears|ends|wears off) after "+RuleLine.Amount+@" (?<unit>seconds?|ticks?|minutes?)");
    }
    internal static bool Candidate(string s)=>s.Contains("immune",CI)||s.Contains("vulnerable",CI)||s.Contains(" damage",CI)||
        s.Contains("existing ",CI)||s.Contains(" new ",CI)||s.Contains("still ",CI)||s.Contains("no longer ",CI)||
        s.Contains(" hit by ",CI)||s.Contains(" after ",CI)||s.Contains("reflected ",CI)||s.Contains("deflected ",CI)||
        s.Contains("friendly ",CI)||s.Contains("hostile ",CI)||s.Contains("returning ",CI)||s.Contains("outgoing ",CI);
    static string Term(string t)=>t switch{
        "burn"or"burns"=>"화상","bleeding"=>"출혈","poison"or"poisoning"=>"독","chill"=>"오한","frost"=>"서리",
        "freezing"=>"빙결","silence"=>"침묵","stun"or"stuns"=>"기절","curse"or"curses"=>"저주","fire"=>"화염",
        "acid"=>"산성","magic"=>"마법","fall"=>"낙하","lava"=>"용암","cold"=>"냉기","contact"=>"접촉",_=>null
    };
    internal static string Resolve(string s)
    {
        var m=Rules.Hazard.Match(s);
        string R(string n)=>Raw(m,n);string W(string n)=>Word(m,n);
        if(m.Success && When(m)is string timing){
            return timing+Term(W("status"))+" 피해를 "+(W("aux")switch{
                "can still"=>"여전히 받을 수 있습니다.","still"=>"계속 받습니다.","can no longer"=>"더 이상 받지 않습니다.",_=>"받지 않습니다."
            });
        }
        m=Rules.Immune.Match(s);
        if(m.Success&&When(m)is string time){
            string stat=Term(W("status"));
            if(!Has(m,"harm")&&stat=="독")stat="중독";
            return time+stat+(Has(m,"harm")?" 피해":"")+"에 "+(W("state")switch{
                "immune"=>"면역이 됩니다.","still immune"=>"여전히 면역입니다.","no longer immune"=>"더 이상 면역이 아닙니다.",
                "not immune"=>"면역이 없습니다.","vulnerable"=>"취약해집니다.",_=>"여전히 취약합니다."
            });
        }
        m=Rules.Facing.Match(s);
        if(m.Success&&When(m)is string when){
            string dir=W("direction")switch{"behind"=>"뒤","above"=>"위","below"=>"아래","the front"=>"앞",_=>"옆"};
            string change=W("change").TrimEnd('s');
            bool amount=change is "increase"or"reduce";
            if(!amount&&Has(m,"value"))return null;
            string tail=change switch{
                "halve"=>"절반이 됩니다.","double"=>"두 배가 됩니다.","triple"=>"세 배가 됩니다.",
                _=>(Has(m,"value")?R("value")+" ":"")+(change=="increase"?"증가합니다.":"감소합니다.")
            };
            return when+dir+"에서 받는 피해가 "+tail;
        }
        m=Rules.Hits.Match(s);
        if(m.Success){
            if(Has(m,"back")!=(W("verb")=="knock"))return null;
            string src=W("reflected") switch{
                "reflected"=>"반사된 ","deflected"=>"튕겨 낸 ","returning"=>"돌아오는 ","outgoing"=>"날아가는 ",
                "friendly"=>"아군의 ","hostile"=>"적의 ",_=>""
            };
            string obj=W("what").TrimEnd('s') switch{
                "arrow"=>"화살","bullet"=>"총알","bolt"=>"볼트","spell"=>"주문","fireball"=>"화염구",_=>"투사체"
            };
            string who=W("target")switch{"enemies"=>"적","players"or"you"=>"플레이어","bosses"=>"보스","teammates"=>"팀원",_=>"아군"};
            bool hit=W("verb") is "hurt"or"damage";
            string verb=W("verb")switch{"stun"=>"기절시키","poison"=>"중독시키","slow"=>"둔화시키","knock"=>"밀쳐 내",_=>"피해를 주"};
            string direct=verb switch{"밀쳐 내"=>"밀쳐 냅니다.","피해를 주"=>"피해를 줍니다.",_=>verb[..^1]+"킵니다."};
            string tone=W("aux")switch{
                "still"=>"여전히 "+direct,"can still"=>"여전히 "+(verb switch{"밀쳐 내"=>"밀쳐 낼","피해를 주"=>"피해를 줄",_=>verb[..^1]+"킬"})+" 수 있습니다.",
                "cannot"=>verb+"지 못합니다.",_=>verb+"지 않습니다."
            };
            return (Has(m,"pronoun")?"":Topic(src+obj)+" ")+(W("aux") is "no longer"or"can no longer"?"더 이상 ":"")+
                (hit?who+"에게":ObjectForm(who))+" "+tone;
        }
        m=Rules.Prevent.Match(s);
        if(m.Success){
            string medium=W("medium")switch{"water"=>"물","lava"=>"용암","shimmer"=>"쉬머",_=>"꿀"};
            string act=W("act")switch{"standing"=>"서 있으면 ","swimming"=>"헤엄치면 ",_=>"이동하면 "};
            string stat=Term(W("status"));if(stat=="독")stat="중독";
            return medium+(medium=="물"?"속에":" 속에")+(W("act")=="standing"?" ":"서 ")+act+stat+" 상태에 새로 걸리지 않습니다.";
        }
        m=Rules.Existing.Match(s);
        if(m.Success){
            string obj=W("effect")switch{"flames"=>"붙은 불","burns"=>"입은 화상","poison"or"poisoning"=>"걸린 중독",
                "bleeding"=>"발생한 출혈","debuffs"=>"걸린 디버프","buffs"=>"적용 중인 버프",_=>"걸린 저주"};
            string what=W("effect")=="flames"?"꺼지지 않습니다.":"사라지지 않습니다.";
            return "이미 "+Topic(obj)+" "+what;
        }
        m=Rules.Direction.Match(s);
        if(m.Success && W("dir")!=W("except")){
            string obj=W("obj").TrimEnd('s')switch{"blade"=>"칼날","arrow"=>"화살","boomerang"=>"부메랑","spear"=>"창","axe"=>"도끼",_=>"투사체"};
            string path=W("dir")=="returning"?"돌아올 때 ":"날아갈 때 ";
            string action=W("action").TrimEnd('s')switch{"slow"=>"둔화시킵니다.","stun"=>"기절시킵니다.","freeze"=>"얼립니다.",
                "poison"=>"중독시킵니다.","burn"=>"불태웁니다.","blind"=>"실명시킵니다.",_=>"침묵시킵니다."};
            return Subject(obj)+" "+path+"맞은 "+(W("to")=="targets"?"대상만 ":"적만 ")+action;
        }
        m=Rules.Expire.Match(s);
        if(m.Success){
            string what=W("item")switch{"effect"=>"효과","buff"=>"버프","debuff"=>"디버프","bonus"=>"보너스","shield"=>"보호막",
                "barrier"=>"방벽","charge"=>"충전량",_=>"표식"};
            string unit=W("unit").TrimEnd('s')switch{"tick"=>"틱","minute"=>"분",_=>"초"};
            return Topic(what)+" "+R("n")+unit+" 후 사라집니다.";
        }
        m=Rules.Reactive.Match(s);
        if(!m.Success)return null;
        string who2=W("who")switch{"a nearby ally"=>"주변 아군","an ally"=>"아군","an enemy"=>"적","a nearby enemy"=>"주변 적",_=>""};
        string limit=W("ratio")switch{"more than"=>"보다 크면 ","less than"=>"보다 적으면 ","at least"=>" 이상이면 ",_=>" 이하이면 "};
        string take=(who2==""?"":Subject(who2)+" ")+(Has(m,"single")?"한 번에 ":"")+"받는 피해가 "+R("value")+limit;
        string gain=W("thing")switch{"a shield"=>"보호막","a barrier"=>"방벽","a stack"or"one stack"=>"중첩 하나",_=>null};
        if(gain==null)return null; // Don't move a numbered resource in front of a numbered trigger.
        return take+ObjectForm(gain)+" "+(W("verb").TrimEnd('s')switch{"gain"=>"얻습니다.","lose"=>"잃습니다.",_=>"회복합니다."});
    }
}
