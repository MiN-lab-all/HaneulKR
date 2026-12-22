using System;
using System.Text.RegularExpressions;

namespace WordBridge;

// Resolve a complete resource transaction, including who triggered it, the
// direction of the transfer, and its price or interval. An incomplete match
// is never inserted into the middle of a longer sentence.
internal static class ResourceFlow
{
    const StringComparison CI=StringComparison.OrdinalIgnoreCase;
    const RegexOptions Options=RegexOptions.CultureInvariant|RegexOptions.IgnoreCase|RegexOptions.ExplicitCapture;
    const string Pool=@"(?<pool>health|life|HP|mana|MP|energy|stamina|rage|adrenaline|charge)";
    const string N=RuleLine.Amount;
    const string Event=@"(?:on hit|on kill|when hit|when hurt|on taking damage|after taking damage|upon taking damage|"+
        @"when (?:you (?:are hit|take damage|kill an enemy|hit an enemy|deal damage|deal damage to enemies|take a hit|respawn)|"+
        @"(?:an enemy takes|enemies take) damage from (?:the |your |these )?(?:flames|fire|explosion|projectiles|arrows|bullets|minions))|"+
        @"on (?:a )?critical hit|after killing an enemy|upon dealing damage|upon respawn|when dealing damage(?: to enemies)?|"+
        @"while (?:active|charging|channeling|firing|moving|standing still|dashing|in combat|the weapon is charging|fully charged)|at full charge)";
    const string Start=@"\A(?:(?<start>"+Event+@"),? )?";
    const string End=@"(?: (?<end>"+Event+@"))?\.?\z";
    const string Chance=@"(?:(?:has |there is )?(?:an? )?(?:(?<rate>"+N+@"%) )?chance to )?";
    const string Amount=@"(?<units>"+N+@")(?:(?<percent>%)(?: of)? (?:(?:your )?(?<kind>max(?:imum)?|missing|current) |your )?| )";
    const string Interval=@"(?: (?<interval>every second|per second|a second|per hit|per shot|each shot|per attack|per use|each use|per tick|every "+N+@" seconds?))?";
    static readonly Regex Transfer=new(Start+Chance+@"(?:you |(?<weapon>this weapon |this attack |the weapon ))?"+
        @"(?<verb>consume[s]?|cost[s]?|use[s]?|spend[s]?|restore[s]?|recover[s]?|regain[s]?|refund[s]?|gain[s]?|lose[s]?) "+
        Amount+Pool+Interval+End,Options);
    static readonly Regex Free=new(Start+@"(?:this (?:weapon|attack|ability) |the weapon |you )?"+
        @"(?:does not|doesn't|do not|don't|will not|won't|never) (?:consumes?|costs?|uses?|spends?) (?:any )?"+Pool+End,Options);
    static readonly Regex ConditionalRestore=new(Start+@"(?:(?:has |there is )?(?:an? )?(?:(?<rate>"+N+@"%) )?chance to )"+
        @"(?:restore|recover|regain) "+Pool+End,Options);
    static readonly Regex Cost=new(Start+@"(?:(?<pool>mana|energy|stamina|health|life) costs? (?:is |are )?(?<verb>increased|decreased|reduced)|"+
        @"(?<verb>reduces?|decreases?|increases?) (?:the |your )?(?<pool>mana|energy|stamina|health|life) costs?) (?<op>by|to) "+N+@"(?<pc>%)?"+End,Options);
    static readonly Regex CostStat=new(Start+N+@"% (?<verb>reduced|increased|decreased) (?<pool>mana|health|life|energy|stamina) costs?"+End,Options);
    static readonly Regex Range=new(@"\Arestores? (?<a>"+N+@") to (?<b>"+N+@") "+Pool+Interval+@"\.?\z",Options);
    static readonly Regex Replacement=new(@"\A(?:replace[s]?|convert[s]?) (?<first>normal |wooden |standard |basic )?"+
        @"(?<from>arrows|bullets|rockets|ammo|ammunition) (?:with|into) (?<to>plasma rounds|energy bolts|fire arrows|flaming arrows|"+
        @"ice arrows|frostburn arrows|explosive bullets|crystal bullets|homing rockets|high velocity bullets|magic arrows) (?:for|at a cost of|at the cost of) "+
        @"(?<price>"+N+@") "+Pool+@"(?: \((?<alt>"+N+@") for (?<mode>spread shot|rapid fire|burst fire|charged shots?|fully charged shots?)\))?\.?\z",Options);

    internal static bool Candidate(string s)=>s.Contains("mana",CI) || s.Contains("energy",CI) || s.Contains("health",CI) ||
        s.Contains("life",CI) || s.Contains(" HP",CI) || s.Contains(" MP",CI) || s.Contains("stamina",CI) ||
        s.Contains("rage",CI) || s.Contains("adrenaline",CI) || s.Contains("charge",CI);

