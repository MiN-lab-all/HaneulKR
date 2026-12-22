using System;
using System.Text.RegularExpressions;
using static WordBridge.PanelVocabulary;

namespace WordBridge;

// Parse whole instructions only. A trigger, duration, endpoint and consequence
// must each have an unambiguous reading. Unknown parts fall back as one unit.
internal static class PanelGrammar
{
    const RegexOptions R=RegexOptions.IgnoreCase|RegexOptions.CultureInvariant|RegexOptions.ExplicitCapture;
    const string N=RuleLine.Amount;
    const string Span=N+@"(?<space> ?)(?<unit>milliseconds?|msecs?|ms|seconds?|secs?|s|ticks?|minutes?|mins?|hours?|days?|frames?)";
    const string Edge=@"(?<edge>at least|at most|more than|fewer than|less than|up to|under|over|below|above|exactly|no more than|no less than|not less than|not more than)";
    const string Noun=@"(?<group>[a-z]+(?: [a-z]+){0,2}?)";
    const string Lead=@"\A(?:(?<do>show|list|display|hide|highlight|select|mark|exclude|include) )?(?<only>only )?";
    const string Word=@"(?<what>[a-z]+(?: [a-z]+){0,2}?)";
    const string End=@"[.]?\z";
    static readonly Regex Stamp=new(@"\A(?<rank>last|previous|next|first|most recent) "+Word+@"(?<sep>: ?| +)(?<in>in )?"+Span+@"(?<suf> ago| before| later| left| remaining| from now)?"+End,R);
    static readonly Regex Timed=new(@"\A(?:the )?"+Word+@" (?:will |is set to )?(?<verb>open|close|move|start|stop|reset|return|disappear|appear|depart|arrive|ring|activate|deactivate|reopen|unlock|lock|restart|refresh|update|expire|run|reload|recharge|return to normal|be ready)(?<again> again)? (?<prep>after|in|every|within) "+Span+End,R);
    static readonly Regex Reading=new(@"\A(?:(?<op>send|transmit|show|display|take|record|save|update|refresh|share|check|log|sample|request) )?(?:a |the )?(?<new>new )?"+Word+
        @"(?<measure> readings?| measurements?| samples?| data| reports?| values?)? (?<way>every|after|in|once every|(?:is |are )?delayed by|(?:is |are )?updated every) "+Span+End,R);
    static readonly Regex Gesture=new(@"\A(?<op>hold down|hold|press and hold|drag|release|let go|keep pressing)(?: (?:the )?(?<control>[a-z]+(?: [a-z]+){0,2}?) (?<type>key|button))? (?<way>for|within|after) (?:"+Edge+" )?"+Span+@" to (?<result>[a-z]+(?: [a-z]+){0,5})"+End,R);
    static readonly Regex TimeLabel=new(@"\A(?:the )?"+Word+@" (?<kind>offset|delay|duration|interval|time|fade time|fade duration|cooldown|lifetime|timeout|duration limit|response time)(?: in (?<unit>milliseconds?|seconds?|minutes?|hours?|ticks?|frames?)|(?<sep>: ?)"+Span+@"(?: (?<dir>before|after) (?<anchor>[a-z ]{2,16}))?)"+End,R);
    static readonly Regex Rate=new(@"\A(?:a |the )?(?<full>full )?"+Word+@" (?<verb>takes?|requires?) (?<about>about |approximately |roughly )?"+Span+@" (?:per|for each) (?<one>[a-z]+)"+End,R);
    static readonly Regex Range=new(Lead+@"(?<type>unclaimed |claimed |new |empty |available |active |inactive |nearby |unopened |unread |unlocked |locked |hidden )?"+Noun+
        @" (?<value>worth |costing |with a value of |priced at )?"+Edge+" "+N+@" (?<unit>tiles?|blocks?|slots?|stacks?|levels?|coins?|copper|silver|gold|platinum)(?: (?<axis>wide|deep|long|tall|high|away|apart))?"+End,R);
    static readonly Regex Feature=new(Lead+Noun+@" (?<qual>with no|without|with|lacking|missing|that have no|that have|that lack) (?:any |a |an )?"+Word+End,R);
    static readonly Regex Modified=new(Lead+@"(?<attr>unread|read|unused|unclaimed|new|open|closed|locked|unlocked|unopened|opened|hidden|visible|unvisited|visited|unmarked|marked|empty|full|damaged|broken|undiscovered|discovered|unexplored|explored|equipped|unequipped|incomplete|completed|available|nearby|expired|active|inactive|favorite|favorited|missing|uncollected) "+Noun+End,R);
    static readonly Regex Schedule=new(Lead+Noun+@" (?:that )?(?<act>bite|arrive|arriving|leave|leaving|depart|departing|appear|appearing|visiting|visit|open|close|spawn|spawning|available|active|seen|caught|sold|found|expire|expiring) (?<limit>only )?(?<anchor>before|after|at|during) (?:the )?"+Word+End,R);
    static readonly Regex Owner=new(Lead+Noun+@" (?<attr>written|sent|owned|made|created|placed|marked|reported|added|shared|built|opened|discovered) by (?<one>\{[a-z0-9_]+\})(?: (?<logic>or|and) (?<two>\{[a-z0-9_]+\}))?"+End,R);

