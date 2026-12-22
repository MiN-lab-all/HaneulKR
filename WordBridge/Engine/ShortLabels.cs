using System;
using System.Collections.Generic;

namespace WordBridge;

// Recognition is by localization field and complete text, never by blind
// substring substitution. A label like "Present" or "Clear" has several
// valid readings. In dialogue we intentionally defer to the normal engine.
internal static class ShortLabels
{
    const StringComparison CI=StringComparison.OrdinalIgnoreCase;
    static readonly Dictionary<string,string> Tiles=new(StringComparer.OrdinalIgnoreCase) {
        ["Fossil"]="화석",["Column"]="기둥",["Ribs"]="갈비뼈",["Stalagmite"]="석순",
        ["Stalactite"]="종유석",["Basin"]="대야",["Jukebox"]="주크박스",["Sconce"]="벽걸이 등",
        ["Console"]="콘솔",["Display"]="디스플레이",["Screen"]="화면",["Server"]="서버",
        ["Grass"]="잔디",["Anvil"]="모루",["Sunflower"]="해바라기",
        ["Present"]="선물",["Meteorite"]="운석",["Spikes"]="가시",["Cobweb"]="거미줄",
        ["Vine"]="덩굴",["Glass"]="유리",["Obsidian"]="흑요석",["Hellstone"]="지옥석",
        ["Hellforge"]="지옥의 용광로",["Cactus"]="선인장",["Loom"]="베틀",["Weeds"]="잡초",
        ["Thorns"]="가시덤불",["Furniture"]="가구",["Workbench"]="작업대",["Work Bench"]="작업대",
        ["Campfire"]="모닥불",["Chest"]="상자",["Torch"]="횃불",["Lantern"]="등불",["Statue"]="조각상",
        ["Trap"]="함정",["Door"]="문",["Chair"]="의자",["Table"]="탁자",["Candle"]="양초",
        ["Platform"]="플랫폼",["Bookcase"]="책장",["Sawmill"]="제재소",["Keg"]="술통",
        ["Cooking Pot"]="요리 냄비",["Water Candle"]="물 양초",["Tombstone"]="묘비",["Bottle"]="병",
        ["Clay"]="점토",["Mud"]="진흙",["Dirt"]="흙",["Stone"]="돌",["Sand"]="모래",["Snow"]="눈",
        ["Ice"]="얼음",["Wood"]="나무",["Rope"]="밧줄",["Chain"]="사슬",["Lever"]="레버",
        ["Wire"]="전선",["Fallen Star"]="별똥별",["Dye Vat"]="염료통",["Alchemy Table"]="연금술 탁자"
    };
    static readonly Dictionary<string,string> Controls=new(StringComparer.OrdinalIgnoreCase) {
        ["Ingredients"]="재료",["Players:"]="플레이어:",["Password..."]="비밀번호...",
        ["Coordinates"]="좌표",["Weather"]="날씨",["Event"]="이벤트",["MaxHP"]="최대 생명력",
        ["Max HP"]="최대 생명력",["Max Mana"]="최대 마나",["Level"]="레벨",["Settings"]="설정",
        ["Cooldown"]="재사용 대기시간",["Bonuses"]="보너스",["Effects"]="효과",["Duration"]="지속 시간",
        ["Crafting"]="제작",["Materials"]="재료",["Recipes"]="제작법",["Recipe"]="제작법",
        ["Insert Item"]="아이템 넣기",["InsertItem"]="아이템 넣기",["Sort"]="정렬",["Filter"]="필터",
        ["Details"]="자세히 보기",["Preview"]="미리 보기",["Buttons"]="버튼",["Button"]="버튼",
        ["Controls"]="조작",["Reset"]="초기화",["Close"]="닫기",["Confirm"]="확인",["Search"]="검색",
        ["Select"]="선택",["Cancel"]="취소",["Canceled!"]="취소했습니다!",["Cancelled!"]="취소했습니다!",
        ["Enabled"]="켜짐",["Disabled"]="꺼짐",["Visual"]="시각 효과",["Opacity"]="불투명도",
        ["Scale"]="크기",["Layout"]="배치",["Inventory"]="소지품",["Equipment"]="장비",["Accessories"]="장신구",
        ["Storage"]="보관함",["Weapons"]="무기",["Tools"]="도구",["Pets"]="펫",["Mounts"]="탈것",
        ["Minions"]="소환수",["Ammunition"]="탄약",["Furniture"]="가구",["Rarity"]="희귀도",
        ["Animate"]="애니메이션 재생",["Volume"]="음량",["Background"]="배경",["Foreground"]="전경",
        ["Size"]="크기",["Simple"]="간단히",["Fancy"]="장식형",["Compact"]="간략형",["Minimal"]="최소형"
    };
    static readonly Dictionary<string,string> Ammo=new(StringComparer.OrdinalIgnoreCase){
        ["Solution"]="용액",["Gel"]="젤",["Nail"]="못",["Snowball"]="눈덩이",["Stake"]="말뚝",
        ["Ale"]="에일",["Souls"]="영혼",["Infinite"]="무한",["Arrow"]="화살",["Bullet"]="총알",
        ["Rocket"]="로켓",["Dart"]="다트",["Flare"]="조명탄",["Sand"]="모래",["Star"]="별"
    };
    static readonly Dictionary<string,string> Groups=new(StringComparer.OrdinalIgnoreCase){
        ["Phasesaber"]="광선 세이버",["Phaseblade"]="광선검",["Gem"]="보석",["Gems"]="보석",
        ["Butterflies"]="나비",["Rubblemaker"]="잔해 생성기",["Bars"]="주괴",["Ores"]="광석",
        ["Anvils"]="모루",["Torches"]="횃불",["Bottles"]="병",["Herbs"]="약초",["Wings"]="날개"
    };
    internal static string Render(string k,string v)
    {
        if(v.Length is <2 or >20 || k.Contains(".Dialog",CI) || k.Contains(".Chat",CI) ||
           k.Contains(".Lore.",CI) || k.Contains(".NPCs.",CI) || k.Contains(".Players.",CI))return null;
        if(Tiles.TryGetValue(v,out string label) && (k.Contains(".TileNameFallback.",CI) ||
           k.Contains(".Architecture.",CI) || k.Contains(".Tiles.",CI) || k.Contains(".MapObject.",CI)))return label;
        if(Ammo.TryGetValue(v,out label) && (k.Contains(".Ammo",CI)||k.Contains(".Ammunition.",CI)))return label;
        if(Groups.TryGetValue(v,out label) && (k.Contains(".RecipeGroups.",CI)||k.Contains(".CraftingGroups.",CI)))return label;
        if(!Controls.TryGetValue(v,out label))return null;
        if(k.Contains(".UI.",CI) || k.Contains(".GUI.",CI) || k.Contains(".Interface.",CI) ||
           k.Contains(".Config",CI) || k.Contains(".Settings.",CI) || k.Contains(".Filters.",CI) ||
           k.Contains(".Menu.",CI) || k.Contains(".HUD.",CI) || k.Contains(".Buttons.",CI) ||
           k.EndsWith(".Ingredients",CI) || k.EndsWith(".Popup",CI) || k.Contains(".SettingOption.",CI) ||
           k.Contains(".CombatText.",CI) || k.Contains(".UIArmorSetCatalogue.",CI))return label;
        return null;
    }
}