    static string PoolName(string v)=>v.ToLowerInvariant() switch {
        "hp" or "life" or "health"=>"생명력","mp" or "mana"=>"마나","stamina"=>"기력","energy"=>"에너지",
        "rage"=>"분노","adrenaline"=>"아드레날린","charge"=>"충전량",_=>null };
    static string AsObject(string pool)=>pool+(pool is "생명력" or "기력" or "아드레날린" or "충전량"?"을":"를");
    static string When(string raw)
    {
        string word=raw.ToLowerInvariant();
        if(word.StartsWith("when enemies take ",StringComparison.Ordinal) || word.StartsWith("when an enemy takes ",StringComparison.Ordinal)){
            string src=word[(word.LastIndexOf(' ')+1)..] switch{
                "flames"=>"불꽃","fire"=>"불","explosion"=>"폭발","projectiles"=>"투사체","arrows"=>"화살","bullets"=>"총알","minions"=>"소환수",_=>null};
            if(src==null)return null;
            string marker=word.Contains(" from your ")?"플레이어의 ":word.Contains(" from the ")||word.Contains(" from these ")?"이 ":"";
            return "적이 "+marker+src+"에 피해를 입으면 ";
        }
        return word switch {
            ""=>"", "on hit"=>"적중 시 ", "on kill"=>"적 처치 시 ", "on critical hit" or "on a critical hit"=>"치명타 적중 시 ",
            "when hit" or "when hurt" or "when you are hit" or "when you take a hit"=>"피격 시 ",
            "after taking damage"=>"피해를 받은 후 ", "when you take damage" or "upon taking damage" or "on taking damage"=>"피해를 받으면 ",
            "after killing an enemy"=>"적을 처치한 후 ", "when you kill an enemy"=>"적을 처치하면 ", "when you hit an enemy"=>"적을 맞히면 ",
            "upon dealing damage" or "when dealing damage" or "when you deal damage"=>"피해를 주면 ",
            "when dealing damage to enemies" or "when you deal damage to enemies"=>"적에게 피해를 주면 ",
            "upon respawn" or "when you respawn"=>"부활하면 ", "while active"=>"활성화된 동안 ",
            "while charging"=>"충전 중에는 ", "while the weapon is charging"=>"무기를 충전하는 동안 ",
            "while fully charged" or "at full charge"=>"완전히 충전된 상태에서는 ",
            "while firing"=>"발사 중에는 ", "while channeling"=>"집중하는 동안 ", "while moving"=>"이동 중에는 ",
            "while standing still"=>"가만히 서 있는 동안 ", "while dashing"=>"돌진 중에는 ", "while in combat"=>"전투 중에는 ",_=>null};
    }
    static string Prefix(Match m)
    {
        var g=m.Groups;
        if(g["start"].Success && g["end"].Success)return null;
        return When(g["start"].Value+g["end"].Value);
    }
    static string Frequency(Group item)
    {
        if(!item.Success)return "";
        string s=item.Value;
        return s.ToLowerInvariant() switch {
            "per second" or "every second" or "a second"=>"초당 ","per hit"=>"적중할 때마다 ",
            "per shot" or "each shot"=>"한 발당 ","per attack"=>"공격당 ","per use" or "each use"=>"사용할 때마다 ",
            "per tick"=>"틱당 ",_=>s[6..s.LastIndexOf(' ')]+"초마다 "};
    }
    static string RenderCost(Match m)
    {
        var g=m.Groups;
        string prefix=Prefix(m),pool=PoolName(g["pool"].Value);
        if(prefix==null || pool==null)return null;
        bool to=g["op"].Value.Equals("to",CI);
        bool percent=!g["op"].Success||g["pc"].Success;
        string suffix=to?(percent?"%로 ":"까지 "):percent?"% ":"만큼 ";
        string n=g["n"].Value;
        return prefix+pool+" 소모량이 "+n+suffix+(g["verb"].Value.StartsWith("increas",CI)?"증가합니다.":"감소합니다.");
    }


