using System;
using System.Text.RegularExpressions;

namespace WordBridge;

// Keep the bearer of a status separate from who caused the contact.
internal static class ContactEffect
{
    const StringComparison CI=StringComparison.OrdinalIgnoreCase;
    const RegexOptions O=RegexOptions.CultureInvariant|RegexOptions.IgnoreCase|RegexOptions.ExplicitCapture;
    const string Status=@"(?:are|is|become|becomes|will be) (?<effect>poisoned|burned|burnt|set on fire|frozen|slowed|stunned|confused|silenced|blinded|weakened|immobilized|rooted|knocked back|electrocuted|inflicted with \[(?:cebuff|cbuff):[A-Za-z0-9_./-]{1,80}\])";
    const string Duration=@"(?: for (?<period>a short time|a long (?:time|duration)|"+RuleLine.Amount+@" seconds?))?";
    static readonly Regex Ground=new(@"\A(?<who>enemies|foes|players|you) "+Status+Duration+
        @" (?:when|if) (?<actor>they|you) (?:step on|walk over) (?<from>the|your|these) (?<ground>flames|fire|ice|spikes|traps|mines|lava|thorns)\.?\z",O);
    static readonly Regex Victim=new(@"\A(?<target>enemies you hit|enemies hit by your (?:attacks|projectiles|minions|arrows)|"+
        @"enemies (?:that|who) (?:hit you|damage you|take damage from you|deal damage to you)|attackers|the attacker|"+
        @"when (?:you hit an enemy|an enemy hits you),? (?:it|you|the enemy)) "+Status+Duration+@"\.?\z",O);
    internal static bool Candidate(string s)=>s.StartsWith("enemies ",CI) || s.StartsWith("foes ",CI) ||
        s.StartsWith("players ",CI) || s.StartsWith("when you hit ",CI) || s.StartsWith("when an enemy hits ",CI) ||
        s.StartsWith("attackers ",CI) || s.StartsWith("the attacker ",CI) || s.StartsWith("you are ",CI) || s.StartsWith("you will be ",CI);
    static string Subject(string s)=>s.ToLowerInvariant().Replace("who ","that ",StringComparison.Ordinal).Replace(",","",StringComparison.Ordinal) switch{
        "enemies you hit"=>"플레이어가 맞힌 적은 ",
        "enemies that hit you"=>"플레이어를 맞힌 적은 ",
        "enemies that damage you" or "enemies that deal damage to you"=>"플레이어에게 피해를 준 적은 ",
        "enemies that take damage from you"=>"플레이어로부터 피해를 입은 적은 ",
        "attackers" or "the attacker"=>"공격자는 ",
        "enemies hit by your attacks"=>"플레이어의 공격에 맞은 적은 ",
        "enemies hit by your projectiles"=>"플레이어의 투사체에 맞은 적은 ",
        "enemies hit by your minions"=>"플레이어의 소환수에게 공격을 받은 적은 ",
        "enemies hit by your arrows"=>"플레이어의 화살에 맞은 적은 ",
        "when you hit an enemy it" or "when you hit an enemy the enemy"=>"적을 맞히면 해당 적이 ",
        "when you hit an enemy you"=>"적을 맞히면 플레이어가 ",
        "when an enemy hits you it" or "when an enemy hits you the enemy"=>"적에게 피격되면 해당 적이 ",
        "when an enemy hits you you"=>"적에게 피격되면 플레이어가 ", _=>null};
    static string Outcome(GroupCollection g)
    {
        string time=g["period"].Value.ToLowerInvariant() switch{
            ""=>"","a short time"=>"잠시 ","a long time" or "a long duration"=>"오랫동안 ",_=>g["n"].Value+"초 동안 "};
        string raw=g["effect"].Value;
        string verb=raw.ToLowerInvariant() switch{
            "poisoned"=>"중독됩니다.","burned" or "burnt" or "set on fire"=>"불에 탑니다.",
            "frozen"=>"얼어붙습니다.","slowed"=>"느려집니다.","stunned"=>"기절합니다.",
            "confused"=>"혼란에 빠집니다.","silenced"=>"침묵 상태가 됩니다.","blinded"=>"실명합니다.",
            "weakened"=>"약해집니다.","rooted" or "immobilized"=>"이동할 수 없습니다.",
            "knocked back"=>"뒤로 밀려납니다.","electrocuted"=>"감전됩니다.",_=>null};
        // The source lists the icon before its duration. Keep this token order.
        int icon=raw.IndexOf('[');
        if(icon>=0 && raw.StartsWith("inflicted with ",CI))return raw[icon..]+" 효과를 "+time+"받습니다.";
        return verb==null?null:time+verb;
    }
    internal static string Render(string s)
    {
        if(s.Length>217)return null;
        if(s.TrimEnd('.').Equals("Enemies are less likely to target you",CI))return "적의 주의를 덜 끕니다.";
        if(s.TrimEnd('.').Equals("Enemies are more likely to target you",CI))return "적의 주의를 더 쉽게 끕니다.";
        Match m=Victim.Match(s);
        if(m.Success){
            string target=Subject(m.Groups["target"].Value);
            return target!=null && Outcome(m.Groups) is string value?target+value:null;
        }
        m=Ground.Match(s);
        if(!m.Success)return null;
        var g=m.Groups;
        string side=g["who"].Value.ToLowerInvariant();
        if((side=="you")!=g["actor"].Value.Equals("you",CI))return null;
        string actor=side is "players" or "you"?"플레이어는 ":"적은 ";
        string owner=g["from"].Value.Equals("your",CI)?"플레이어의 ":"이 ";
        string what=g["ground"].Value.ToLowerInvariant() switch{
            "flames"=>"불꽃을","fire"=>"불을","ice"=>"얼음을","spikes"=>"가시를","traps"=>"함정을",
            "mines"=>"지뢰를","lava"=>"용암을",_=>"가시덤불을"};
        string outcome=Outcome(g);
        if(outcome==null)return null;
        if(side=="you")return (g["from"].Value.Equals("your",CI)?"자신의 ":owner)+what+" 밟으면 "+outcome;
        return owner+what+" 밟은 "+actor+outcome;
    }
}
