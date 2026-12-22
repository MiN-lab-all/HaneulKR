using System;
using System.Text.RegularExpressions;

namespace WordBridge;

// A match must resolve an entire line, including its subject and restrictions.
// Keep case-preserving quantities separate from the lexical groups.
internal static class EffectSyntax
{
    internal const StringComparison CI=StringComparison.OrdinalIgnoreCase;
    internal const string AttackType=@"(?:heavy melee|regular melee|normal melee|true melee|ranged|melee|magic|summon|throwing|rogue|whip)";
    internal const string OptionalType=@"(?:(?<class>"+AttackType+@") )?";
    internal const string Count=@"(?:[0-9]{1,7}(?:\.[0-9]{1,4})?|\{(?:[0-9]{1,3}|[A-Z_][A-Z_0-9]{0,39})(?::[A-Z0-9.]{1,16})?\})";
    internal const string Number=@"(?<value>"+Count+@"%?)";
    internal const string Timer=@"(?: for (?<dur>"+Count+@") (?<unit>seconds?|ticks?|minutes?))?";
    internal const string TimeWord=@"(?:while (?:the |your )?(?:gate|door|chest|shield|barrier|portal|weapon|buff) is (?:open|closed|active|inactive|equipped|raised|lowered)|while (?:the |your )?shield faces (?:forward|backward)|after (?:a dodge|a parry|a perfect cast|a critical hit|a kill|landing|reloading|blocking (?:a spell|an attack)|dodging (?:a spell|an attack))|on (?:hit|kill|critical hit)|when you (?:take damage|hit an enemy)|when hit|while (?:airborne|invisible|rooted|wet|underwater|standing still|you stand still|sprinting|gliding|mounted|moving|falling|flying|on fire)|underwater|under a full moon|at night|during the day)";
    internal const string Start=@"(?:(?<when>"+TimeWord+@"), )?";
    internal const string Limit=@"(?: (?<end>"+TimeWord+@"))?";
    internal static Regex Whole(string grammar)=>new(@"\A(?:"+grammar+@")\.?\z",
        RegexOptions.ExplicitCapture|RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    internal static string Word(Match m,string name)=>m.Groups[name].Value.ToLowerInvariant();
    internal static string Raw(Match m,string name)=>m.Groups[name].Value;
    internal static bool Has(Match m,string name)=>m.Groups[name].Success;
    internal static string Attacks(string type)=>type switch{
        "heavy melee"=>"중량 근접 ","normal melee" or "regular melee"=>"일반 근접 ","true melee"=>"순수 근접 ",
        "melee"=>"근접 ","ranged"=>"원거리 ","summon"=>"소환 ","magic"=>"마법 ","rogue"=>"로그 ",
        "throwing"=>"투척 ","whip"=>"채찍 ",""=>"",_=>null
    };
    internal static bool Coda(string v)=>v.Length>0 && v[^1] is >= '가' and <= '힣' && (v[^1]-'가')%28!=0;
    internal static string Subject(string word)=>word+(Coda(word)?"이":"가");
    internal static string Topic(string word)=>word+(Coda(word)?"은":"는");
    internal static string ObjectForm(string word)=>word+(Coda(word)?"을":"를");
    internal static string By(string word)=>word+(Coda(word)&&(word[^1]-'가')%28!=8?"으로":"로");
    internal static string Duration(Match m)=>Has(m,"dur")?Raw(m,"dur")+
        (Word(m,"unit") switch{"tick"or"ticks"=>"틱 ","minute"or"minutes"=>"분 ",_=>"초 "})+"동안 ":"";
    static string State(string at)
    {
        if(!at.StartsWith("while ",StringComparison.Ordinal))return null;
        int middle=at.IndexOf(" is ",StringComparison.Ordinal);
        if(middle<0)return null;
        int start=at.StartsWith("while the ",StringComparison.Ordinal)?10:at.StartsWith("while your ",StringComparison.Ordinal)?11:6;
        string target=at[start..middle] switch{"gate"=>"관문","door"=>"문","chest"=>"상자","shield"=>"방패","barrier"=>"방벽",
            "portal"=>"차원문","weapon"=>"무기","buff"=>"버프",_=>null};
        string state=at[(middle+4)..] switch{
            "open"=>"열려 있는 동안 ","closed"=>"닫혀 있는 동안 ","active"=>"활성화된 동안 ","inactive"=>"비활성화된 동안 ",
            "equipped"=>"장착된 동안 ","raised"=>"올라가 있는 동안 ","lowered"=>"내려가 있는 동안 ",_=>null
        };
        return target==null||state==null?null:Subject(target)+" "+state;
    }
    internal static string Time(string at)=>at switch{
        ""=>"",
        "after a perfect cast"=>"완벽한 시전 후 ","after a dodge"=>"회피 후 ","after a parry"=>"공격을 쳐낸 후 ","after a critical hit"=>"치명타 적중 후 ",
        "after a kill"=>"적을 처치한 후 ","after landing"=>"착지 후 ","after reloading"=>"재장전 후 ",
        "after blocking a spell"=>"주문을 막은 후 ","after blocking an attack"=>"공격을 막은 후 ",
        "after dodging a spell"=>"주문을 회피한 후 ","after dodging an attack"=>"공격을 회피한 후 ",
        "on hit"=>"적중 시 ","on kill"=>"처치 시 ","on critical hit"=>"치명타 적중 시 ",
        "when you take damage"=>"피해를 받으면 ","when hit"=>"피격 시 ","when you hit an enemy"=>"적을 맞히면 ",
        "while airborne"=>"공중에 있는 동안 ","while invisible"=>"투명한 동안 ","while rooted"=>"이동 불가 상태에서 ",
        "while wet"=>"젖어 있는 동안 ","while underwater" or "underwater"=>"물속에서 ",
        "while standing still"or"while you stand still"=>"가만히 서 있는 동안 ","while sprinting"=>"질주하는 동안 ",
        "while gliding"=>"활공하는 동안 ","while mounted"=>"탈것을 탄 동안 ","while moving"=>"이동 중 ",
        "while falling"=>"떨어지는 동안 ","while flying"=>"비행 중 ","while on fire"=>"불이 붙은 동안 ",
        "under a full moon"=>"보름달이 뜨면 ","at night"=>"밤에는 ","during the day"=>"낮에는 ",
        "while the shield faces forward"or"while your shield faces forward"or"while shield faces forward"=>"방패가 앞을 향하는 동안 ",
        "while the shield faces backward"or"while your shield faces backward"or"while shield faces backward"=>"방패가 뒤를 향하는 동안 ",_=>State(at)
    };
    internal static string When(Match m)
    {
        if(Has(m,"when")&&Has(m,"end"))return null;
        return Time(Word(m,Has(m,"end")?"end":"when"));
    }
    internal static bool Candidate(string s)=>s.Contains("bonus",CI)||s.Contains("next ",CI)||s.Contains("consume ",CI)||s.Contains("damage",CI)||
        s.Contains("heavy melee",CI)||s.Contains("explosion",CI)||s.Contains("enemies that",CI)||
        s.Contains("extra ",CI)||s.Contains("additional ",CI)||s.Contains("convert",CI)||s.Contains("time added",CI)||s.Contains(" inflict ",CI)||s.Contains("ignore",CI)||s.Contains("total ",CI)||
        StateEffect.Candidate(s)||s.Contains("weapon",CI)||s.Contains("cooldown",CI)||s.Contains("critical hits",CI);
    internal static string Render(string s)
    {
        if(s.Length>260 || s.Contains('\n')||s.Contains('\r'))return null;
        if(s.Contains("damage",CI)||s.Contains("explosion",CI)||s.Contains("enemies that",CI)||s.Contains(" inflict ",CI)){
            string v=EffectSource.Resolve(s);
            if(v!=null)return v;
        }
        if(s.Contains("next ",CI)||s.Contains("consume ",CI)){
            string v=OneUse.Resolve(s);
            if(v!=null)return v;
        }
        if(s.Contains("bonus",CI)||s.Contains("extra ",CI)||s.Contains("additional ",CI)||s.Contains("convert",CI)||s.Contains("time added",CI)||s.Contains("total ",CI)){
            string v=StatSource.Resolve(s);
            if(v!=null)return v;
        }
        if(StateEffect.Candidate(s)&&StateEffect.Resolve(s) is string result)return result;
        return WeaponClass.Resolve(s);
    }
}
