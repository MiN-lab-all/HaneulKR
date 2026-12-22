using System.Text.RegularExpressions;
using static WordBridge.EffectSyntax;

namespace WordBridge;

// Preserve categories (not the physical weight or strength of an attack) and
// distinguish the weapon being held from the scope of the resulting effect.
internal static class WeaponClass
{
    const string Kind=@"(?<weapon>"+AttackType+@")";
    const string Group=@"(?<group>"+AttackType+@")";
    const string Action=@"(?<event>attacks?|hits?|critical hits?|strikes?|projectiles?|weapons?)";
    const string Stat=@"(?<stat>damage|speed|attack speed|movement speed|defen[cs]e|critical strike chance|critical strike damage|knockback)";
    static class Rules
    {
        internal static readonly Regex Pierce=Whole(Start+OptionalType+Action+@" (?:ignore|ignores|pierce|pierces) "+Number+@" (?:points? of )?(?:(?:enemy|target|the target's) )?(?:defen[cs]e|armo[u]?r)"+Limit);
        internal static readonly Regex Hold=Whole(@"(?:gain|grants?) (?<n>\+?"+Count+@"%?) "+@"(?:(?<school>"+AttackType+@") )?"+Stat+@" while (?<verb>holding|charging|using|wielding|swinging) (?:a |an )?"+Kind+" weapon");
        internal static readonly Regex Pair=Whole(Start+@"(?<type>regular|normal) and heavy melee weapons (?:both )?(?<verb>swing|attack) (?<dir>faster|slower)"+Limit);
        internal static readonly Regex Power=Whole(@"while (?<verb>charging|holding|wielding|using|swinging) (?:a |an )?"+Kind+@" weapon, (?:you )?deal (?:(?<n>"+Count+@"%?) )?(?<dir>more|less) damage with (?:(?<all>all) |"+Group+@" )attacks");
        internal static readonly Regex Weight=Whole(Kind+@" weapons (?:swing|attack) (?<dir>faster|slower) while (?:a |an )?"+Group+@" weapon is (?:on|in) your (?<slot>hotbar|inventory)");
        internal static readonly Regex Diminish=Whole(Kind+" "+Stat+@" (?<first>rises|falls|increases|decreases) as (?:your )?(?<other>mana|life|health|stamina|energy|rage) (?<second>rises|falls|increases|decreases)");
        internal static readonly Regex NoChange=Whole(Kind+" "+Stat+@" (?:is unchanged|is not affected|does not change|remains unchanged)");
        internal static readonly Regex Cooldown=Whole(Kind+" "+Action+@" (?<dir>reduce|reduces|shorten|shortens|extend|extends|increase|increases) (?:your |the )?(?<skill>dash|dodge|teleport|potion|healing potion|skill|ability|spell) cooldown by "+Number+@"(?: (?<unit>ticks?|seconds?|minutes?))?");
        internal static readonly Regex LimitHit=Whole(@"only "+Kind+@" weapons can (?<ability>deflect|reflect|block|destroy|absorb) (?<object>\[c/[a-f0-9]{6}:[^\[\]\r\n]{1,72}\]|projectiles|incoming projectiles|enemy projectiles|arrows|bullets|spells|attacks|magic attacks)");
        internal static readonly Regex Scale=Whole(@"(?:your )?"+Kind+@" "+Action+@" (?:grant|grants|give|gives) (?<n>\+?"+Count+@"%?) "+Group+" "+Stat+@" (?:per|for each) (?<trait>marked|nearby|burning|poisoned|frozen|stunned) (?:foe|enemy|target)");
        internal static readonly Regex Element=Whole(@"this (?<noun>blade|sword|whip|staff|weapon|spear|bow|axe) deals "+Kind+@" damage even when (?<verb>swung|used|wielded) like (?:a |an )?"+Group+@" weapon");
    }
    static string Ability(string s)=>s switch{
        "damage"=>"피해량","attack speed"or"speed"=>"공격 속도","movement speed"=>"이동 속도","defense"or"defence"=>"방어력",
        "critical strike chance"=>"치명타 확률","critical strike damage"=>"치명타 피해량","knockback"=>"넉백",_=>null
    };
    static string ActionName(string s)=>s.TrimEnd('s') switch{
        "attack"=>"공격","hit"=>"공격 적중","critical hit"=>"치명타 적중","strike"=>"일격",
        "projectile"=>"투사체","weapon"=>"무기",_=>null
    };
    static string Holding(Match m)=>Attacks(Word(m,"weapon"))+"무기를 "+(Word(m,"verb")switch{
        "charging"=>"충전하는 동안 ","wielding"or"holding"=>"들고 있는 동안 ","using"=>"사용하는 동안 ",_=>"휘두르는 동안 "
    });
    static string Trigger(string type,string action)
    {
        string pre=Attacks(type);
        return action.TrimEnd('s')switch{
            "hit"=>pre+"공격이 적중하면 ","critical hit"=>pre+"공격이 치명타로 적중하면 ",
            "weapon"=>By(pre+"무기")+" 공격하면 ","projectile"=>pre+"투사체는 ",_=>pre+"공격은 "
        };
    }
    static string Speed(string word)=>word=="faster"?"빨라집니다.":"느려집니다.";
    // Mask complete class terms only when the row still has a predicate
    // for the neural decoder. Do not rewrite a term inside an identifier.
    static class ClassTerms
    {
        internal static readonly Regex Phrases=new(@"\b(?<weapon>heavy melee|regular melee|normal melee|true melee) (?<noun>weapons?|attacks?|damage|hits?|critical hits?|finishers?|projectiles?|strikes?)\b",RegexOptions.CultureInvariant|RegexOptions.ExplicitCapture|RegexOptions.IgnoreCase);
    }
    internal static string Protect(string s, System.Func<string,string> mark)
    {
        if(!s.Contains(" melee ",CI))return s;
        return ClassTerms.Phrases.Replace(s,m=>{
            string noun=Word(m,"noun").TrimEnd('s');
            string ko=noun switch{"hit"=>"공격 적중","critical hit"=>"치명타 적중","damage"=>"피해량",
                "finisher"=>"마무리 공격",_=>ActionName(noun)};
            return ko==null?m.Value:mark(Attacks(Word(m,"weapon"))+ko);
        });
    }
    internal static string Resolve(string s)
    {
        if(!(s.Contains("melee",CI)||s.Contains("weapon",CI)||s.Contains("ignore",CI)||s.Contains("cooldown",CI)||
             s.Contains("damage",CI)||s.Contains("critical hit",CI)))return null;
        var m=Rules.Pierce.Match(s);
        string W(string n)=>Word(m,n);string R(string n)=>Raw(m,n);
        string First()=>Attacks(W("weapon"));string Other()=>Attacks(W("group"));
        if(m.Success&&When(m)is string when){
            string name=ActionName(W("event"));
            if(name==null||name=="공격 적중")return null;
            if(name=="치명타 적중")name="치명타";
            return when+Topic(Attacks(W("class"))+name)+" 방어력을 "+R("value")+" 무시합니다.";
        }
        m=Rules.Hold.Match(s);
        if(m.Success){
            string label=Attacks(W("school"))+Ability(W("stat"));
            if(R("n").StartsWith("+",System.StringComparison.Ordinal))return Holding(m)+label+" "+R("n");
            return Holding(m)+Subject(label)+" "+R("n")+" 증가합니다.";
        }
        m=Rules.Pair.Match(s);
        if(m.Success&&When(m)is string time)return time+"일반 근접 무기와 중량 근접 무기의 공격 속도가 모두 "+Speed(W("dir"));
        m=Rules.Power.Match(s);
        if(m.Success)return Holding(m)+(Has(m,"all")?"모든 ":Other())+"공격의 피해량이 "+
            (Has(m,"n")?R("n")+" ":"")+(W("dir")=="more"?"증가합니다.":"감소합니다.");
        m=Rules.Weight.Match(s);
        if(m.Success)return (W("slot")=="hotbar"?"단축바":"인벤토리")+"에 "+Other()+"무기가 있으면 "+First()+"무기의 공격 속도가 "+Speed(W("dir"));
        m=Rules.Diminish.Match(s);
        if(m.Success){
            string stat=W("other")switch{"mana"=>"마나","rage"=>"분노","stamina"=>"스태미나","energy"=>"에너지",_=>"생명력"};
            bool Up(string dir)=>dir is "rises"or"increases";
            return Subject(stat)+(Up(W("second"))?" 높을수록 ":" 낮을수록 ")+Subject(First()+Ability(W("stat")))+
                (Up(W("first"))?" 증가합니다.":" 감소합니다.");
        }
        m=Rules.NoChange.Match(s);
        if(m.Success)return Topic(First()+Ability(W("stat")))+" 변하지 않습니다.";
        m=Rules.Cooldown.Match(s);
        if(m.Success){
            bool percent=R("value").EndsWith("%",System.StringComparison.Ordinal);
            if(Has(m,"unit")==percent)return null;
            string skill=W("skill")switch{"dash"=>"돌진","dodge"=>"회피","teleport"=>"순간이동","potion"=>"포션",
                "healing potion"=>"회복 포션","skill"=>"스킬","spell"=>"주문",_=>"능력"};
            string unit=percent?"":W("unit")switch{"tick"or"ticks"=>"틱","minute"or"minutes"=>"분",_=>"초"};
            return Trigger(W("weapon"),W("event"))+skill+" 재사용 대기시간이 "+R("value")+unit+
                (W("dir").TrimEnd('s') is "reduce"or"shorten"?" 감소합니다.":" 증가합니다.");
        }
        m=Rules.LimitHit.Match(s);
        if(m.Success){
            string item=W("object")switch{
                "projectiles"=>"투사체","incoming projectiles"=>"날아오는 투사체","enemy projectiles"=>"적의 투사체",
                "arrows"=>"화살","bullets"=>"총알","spells"=>"주문","attacks"=>"공격","magic attacks"=>"마법 공격",_=>null
            };
            if(item==null)return null; // Preserve actual coloured proper names for contextual translation.
            return First()+"무기로만 "+ObjectForm(item)+" "+(W("ability")switch{
                "deflect"=>"튕겨 낼","reflect"=>"반사할","block"=>"막을","destroy"=>"파괴할",_=>"흡수할"
            })+" 수 있습니다.";
        }
        m=Rules.Scale.Match(s);
        if(m.Success){
            string who=W("trait") switch{"marked"=>"표식이 있는","nearby"=>"주변","burning"=>"불이 붙은","poisoned"=>"중독된",
                "frozen"=>"얼어붙은",_=>"기절한"};
            string stat=Other()+Ability(W("stat"));
            return Trigger(W("weapon"),W("event"))+who+" 적 하나당 "+
                (R("n").StartsWith("+",System.StringComparison.Ordinal)?stat+" "+R("n"):Subject(stat)+" "+R("n")+" 증가합니다.");
        }
        m=Rules.Element.Match(s);
        if(!m.Success)return null;
        string noun=W("noun")switch{"blade"=>"칼날","sword"=>"검","whip"=>"채찍","staff"=>"지팡이","spear"=>"창",
            "bow"=>"활","axe"=>"도끼",_=>"무기"};
        return "이 "+Topic(noun)+" "+Other()+"무기처럼 "+(W("verb")=="swung"?"휘둘러도 ":"사용해도 ")+First()+"피해를 줍니다.";
    }
}
