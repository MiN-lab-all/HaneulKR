using System.Text.RegularExpressions;
using static WordBridge.EffectSyntax;

namespace WordBridge;

// The next attempt and the next successful hit need different consumption rules.
internal static class OneUse
{
    const string Verb=@"(?<act>attack|shot|strike|swing|arrow|bullet|spell|hit|successful hit|critical hit|dash|dodge|heal)";
    const string Next=@"(?:the |your )?next "+OptionalType+Verb;
    const string Resource=@"(?<res>mana|life|health|stamina|energy|rage|ammo|ammunition|charge)";
    const string Misses=@"(?:,? (?<miss>even if it misses|whether it (?:hits|connects) or not|even on a miss|only if it hits|if it hits))?";
    static class Rules
    {
        internal static readonly Regex Restore=Whole(Start+Next+@" (?<event>restores?|grants?|recovers?|consumes?|spends?|uses?|costs?) "+Number+" "+Resource+Misses+Limit);
        internal static readonly Regex Spend=Whole(Start+Next+@" (?<spend>spends|uses|consumes|does not consume|will not consume) (?:the |a |your )?"+Resource+Misses+Limit);
        internal static readonly Regex Free=Whole(Start+Next+@" (?:costs? no|does not cost|does not use|consumes? no) "+Resource+Misses+Limit);
        internal static readonly Regex Discount=Whole(Start+Next+@" costs (?:only )?"+Number+@" of (?:its |the )?usual "+Resource+Limit);
        internal static readonly Regex Multiple=Whole(Start+Next+@" (?:will deal|deals?|inflicts?) (?<factor>double|triple|half|twice the|three times the|half the|twice as much|half as much) (?:normal )?damage"+Misses+Limit);
        internal static readonly Regex Critical=Whole(Start+Next+@"(?: (?<setup>fired after a reload|after reloading|after a dodge|after a parry))? (?<rule>is guaranteed to crit|is guaranteed to critically strike|always crits|always deals a critical hit|cannot crit|cannot critically strike|never crits)(?:,? but (?:its )?(?<final>final )?damage is multiplied by (?<factor>"+Count+@"))?"+Misses+Limit);
        internal static readonly Regex Keep=Whole(@"(?:missing|a miss|missed attacks) (?<rule>does not|do not|will not|will|does|can) consume (?:(?:this|the) )?(?<item>effect|charge|buff|bonus)");
        internal static readonly Regex Against=Whole(Start+Next+@" against (?:a |an )?(?<enemy>burning|poisoned|chilled|frozen|stunned|wet|bleeding) (?:enemy|target) gains? (?<n>\+?"+Count+@"%) (?<stat>critical strike chance|crit chance|damage|critical strike damage)");
        internal static readonly Regex CostOfHit=Whole(@"(?:the |your )?next hit you take (?<event>breaks|destroys|shatters|consumes) (?:the |your )?(?<item>shell|shield|barrier|charge) and deals "+Number+@" (?<change>less|more) damage");
    }
    static string ResourceName(string name)=>name switch{
        "mana"=>"마나","life"or"health"=>"생명력","stamina"=>"스태미나","energy"=>"에너지","rage"=>"분노",
        "ammo"or"ammunition"=>"탄약","charge"=>"충전량",_=>null
    };
    static string Noun(Match m)
    {
        string n=Word(m,"act") switch{
            "attack"=>"공격","shot"=>"사격","swing"=>"휘두르기","strike"=>"일격","arrow"=>"화살","bullet"=>"총알",
            "spell"=>"주문","hit"or"successful hit"=>"공격","critical hit"=>"치명타","dash"=>"돌진","dodge"=>"회피","heal"=>"회복",_=>null
        };
        if(n==null)return null;
        return (Word(m,"act") is "hit"or"successful hit"?"다음에 적중하는 ":"다음 ")+Attacks(Word(m,"class"))+n;
    }
    static string OnUse(Match m,string name)
    {
        string cond=Word(m,"miss");
        if((Word(m,"act") is "hit" or "successful hit" or "critical hit")&&cond!="")return null;
        return cond switch{
            "if it hits"=>Subject(name)+" 적중하면 ","only if it hits"=>Subject(name)+" 적중해야만 ",
            "even if it misses"or"even on a miss"=>Subject(name)+" 빗나가도 ",
            "whether it hits or not"or"whether it connects or not"=>Topic(name)+" 적중 여부와 관계없이 ",
            _=>Word(m,"act") switch{
                "hit"or"successful hit"=>"다음 "+Attacks(Word(m,"class"))+"공격 적중 시 ",
                "critical hit"=>"다음 "+Attacks(Word(m,"class"))+"치명타 적중 시 ",
                _=>name+" 시 "
            }
        };
    }
    internal static string Resolve(string s)
    {
        var m=Rules.Keep.Match(s);
        string W(string n)=>Word(m,n);string R(string n)=>Raw(m,n);
        if(m.Success){
            string item=W("item")switch{"effect"=>"효과","charge"=>"충전량","buff"=>"버프",_=>"보너스"};
            string rule=W("rule")switch{"will"or"does"=>"소모됩니다.","can"=>"소모될 수 있습니다.",_=>"소모되지 않습니다."};
            return "공격이 빗나가면 "+Subject(item)+" "+rule;
        }
        m=Rules.CostOfHit.Match(s);
        if(m.Success){
            string item=W("item")switch{"shell"=>"껍질","shield"=>"보호막","barrier"=>"방벽",_=>"충전량"};
            string result=W("event")=="consumes"?"소모되고":"깨지고";
            return "다음에 피격되면 "+Subject(item)+" "+result+", 그 공격으로 받는 피해가 "+R("value")+
                (W("change")=="less"?" 감소합니다.":" 증가합니다.");
        }
        m=Rules.Multiple.Match(s);
        if(m.Success&&When(m)is string at && Noun(m)is string next){
            if(W("miss") is not ("" or "if it hits" or "only if it hits"))return null;
            string mult=W("factor") switch{
                "double"or"twice the"or"twice as much"=>"두 배","triple"or"three times the"=>"세 배",_=>"절반"
            };
            if(Has(m,"miss")){
                var phrase=OnUse(m,next);if(phrase==null)return null;
                return at+phrase+mult+"의 피해를 줍니다.";
            }
            return at+Topic(next)+" "+mult+"의 피해를 줍니다.";
        }
        m=Rules.Against.Match(s);
        if(m.Success&&When(m)is string when && Noun(m)is string action){
            string enemy=W("enemy")switch{"burning"=>"불이 붙은","frozen"=>"얼어붙은","wet"=>"젖은",
                "chilled"=>"오한 상태인","poisoned"=>"중독된","bleeding"=>"출혈 상태인",_=>"기절한"};
            string stat=W("stat")switch{"damage"=>"피해량","critical strike damage"=>"치명타 피해량",_=>"치명타 확률"};
            return when+enemy+" 적을 상대로 "+action+"의 "+stat+" "+R("n");
        }
        m=Rules.Critical.Match(s);
        if(m.Success&&When(m)is string moment&&Noun(m)is string move){
            if(W("setup")!=""){
                if(moment!="")return null;
                moment=Time(W("setup")=="fired after a reload"?"after reloading":W("setup"));if(moment==null)return null;
            }
            bool no=W("rule") is "cannot crit"or"cannot critically strike"or"never crits";
            if(Has(m,"miss")&&(W("miss")!="if it hits"||no||Has(m,"factor")))return null;
            if(!no&&Has(m,"factor"))return null;
            string first=moment+(Has(m,"miss")?Subject(move)+" 적중하면 ":Topic(move)+" ");
            if(!no)return first+"반드시 치명타가 됩니다.";
            return first+"치명타가 발생하지 않"+(!Has(m,"factor")?"습니다.":"지만 "+(Has(m,"final")?"최종 ":"")+"피해량이 "+R("factor")+"배가 됩니다.");
        }
        m=Rules.Discount.Match(s);
        if(m.Success&&When(m)is string d&&Noun(m)is string use&&R("value").EndsWith("%",System.StringComparison.Ordinal))
            return d+use+"의 "+ResourceName(W("res"))+" 소모량은 평소의 "+R("value")+"입니다.";
        m=Rules.Restore.Match(s);if(!m.Success)m=Rules.Free.Match(s);if(!m.Success)m=Rules.Spend.Match(s);
        if(!m.Success||Noun(m)is not string name||When(m)is not string time||OnUse(m,name)is not string trigger)return null;
        string resource=ResourceName(W("res"));
        if(resource==null)return null;
        if(!Has(m,"event")){
            if(!Has(m,"spend")||W("spend").Contains("not",CI))return time+trigger+ObjectForm(resource)+" 소모하지 않습니다.";
            return time+trigger+ObjectForm(resource)+" 소모합니다.";
        }
        string effect=W("event").TrimEnd('s') switch{
            "restore"or"recover"=>"회복합니다.","grant"=>"얻습니다.",_=>"소모합니다."
        };
        return time+trigger+ObjectForm(resource)+" "+R("value")+" "+effect;
    }
}
