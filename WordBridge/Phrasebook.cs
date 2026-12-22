using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
namespace WordBridge;

// 게임 UI와 수치에 자주 나오는 문장만 완전 일치시켜 처리한다.
// 원문을 찾지 못하면 일반 번역기로 넘기고 뜻을 추측하지 않는다.
internal static class Phrasebook
{
    static readonly Dictionary<string,string> Terms=new(StringComparer.OrdinalIgnoreCase);
    const string Amount=@"(?:[+-]?\d+(?:\.\d+)?|\{\d+(?::[^{}]+)?\})";
    static readonly RegexOptions Flags=RegexOptions.IgnoreCase|RegexOptions.None|RegexOptions.CultureInvariant;
    static readonly Regex NumericLabel=new(@"^([a-zA-Z][a-zA-Z '-]{1,55})(:?\s+)("+Amount+@"%?)(\.?)$",Flags);
    static readonly Regex Cooldown=new(@"^(.{2,40}?) (Cooldown|Duration|Chance|Damage|Resistance|Speed|Radius|Level|Recipes|Capacity|Mode|Toggle|Intensity|Opacity|Bonus|Effect|Effects|Buff|Debuff|Meter|Bar|Cost|Multiplier|Range|Rate)$",Flags);
    static readonly Regex LabelAction=new(@"^(Show|Hide|Enable|Disable|Toggle|Reset|Change|Open|Close|Select|Choose|View|Set|Reload|Display|Add|Remove|Delete|Increase|Decrease|Summons?|Grants immunity to) (?:the |your |an? )?([a-zA-Z' -]{2,54})([.!]?)$",Flags);
    static readonly Regex Percent=new(@"^("+Amount+@"%) (?:increased |more |additional |extra )?([a-zA-Z -]{2,46})$",Flags);
    static readonly Regex English=new("[A-Za-z]{3,}",Flags);
    static readonly Regex Warning=new(@"배송|견적 요청|견적문의|상품평|지금 연락|연락처에 있는 편지|결제완료|상품문의|최저가|판매자|구매후기|기자단|제휴문의|중고나라|더 보기.*더 보기|카지노사이트|장바구니|회원가입|뉴스레터|제공합니다\. 제공|하나님께|성경에 따르면",Flags);
    static readonly Regex Negative=new(@"\b(?:cannot|can't|does not|doesn't|will not|won't|do not|don't|never|unable to|not allowed)\b",Flags);
    static readonly Regex NegativeKo=new("않|없|못|안 |금지|불가|불가능|해제|방지|막|제외|금물|무효|막아|마세요|무시|아니|아닙|말라|그만|말고|말아|아님|제한|불허|비활성|적용 안|미적용",Flags);
    static readonly Regex BadHealth=new(@"\b(?:life|health|hp)\b",Flags);
    static readonly Regex Shell=new(@"^(\s*(?:(?:[•✕←→★✓►+*]|- )\s*)?)(.*?)(\s*)$",RegexOptions.None);
    static readonly Regex Whitelist=new(@"^(?:Hold|Press) '(\{\d+\})' (?:to (Excavate|Chain-harvest|Chain-paint|Chain-place|Chain-plant|Chain-swap)|over item to (whitelist|blacklist))!$",Flags);
    static Phrasebook(){
        foreach(string line in Labels.Split(new[]{'|','\n'},StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries)){
            int i=line.IndexOf('=');
            if(i>0)Terms[line[..i]]=line[(i+1)..];
        }
    }
    internal static string Whole(string key,string value) {
        if(value.Length>220||value.Contains('\n'))return null;
        if(key.Contains("Configs.")||key.Contains(".UI.")||key.Contains(".Keybinds.")||key.Contains(".GUI.")||key.Contains(".Options.")){
            var m=Shell.Match(value);
            if(m.Success){
                var s=m.Groups[2].Value;
                var result=Short(s);
                if(result!=null)return m.Groups[1].Value+result+m.Groups[3].Value;
            }
        }
        return null;
    }
    static string Term(string value){
        if(Terms.TryGetValue(value,out var local))return local;
        var r=Lexicon.Translate(value,"ko");
        return r!=null && !r.Contains('\n') && r.Length<=42?r:null;
    }
    internal static string Short(string raw){
        if(raw.Length>180||raw.Length<2||raw.Contains('\n'))return null;
        string s=raw.Trim();
        if(s.Length<2)return null;
        string WithSpace(string v)=>raw.Length==s.Length?v:raw[..(raw.Length-raw.TrimStart().Length)]+v+raw[raw.TrimEnd().Length..];
        if(Terms.TryGetValue(s,out var exact))return WithSpace(exact);
        if(s[^1] is ':' or '.' or '!' && Term(s[..^1]) is string known)return WithSpace(known+s[^1]);
        var m=NumericLabel.Match(s);
        if(m.Success && Term(m.Groups[1].Value.Trim()) is string label)
            return WithSpace(label+m.Groups[2].Value+m.Groups[3].Value+m.Groups[4].Value);
        m=Whitelist.Match(s);
        if(m.Success){
            string key=m.Groups[1].Value;
            if(m.Groups[3].Success)return WithSpace("아이템 위에서 '"+key+"' 키를 눌러 "+(m.Groups[3].Value.StartsWith("white")?"허용":"차단")+" 목록에 추가하세요!");
            string act=m.Groups[2].Value.ToLowerInvariant() switch{"excavate"=>"일괄 채굴","chain-harvest"=>"일괄 수확","chain-paint"=>"일괄 칠하기","chain-place"=>"일괄 설치","chain-plant"=>"일괄 심기",_=>"일괄 교체"};
            return WithSpace("'"+key+"' 키를 누르고 있으면 "+act+"합니다!");
        }
        if(s.Length>66)return null;
        m=LabelAction.Match(s);
        if(m.Success&&Term(m.Groups[2].Value) is string obj) {
            string verb=m.Groups[1].Value.ToLowerInvariant() switch{
                "show" or "display"=>"표시","hide"=>"숨기기","enable"=>"활성화","disable"=>"비활성화","toggle"=>"전환","reset"=>"초기화",
                "change"=>"변경","open"=>"열기","close"=>"닫기","select" or "choose"=>"선택","view"=>"보기","set"=>"설정","reload"=>"다시 불러오기",
                "add"=>"추가","remove"=>"제거","delete"=>"삭제","increase"=>"증가","decrease"=>"감소","summon" or "summons"=>"소환",_=>"면역 부여"};
            return WithSpace(obj+" "+verb+m.Groups[3].Value);
        }
        m=Cooldown.Match(s);
        if(m.Success&&Term(m.Groups[1].Value) is string head) {
            string noun=m.Groups[2].Value.ToLowerInvariant() switch{
                "cooldown"=>"재사용 대기시간","duration"=>"지속 시간","chance"=>"확률","damage"=>"피해","resistance"=>"저항","speed"=>"속도","radius"=>"반경",
                "level"=>"레벨","recipes"=>"제작법","capacity"=>"용량","mode"=>"모드","toggle"=>"전환","intensity"=>"강도","opacity"=>"불투명도",
                "bonus"=>"보너스","effect" or "effects"=>"효과","buff"=>"버프","debuff"=>"디버프","meter" or "bar"=>"게이지","cost"=>"비용","multiplier"=>"배율","range"=>"범위",_=>"비율"};
            return WithSpace(head+" "+noun);
        }
        m=Percent.Match(s);
        if(m.Success && Term(m.Groups[2].Value) is string stat && !stat.Contains("감소") &&
            (s.Contains(" more ")||s.Contains(" extra ")||s.Contains(" increased ")||s.Contains(" additional ")))
            return WithSpace(stat+" "+m.Groups[1].Value+" 증가");
        return null;
    }
    internal static bool AllowMixed(string s,string result){
        if(!Patterns.IsMatch(result,"[가-힣]{2}"))return false;
        var words=English.Matches(result);
        return words.Count<=3 && words.All(m=>char.IsUpper(m.Value[0])&&s.Contains(m.Value,StringComparison.Ordinal));
    }
    internal static bool UnsafeMeaning(string s,string result,bool dialogue=false) {
        if(Warning.IsMatch(result))return true;
        if(result.Contains("자동차") && Patterns.IsMatch(s,@"\bauto(?:matic)?\b",Flags) && !Patterns.IsMatch(s,@"\b(car|vehicle|motor)\b",Flags))return true;
        if(result.Contains("직원") && Patterns.IsMatch(s,@"\bstaff\b",Flags) && Patterns.IsMatch(s,@"\b(summons?|shoots?|fires?|mana|magic|weapon|caster|wand|projectiles?|spells?)\b",Flags))return true;
        if(Negative.IsMatch(s) && !NegativeKo.IsMatch(result) &&
            !(dialogue && DialogueMeaning.NegativeRendered(s,result)))return true;
        if(BadHealth.IsMatch(s) && s.Contains('%') && !Patterns.IsMatch(result,"체력|생명|건강|피|목숨|라이프"))return true;
        if(s.Contains('%')){
            if(Patterns.IsMatch(s,@"\b(increases?|increased|higher|greater)\b",Flags) && result.Contains("감소") && !Patterns.IsMatch(s,@"reduc|decreas|less|lower",Flags))return true;
            if(Patterns.IsMatch(s,@"\b(reduces?|decreases?|reduced|decreased)\b",Flags) && result.Contains("증가") && !Patterns.IsMatch(s,@"increas|more|higher",Flags))return true;
        }
        return false;
    }
    internal static string Polish(string s,string value){
        var v=value.Replace("왼쪽 단추","왼쪽 버튼").Replace("오른쪽 단추","오른쪽 버튼").Replace("마우스 오른쪽 버튼을 클릭","우클릭").Replace("마우스 왼쪽 버튼을 클릭","좌클릭");
        if(s.Contains("shoot",StringComparison.OrdinalIgnoreCase) && !Patterns.IsMatch(s,@"camera|photo|film|video",Flags))v=v.Replace("촬영","발사");
        if(s.Contains("god",StringComparison.OrdinalIgnoreCase))v=v.Replace("하나님","신");
        if(Patterns.IsMatch(s,@"\bboss(?:es)?\b",Flags))v=v.Replace("상사가","보스가").Replace("상사를","보스를").Replace("상사","보스").Replace("사장님","보스").Replace("사장이","보스가").Replace("사장","보스");
        if(Patterns.IsMatch(s,@"\bstaff\b",Flags) && !Patterns.IsMatch(s,@"team|employee|member|server|development|hotel",Flags))v=v.Replace("직원이 ","지팡이가 ").Replace("직원은","지팡이는").Replace("직원을","지팡이를").Replace("직원","지팡이");
        if(Patterns.IsMatch(s,@"\b(?:fires?|firing)\b",Flags))v=v.Replace("화재 발생률","발사 속도").Replace("화재 속도","발사 속도").Replace("화재 피해","화염 피해").Replace("화재","화염");
        if(Patterns.IsMatch(s,@"\bhealth\b",Flags) && !Patterns.IsMatch(s,@"mental|feel|eat|food",Flags))v=v.Replace("건강 상태","체력 상태").Replace("건강","체력");
        if(Patterns.IsMatch(s,@"\b(?:inventories|inventory)\b",Flags))v=v.Replace("재고","소지품");
        if(s.Contains("projectile",StringComparison.OrdinalIgnoreCase))v=v.Replace("발사체","투사체");
        if(s.Contains("inventory",StringComparison.OrdinalIgnoreCase))v=v.Replace("인벤토리","소지품").Replace("재고 목록","소지품");
        if(s.Contains("item",StringComparison.OrdinalIgnoreCase))v=v.Replace("이 항목을","이 아이템을").Replace("이 항목은","이 아이템은").Replace("이 물건을","이 아이템을");
        if(s.Contains("damage",StringComparison.OrdinalIgnoreCase))v=v.Replace("손상","피해").Replace("데미지","피해");
        if(s.Contains("craft",StringComparison.OrdinalIgnoreCase))v=v.Replace("공예품","제작품").Replace("공예","제작");
        if(s.Contains("recipe",StringComparison.OrdinalIgnoreCase))v=v.Replace("레시피","제작법");
        if(s.Contains("defense",StringComparison.OrdinalIgnoreCase))v=v.Replace("방위력","방어력");
        return v;
    }
    const string Labels=@"Storage=저장소|Map=지도|Storage System=저장소 시스템|Storage Unit=저장 장치|Recipes=제작법|Recipe=제작법|Recipe Browser=제작법 검색기|Crafting Station=제작대
All networks=모든 네트워크|Network=네트워크|Storage network=저장소 네트워크|Access=접근|Private=비공개|Owner=소유자|Public=공개|Shared=공유|Team=팀|Create Network=네트워크 만들기
Active Skills=액티브 스킬|Active Skill=액티브 스킬|Open Active Skills=액티브 스킬 열기|Skills=스킬|Passive Skills=패시브 스킬|Skill Tree=스킬 트리|Skill Points=스킬 포인트
Place items in nearby chests=주변 상자에 아이템 넣기|Chest Loot Changes=상자 전리품 변경 사항|Loot table will be rolled {0} times=전리품 추첨 횟수 {0}회|Loot=전리품
Ammo Chain=탄약 순서|Add Ammo Chain=탄약 순서 추가|You have no Ammo Chain for now, add one first=등록된 탄약 순서가 없습니다. 먼저 순서를 추가하세요
Click to deactivate=클릭하여 비활성화|Click to activate=클릭하여 활성화|Click to quickly return to the main menu=클릭하여 메인 메뉴로 돌아가기|Show recipes disabled by Mods=모드가 비활성화한 제작법 표시
Showing recipes added by '{0}'='{0}'에서 추가한 제작법 표시|No togglable effects equipped!=장착한 효과 중 전환할 수 있는 효과가 없습니다!|Toggle Favorited Recipes Window=즐겨찾는 제작법 창 전환
{0}% of books found!=책 발견률 {0}%!|No Issues Detected! ✓=문제가 발견되지 않았습니다! ✓|Local Mods (Not From Workshop)=로컬 모드 (창작마당 외부)|Main Menu=메인 메뉴
Eternity Mode is enabled=이터니티 모드가 활성화되었습니다|Eternity Mode is disabled=이터니티 모드가 비활성화되었습니다|Eternity Mode=이터니티 모드|Expert Mode=전문가 모드|Master Mode=마스터 모드
Calamity Style=칼라미티 스타일|Adrenaline=아드레날린|Nanomachines=나노 기계|Rage=분노|Current Charge=현재 충전량|Defense Damage=방어력 피해|Stealth=은신|{0} Mode={0} 모드
Active=활성|Not active=비활성|Revengeance=리벤전스|Death=죽음|Malice=악의|Segments=몸체 마디|Creepers=크리퍼|Hands=손|Arms=팔|Guns=총기|Cannons=대포|Dark Energy=암흑 에너지|Body Parts=신체 부위
Arsenal=무기고|Ascension=승천|Elemental Mastery=원소 숙련도|Crystal Powder=수정 가루|Dodge=회피|Holy Protection=신성한 보호|Ink Bomb=먹물 폭탄|Kill Mode Active=처치 모드 활성화|Kill Mode=처치 모드
Chambered Rounds=장전된 탄환|Oblivion=망각|Stamina=기력|Abyssal Madness=심연의 광기|Panacea=만병통치약|Healing=치유|Scarf=목도리|Warbanner Strength=전쟁 깃발 위력|Cost=비용
Contact=접촉|Summon=소환|Exit=나가기|Communicate=대화|Are you sure?=정말 진행하시겠습니까?|Debuff Resistances=디버프 저항|Heat=열기|Cold=냉기|Sickness=질병|Water=물|Electricity=전기
Weak=취약|Neutral=중립|Resistant=저항|Introduction=소개|Task Complete=임무 완료|Your Origins=당신의 기원|Your Goals=당신의 목표|What is Exotech?=엑소테크란 무엇인가요?|Miracle Matter=기적의 물질
Your Forge=당신의 대장간|Yharim=야림|Dragon Aerie=용의 둥지|Distortion=왜곡|The Plague=역병|Astral Infection=아스트랄 감염|Sulphurous Sea=유황 바다|Disenchant=마법 해제
Enemy Health=적 체력|Boss Health=보스 체력|Boss Damage=보스 피해|Enemy Damage=적 피해|Rogue Critical=로그 치명타 확률|Rogue Bonus Velocity=로그 추가 투사체 속도|Pickaxe Power=곡괭이 성능
Dialogue Box Width=대화 상자 너비|Select Dialogue Style=대화창 스타일 선택|Disable Camera Lock=카메라 고정 해제|Screen Shake Intensity=화면 흔들림 강도|Extra Dialogue Wait Time=대화 추가 대기 시간
Dialogue Text Speed=대화 글자 표시 속도|Disable Elements=원소 시스템 비활성화|Reset Structure Coords=구조물 좌표 초기화|Always On=항상 켜기|Always Off=항상 끄기|All Disabled=모두 비활성화|All Enabled=모두 활성화
Normal=일반|Always=항상|During bossfights=보스전 중|Off=끄기|On=켜기|Disabled=비활성화|Enabled=활성화|Icon Only=아이콘만|Icon and Timer=아이콘 및 타이머|Top=위쪽|Bottom=아래쪽
Keep Chapel=요새 예배당|Tranquil Empyrean=고요한 천상|Turbulent Expanse=격동의 광야|Building Selection=건물 선택|Choose your destination=목적지 선택|Music Box=뮤직 박스|Cooldown=재사용 대기시간
Quest completed!=퀘스트 완료!|Right click=우클릭|Left click=좌클릭|Right-click=우클릭|Left-click=좌클릭|Place a weapon here=여기에 무기를 놓으세요|Deposit All=모두 넣기|Loot All=모두 꺼내기
Left click to show .tmod file=좌클릭으로 .tmod 파일 표시|Alignment=성향|Press any key=아무 키나 누르세요|Cancel=취소|Continue=계속|Back=뒤로|Apply=적용|Confirm=확인|Current=현재
Save and Exit=저장 후 나가기|Loadout=장비 구성|Dash=돌진|Boss Rush=보스 러시|Expert=전문가|Master=마스터|Accessory=장신구|Accessories=장신구|Toggle=전환|Keybinds=키 설정|Crafting=제작
Enemy=적|Boss=보스|Player=플레이어|Health=체력|Mana=마나|Energy=에너지|Shields=보호막|Speed=속도|Velocity=속력|Projectile=투사체|Melee=근접|Ranged=원거리|Rogue=로그|Magic=마법|Summon Damage=소환 피해
Buffs=버프|Debuffs=디버프|Buff=버프|Debuff=디버프|Resistances=저항|Dodge Chance=회피 확률|Defense=방어력|Damage=피해|Loot Table=전리품 목록|Skill=스킬|Mana Cost=마나 소모량|Visual Effects=시각 효과";
}