    static string Get(GroupCollection g,string k)=>g[k].Value.ToLowerInvariant();
    static string Unit(GroupCollection g)
    {
        string unit=Get(g,"unit");
        return unit switch{
            "hour" or "hours"=>"시간","day" or "days"=>"일","frame" or "frames"=>"프레임",
            _=>DurationLabels.Unit(g)};
    }
    static string Value(GroupCollection g)=>g["n"].Value+Unit(g);
    static string At(string prep,string amount)=>prep switch{
        "every"=>amount+"마다 ","once every"=>amount+"마다 한 번씩 ",
        "within"=>amount+" 이내에 ","after" or "in"=>amount+" 후 ",_=>null};
    static string Format(GroupCollection g,string text)
    {
        if(text==null)return null;
        string op=Get(g,"do")switch{"show" or "list" or "display"=>" 표시","hide"=>" 숨기기",
            "highlight"=>" 강조 표시","mark"=>" 표시하기","exclude"=>" 제외","include"=>" 포함","select"=>" 선택",_=>""};
        return text+(g["only"].Success?"만":"")+op;
    }
    // All regexes are anchored and evaluated only for short, ordinary menu text.
    internal static string Render(string key,string raw)
    {
        if(raw==null)return null;
        if(raw.Length is >=3 and <=440 && raw.Contains('|') && SelectorLanguage.IsPanel(key))
            return OptionLabels.Block(raw);
        if(raw.Length is <6 or >120 || !raw.Contains(' ') ||
            raw.AsSpan().IndexOfAny('\r','\n','[')>=0 || !SelectorLanguage.IsPanel(key))return null;
        bool num=raw.AsSpan().IndexOfAnyInRange('0','9')>=0 || raw.Contains('{');
        if(num || raw.Contains(" in ",StringComparison.OrdinalIgnoreCase)){
            string timed=Timing(raw);
            if(timed!=null)return timed;
        }
        return Filter(raw,num);
    }
    static string Timing(string raw)
    {
        var g=Stamp.Match(raw).Groups;
        if(g["rank"].Success){
            string n=Event(Get(g,"what"));if(n==null)return null;
            string rank=Get(g,"rank")switch{"last" or "most recent"=>"최근 ","next"=>"다음 ","first"=>"첫 ",_=>"이전 "};
            string ago=g["in"].Success&&!g["suf"].Success?" 후":!g["in"].Success?Get(g,"suf")switch{
                " ago"=>" 전"," later" or " from now"=>" 후"," left" or " remaining"=>" 남음",""=>"",_=>null}:null;
            if(ago==null)return null;
            return rank+n+g["sep"].Value+Value(g)+ago;
        }
        g=Gesture.Match(raw).Groups;
        if(g["op"].Success)return Action(g);
        g=Timed.Match(raw).Groups;
        if(g["verb"].Success){
            string n=Device(Get(g,"what"))??Event(Get(g,"what"));
            string verb=Get(g,"verb")switch{
                "open"=>"열립니다","close"=>"닫힙니다","move"=>"움직입니다","start"=>"시작됩니다",
                "stop"=>"멈춥니다","reset"=>"초기화됩니다","return"=>"돌아옵니다","disappear"=>"사라집니다",
                "appear"=>"나타납니다","depart"=>"출발합니다","arrive"=>"도착합니다","ring"=>"울립니다",
                "activate"=>"활성화됩니다","deactivate"=>"비활성화됩니다","reopen"=>"다시 열립니다",
                "unlock"=>"잠금 해제됩니다","lock"=>"잠깁니다","restart"=>"재시작됩니다","refresh"=>"새로 고쳐집니다",
                "update"=>"갱신됩니다","expire"=>"만료됩니다","run"=>"실행됩니다","reload"=>"다시 불러와집니다",
                "recharge"=>"충전됩니다","return to normal"=>"정상으로 돌아옵니다","be ready"=>"준비됩니다",_=>null};
            if(n==null||verb==null||g["again"].Success&&verb.StartsWith("다시",StringComparison.Ordinal))return null;
            return At(Get(g,"prep"),Value(g))+Subject(n)+(g["again"].Success?" 다시 ":" ")+verb+".";
        }
        g=TimeLabel.Match(raw).Groups;
        if(g["kind"].Success){
            string n=Get(g,"what")switch{
                "trail"=>"잔상","text"=>"글자","image"=>"이미지","input"=>"입력","output"=>"출력",
                "animation"=>"애니메이션","sound"=>"소리","warning"=>"경고","effect"=>"효과","particle"=>"입자",
                "shadow"=>"그림자","target"=>"대상","transition"=>"전환","music"=>"음악",_=>Device(Get(g,"what"))??Event(Get(g,"what"))};
            string kind=Get(g,"kind")switch{"offset"=>"시간 보정","delay"=>"지연 시간","duration"=>"지속 시간",
             "interval"=>"간격","time"=>"시간","fade time" or "fade duration"=>"서서히 사라지는 시간","cooldown"=>"재사용 대기시간",
             "lifetime"=>"유지 시간","timeout"=>"제한 시간","duration limit"=>"지속 시간 제한","response time"=>"응답 시간",_=>null};
            if(n==null||kind==null||Unit(g)==null)return null;
            string label=kind=="서서히 사라지는 시간"?Subject(n)+" "+kind:n+" "+kind;
            if(Get(g,"kind")=="offset" && Get(g,"what") is "bell" or "alarm")label=Subject(n)+" 울리는 시각";
            if(!g["n"].Success)return label+" ("+Unit(g).Trim()+")";
            string anchor=TimeOfDay(Get(g,"anchor"))??Event(Get(g,"anchor"));
            if(g["dir"].Success&&anchor==null)return null;
            return label+g["sep"].Value+(anchor==null?Value(g):anchor+" "+Value(g)+(Get(g,"dir")=="before"?" 전":" 후"));
        }
        return Measurements(raw);
    }
    static string Measurements(string raw)
    {
        var g=Reading.Match(raw).Groups;
        if(g["way"].Success){
            string op=Get(g,"op"),what=Get(g,"what"),time=Get(g,"way");
            string parameter=Parameter(what);
            if(parameter==null)return null;
            bool reading=g["measure"].Success;
            string n=Get(g,"measure").Trim()switch{
                "reading" or "readings" or "measurement" or "measurements"=>" 측정값",
                "data"=>" 데이터","sample" or "samples"=>" 표본","report" or "reports"=>" 보고서",
                "value" or "values"=>" 값",_=>""};
            string item=(g["new"].Success?"새 ":"")+parameter+n;
            if(op==""){
                if(!reading)return null;
                if(time.EndsWith("delayed by",StringComparison.Ordinal))return Subject(item)+" "+Value(g)+" 늦게 반영됩니다.";
                if(time.EndsWith("updated every",StringComparison.Ordinal))return Subject(item)+" "+Value(g)+"마다 갱신됩니다.";
                return null;
            }
            string when=At(time,Value(g));
            if(when==null)return null;
            if(op=="take"&&n==" 측정값")return when+Object(parameter)+(g["new"].Success?" 새로":"")+" 측정합니다.";
            string verb=op switch{
                "send" or "transmit"=>"전송합니다","show" or "display"=>"표시합니다","record" or "log"=>"기록합니다",
                "save"=>"저장합니다","update" or "refresh"=>"갱신합니다","share"=>"공유합니다","check"=>"확인합니다",
                "request"=>"요청합니다","sample"=>"측정합니다",_=>null};
            return verb==null?null:when+Object(item)+" "+verb+".";
        }
        g=Rate.Match(raw).Groups;
        if(!g["one"].Success)return null;
        string task=Get(g,"what")switch{
            "search"=>"검색","download"=>"다운로드","upload"=>"업로드","load"=>"불러오기",
            "cycle"=>"주기","round"=>"라운드","backup"=>"백업","generation"=>"생성",
            _=>Event(Get(g,"what"))};
        string count=Get(g,"one")switch{"island"=>"섬","world"=>"월드","area"=>"구역","room"=>"방",
            "cave"=>"동굴","map"=>"지도","player"=>"플레이어","item"=>"아이템","file"=>"파일","tile"=>"타일",
            "block"=>"블록","chunk"=>"청크","page"=>"페이지","entry"=>"항목","object"=>"개체","target"=>"대상",_=>null};
        if(task==null||count==null)return null;
        string duration=(g["about"].Success?"약 ":"")+Value(g);
        return (g["full"].Success?"전체 ":"")+Topic(task)+" "+count+"당 "+duration+" 걸립니다.";
    }
    static string Action(GroupCollection g)
    {
        string op=Get(g,"op"),way=Get(g,"way"),condition=Get(g,"edge");
        string verb=Get(g,"result")switch{
            "confirm"=>"확정합니다","cancel"=>"취소합니다","activate"=>"활성화합니다",
            "move"=>"이동합니다","start"=>"시작합니다","skip"=>"건너뜁니다","stop"=>"멈춥니다","close"=>"닫습니다",
            "select"=>"선택합니다","throw"=>"던집니다","cast"=>"시전합니다","open"=>"엽니다","save"=>"저장합니다",
            "reset"=>"초기화합니다","jump"=>"점프합니다","dash"=>"돌진합니다","release"=>"놓습니다",
            "attach"=>"연결합니다","detach"=>"분리됩니다","fire"=>"발사합니다","attack"=>"공격합니다",
            "start drawing" or "begin drawing"=>"그리기를 시작합니다","start moving"=>"이동을 시작합니다",
            "start placing"=>"배치를 시작합니다","start recording"=>"녹화를 시작합니다","start charging"=>"충전을 시작합니다",
            "draw a line"=>"선을 긋습니다","clear the selection"=>"선택을 해제합니다","select a target"=>"대상을 선택합니다",
            "zoom in"=>"확대합니다","zoom out"=>"축소합니다","open the menu"=>"메뉴를 엽니다",
            "open the map"=>"지도를 엽니다","reset the timer"=>"타이머를 초기화합니다","mark the target"=>"대상에 표식을 남깁니다",
            "mark the catch"=>"낚은 대상에 표시합니다","mark this location" or "mark your position"=>"현재 위치에 표시합니다",
            "place a marker" or "set a marker"=>"표식을 남깁니다",
            "drop a pin" or "place a pin" or "set a pin"=>"핀을 꽂습니다","remove the pin"=>"핀을 뺍니다",
            "wake up"=>"잠에서 깨어납니다","reel in"=>"낚싯줄을 감습니다","begin fishing"=>"낚시를 시작합니다",_=>null};
        if(verb==null)return null;
        string key="";
        if(g["type"].Success){
            string name=Get(g,"control")switch{
                "up"=>"위 방향","down"=>"아래 방향","left"=>"왼쪽 방향","right"=>"오른쪽 방향",
                "map"=>"지도","inventory"=>"인벤토리","jump"=>"점프","mount"=>"탑승","attack"=>"공격",
                "cancel"=>"취소","interact" or "interaction"=>"상호작용","use"=>"사용","menu"=>"메뉴",
                "confirm"=>"확인","action"=>"동작","alt"=>"Alt","shift"=>"Shift","control" or "ctrl"=>"Ctrl",
                "space"=>"Space","left mouse"=>"마우스 왼쪽","right mouse"=>"마우스 오른쪽","middle mouse"=>"마우스 가운데",
                _=>null};
            if(name==null)return null;
            key=name+(Get(g,"type")=="button"?" 버튼을 ":name.EndsWith("방향",StringComparison.Ordinal)?"키를 ":" 키를 ");
        }
        bool up=op is "let go" or "release";
        if(up && way=="for"||!up && way!="for"||way!="for"&&condition!="")return null;
        string times=Value(g);
        if(up)return At(way,times)+key+"놓으면 "+verb+".";
        if(op=="drag"&&key!="")return null;
        string during=condition switch{
            ""=>times+" 동안","at least" or "no less than" or "not less than"=>times+" 이상",
            "more than" or "over"=>times+" 넘게","less than" or "under"=>times+" 미만으로",
            "exactly"=>"정확히 "+times+" 동안",_=>null};
        if(during==null)return null;
        return key+during+(op=="drag"?" 드래그하면 ":" 누르고 있으면 ")+verb+".";
    }
    static string State(string word)=>word.Trim()switch{
        ""=>"","unread"=>"읽지 않은 ","read"=>"읽은 ","unused"=>"사용하지 않은 ","unclaimed"=>"아직 받지 않은 ",
        "claimed"=>"이미 받은 ","new"=>"새 ","unopened"=>"아직 열지 않은 ","opened"=>"열어 본 ",
        "open"=>"열려 있는 ","closed"=>"닫혀 있는 ","locked"=>"잠긴 ","unlocked"=>"잠금 해제된 ",
        "hidden"=>"숨겨진 ","visible"=>"보이는 ","unvisited"=>"방문하지 않은 ","visited"=>"방문한 ",
        "marked"=>"표시된 ","unmarked"=>"표시되지 않은 ","empty"=>"비어 있는 ","full"=>"가득 찬 ",
        "damaged"=>"손상된 ","broken"=>"부서진 ","undiscovered"=>"발견하지 못한 ","discovered"=>"발견한 ",
        "unexplored"=>"탐험하지 않은 ","explored"=>"탐험한 ","equipped"=>"장착한 ","unequipped"=>"장착하지 않은 ",
        "incomplete"=>"미완료 ","completed"=>"완료한 ","available"=>"이용 가능한 ","nearby"=>"근처의 ",
        "expired"=>"만료된 ","active"=>"활성 상태인 ","inactive"=>"비활성 상태인 ","favorite" or "favorited"=>"즐겨찾기에 등록한 ",
        "uncollected"=>"수집하지 않은 ",_=>null};
    static string Filter(string raw,bool num)
    {
        if(num){
            var m=Range.Match(raw).Groups;
            if(m["edge"].Success){
                string n=Group(Get(m,"group")),cmp=Boundary(Get(m,"edge")),attr=State(Get(m,"type"));
                if(n==null||cmp==null||attr==null)return null;
                string axis=Get(m,"axis")switch{
                    "wide"=>"너비","tall" or "high"=>"높이","deep"=>"깊이","long"=>"길이","away"=>"거리","apart"=>"간격",_=>null};
                string unit=Get(m,"unit"),amount=m["n"].Value,money=Coin(unit);
                if(m["value"].Success && axis!=null)return null;
                if(axis!=null&&unit is not("tile" or "tiles" or "block" or "blocks"))return null;
                string amountText=unit switch{
                    "tile" or "tiles"=>amount+"타일","block" or "blocks"=>amount+"블록","slot" or "slots"=>amount+"칸",
                    "level" or "levels"=>amount+"레벨","stack" or "stacks"=>amount+"중첩","coin" or "coins"=>"동전 "+amount+"개",
                    _=>money==null?null:money+" "+amount+"개"};
                if(amountText==null)return null;
                if(m["value"].Success && unit is not ("coin" or "coins") && money==null)return null;
                string subject=m["value"].Success?(Get(m,"value").StartsWith("worth",StringComparison.Ordinal)||Get(m,"value").Contains("value",StringComparison.Ordinal)?"가치":"가격"):axis;
                if(subject==null)return null;
                string limit=cmp=="정확히"?cmp+" "+amountText:amountText+" "+cmp;
                string threshold=cmp=="초과"?Object(amountText)+" 넘는 ":limit+"인 ";
                if(attr.Length>0)return Format(m,attr+n+" 중 "+Subject(subject)+" "+threshold.TrimEnd()+" 항목");
                return Format(m,Subject(subject)+" "+threshold+n);
            }
            m=Owner.Match(raw).Groups;
            if(m["attr"].Success){
                string noun=Group(Get(m,"group"));if(noun==null)return null;
                string action=Get(m,"attr")switch{
                    "written"=>"작성한","sent"=>"보낸","owned"=>"소유한","made"=>"만든","created"=>"생성한",
                    "placed"=>"배치한","marked"=>"표시한","reported"=>"신고한","added"=>"추가한","shared"=>"공유한",
                    "built"=>"건설한","opened"=>"연","discovered"=>"발견한",_=>null};
                string who=m["one"].Value+(m["two"].Success?(Get(m,"logic")=="or"?" 또는 ":" 및 ")+m["two"].Value:"");
                return action==null?null:Format(m,who+"이(가) "+action+" "+noun);
            }
        }
        var g=Feature.Match(raw).Groups;
        if(g["qual"].Success){
            string n=Group(Get(g,"group"));
            string feature=Get(g,"what")switch{
                "light source" or "light sources"=>"광원","light" or "lighting"=>"조명","torch" or "torches"=>"횃불",
                "water"=>"물","lava"=>"용암","furniture"=>"가구","door" or "doors"=>"문","wall" or "walls"=>"벽",
                "roof"=>"지붕","floor"=>"바닥","entrance"=>"입구","exit" or "exits"=>"출구","return route" or "way back"=>"돌아갈 길",
                "bed" or "beds"=>"침대","table"=>"탁자","chair"=>"의자","window" or "windows"=>"창문","lock"=>"잠금장치",
                "key"=>"열쇠","owner" or "owners"=>"소유자","occupants"=>"거주자","enemies"=>"적","traps"=>"함정",
                "treasure"=>"보물","chests"=>"상자","items"=>"아이템","contents"=>"내용물","description"=>"설명",
                "name"=>"이름","text"=>"글자","rewards"=>"보상","free space"=>"빈 공간","power"=>"전력",
                "marker" or "markers"=>"표식","label" or "labels"=>"라벨","path"=>"경로","attachments"=>"첨부물",
                "tags"=>"태그","price"=>"가격","stock"=>"재고","prefix"=>"접두사","modifier" or "modifiers"=>"수식어",
                _=>null};
            if(n==null||feature==null)return null;
            return Format(g,Subject(feature)+(Get(g,"qual") is "with" or "that have"?" 있는 ":" 없는 ")+n);
        }
        g=Schedule.Match(raw).Groups;
        if(g["anchor"].Success){
            string n=Group(Get(g,"group")),t=TimeOfDay(Get(g,"what"));
            string act=Get(g,"act")switch{
                "arrive" or "arriving"=>"도착하는","visit" or "visiting"=>"방문하는",
                "leave" or "leaving"=>"떠나는","depart" or "departing"=>"출발하는",
                "appear" or "appearing"=>"나타나는","open"=>"열리는","close"=>"닫히는",
                "spawn" or "spawning"=>"출현하는","active"=>"활동하는","seen"=>"보이는",
                "bite" when n=="물고기"=>"미끼를 무는","caught" when n=="물고기"=>"잡히는",
                "sold"=>"판매되는","found"=>"발견되는","expired" or "expire" or "expiring"=>"만료되는",_=>null};
            if(act==null||t==null||n==null||g["only"].Success&&g["limit"].Success)return null;
            string prep=Get(g,"anchor")switch{"after"=>" 후에","before"=>" 전에","at"=>"에","during"=>" 동안에",_=>null};
            if(prep==null)return null;
            return Format(g,t+prep+(g["limit"].Success?"만 ":" ")+act+" "+n);
        }
        var simple=Modified.Match(raw).Groups;
        if(!simple["attr"].Success)return null;
        string name=Group(Get(simple,"group")),adjective=State(Get(simple,"attr"));
        if(name==null||adjective==null)return null;
        if(Get(simple,"attr") is "open" or "read" && !simple["do"].Success)return null;
        return Format(simple,adjective+name);
    }
}