    static string Trade(Match m)
    {
        var g=m.Groups;
        string pool=PoolName(g["pool"].Value);
        string item=g["from"].Value.ToLowerInvariant() switch {
            "arrows"=>"화살을","bullets"=>"총알을","rockets"=>"로켓을",_=>"탄약을"};
        string quality=g["first"].Value.ToLowerInvariant() switch{
            ""=>"","wooden "=>"나무 ","normal " or "standard " or "basic "=>"일반 ",_=>null};
        if(pool==null || quality==null || quality=="나무 "&&item!="화살을")return null;
        string output=g["to"].Value.ToLowerInvariant() switch {
            "plasma rounds"=>"플라스마 탄환으로", "energy bolts"=>"에너지탄으로","fire arrows" or "flaming arrows"=>"불화살로",
            "frostburn arrows"=>"서릿불 화살로", "ice arrows"=>"얼음 화살로","explosive bullets"=>"폭발탄으로",
            "crystal bullets"=>"수정 총알로","homing rockets"=>"유도 로켓으로","high velocity bullets"=>"고속 총알로",
            "magic arrows"=>"마법 화살로", _=>null};
        if(output==null)return null;
        string effect=quality+item+" "+output+" 바꾸는 데 "+pool+" "+g["price"].Value+" 소모";
        if(!g["alt"].Success)return AsObject(pool)+" "+g["price"].Value+" 소모해 "+quality+item+" "+output+" 바꿉니다.";
        string mode=g["mode"].Value.ToLowerInvariant() switch {
            "spread shot"=>"확산 사격", "rapid fire"=>"속사","burst fire"=>"점사",
            "charged shot" or "charged shots"=>"충전 사격",_=>"완전 충전 사격"};
        return effect+" ("+mode+" 시 "+g["alt"].Value+" 소모)";
    }
    static string Quantity(Match m)
    {
        var g=m.Groups;
        string prefix=Prefix(m),pool=PoolName(g["pool"].Value);
        if(prefix==null || pool==null)return null;
        var interval=g["interval"];
        string cadence=Frequency(interval);
        string after=interval.Success && interval.Value.StartsWith("every ",CI) && !interval.Value.Equals("every second",CI)?cadence:"";
        string rate=g["rate"].Value;
        string chance=!m.Value.Contains("chance to ",CI)?"":(rate==""?"일정":rate)+" 확률로 ";
        if(chance!="" && m.Value.Contains("chance to you ",CI))return null;
        if(prefix.Length>0 && (cadence=="적중할 때마다 " || cadence=="공격당 ") && prefix.Contains("적중",StringComparison.Ordinal))return null;
        string head=prefix+chance+(after.Length==0?cadence:"");
        string verb=g["verb"].Value.ToLowerInvariant() switch {
            "cost" or "costs" or "use" or "uses" or "consume" or "consumes" or "spend" or "spends"=>"소모합니다.",
            "refund" or "refunds"=>"돌려받습니다.", "lose" or "loses"=>"잃습니다.",
            "gain" or "gains"=>"얻습니다.",_=>"회복합니다."};
        if(g["weapon"].Success && verb!="소모합니다.")return null;
        string qty=g["units"].Value+g["percent"].Value;
        if(after.Length!=0)qty+="씩";
        if(g["kind"].Success){
            string qualifier=g["kind"].Value.ToLowerInvariant() switch {
                "missing"=>"잃은 ","current"=>"현재 ",_=>"최대 "};
            return head+qualifier+pool+"의 "+qty+(after==""?"를 ":" ")+after+verb;
        }
        return head+AsObject(pool)+" "+qty+" "+after+verb;
    }
    internal static string Render(string s)
    {
        if(s.Length is <9 or >230 || s.Contains('\n') || s.Contains('\r'))return null;
        if(s.StartsWith("replace",CI) || s.StartsWith("convert",CI)){
            var exchange=Replacement.Match(s);
            return exchange.Success?Trade(exchange):null;
        }
        if(s.Contains("cost",CI)){
            var cost=Cost.Match(s);
            if(cost.Success)return RenderCost(cost);
            cost=CostStat.Match(s);
            if(cost.Success)return RenderCost(cost);
        }
        if(s.Contains("chance to",CI)){
            var random=ConditionalRestore.Match(s);
            if(random.Success){
                string start=Prefix(random);
                if(start==null)return null;
                string chance=random.Groups["rate"].Success?random.Groups["rate"].Value:"일정";
                return start+chance+" 확률로 "+AsObject(PoolName(random.Groups["pool"].Value))+" 회복합니다.";
            }
        }
        if(s.StartsWith("restore",CI) && s.Contains(" to ",CI)){
            var range=Range.Match(s);
            if(range.Success){
                var g=range.Groups;
                var interval=g["interval"];
                if(interval.Success && interval.Value.StartsWith("every ",CI) && !interval.Value.Equals("every second",CI))return null;
                return Frequency(interval)+AsObject(PoolName(g["pool"].Value))+" "+g["a"].Value+"에서 "+g["b"].Value+"까지 회복합니다.";
            }
        }
        var normal=Transfer.Match(s);
        if(normal.Success)return Quantity(normal);
        var free=Free.Match(s);
        if(!free.Success)return null;
        string condition=Prefix(free);
        if(condition==null)return null;
        return condition+AsObject(PoolName(free.Groups["pool"].Value))+" 소모하지 않습니다.";
    }
}
