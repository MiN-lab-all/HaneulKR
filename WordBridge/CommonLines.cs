using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
namespace WordBridge;
internal static class CommonLines {
    static readonly RegexOptions Opt=RegexOptions.None|RegexOptions.CultureInvariant|RegexOptions.IgnoreCase;
    static readonly Regex Music=new(@"^Plays '([^'\r\n].{0,98})' by ([\w][^\r\n]{1,70})$",Opt);
    static readonly Regex Bonus=new(@"^Nearby players get a bonus against: (.{1,70})$",Opt);
    static readonly Regex Press=new(@"^(Press|Hold) (<left>|<right>|\{\d+\}|\[[a-zA-Z0-9_]{2,32}\])(?: to (.+?))?([.!]?)$",Opt);
    static readonly Regex Ammo=new(@"^(?:Grants a )?(\{[0-9]+\}|[0-9.]+)% chance to (?:not consume|save) (ammo|arrows|bullets|rockets)(\.?)$",Opt);
    static readonly Regex Cost=new(@"^Uses (.+?) (?:as|for) (?:ammo|ammunition)(\.?)$",Opt);
    static readonly Dictionary<string,string> Common=new(StringComparer.OrdinalIgnoreCase) {
        ["Reach: {0} tiles"]="사거리: {0}칸",["Launch Velocity: {1}"]="발사 속도: {1}",["Reelback Velocity: {2}"]="회수 속도: {2}",["Pull Velocity: {3}"]="끌려가는 속도: {3}",
        ["Speed: {1}"]="속도: {1}",["Duration: {2} seconds"]="지속 시간: {2}초",["Infinite throw duration"]="투척 시간 무제한",
        ["Explodes on enemy hits"]="적에게 적중하면 폭발합니다",["Fires feathers when enemies are near"]="주변에 적이 있으면 깃털을 발사합니다",
        ["Fires homing blood when enemies are near"]="주변에 적이 있으면 적을 추적하는 핏방울을 발사합니다",
        ["Consumes gel"]="젤을 소모합니다",["Consumes Gel"]="젤을 소모합니다",["Uses gel as ammo"]="젤을 탄약으로 사용합니다",["Surface Marble"]="지상의 대리석",["Spread Angle"]="분산 각도",
        ["Got it"]="확인",["Ruined Kingdom"]="폐허가 된 왕국",["Auto Fisher"]="자동 낚시 장치",["Auto Fishing"]="자동 낚시",
        ["Explodes when stepped on"]="밟으면 폭발합니다",["Magic Storage audit log will be cleared..."]="Magic Storage 감사 기록이 삭제됩니다…",
        ["{0} more until completion"]="완료까지 {0}개 남음",["No damage"]="피해 없음",["Left mouse button"]="마우스 왼쪽 버튼",["Right mouse button"]="마우스 오른쪽 버튼",
        ["Call Draedon"]="드레이돈 호출",["Setting god killing traps"]="신을 죽이는 함정 설치 중",["Rain locked"]="비 상태 고정",
        ["Max Speed: {0} mph"]="최고 속도: {0} mph",["Make all the buffs stay active after death"]="사망 후에도 모든 버프를 유지합니다",
        ["'Great for impersonating devs!'"]="'개발자 흉내를 내기에 딱 좋다!'",["'Great for impersonating a zombified corpse!'"]="'좀비 흉내를 내기에 딱 좋다!'",
        ["Changes your voice"]="목소리가 바뀝니다",["Weapon Override Management"]="무기 변경 설정 관리",["Melee damage"]="근접 피해",
        ["Decreases target's defense and drains life"]="대상의 방어력을 낮추고 체력을 흡수합니다",["Functions as a normal anvil"]="일반 모루처럼 사용할 수 있습니다",
        ["Combined Stations (Final Tier)"]="통합 제작대 (최종 단계)",["{0} is destroyed!"]="{0} 파괴됨!",["Set to true to restore damage to vanilla value."]="켜면 피해량이 기본 게임의 수치로 돌아갑니다.",
        ["Press Up/Down to adjust the spine curvature"]="위 또는 아래 키를 눌러 척추의 휘어진 정도를 조절합니다",
        ["Places down a decorative scourge fossil"]="장식용 스커지 화석을 설치합니다",
        ["A witch's staff that shoots enchanting spark projectiles"]="매혹적인 불꽃을 발사하는 마녀의 지팡이",
        ["Greatly increases Lost Girl spawn rates"]="길 잃은 소녀의 출현 확률이 크게 증가합니다",
        ["Used to open a locked chest in an ancient structure"]="고대 구조물에 있는 잠긴 상자를 여는 데 사용됩니다",
        ["Unlocks a chest in the Blazing Bastion"]="불타는 요새의 상자를 엽니다",
        ["Splits into five homing bolts when near a target"]="대상에 접근하면 다섯 발의 유도탄으로 분열합니다",
        ["Chain lightning leaps between up to four foes"]="연쇄 번개가 최대 네 명의 적에게 옮겨 갑니다",
        ["Summons a ventriloquist's hand to control you"]="플레이어를 조종하는 복화술사의 손을 소환합니다",
        ["Falling below {0}% health temporarily increases whip and minion speed by {1}%"]="체력이 {0}% 아래로 떨어지면 일시적으로 채찍과 소환수의 속도가 {1}% 증가합니다",
        ["Used to craft cosmetic items"]="치장용 아이템 제작에 사용됩니다",["Cannot be used during boss fights"]="보스전 중에는 사용할 수 없습니다",
        ["No enemies nearby"]="주변에 적이 없습니다",["The icon pack to use for tools"]="도구에 사용할 아이콘 팩",
        ["Can be placed"]="설치 가능",["Material"]="재료",["Not consumable"]="소모되지 않음",["Consumable"]="소모품",
        ["Right click to open"]="우클릭하여 열기",["Right-click to open"]="우클릭하여 열기",["Right click to use"]="우클릭하여 사용",
        ["Left click to use"]="좌클릭하여 사용",["Double tap down"]="아래 키 두 번 누르기",["Does not stack"]="중첩되지 않습니다",
        ["Only usable during the day"]="낮에만 사용할 수 있습니다",["Can only be used at night"]="밤에만 사용할 수 있습니다",
        ["Can only be used during the day"]="낮에만 사용할 수 있습니다",["Cannot be used during the day"]="낮에는 사용할 수 없습니다",
        ["Can only be used once"]="한 번만 사용할 수 있습니다",["Can be used infinitely"]="횟수 제한 없이 사용할 수 있습니다",
        ["Can be used in water"]="물속에서 사용할 수 있습니다",["Cannot be used in water"]="물속에서 사용할 수 없습니다"
    };
    internal static string Find(string raw) {
        if(raw.Length<2||raw.Length>225||raw.Contains('\n'))return null;
        string s=raw.Trim();
        if(s.Length<2)return null;
        string Keep(string k)=>s.Length==raw.Length?k:raw[..(raw.Length-raw.TrimStart().Length)]+k+raw[raw.TrimEnd().Length..];
        if(Common.TryGetValue(s,out var word))return Keep(word);
        if(s.Contains(' ') && LineBook.Map.TryGetValue(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s))),out var t))return Keep(t);
        var m=Bonus.Match(s);
        if(m.Success){
            string target=m.Groups[1].Value;
            return Keep("주변 플레이어가 다음 적을 상대할 때 강화됩니다: "+(GameTerms.Translate("Mods.WordBridge.NPCs.Target.DisplayName",target)??target));
        }
        m=Music.Match(s);
        if(m.Success)return Keep("재생 곡 '"+m.Groups[1].Value+"' / "+m.Groups[2].Value);
        m=Ammo.Match(s);
        if(m.Success){
            string what=m.Groups[2].Value.ToLowerInvariant() switch{"bullets"=>"총알을","arrows"=>"화살을","rockets"=>"로켓을",_=>"탄약을"};
            return Keep(m.Groups[1].Value+"% 확률로 "+what+" 소모하지 않습니다"+m.Groups[3].Value);
        }
        m=Cost.Match(s);
        if(m.Success){
            string material=m.Groups[1].Value.ToLowerInvariant() switch{"gel"=>"젤","lava cream"=>"용암 크림","coins"=>"동전","mana"=>"마나","arrows"=>"화살","bullets"=>"총알","rockets"=>"로켓","stars"=>"별","fallen stars"=>"별똥별","sand"=>"모래","wood"=>"나무","darts"=>"다트",_=>null};
            if(material!=null)return Keep("사용 탄약: "+material+m.Groups[2].Value);
        }
        m=Press.Match(s);
        if(m.Success){
            string action=m.Groups[3].Value.ToLowerInvariant() switch{
                "toggle"=>"전환","activate"=>"활성화","deactivate"=>"비활성화","use"=>"사용","cancel"=>"취소","confirm"=>"확인","dash"=>"돌진",
                "open"=>"열기","close"=>"닫기","shoot" or "fire"=>"발사","reload"=>"재장전","change modes" or "switch modes"=>"모드 변경",
                "attack"=>"공격","summon"=>"소환","teleport"=>"순간이동","jump"=>"점프","interact"=>"상호작용","dodge"=>"회피",""=> "","parry"=>"받아넘기기",_=>null};
            if(action!=null)return Keep(m.Groups[2].Value+(m.Groups[1].Value.Equals("Press",StringComparison.OrdinalIgnoreCase)?" 누르기":" 길게 누르기")+(action.Length>0?" — "+action:"")+m.Groups[4].Value);
        }
        return null;
    }
}
