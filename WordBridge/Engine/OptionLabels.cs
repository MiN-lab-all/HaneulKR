using System;
using System.Text.RegularExpressions;

namespace WordBridge;

// Menu enumerations only. Never use this vocabulary for names or dialogue.
// A key, icon, numeric cell, seed or empty cell is handled by ControlLiterals.
internal static class OptionLabels
{
    const RegexOptions Flags=RegexOptions.IgnoreCase|RegexOptions.CultureInvariant|RegexOptions.ExplicitCapture;
    static readonly Regex Duration=new(@"\A"+RuleLine.Amount+DurationLabels.Time+@"\z",Flags);
    static readonly Regex Scope=new(@"\A(?:this )?(?<what>action|setting|choice|rule|filter|change|option) applies to (?<scope>all|duplicate|selected|new|active|existing|unread|visible) (?<item>[a-z]+(?: [a-z]+)?)\.?\z",Flags);
    static readonly Regex Destination=new(@"\A(?:pick|select|choose) (?:a |the )?(?<what>destination|location|target|color|colour|style|category|group) for (?:the )?(?<scope>selected|new|current|visible|marked|highlighted) (?<item>[a-z]+(?: [a-z]+)?)\.?\z",Flags);
    static string Header(string original)
    {
        string line=original.Trim(),raw=line.ToLowerInvariant();
        if(line.Length==0)return original;
        var g=Scope.Match(line).Groups;
        string text;
        if(g["what"].Success){
            string group=PanelVocabulary.Group(g["item"].Value.ToLowerInvariant());
            string name=g["what"].Value.ToLowerInvariant()switch{
                "action"=>"동작","setting"=>"설정","choice"=>"선택","rule"=>"규칙","filter"=>"필터","change"=>"변경 사항","option"=>"옵션",_=>null};
            string scope=g["scope"].Value.ToLowerInvariant()switch{
                "all"=>"모든","duplicate"=>"중복된","selected"=>"선택한","new"=>"새","active"=>"활성 상태인",
                "existing"=>"기존","unread"=>"읽지 않은","visible"=>"표시된",_=>null};
            if(group==null||name==null||scope==null)return null;
            text="이 "+PanelVocabulary.Topic(name)+" "+scope+" "+group+"에 적용됩니다.";
        }
        else if((g=Destination.Match(line).Groups)["what"].Success){
            string group=PanelVocabulary.Group(g["item"].Value.ToLowerInvariant());
            string name=g["what"].Value.ToLowerInvariant()switch{
                "destination"=>"목적지","location"=>"위치","target"=>"대상","color" or "colour"=>"색상",
                "style"=>"스타일","category"=>"분류","group"=>"그룹",_=>null};
            string scope=g["scope"].Value.ToLowerInvariant()switch{
                "selected"=>"선택한","new"=>"새","current"=>"현재","visible"=>"표시된","marked"=>"표시한","highlighted"=>"강조 표시된",_=>null};
            if(group==null||name==null||scope==null)return null;
            text=scope+" "+group+"의 "+PanelVocabulary.Object(name)+" 선택하세요.";
        }
        else{
            bool colon=raw.EndsWith(':');
            string baseText=colon?raw[..^1].TrimEnd():raw;
            int sep=baseText.LastIndexOf(' ');
            if(sep<1)return null;
            string noun=baseText[..sep] switch{
                "anchor"=>"고정","key"=>"키","player"=>"플레이어","target"=>"대상","quest"=>"퀘스트",
                "damage"=>"피해량","effect"=>"효과","name"=>"이름","text"=>"글자","button"=>"버튼",
                "label"=>"라벨","position"=>"위치","chat"=>"채팅","hotkey"=>"단축키","input"=>"입력",
                _=>PanelVocabulary.Device(baseText[..sep])};
            string property=baseText[(sep+1)..] switch{
                "labels"=>"라벨","style"=>"스타일","appearance"=>"모양","type"=>"유형","point"=>"지점",
                "position"=>"위치","layout"=>"배치","mode"=>"모드","size"=>"크기","quality"=>"품질",
                "color" or "colour"=>"색상","target"=>"대상","direction"=>"방향","priority"=>"우선순위",
                "alignment"=>"정렬","visibility"=>"표시 여부","options"=>"옵션","settings"=>"설정",_=>null};
            if(noun==null||property==null)return null;
            text=noun+" "+property+(colon?":":"");
        }
        int pad=original.Length-original.TrimStart().Length;
        return original[..pad]+text+original[(pad+line.Length)..];
    }
    // A complete option block can be applied synchronously if every visible
    // cell and its context are known. Otherwise keep the current line pipeline.
    internal static string Block(string raw)
    {
        if(raw.Contains("://",StringComparison.Ordinal)||raw.Contains('\\')||raw.Contains("{$",StringComparison.Ordinal))return null;
        int budget=0;
        static string Unknown(string part,ref int missed){missed++;return null;}
        string[] parts=raw.Split('\n');
        if(parts.Length>6)return null;
        bool active=false;
        for(int i=0;i<parts.Length;i++){
            bool cr=parts[i].EndsWith('\r');
            string original=cr?parts[i][..^1]:parts[i];
            if(original.Contains('\r'))return null;
            string value;
            if(original.Contains('|')){
                active=true;
                value=ControlLiterals.Options(original,Unknown,ref budget);
            }
            else value=Header(original);
            if(value==null||budget>0)return null;
            parts[i]=value+(cr?"\r":"");
        }
        return active?string.Join("\n",parts):null;
    }

