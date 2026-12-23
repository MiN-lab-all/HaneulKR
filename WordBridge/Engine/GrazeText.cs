using System;
using System.Text.RegularExpressions;

namespace WordBridge;

// In projectile descriptions, grazing is a near miss. Reject subjects like
// "our darts graze the enemy" and ordinary dialogue about grazing animals.
internal static class GrazeText
{
    const RegexOptions O=RegexOptions.IgnoreCase|RegexOptions.CultureInvariant|RegexOptions.ExplicitCapture;
    const string Bullet=@"(?<hostile>hostile |enemy )?projectiles?";
    const string Trigger=@"(?:(?:when|whenever|if) (?:you graze|the (?:user|player) grazes) (?:a |an )?|(?:upon |on )?grazing (?:a |an )?)"+Bullet;
    static readonly Regex Skill=new(@"\A(?:grants (?:you )?the ability to|allows you to|you (?:can|may)) graze (?:hostile|enemy) projectiles\.?\z",O);
    static readonly Regex Heal=new(@"\A"+Trigger+@",? (?:you )?(?<verb>restore|recover|regenerate|gain)s? "+
        RuleLine.Amount+@"(?<pc>%(?: of)? (?:your )?(?:max|maximum))? (?<stat>HP|life|health|MP|mana)\.?\z",O);
    static readonly Regex Meter=new(@"\A"+Trigger+@",? (?:your |the )?(?<meter>spirit|rage|energy|mana|stamina) (?:gauge|meter|bar) "+
        @"(?:will increase|increases|fills) based on (?:its|the projectile's|the projectile’s) damage\.?\z",O);
    static readonly Regex Range=new(@"\A"+RuleLine.Amount+@"% (?<direction>increased|decreased|reduced) graz(?:ing|e) (?<space>radius|range)\.?\z",O);
    // Combat-only clauses from grazing equipment. Match the complete clause:
    // never treat damage taken as a damage bonus, or a graze as an actual hit.
    static readonly Regex Limit=new(@"\A"+RuleLine.Amount+@"% (?<direction>increased|decreased|reduced) graz(?:e|ing) bonus damage cap\.?\z",O);
    static readonly Regex Gain=new(@"\A(?:(?<verb>increases|decreases|reduces)|(?<neg>does not|doesn['’]t) (?<verb>increase|decrease|reduce)) "+
        @"(?:the )?(?:(?<gain>(?:bonus )?damage gained)|(?<taken>damage taken)) (?:per graze|with each graze)"+
        @"(?: (?<condition>(?:when|while) (?:you are )?(?:not )?(?:poisoned|bleeding|burning|attacking|moving|stationary)))?\.?\z",O);
    static readonly Regex Glance=new(@"\A(?<subject>your|enemy|hostile) projectile(?:s graze| grazes) (?<target>the enemy|enemies|you)\.?\z",O);
    static readonly Regex Pasture=new(@"\A(?:the |a )?(?<animal>goats?|cows?|horses?|sheep|deer|cattle) graz(?:e|es) in (?:the |a )?(?<where>meadow|field|pasture)\.?\z",O);
    static readonly Regex Cooldown=new(@"\Agraze bomb has (?:an? )?"+RuleLine.Amount+@"[ -]seconds? cooldown\.?\z",O);
    static readonly Regex Wave=new(@"\Agraze bomb unleashes a wave of spheres and destroys (?<scope>most |all )?hostile projectiles\.?\z",O);
    static string Equipment(string text){
        if(text.Length<11||text.Length>220)return null;
        var m=Limit.Match(text);
        if(m.Success)return "스치기로 얻는 추가 피해의 상한이 "+m.Groups["n"].Value+"% "+
            (m.Groups["direction"].Value.Equals("increased",StringComparison.OrdinalIgnoreCase)?"증가합니다.":"감소합니다.");
        m=Gain.Match(text);
        if(m.Success){
            bool up=m.Groups["verb"].Value.StartsWith("increase",StringComparison.OrdinalIgnoreCase);
            string subject=m.Groups["gain"].Success?"얻는 추가 피해가 ":"받는 피해가 ";
            string state=m.Groups["condition"].Value.ToLowerInvariant();
            string modifier="";
            if(state.Length!=0){
                bool neg=state.Contains(" not ",StringComparison.Ordinal);
                modifier=state[(state.LastIndexOf(' ')+1)..] switch{
                    "poisoned"=>neg?"중독되지 않은 동안에는 ":"중독된 동안에는 ",
                    "bleeding"=>neg?"출혈 상태가 아닐 때는 ":"출혈 상태일 때는 ",
                    "burning"=>neg?"불이 붙지 않은 동안에는 ":"불이 붙은 동안에는 ",
                    "attacking"=>neg?"공격하지 않는 동안에는 ":"공격 중에는 ",
                    "moving"=>neg?"움직이지 않을 때는 ":"이동 중에는 ",
                    _=>neg?"이동 중에는 ":"가만히 있을 때는 "};
            }
            return modifier+"한 번 스칠 때마다 "+subject+(up?"증가":"감소")+(m.Groups["neg"].Success?"하지 않습니다.":"합니다.");
        }
        m=Glance.Match(text);
        if(m.Success){
            bool yours=m.Groups["subject"].Value.Equals("your",StringComparison.OrdinalIgnoreCase);
            bool you=m.Groups["target"].Value.Equals("you",StringComparison.OrdinalIgnoreCase);
            return (yours?"플레이어의 ":"적의 ")+"투사체가 "+(you?"플레이어를 ":"적을 ")+"스쳐 지나갑니다.";
        }
        m=Pasture.Match(text);
        if(m.Success){
            string animal=m.Groups["animal"].Value.ToLowerInvariant() switch{
                "goat" or "goats"=>"염소가","cow" or "cows" or "cattle"=>"소가","horse" or "horses"=>"말이","deer"=>"사슴이",_=>"양이"};
            string location=m.Groups["where"].Value.ToLowerInvariant() switch{"field"=>"들판","pasture"=>"목초지",_=>"초원"};
            return animal+" "+location+"에서 풀을 뜯습니다.";
        }
        m=Cooldown.Match(text);
        if(m.Success)return "스치기 폭탄의 재사용 대기시간은 "+m.Groups["n"].Value+"초입니다.";
        m=Wave.Match(text);
        if(!m.Success)return null;
        string scope=m.Groups["scope"].Value.ToLowerInvariant() switch{"most "=>"대부분 ","all "=>"모두 ",_=>""};
        return "스치기 폭탄이 구체를 파도처럼 내보내고 적의 투사체를 "+scope+"파괴합니다.";
    }

