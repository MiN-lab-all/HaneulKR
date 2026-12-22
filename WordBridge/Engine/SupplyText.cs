using System;
using System.Text.RegularExpressions;

namespace WordBridge;

// UI and configuration clauses need their own vocabulary. Do not interpret the
// word "character" as a search distance in a player name or an NPC's line.
internal static class SupplyText
{
    const RegexOptions O=RegexOptions.IgnoreCase|RegexOptions.CultureInvariant|RegexOptions.ExplicitCapture;
    const string Amount=RuleLine.Amount;
    static class Yield
    {
        internal static readonly Regex Double=new(@"\A(?:each (?:yield|harvest)|(?:mining|harvesting)) has (?:a |an )?"+Amount+
            @"% chance to double(?: (?:its |the |your )?yield)?\.?\z",O);
        internal static readonly Regex Mine=new(@"\Ainstall (?:in|into) a mining machine to give each yield (?:a |an )?"+Amount+
            @"% chance to double\.?\z",O);
    }
    const string Count=@"(?<n>[0-9]{1,8}|\{(?:[0-9]{1,2}|[a-z_][a-z_0-9]{0,39})\})";
    static readonly Regex Distance=new(@"\A(?:allows? (?:a )?deviation of "+Count+@" characters?|allows? (?:up to )?"+
        Count+@" characters? of deviation) (?:when searching|in search(?:es|ing)?)\.?\z",O);
    static readonly Regex Ammo=new(@"\A(?:(?<mode>in hardmode|before hardmode|in pre-hardmode),? )?"+
        @"(?<kind>ammunition|ammo|arrows|bullets|rockets|potions|bait|throwing knives) (?:is|are) not consumed (?:if|when) you have a (?:single )?stack of "+
        @"(?<limit>at least|more than|at most|less than|exactly) "+Count+@"(?:,? (?<end>in hardmode|before hardmode|in pre-hardmode))?\.?\z",O);
    internal static string Line(int role,string body)
    {
        if(role is not (KoreanRole.Menu or KoreanRole.Effect) || body is not { Length:>=14 and <=184 })return null;
        const StringComparison ci=StringComparison.OrdinalIgnoreCase;
        if(role==KoreanRole.Menu && body.Contains("deviation",ci) && body.Contains("search",ci)){
            var t=Distance.Match(body);
            if(t.Success)return "검색할 때 "+t.Groups["n"].Value+"글자까지 틀려도 찾을 수 있습니다.";
        }
        if(role==KoreanRole.Effect && body.Contains("yield",ci)&&body.Contains("chance",ci)){
            string result=null;
            var hit=Yield.Mine.Match(body);
            if(hit.Success)result="채굴기에 장착하면 채굴할 때마다 "+hit.Groups["n"].Value+"% 확률로 채굴량이 두 배가 됩니다.";
            else {
                hit=Yield.Double.Match(body);
                if(hit.Success){
                    string action=body.Contains("mining",ci)?"채굴할 때마다 ":body.Contains("harvest",ci)?"수확할 때마다 ":"생산할 때마다 ";
                    string output=body.Contains("mining",ci)?"채굴량":body.Contains("harvest",ci)?"수확량":"생산량";
                    result=action+hit.Groups["n"].Value+"% 확률로 "+output+"이 두 배가 됩니다.";
                }
            }
            return result;
        }
        if(!body.Contains("not consumed",ci)||!body.Contains("stack",ci))return null;
        var m=Ammo.Match(body);
        if(!m.Success||m.Groups["mode"].Success&&m.Groups["end"].Success)return null;
        string mode=(m.Groups["mode"].Value+m.Groups["end"].Value).ToLowerInvariant()switch{
            "in hardmode"=>"하드모드에서 ","before hardmode" or "in pre-hardmode"=>"하드모드 진입 전에는 ",_=>""};
        string kind=m.Groups["kind"].Value.ToLowerInvariant() switch {
            "arrows"=>"화살","bullets"=>"총알","rockets"=>"로켓","potions"=>"포션","bait"=>"미끼",
            "throwing knives"=>"투척용 단검",_=>"탄약"};
        string n=m.Groups["n"].Value+"개";
        string condition=m.Groups["limit"].Value.ToLowerInvariant() switch {
            "at least"=>n+" 이상이면","more than"=>n+"를 초과하면","at most"=>n+" 이하면",
            "less than"=>n+" 미만이면",_=>"정확히 "+n+"이면"};
        string particle=kind=="미끼"?"를":"을";
        return mode+kind+" 한 묶음의 수량이 "+condition+" 해당 "+kind+particle+" 소모하지 않습니다.";
    }
}
