namespace WordBridge;

// A noun is valid only inside a recognised UI construction. Never insert words
// from this table into a partial translation, a name, a seed, a path or a command.
internal static class PanelVocabulary
{
    static bool Final(string word)=>word.Length>0 && word[^1] is >= '가' and <= '힣' && (word[^1]-'가')%28!=0;
    internal static string Subject(string noun)=>noun+(Final(noun)?"이":"가");
    internal static string Object(string noun)=>noun+(Final(noun)?"을":"를");
    internal static string Topic(string noun)=>noun+(Final(noun)?"은":"는");

    internal static string Boundary(string value)=>value switch{
        "more than" or "over" or "greater than" or "above"=>"초과",
        "at least" or "no less than" or "not less than"=>"이상",
        "at most" or "no more than" or "not more than" or "up to"=>"이하",
        "less than" or "fewer than" or "under" or "below"=>"미만",
        "exactly"=>"정확히",_=>null};

    internal static string Coin(string raw)=>raw switch{
        "platinum"=>"백금화","gold"=>"금화","silver"=>"은화","copper"=>"동화",_=>null};

    internal static string TimeOfDay(string raw)=>raw switch{
        "morning"=>"아침","noon" or "midday"=>"정오","afternoon"=>"오후","evening"=>"저녁",
        "midnight"=>"자정","nightfall"=>"해 질 무렵","dawn"=>"새벽","dusk"=>"해 질 녘",
        "sunrise" or "daybreak"=>"일출","sunset"=>"일몰","daytime" or "day"=>"낮","night"=>"밤",
        "the hour"=>"정각","the next hour"=>"다음 정각","the next day"=>"다음 날",_=>null};

    internal static string Event(string raw)=>raw switch{
        "visit"=>"방문","arrival"=>"도착","departure"=>"출발","delivery"=>"배달","pickup"=>"수거",
        "collection"=>"수집","payment"=>"지불","purchase"=>"구매","sale"=>"판매","trade"=>"거래",
        "attack"=>"공격","death"=>"사망","hit"=>"적중","kill"=>"처치","teleport"=>"순간이동",
        "save"=>"저장","auto-save" or "autosave"=>"자동 저장","sync"=>"동기화","update"=>"업데이트",
        "change"=>"변경","use"=>"사용","repair"=>"수리","action"=>"동작","cast"=>"시전",
        "refill"=>"보충","reset"=>"초기화","refresh"=>"새로 고침","check"=>"확인","retry"=>"재시도",
        "respawn"=>"부활","spawn"=>"출현","wave"=>"웨이브","invasion"=>"침공","harvest"=>"수확",
        "run"=>"실행","scan"=>"스캔","survey"=>"조사","measurement"=>"측정","signal"=>"신호",
        "recharge"=>"재충전","connection"=>"연결","request"=>"요청","attempt"=>"시도",
        "reward"=>"보상","shipment"=>"발송","dispatch"=>"발송","notification"=>"알림","report"=>"보고",
        _=>null};

    internal static string Device(string raw)=>raw switch{
        "door"=>"문","gate"=>"관문","chest"=>"상자","lid"=>"뚜껑","elevator" or "lift"=>"승강기",
        "cart"=>"수레","minecart"=>"광산 수레","platform"=>"플랫폼","trap"=>"함정","pump"=>"펌프",
        "bell"=>"종","horn"=>"뿔피리","alarm"=>"경보","beacon"=>"신호기","lamp"=>"등불",
        "train"=>"열차","ferry"=>"연락선","ship"=>"배","bridge"=>"다리","portal"=>"차원문","pylon"=>"파일런",
        "map"=>"지도","marker"=>"표식","pin"=>"핀","ruler"=>"자","cursor"=>"커서",
        "window"=>"창","dialog"=>"대화창","menu"=>"메뉴","panel"=>"패널","overlay"=>"오버레이",
        "preview"=>"미리 보기","message"=>"메시지","tooltip"=>"툴팁","icon"=>"아이콘","indicator"=>"표시기",
        "shop"=>"상점","timer"=>"타이머","slot"=>"슬롯","device"=>"장치",_=>null};

    internal static string Parameter(string raw)=>raw switch{
        "depth"=>"깊이","height"=>"높이","altitude"=>"고도","temperature"=>"온도","humidity"=>"습도",
        "wind"=>"풍속","wind speed"=>"풍속","wind direction"=>"풍향","pressure"=>"기압",
        "speed"=>"속도","distance"=>"거리","light"=>"밝기","brightness"=>"밝기","water level"=>"수위",
        "level"=>"레벨","health"=>"생명력","mana"=>"마나","energy"=>"에너지","volume"=>"음량",
        "position" or "location"=>"위치","time"=>"시간","progress"=>"진행도","damage"=>"피해량",
        "signal"=>"신호","strength"=>"강도","weather"=>"날씨","power"=>"전력","range"=>"범위",
        "latency"=>"지연 시간","ping"=>"핑","density"=>"밀도","weight"=>"무게",
        _=>null};

    internal static string Group(string raw)=>raw switch{
        "enemies"=>"적","monsters"=>"몬스터","creatures"=>"생물","players"=>"플레이어","allies"=>"아군",
        "villagers"=>"주민","traders"=>"상인","merchants"=>"상인","visitors"=>"방문객","travelers"=>"여행자",
        "weapons"=>"무기","items"=>"아이템","drops"=>"전리품","rewards"=>"보상","prizes"=>"상품",
        "offers"=>"제안","orders"=>"주문","contracts"=>"계약","bounties"=>"현상금","quests"=>"퀘스트",
        "recipes"=>"조합법","materials"=>"재료","blocks"=>"블록","tiles"=>"타일","potions"=>"포션",
        "rooms"=>"방","buildings"=>"건물","houses"=>"집","homes"=>"거처","shops"=>"상점","shelters"=>"대피소",
        "caves"=>"동굴","islands"=>"섬","tunnels"=>"터널","areas"=>"구역","zones"=>"지역","passages"=>"통로",
        "rivers"=>"강","lakes"=>"호수","ponds"=>"연못","paths"=>"경로","bridges"=>"다리","exits"=>"출구",
        "worlds"=>"월드","maps"=>"지도","routes"=>"경로","minecart tracks"=>"광산 수레 선로",
        "traps"=>"함정","torches"=>"횃불","lights"=>"조명","devices"=>"장치","machines"=>"기계","doors"=>"문",
        "chests"=>"상자","sky chests"=>"하늘 상자","gold chests"=>"황금 상자","containers"=>"보관함",
        "crates"=>"상자","packages"=>"소포","parcels"=>"소포","mail"=>"우편","letters"=>"편지",
        "entries"=>"항목","notes"=>"메모","messages"=>"메시지","signs"=>"표지판","pages"=>"페이지",
        "markers"=>"표식","pins"=>"핀","waypoints"=>"경유지","events"=>"이벤트","logs"=>"기록",
        "channels"=>"채널","files"=>"파일","saves"=>"저장 파일","presets"=>"프리셋","teams"=>"팀",
        "banners"=>"깃발","bosses"=>"보스","minions"=>"소환수","town npcs"=>"마을 NPC",
        "fish"=>"물고기","plants"=>"식물","crops"=>"작물","seeds"=>"씨앗","trees"=>"나무",_=>null};
}