    // Refresh older composite translations that would otherwise bypass these lines.
    internal static bool UsesNewEquipmentText(string source)
    {
        if(!source.Contains("graz",StringComparison.OrdinalIgnoreCase))return false;
        foreach(var line in source.Split('\n')){
            string text=line.Trim();
            if(Equipment(text)!=null||text.Contains("graze bomb",StringComparison.OrdinalIgnoreCase)||
               text.Contains("per graze",StringComparison.OrdinalIgnoreCase)||text.Contains("each graze",StringComparison.OrdinalIgnoreCase)||
               text.Contains("graze bonus damage",StringComparison.OrdinalIgnoreCase)||text.Contains("projectile",StringComparison.OrdinalIgnoreCase))return true;
        }
        return false;
    }
    internal static string Render(string text)
    {
        if(Equipment(text) is string equipment)return equipment;
        if(Skill.IsMatch(text))return "적의 투사체를 아슬아슬하게 피하면 스치기 판정을 받습니다.";
        var m=Range.Match(text);
        if(m.Success)return "스치기 판정 "+(m.Groups["space"].Value.Equals("radius",StringComparison.OrdinalIgnoreCase)?"반경 ":"범위 ")+m.Groups["n"].Value+"% "+
            (m.Groups["direction"].Value.Equals("increased",StringComparison.OrdinalIgnoreCase)?"증가":"감소");
        m=Heal.Match(text);
        if(m.Success){
            string reason=m.Groups["hostile"].Success?"적의 투사체가 스치면 ":"투사체가 스치면 ";
            string stat=m.Groups["stat"].Value.ToLowerInvariant() is "hp" or "health" or "life"?"생명력":"마나";
            string n=m.Groups["n"].Value;
            string amount=m.Groups["pc"].Success?"최대 "+stat+"의 "+n+"%":stat+" "+n;
            bool gain=m.Groups["verb"].Value.Equals("gain",StringComparison.OrdinalIgnoreCase);
            return reason+amount+(gain?"만큼 얻습니다.":"만큼 회복합니다.");
        }
        m=Meter.Match(text);
        if(!m.Success)return null;
        string trigger=m.Groups["hostile"].Success?"적의 투사체가 스치면 ":"투사체가 스치면 ";
        string meter=m.Groups["meter"].Value.ToLowerInvariant() switch{
            "spirit"=>"영혼","rage"=>"분노","energy"=>"에너지","mana"=>"마나",_=>"기력"};
        return trigger+"해당 투사체의 피해량에 따라 "+meter+" 게이지가 차오릅니다.";
    }
}