    internal static string Cell(string raw,string row=null)
    {
        if(raw.Length is <2 or >78)return null;
        if(raw.StartsWith("[c/",StringComparison.Ordinal)&&raw.Length>11&&raw[9]==':'&&
           raw.EndsWith(']')&&raw.IndexOf(']')==raw.Length-1){
            for(int i=3;i<9;i++)if(!Uri.IsHexDigit(raw[i]))return null;
            string caption=Term(raw[10..^1],row);
            return caption==null?null:raw[..10]+caption+"]";
        }
        int sep=raw.IndexOf(':');
        if(sep<1)return Term(raw,row);
        var head=raw[..sep].ToLowerInvariant()switch{
            "resource type"=>"리소스 유형","anchor"=>"고정점","position"=>"위치","target"=>"대상",
            "time"=>"시간","time of day"=>"시간대","category"=>"분류","difficulty"=>"난이도",
            "filter"=>"필터","mode"=>"모드","layout"=>"배치","quality"=>"품질","style"=>"스타일",
            "alignment"=>"정렬","effects on defeat"=>"패배 시 효과","effects on death"=>"사망 시 효과",
            "location"=>"위치","destination"=>"목적지","biome"=>"지형","region"=>"지역","orientation"=>"방향",
            "language"=>"언어","sort by"=>"정렬 기준","direction"=>"방향",
            "layer"=>"레이어","layers"=>"레이어","map layers"=>"지도 레이어","chart layers"=>"도표 레이어",
            "color" or "colour"=>"색상","size"=>"크기","input"=>"입력","controls"=>"조작","device"=>"장치",
            "material"=>"재료","type"=>"종류","view"=>"보기","display"=>"표시","unit"=>"단위",
            "action"=>"동작","source"=>"출처","state"=>"상태","status"=>"상태","weather"=>"날씨",
            "camera"=>"카메라","camera target"=>"카메라 대상","priority"=>"우선순위",_=>null};
        if(head==null)return null;
        string part=raw[(sep+1)..].TrimStart();
        var label=Term(part,row);
        return label==null?null:head+raw[sep..(raw.Length-part.Length)]+label;
    }
    static string Term(string raw,string row)
    {
        if(string.IsNullOrEmpty(raw))return null;
        if(char.IsAsciiDigit(raw[0])||raw[0]=='{'){
            var m=Duration.Match(raw);
            if(m.Success)return m.Groups["n"].Value+DurationLabels.Unit(m.Groups);
        }
        string value=raw.ToLowerInvariant();
        bool Alongside(string token)=>row?.Contains(token,StringComparison.OrdinalIgnoreCase)==true;
        if(value=="current" && (Alongside("tide")||Alongside("depth")||Alongside("ocean")))return "해류";
        if(value=="current" && (Alongside("next")||Alongside("previous")||Alongside("last")))return "현재";
        if(value=="withdraw"){
            if(Alongside("deposit"))return "인출";
            if(Alongside("invite"))return "철회";
            if(Alongside("join"))return "탈퇴";
            return null;
        }
        if(value.StartsWith("open ",StringComparison.Ordinal)||value.StartsWith("closed ",StringComparison.Ordinal)){
            int space=value.IndexOf(' ');
            string noun=value[(space+1)..] switch{"stalls"=>"가판대","shops"=>"상점","stores"=>"상점","markets"=>"시장",_=>null};
            if(noun!=null)return (value[0]=='o'?"영업 중인 ":"영업을 마친 ")+noun;
        }
        if(value=="bank"&&Alongside("river"))return "강둑";
        if(value=="read"&&!Alongside("unread"))return "읽기";
        if(value=="solid"&&(Alongside("liquid")||Alongside("gas")))return "고체";
        if(value=="solid"&&!Alongside("dotted")&&!Alongside("dashed"))return null;
        string location=Place(value);
        if(location!=null)return location;
        if(value.StartsWith("to ",StringComparison.Ordinal)&&Place(value[3..]) is string place)
            return place+(HasFinalExceptRieul(place)?"으로":"로");
        return Label(value)??PanelVocabulary.TimeOfDay(value)??PanelVocabulary.Parameter(value)??
            PanelVocabulary.Device(value)??PanelVocabulary.Group(value);
    }
    static bool HasFinalExceptRieul(string place)
    {
        int end=(place[^1]-'가')%28;
        return end!=0&&end!=8;
    }
    static string Place(string value)=>value switch{
        "port" or "harbor" or "harbour"=>"항구","dock" or "pier"=>"부두","market"=>"시장","inn"=>"여관",
        "greenhouse"=>"온실","observatory"=>"천문대","tower"=>"탑","temple"=>"사원","ruins"=>"폐허",
        "village"=>"마을","castle"=>"성","forge"=>"대장간","workshop"=>"작업장","camp"=>"야영지",
        "desert"=>"사막","jungle"=>"정글","ocean"=>"바다","forest"=>"숲","cave"=>"동굴","mine"=>"광산",
        "library"=>"도서관","bank"=>"은행","museum"=>"박물관","farm"=>"농장","garden"=>"정원","arena"=>"투기장",
        "east bank"=>"동쪽 강둑","west bank"=>"서쪽 강둑","left bank"=>"왼쪽 강둑","right bank"=>"오른쪽 강둑",
        "vault"=>"금고","warehouse"=>"창고","storage"=>"보관함","chest"=>"상자","backpack"=>"배낭",
        "inventory"=>"인벤토리","trash"=>"휴지통","inbox"=>"받은 편지함","outbox"=>"보낸 편지함",
        "archive"=>"보관함","mailbox"=>"우편함","stash"=>"보관함","favorites"=>"즐겨찾기",
        "spawn point"=>"생성 지점","base"=>"기지","bed"=>"침대",_=>null};
    static string Label(string value)=>value switch{
        "on"=>"켜기","off"=>"끄기","enabled"=>"활성화","disabled"=>"비활성화","default"=>"기본값",
        "always"=>"항상","never"=>"안 함","automatic" or "auto"=>"자동","manual"=>"수동",
        "custom"=>"사용자 지정","all"=>"전체","none"=>"없음","any"=>"무관","unlimited"=>"제한 없음",
        "yes"=>"예","no"=>"아니요","accept"=>"수락","decline" or "reject"=>"거절",
        "confirm"=>"확인","cancel"=>"취소","apply"=>"적용","reset"=>"초기화","save"=>"저장","discard"=>"버리기",
        "keep"=>"유지","replace"=>"교체","overwrite"=>"덮어쓰기","skip"=>"건너뛰기","remove"=>"제거","delete"=>"삭제",
        "single press"=>"한 번 누르기","double press" or "double tap"=>"두 번 누르기","toggle"=>"전환",
        "hold"=>"길게 누르기","tap"=>"짧게 누르기","press"=>"누르기","release"=>"놓기",
        "low"=>"낮음","medium"=>"보통","high"=>"높음","normal"=>"보통","very high"=>"매우 높음",
        "small"=>"작게","large"=>"크게","fast"=>"빠르게","slow"=>"느리게","instant"=>"즉시",
        "ascending"=>"오름차순","descending"=>"내림차순","alphabetical"=>"이름순","newest"=>"최신순","oldest"=>"오래된 순",
        "nearest" or "closest"=>"가장 가까운 순","farthest" or "furthest"=>"가장 먼 순","random"=>"무작위",
        "left"=>"왼쪽","right"=>"오른쪽","top"=>"위","bottom"=>"아래","center" or "centre"=>"가운데",
        "top left" or "top-left"=>"왼쪽 위","top right" or "top-right"=>"오른쪽 위",
        "bottom left" or "bottom-left"=>"왼쪽 아래","bottom right" or "bottom-right"=>"오른쪽 아래",
        "top center"=>"위쪽 가운데","bottom center"=>"아래쪽 가운데","horizontal"=>"가로","vertical"=>"세로",
        "list"=>"목록","grid"=>"격자","compact"=>"간략히","expanded"=>"펼치기","detailed"=>"자세히",
        "icons"=>"아이콘","names"=>"이름","both"=>"둘 다","text"=>"텍스트","labels"=>"표시 이름",
        "world"=>"월드","map"=>"지도","camera"=>"카메라","free camera"=>"자유 시점","last attacker"=>"마지막 공격자",
        "day"=>"낮","night"=>"밤","noon"=>"정오","midnight"=>"자정","dawn"=>"새벽","dusk"=>"황혼",
        "time"=>"시간","weather"=>"날씨","lighting"=>"조명","rain"=>"비","wind"=>"바람","clear sky"=>"맑음",
        "friendly"=>"우호적","hostile"=>"적대적","non-hostile"=>"비적대적","neutral"=>"중립",
        "players" or "player"=>"플레이어","npcs" or "npc"=>"NPC","town npcs"=>"마을 NPC",
        "enemy" or "enemies"=>"적","allies"=>"아군","boss" or "bosses"=>"보스","targets"=>"대상",
        "pet" or "pets"=>"펫","minions"=>"소환수","projectiles"=>"투사체","items"=>"아이템","monsters"=>"몬스터",
        "all players"=>"모든 플레이어","my team"=>"내 팀","other teams"=>"다른 팀","spectators"=>"관전자",
        "owner"=>"소유자","host"=>"호스트","everyone"=>"모두","teammates"=>"팀원","self"=>"자신",
        "textures"=>"텍스처","sounds"=>"효과음","fonts"=>"글꼴","effects"=>"효과","music"=>"음악",
        "town"=>"마을","wilderness"=>"야생","forest"=>"숲","desert"=>"사막","caverns"=>"대동굴",
        "dungeon"=>"던전","ocean"=>"바다","beach"=>"해변","jungle"=>"정글","tundra"=>"설원","underworld"=>"지하세계",
        "sky"=>"하늘","surface"=>"지상","underground"=>"지하","spawn"=>"생성 지점","last bed"=>"마지막으로 사용한 침대",
        "pylon"=>"파일런","nearest pylon"=>"가장 가까운 파일런","home"=>"집","current position"=>"현재 위치",
        "sparks"=>"불꽃","glow"=>"빛","smoke"=>"연기","confetti"=>"색종이","bubbles"=>"거품","dust"=>"먼지",
        "wood"=>"나무","stone"=>"돌","glass"=>"유리","sand"=>"모래","water"=>"물","lava"=>"용암",
        "health" or "life"=>"생명력","mana"=>"마나","stamina"=>"기력","damage"=>"피해량","defense"=>"방어력",
        "save changes"=>"변경 사항 저장","discard changes"=>"변경 사항 취소","apply changes"=>"변경 사항 적용",
        "save as copy" or "save a copy"=>"사본 저장","save as new"=>"새로 저장","keep existing"=>"기존 항목 유지",
        "ask every time" or "ask each time" or "always ask"=>"매번 확인","no limit"=>"무제한",
        "while moving"=>"이동 중","while airborne" or "in the air"=>"공중에 있을 때",
        "while standing still"=>"제자리에 있을 때","while mounted"=>"탑승 중","on the ground"=>"지상에 있을 때",
        "cost"=>"비용","crafting cost"=>"제작 비용","sell price"=>"판매 가격","buy price"=>"구매 가격",
        "accept all"=>"모두 수락","reject all"=>"모두 거절","select all"=>"모두 선택","deselect all"=>"선택 해제",
        "keep both"=>"둘 다 유지","keep newer"=>"최신 항목 유지","keep older"=>"이전 항목 유지",
        "replace older"=>"이전 항목 교체","replace newer"=>"최신 항목 교체","replace all"=>"모두 교체",
        "save as"=>"다른 이름으로 저장","save and quit"=>"저장 후 종료","rename"=>"이름 변경","merge"=>"병합",
        "load"=>"불러오기","restore"=>"복원","copy"=>"복사","paste"=>"붙여넣기","cut"=>"잘라내기",
        "undo"=>"실행 취소","redo"=>"다시 실행","revert"=>"되돌리기","edit"=>"편집","clear"=>"지우기",
        "invite"=>"초대","visit"=>"방문","leave"=>"나가기","join"=>"참가",
        "kick"=>"추방","send"=>"보내기","receive"=>"받기","reply"=>"답장","forward"=>"전달",
        "new"=>"새로 만들기","create"=>"만들기","continue"=>"계속","close"=>"닫기","open"=>"열기",
        "exit"=>"나가기","quit"=>"종료","next"=>"다음","previous"=>"이전",
        "move"=>"이동","sort"=>"정렬","equip"=>"장착","unequip"=>"장착 해제","use"=>"사용",
        "buy"=>"구매","sell"=>"판매","trade"=>"거래","store"=>"보관","deposit"=>"맡기기","take"=>"가져오기",
        "transfer"=>"옮기기","pickup" or "pick up"=>"줍기","craft"=>"제작","repair"=>"수리","upgrade"=>"강화",
        "lock"=>"잠그기","unlock"=>"잠금 해제","show"=>"표시","hide"=>"숨기기","add"=>"추가",
        "enable"=>"켜기","disable"=>"끄기","mute"=>"음소거","unmute"=>"음소거 해제","pause"=>"일시 정지",
        "resume"=>"계속하기","retry"=>"다시 시도","retry all"=>"모두 다시 시도","stop"=>"중지","start"=>"시작",
        "north"=>"북쪽","south"=>"남쪽","east"=>"동쪽","west"=>"서쪽","up"=>"위","down"=>"아래",
        "inward"=>"안쪽","outward"=>"바깥쪽","clockwise"=>"시계 방향","counterclockwise"=>"반시계 방향",
        "red"=>"빨간색","orange"=>"주황색","yellow"=>"노란색","green"=>"초록색","blue"=>"파란색",
        "purple"=>"보라색","pink"=>"분홍색","black"=>"검은색","white"=>"흰색","gray" or "grey"=>"회색",
        "copper"=>"구리","silver"=>"은","gold"=>"금","platinum"=>"백금","iron"=>"철","tin"=>"주석",
        "tungsten"=>"텅스텐","lead"=>"납","bronze"=>"청동","steel"=>"강철","diamond"=>"다이아몬드",
        "metal"=>"금속","crystal"=>"수정","fire"=>"불","ice"=>"얼음","honey"=>"꿀","snow"=>"눈",
        "cloudy"=>"흐림","sunny"=>"맑음","windy"=>"바람","storm"=>"폭풍","fog"=>"안개","blizzard"=>"눈보라",
        "high tide"=>"만조","low tide"=>"간조","any tide"=>"조수 무관","rising tide"=>"밀물","falling tide"=>"썰물",
        "available"=>"이용 가능","unavailable"=>"이용 불가",
        "keyboard"=>"키보드","mouse"=>"마우스","controller" or "gamepad"=>"컨트롤러","touch"=>"터치",
        "keyboard and mouse"=>"키보드와 마우스","mouse and keyboard"=>"마우스와 키보드",
        "single"=>"단일","multiple"=>"복수","local"=>"로컬","global"=>"전체","server"=>"서버","client"=>"클라이언트",
        "public"=>"공개","private"=>"비공개","friends"=>"친구","friends only"=>"친구만","party"=>"파티",
        "nearby"=>"근처","party members"=>"파티원","team"=>"팀","unread"=>"읽지 않음","read"=>"읽음",
        "active"=>"활성","inactive"=>"비활성","complete"=>"완료","incomplete"=>"미완료",
        "locked"=>"잠김","unlocked"=>"잠금 해제","hidden"=>"숨김","visible"=>"표시",
        "seconds"=>"초","minutes"=>"분","hours"=>"시간","days"=>"일","ticks"=>"틱","milliseconds"=>"밀리초",
        "circle"=>"원","square"=>"정사각형","triangle"=>"삼각형","star"=>"별","cross"=>"십자","arrow"=>"화살표",
        "solid"=>"실선","dashed"=>"파선","dotted"=>"점선","outline"=>"윤곽선","filled"=>"채우기",
        "offense"=>"공격","melee"=>"근접","ranged"=>"원거리","magic"=>"마법","summon"=>"소환",
        "common"=>"일반","uncommon"=>"고급","rare"=>"희귀","epic"=>"영웅","legendary"=>"전설",
        "name"=>"이름","distance"=>"거리","rarity"=>"희귀도","value"=>"가치","quantity"=>"수량","price"=>"가격",
        _=>null};
}
