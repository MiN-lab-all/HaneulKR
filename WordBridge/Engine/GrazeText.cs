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
    internal static string Render(string text)
    {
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
