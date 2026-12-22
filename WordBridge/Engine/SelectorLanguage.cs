using System;
using System.Text.RegularExpressions;

namespace WordBridge;

// Whole selection predicates in a list or editor. Do not apply to speech,
// names, game logic or the conditional half of a longer tooltip.
internal static class SelectorLanguage
{
    const StringComparison CI=StringComparison.OrdinalIgnoreCase;
    const RegexOptions Flags=RegexOptions.CultureInvariant|RegexOptions.IgnoreCase|RegexOptions.ExplicitCapture;
    const string People=@"(?<who>players?|enemies|enemy|npcs?|allies|ally|teammates?|bosses|boss|targets?|monsters?|creatures?|minions?|summons?|pets?)";
    const string Attribute=@"(?<pool>health|life|HP|mana|MP|stamina|energy)";
    const string Limit=@"(?<sign>at or below|at or above|at or under|at or over|below|under|above|over|at least|at most|less than|more than|no less than|no more than|with at least|with at most|with less than|with more than|with exactly|with no more than|with no less than|at|with)";
    const string Count=@"(?<value>"+RuleLine.Amount+@"%?|half|full|maximum|no)";
    const string Lead=@"\A(?:(?<quant>any|all|only) )?";
    const string AttributeScope=@"(?:of (?:their |its )?|(?:their |its ))?(?<max>max(?:imum)? )?";
    const string Qualifier=@"(?:(?<class>friendly|hostile|non-hostile|allied|nearby|living|visible|injured|town|enemy) )?";
    const string Deficit=@"(?<loss>missing|(?:who |that )?(?:have |has )?lost)";
    static readonly Regex ByAmount=new(Lead+Qualifier+People+@" (?:(?:"+Deficit+@" (?:"
        +Limit+@" )?)|(?:"+Limit+@" ))"+Count+@" "+AttributeScope+Attribute+@"(?<remains> left| remaining| missing)?\z",Flags);
    static readonly Regex NothingMissing=new(Lead+Qualifier+People+@" with no missing "+Attribute+@"\z",Flags);
    static readonly Regex ByImmunity=new(Lead+Qualifier+People+@" (?:(?:who|that|which) (?:are|is) )?(?<not>not )?immune to (?<what>knockback|poison|fire|burning|bleeding|stun|freezing|confusion|silence|slow|damage|lava|debuffs|critical hits)\z",Flags);
    static readonly Regex ByState=new(Lead+@"(?:(?<state>dead|living|alive|friendly|hostile|injured|wounded|nearby|frozen|active|inactive|visible|hidden) "+People+
        "|"+People+@" (?:that |which |who )?(?:are |is )?(?<state>dead|living|alive|friendly|hostile|injured|wounded|nearby|frozen|active|inactive|visible|hidden|on no team|without a team|with no team))\z",Flags);
    static readonly Regex Slots=new(@"\A(?<verb>show |hide |list |highlight |mark )?"+People+
        @" (?:(?:that|which|who) )?(?:occupy|occupies|use|uses|take up|takes up|require|requires) (?<cmp>more than |less than |fewer than |at least |at most |no more than |no less than |exactly |only )?(?<qty>"+RuleLine.Amount+@"|one|two|three|four|five|half a) (?<kind>minion |sentry |summon |inventory |accessory )?slots?\.?\z",Flags);
    static readonly Regex Circuits=new(@"\A(?<verb>show |hide |highlight |list )?(?<thing>torches|lights|doors|traps|pumps|switches|blocks|devices|logic gates|timers|statues|pressure plates|mechanisms) (?:on|connected to) (?:the )?(?<which>selected|current|same|active|nearest) (?:wire |wiring )?(?:circuit|network)\.?\z",Flags);
    static readonly Regex Affordable=new(@"\A(?<verb>show |hide |list |highlight )?(?<thing>items|shop items|shop listings|offers|purchases|weapons|accessories|upgrades|potions|blocks|armor|tools|mounts|pets|furniture) (?:that )?(?:I|you|we) (?<can>can|cannot|can't) afford(?<only> only)?\.?\z",Flags);
    static readonly Regex Population=new(@"\A(?<verb>show |hide |highlight |select |target |mark |list )?(?<quant>only |all )?(?:(?<state>friendly|non-hostile|nonhostile|hostile|neutral|injured|wounded|homeless|dead|living|visible|active|inactive|nearby|unhoused|allied) )?(?<town>town )?"+People+
        @"(?: (?<effect>under a healing effect|with a healing effect|with a shield|without a shield|with a target|without a target|with no target|without a home|not hostile|not friendly))?(?: (?<minus>except|excluding|other than) (?<skip>town pets|town npcs|bosses|npcs|enemies|summons|critters|players|minions|pets|teammates|allies|yourself|you|the host|the owner))?(?<only> only)?\.?\z",Flags);
    static readonly Regex Compare=new(@"\A(?<verb>show |hide |highlight |select |target |mark |list )?"+People+@" with (?:a |an )?(?<cmp>higher|lower|greater|smaller|larger|equal) "+Attribute+@"(?<ratio> percentage| ratio)? (?:than|to) (?<other>yours|you|mine|the target|the current target|the selected player)\.?\z",Flags);
    static readonly Regex OrderBy=new(@"\Asort "+People+@" by (?<which>remaining |missing |maximum |current )?"+Attribute+@"(?<ratio> percentage| ratio)?(?<order> ascending| descending)?\.?\z",Flags);
    static string Verb(GroupCollection g,string noun)
    {
        string op=g["verb"].Value.ToLowerInvariant()switch{
            "show "=>" 표시","hide "=>" 숨기기","highlight "=>" 강조","select "=>" 선택","target "=>" 대상으로 지정",
            "mark "=>" 표시","list "=>" 목록 표시",_=>""};
        return noun+op;
    }
    static string Column(string raw)
    {
        if(raw.Contains("slot",CI)){
            var g=Slots.Match(raw).Groups;
            if(!g["qty"].Success)return null;
            var who=Who(g["who"].Value);if(who==null)return null;
            var kind=g["kind"].Value.ToLowerInvariant()switch{
                "minion " or "summon "=>"소환수 ","sentry "=>"보초 ","inventory "=>"인벤토리 ","accessory "=>"장신구 ",_=>""};
            var count=g["qty"].Value.ToLowerInvariant()switch{
                "one"=>"한 칸","two"=>"두 칸","three"=>"세 칸","four"=>"네 칸","five"=>"다섯 칸","half a"=>"반 칸",
                _=>g["qty"].Value+"칸"};
            var restriction=g["cmp"].Value.ToLowerInvariant()switch{
                "more than "=>count+"을 초과해 사용하는 ","less than " or "fewer than "=>count+" 미만을 사용하는 ",
                "at least " or "no less than "=>count+" 이상을 사용하는 ",
                "at most " or "no more than "=>count+" 이하를 사용하는 ","only "=>count+"만 사용하는 ",
                "exactly "=>"정확히 "+count+"을 사용하는 ",_=>count+"을 사용하는 "};
            return Verb(g,kind+"슬롯 "+restriction+who);
        }
        if(raw.Contains("circuit",CI)||raw.Contains("network",CI)){
            var g=Circuits.Match(raw).Groups;
            if(!g["which"].Success)return null;
            string where=g["which"].Value.ToLowerInvariant()switch{
                "selected"=>"선택한 ","current"=>"현재 ","same"=>"같은 ","nearest"=>"가장 가까운 ","active"=>"작동 중인 ",_=>null};
            string part=g["thing"].Value.ToLowerInvariant()switch{
                "torches"=>"횃불","lights"=>"조명","doors"=>"문","traps"=>"함정","pumps"=>"펌프","switches"=>"스위치",
                "blocks"=>"블록","devices"=>"장치","logic gates"=>"논리 게이트","timers"=>"타이머","statues"=>"조각상",
                "pressure plates"=>"압력판","mechanisms"=>"기계 장치",_=>null};
            var net=raw.Contains("network",CI)?"연결망":"회로";
            var wire=raw.Contains("wire ",CI)||raw.Contains("wiring ",CI)?"전선 ":"";
            return part==null||where==null?null:Verb(g,where+wire+net+"에 연결된 "+part);
        }
        if(raw.Contains("afford",CI)){
            var g=Affordable.Match(raw).Groups;
            if(!g["can"].Success)return null;
            string thing=g["thing"].Value.ToLowerInvariant()switch{
                "items"=>"아이템","shop items" or "shop listings"=>"상점 상품","offers"=>"판매 상품","purchases"=>"상품",
                "weapons"=>"무기","accessories"=>"장신구","upgrades"=>"업그레이드","potions"=>"물약","blocks"=>"블록",
                "armor"=>"방어구","tools"=>"도구","mounts"=>"탈것","pets"=>"펫","furniture"=>"가구",_=>null};
            return thing==null?null:Verb(g,"보유 금액으로 살 수 "+
                (g["can"].Value.Equals("can",CI)?"있는 ":"없는 ")+thing+(g["only"].Success?"만":""));
        }
        return null;
    }
    static string Group(GroupCollection g)
    {
        string what=Who(g["who"].Value);
        if(what==null||g["town"].Success&&what is not ("펫" or "NPC"))return null;
        var state=g["state"].Value.ToLowerInvariant() switch{
            "non-hostile" or "nonhostile"=>"비적대적인 ","neutral"=>"중립인 ","friendly"=>"우호적인 ","hostile"=>"적대적인 ",
            "injured" or "wounded"=>"부상당한 ","dead"=>"사망한 ","living"=>"살아 있는 ","visible"=>"보이는 ",
            "active"=>"활성 상태인 ","inactive"=>"비활성 상태인 ","nearby"=>"주변에 있는 ",
            "homeless" or "unhoused"=>"집이 없는 ","allied"=>"아군 ",_=>""};
        var under=g["effect"].Value.ToLowerInvariant() switch{
            "under a healing effect" or "with a healing effect"=>"회복 효과를 받고 있는 ",
            "with a shield"=>"보호막이 있는 ","without a shield"=>"보호막이 없는 ",
            "with a target"=>"대상이 있는 ","without a target" or "with no target"=>"대상이 없는 ",
            "without a home"=>"집이 없는 ","not hostile"=>"적대적이지 않은 ","not friendly"=>"우호적이지 않은 ",_=>""};
        string exclusion=g["skip"].Value.ToLowerInvariant()switch{
            "town pets"=>"마을 펫을 ","town npcs"=>"마을 NPC를 ","bosses"=>"보스를 ","npcs"=>"NPC를 ",
            "enemies"=>"적을 ","summons"=>"소환수를 ","critters"=>"동물을 ","players"=>"플레이어를 ",
            "minions"=>"소환수를 ","pets"=>"펫을 ","teammates"=>"팀원을 ","allies"=>"아군을 ",
            "yourself" or "you"=>"자신을 ","the host"=>"호스트를 ","the owner"=>"소유자를 ",_=>""};
        if(g["minus"].Success&&exclusion=="")return null;
        var only=g["only"].Success||g["quant"].Value.Equals("only ",CI);
        var all=g["quant"].Value.Equals("all ",CI);
        if((only&&all)||(!only&&!all&&!g["verb"].Success&&!g["town"].Success&&state==""&&under==""&&exclusion==""))return null;
        string target=(exclusion!=""?exclusion+"제외한 ":"")+under+state+(all?"모든 ":"")+
            (g["town"].Success?"마을 ":"")+what+(only?"만":"");
        return Verb(g,target);
    }
    static string Ranking(GroupCollection g,bool sort)
    {
        var what=Who(g["who"].Value);
        var stat=Pool(g["pool"].Value);
        if(what==null||stat==null)return null;
        var ratio=g["ratio"].Success?" 비율":"";
        if(sort){
            var by=g["which"].Value.ToLowerInvariant()switch{
                "remaining "=>"남은 ","missing "=>"부족한 ","current "=>"현재 ","maximum "=>"최대 ",_=>""};
            var dir=g["order"].Value.ToLowerInvariant()switch{" ascending"=>" 오름차순"," descending"=>" 내림차순",_=>""};
            return what+" 정렬 기준: "+by+stat+ratio+dir;
        }
        var other=g["other"].Value.ToLowerInvariant()switch{
            "the target"=>"대상","the current target"=>"현재 대상","the selected player"=>"선택한 플레이어",_=>"자신"};
        bool same=g["cmp"].Value.Equals("equal",CI);
        var against=same?(other+(other=="선택한 플레이어"?"와 같은 ":"과 같은 ")):other+"보다 "+(g["cmp"].Value.ToLowerInvariant()is "lower" or "smaller"?"낮은 ":"높은 ");
        var subj=ratio!=""||stat is "생명력" or "기력"?"이 ":"가 ";
        return Verb(g,stat+ratio+subj+against+what);
    }
    static readonly Regex ByOrigin=new(@"\A(?<kind>items|projectiles|npcs|enemies|tiles|buffs|debuffs|blocks|tools|weapons|recipes|accessories|pets|mounts|modifiers|spells|armor|walls|sounds) (?:from (?:vanilla|the base game)|(?:added by|from) (?:the mod |mod )?(?<module>\{[0-9]{1,3}\}|\{ModName\}))\z",Flags);
    static readonly Regex Hitbox=new(@"\A(?<prefix>show |hide )?(?<kind>NPC|enemy|player|item|projectile|tile|tile entity|boss|melee|attack|damage|weapon) hitbox(?:es)?\z",Flags);
    static string Who(string word)=>word.ToLowerInvariant() switch {
        "player" or "players"=>"플레이어","enemies" or "enemy"=>"적","npc" or "npcs"=>"NPC",
        "ally" or "allies"=>"아군","teammate" or "teammates"=>"팀원","boss" or "bosses"=>"보스",
        "target" or "targets"=>"대상","monster" or "monsters"=>"몬스터",
        "creature" or "creatures"=>"생물","minion" or "minions"=>"소환수",
        "summon" or "summons"=>"소환수","pet" or "pets"=>"펫",_=>null};
    static string Pool(string word)=>word.ToLowerInvariant() switch {
        "health" or "life" or "hp"=>"생명력","mana" or "mp"=>"마나","stamina"=>"기력","energy"=>"에너지",_=>null};
    static string Qualified(GroupCollection g,string modifier)
    {
        var who=Who(g["who"].Value);
        if(who==null||modifier==null)return null;
        string flag=g["class"].Value.ToLowerInvariant()switch{
            "friendly"=>"우호적인 ","hostile"=>"적대적인 ","non-hostile"=>"비적대적인 ","allied"=>"아군 ",
            "nearby"=>"근처의 ","living"=>"살아 있는 ","visible"=>"보이는 ","injured"=>"부상당한 ",
            "town"=>"마을 ","enemy"=>"적 ",_=>""};
        who=flag+who;
        return g["quant"].Value.ToLowerInvariant() switch {
            "all"=>modifier+"모든 "+who,"only"=>modifier+who+"만",_=>modifier+who};
    }
    static string Amount(GroupCollection g)
    {
        string pool=Pool(g["pool"].Value),cmp=g["sign"].Value.ToLowerInvariant();
        if(pool==null)return null;
        string amount=g["value"].Value;
        string subject=pool+(pool=="생명력"||pool=="기력"?"이 ":"가 ");
        bool ratio=amount.EndsWith('%');
        if(cmp.StartsWith("with ",CI))cmp=cmp[5..];
        bool shortage=g["loss"].Success || g["remains"].Value.Equals(" missing",CI);
        if(g["loss"].Success&&g["remains"].Success)return null;
        if(g["max"].Success&&!ratio&&!amount.Equals("half",CI))return null;
        if(amount.Equals("full",CI)||amount.Equals("maximum",CI)||amount.Equals("no",CI)){
            if(shortage||cmp is not ("at" or "with"))return null;
            return Qualified(g,subject+(amount.Equals("no",CI)?"없는 ":"가득 찬 "));
        }
        if(amount.Equals("half",CI))amount="절반";
        string op=cmp switch {
            "below" or "under" or "less than"=>" 미만인 ",
            "above" or "over" or "more than"=>" 초과인 ",
            "at least" or "no less than" or "at or above" or "at or over"=>" 이상인 ",
            "at most" or "no more than" or "at or below" or "at or under"=>" 이하인 ",
            "exactly" or "at" or "with" or ""=>"인 ",_=>null};
        if(op==null)return null;
        string basis=(cmp=="exactly"?"정확히 ":"")+(g["max"].Success?"최대치의 ":"");
        if(!shortage)return Qualified(g,subject+basis+amount+op);
        if(cmp is "at" or "at or below" or "at or above")return null;
        return Qualified(g,pool+(pool=="생명력"||pool=="기력"?"을 ":"를 ")+basis+amount+op[..^2]+" 잃은 ");
    }
    static string ByOwner(GroupCollection g)
    {
        string what=g["kind"].Value.ToLowerInvariant()switch{
            "items"=>"아이템","projectiles"=>"투사체","npcs"=>"NPC","enemies"=>"적","tiles"=>"타일",
            "buffs"=>"버프","debuffs"=>"디버프","blocks"=>"블록","tools"=>"도구","weapons"=>"무기",
            "recipes"=>"제작법","accessories"=>"장신구","pets"=>"펫","mounts"=>"탈것","modifiers"=>"수식어",
            "spells"=>"주문","armor"=>"방어구","walls"=>"벽","sounds"=>"소리",_=>null};
        if(what==null)return null;
        return (g["module"].Success?g["module"].Value+" 모드에서 추가한 ":"본편 ")+what;
    }
    // If a longer sentence does not match a filter grammar, still reject a
    // clear reversal of "non-hostile". Korean negatives can follow the noun.
    static readonly Regex Hostility=new(@"\bnon[- ]?hostile\b",Flags);
    static readonly Regex Denial=new(@"비[ \t]*적대|적대(?:적)?(?:인|이지|하지|하진|하는|적이|적이진|적이지)?[ \t]*(?:(?:관계|상태|대상|적|상대)(?:가|이|은|는)?[ \t]*)?(?:않|아니|아닌|없)",Flags);
    internal static bool Intact(string src,string dst)
    {
        if(!src.Contains("hostile",CI)||!src.Contains("non",CI)||!dst.Contains("적대",StringComparison.Ordinal))return true;
        return !Hostility.IsMatch(src)||Denial.IsMatch(dst);
    }
    internal static bool IsPanel(string key)
    {
        // Skip the mod's internal name: e.g. Mods.Filters.Items... is not a filter.
        if(key==null||!key.StartsWith("Mods.",StringComparison.Ordinal))return false;
        int at=key.IndexOf('.',5);
        if(at<0)return false;
        var k=key.AsSpan(at);
        if(k.Contains(".Dialog",CI)||k.Contains(".Lore.",CI)||k.Contains(".Chat",CI)||k.Contains(".Quest",CI)||
           k.Contains(".Bestiary",CI)||k.Contains(".Items.",CI)&&k.EndsWith(".DisplayName",CI))return false;
        return k.Contains(".UI.",CI)||k.Contains(".Interface.",CI)||k.Contains(".Tools.",CI)||k.Contains(".Editor.",CI)||
               k.Contains(".Menu.",CI)||k.Contains(".Filter",CI)||k.Contains(".Config",CI)||k.Contains(".Settings.",CI);
    }
    internal static string Render(string key,string raw)
    {
        if(raw==null||raw.Length is <6 or >120||!raw.Contains(' ')||raw.AsSpan().IndexOfAny('\r','\n','[')>=0 ||
           !IsPanel(key))return null;
        if(raw.Contains("hitbox",CI)){
            Match hm=Hitbox.Match(raw);
            if(!hm.Success)return null;
            string subject=hm.Groups["kind"].Value.ToLowerInvariant()switch{
                "npc"=>"NPC","enemy"=>"적","player"=>"플레이어","item"=>"아이템","projectile"=>"투사체",
                "tile"=>"타일","tile entity"=>"타일 개체","boss"=>"보스","melee"=>"근접 공격",
                "attack"=>"공격","damage"=>"피해","weapon"=>"무기",_=>null};
            string suffix=hm.Groups["prefix"].Value.ToLowerInvariant()switch{"show "=>" 표시","hide "=>" 숨기기",_=>""};
            return subject==null?null:subject+" 판정 범위"+suffix;
        }
        Match m=ByAmount.Match(raw);
        if(m.Success)return Amount(m.Groups);
        m=NothingMissing.Match(raw);
        if(m.Success){
            string pool=Pool(m.Groups["pool"].Value);
            return Qualified(m.Groups,pool+(pool=="생명력"||pool=="기력"?"이 ":"가 ")+"가득 찬 ");
        }
        m=ByImmunity.Match(raw);
        if(m.Success){
            string what=m.Groups["what"].Value.ToLowerInvariant() switch{
                "knockback"=>"넉백","poison"=>"독","fire"=>"불","burning"=>"화상","bleeding"=>"출혈",
                "stun"=>"기절","freezing"=>"빙결","confusion"=>"혼란","silence"=>"침묵","slow"=>"둔화",
                "damage"=>"피해","lava"=>"용암","debuffs"=>"디버프","critical hits"=>"치명타",_=>null};
            return what==null?null:Qualified(m.Groups,what+(m.Groups["not"].Success?"에 면역이 없는 ":"에 면역인 "));
        }
        m=ByState.Match(raw);
        if(m.Success){
            string effect=m.Groups["state"].Value.ToLowerInvariant() switch{
                "dead"=>"사망한 ","living" or "alive"=>"살아 있는 ","friendly"=>"우호적인 ","hostile"=>"적대적인 ",
                "wounded" or "injured"=>"부상당한 ","nearby"=>"주변에 있는 ","frozen"=>"얼어붙은 ",
                "active"=>"활성 상태인 ","inactive"=>"비활성 상태인 ","visible"=>"보이는 ","hidden"=>"숨겨진 ",
                "on no team" or "without a team" or "with no team"=>"팀에 속하지 않은 ",_=>null};
            return Qualified(m.Groups,effect);
        }
        m=Population.Match(raw);
        if(m.Success)return Group(m.Groups);
        if(raw.StartsWith("sort ",CI)){
            m=OrderBy.Match(raw);
            if(m.Success)return Ranking(m.Groups,true);
        }
        if(raw.Contains(" with ",CI)){
            m=Compare.Match(raw);
            if(m.Success)return Ranking(m.Groups,false);
        }
        if(Column(raw) is string column)return column;
        m=ByOrigin.Match(raw);
        return m.Success?ByOwner(m.Groups):null;
    }
}
