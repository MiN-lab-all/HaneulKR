using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
namespace HaneulKR;

// Formatting tokens are kept outside model-generated prose. Never send player text to this parser.
internal static class ContextKorean {
    static readonly RegexOptions O=RegexOptions.CultureInvariant|Patterns.Compile;
    static readonly Regex Proper=new(@"^(?:(?:The|An|A|an|a|the) )?(?:[A-Z][a-zA-Z'-]*|[0-9]+)(?: (?:of |the |and |of the )?(?:[A-Z][a-zA-Z'-]*|[0-9]+)){0,5}$",O);
    static readonly Regex Entity=new(@"^(?<op>summons?|spawns?|summoning|transforms? into|defeat|defeating|after defeating|before defeating|upon defeating|after killing|dropped by|drops from|obtained from|sold by|purchased from|crafted at|crafted from|crafted with|requires|contains|used to craft|used to summon|opens?|unlocks?|grants immunity to|immune to|immunity to|inflicts?|grants?|converts? into|apply|gives? you|catch|find) (?:the |an? )?(?<who>.+?)(?<tail> to fight for you| to fight by your side| to assist you| to follow you| to protect you| that follows you| that fights for you| that attacks enemies| that protects you| after hardmode| in hardmode|, in hardmode| at night| during the day| on hit| when equipped| on enemies| debuff| buff)?$",O|RegexOptions.IgnoreCase);
    static readonly Regex Cmd=new(@"^(?:(?<mode>Press|Hold|Holding|Pressing|Release|Tap|Double tap|Use|Click|Releasing) )?(?<key><left>|<right>|\[[A-Z][A-Z0-9_]+\]|\{\d+\}|(?:right|left)[ -]click|Shift|Alt|Ctrl)(?: (?:to|will)|[:,]) (?<action>[a-zA-Z][^<>]{2,105})$",O|RegexOptions.IgnoreCase);
    static readonly Regex Tagged=new(@"^(?:\{\d+\}|\[(?:cebuff|cbuffplr|cbuff|i|npc|item|i/[a-zA-Z0-9]+):[a-zA-Z0-9_./-]+\])$",O);
    static readonly Regex Expose=new(@"^(?<head>Press|Hold|Holding|Pressing|Releasing|Release|Double tap) (?<key><left>|<right>|\[[A-Z][A-Z0-9_]+\]|\{\d+\})$",O|RegexOptions.IgnoreCase);
    static readonly Regex Results=new(@"^(?:after |once )?(?:the )?(.+?) (?:is|has been|was) (defeated|slain|killed|destroyed|unlocked|enabled|disabled)$",O|RegexOptions.IgnoreCase);
    static readonly Regex Starts=new(@"^(?<when>When you are hit|When you take damage|When hit|On hit|When struck|Upon being hit|After being hit|On critical hit|While equipped|When enabled|When disabled|If enabled|If disabled|When you hit an enemy|After taking damage|When used|If you are hit|Upon hitting an enemy|On enemy hit|On kill|Hitting an enemy|At night|During the day), (?<effect>.{5,142})$",O|RegexOptions.IgnoreCase);
    static readonly Regex KeyValue=new(@"^(?<head>damage|crit chance|critical strike chance|duration|mana|ammo|health|type|mode|distance|range|cooldown|defense|level|speed|cost|price|time left|amount|capacity|progress|total|power|energy|charge|stored|status|count|current|bonus|value|quantity|damage reduction|dps|knockback|rarity|owner|players?|tier|score|time|radius|width|height|size|remaining|stacks?|version|difficulty|boss|item|target|key|material|source|value|effect|page|wave|stage|phase)(?<sep>:? +)(?<value>(?:\{[A-Za-z_0-9:.-]+\}|[+-]?\d+(?:\.\d+)?)(?: ?/ ?(?:\{[A-Za-z_0-9:.-]+\}|\d+))?%?)(?<end> seconds?| minutes?| hours?| tiles?| blocks?| stacks?| coins?|x|s)?$",O|RegexOptions.IgnoreCase);
    static readonly Dictionary<string,string> UI=new(StringComparer.OrdinalIgnoreCase);
    static ContextKorean(){
        const string pairs=@"Completed=완료|Not completed=미완료|Unknown=알 수 없음|Failure=실패|Success=성공|Problem=문제|Previous=이전|Reset to default=기본값으로 초기화|Click here=여기를 클릭|Saved=저장됨|Loaded=불러옴|Failed=실패|Warning=경고|Return=돌아가기|Material=재료|Materials=재료|Stat Sheet=능력치 표|Ammo Chain=탄약 순서|Auto Crafter=자동 제작기|Shimmerable from=쉬머 변환 재료|No recipe macthes the conditions=조건에 맞는 제작법이 없습니다|No recipe matches the conditions=조건에 맞는 제작법이 없습니다|Enable=활성화|Disable=비활성화|Details=세부 정보|Miscellaneous=기타|Misc=기타|Common=일반|Legendary=전설|Controls=조작|Settings=설정|Close=닫기|Confirm=확인|Inventory=소지품|Chest=상자|Chests=상자|Apply changes=변경 사항 적용|Select all=모두 선택|Deselect all=선택 모두 해제|Clear all=모두 지우기|Yes=예|No=아니요|Always=항상|Never=사용 안 함|On=켜짐|Off=꺼짐|Both=둘 다|Right=오른쪽|Left=왼쪽|RMB=마우스 오른쪽 버튼|LMB=마우스 왼쪽 버튼|Instructions=안내|Select=선택|Exit=나가기|Interface=인터페이스|Filter=필터|Sort=정렬|Enabled=활성화|Disabled=비활성화|Max=최대|Min=최소|Default=기본값|New=신규|Options=옵션|Empty=비어 있음|Current=현재|Back=뒤로|Stack=중첩|Stacks=중첩|Level=레벨|Time left=남은 시간|Time=시간|Amount=수량|Value=값|Status=상태|Player=플레이어|Players=플레이어|Owner=소유자|Distance=거리|Type=유형|Count=개수|Capacity=용량|Quantity=수량|Tier=등급|Score=점수|Total=합계|Source=출처|Power=위력|Charge=충전량|Stored=저장량|Page=페이지|Wave=웨이브|Stage=단계|Phase=단계|Key=키|Version=버전|Remaining=남은 수량|Progress=진행도|Item=아이템|Target=대상|Bonus=보너스|Energy=에너지|Rarity=희귀도|Knockback=넉백|Price=가격|Cost=비용|Effect=효과|Width=너비|Height=높이|Size=크기|Radius=반경|Difficulty=난이도|DPS=초당 피해량|NPCs=NPC 목록|Events=이벤트|Bosses=보스|Names=이름|Use=사용|Ready=준비 완료|Unlimited=무제한|Standard=표준|Custom=사용자 지정|Manual=수동|Automatic=자동|Locked=잠김|Unlocked=잠금 해제됨|Stats=능력치|Normal=일반|Permanent=영구|Combinations=조합|Statistic=통계|Statistics=통계|Connection=연결|Other=기타|Everything=전체|General=일반|Advanced=고급|Favorites=즐겨찾기|Zoom=확대/축소|Click=클릭|Attack=공격|Activate=활성화|Buy=구매|Sell=판매|Reward=보상|Rewards=보상|Quests=퀘스트|Shop=상점|Help=도움말|Cancel=취소|Craft=제작|Clear=지우기|Reset=초기화|Reload=다시 불러오기|Apply=적용|Accept=수락|Decline=거절|Exit menu=메뉴 닫기";
        foreach(string pair in pairs.Split('|')){int i=pair.IndexOf('=');UI[pair[..i]]=pair[(i+1)..];}
    }
    static readonly Regex UiKey=new(@"\.(?:UI|Menus?|GUI|Controls|Configs|Settings|Interface|Buttons?|Tabs|Options|Windows?|Shop|Filters?|Sorting|Keybinds|PlayerStats|Labels|DialogOptions|Toolbars?|Panels?|QuestUI|Storage|ChatButtons?)\.|\.(?:Label|ButtonText|Title)$",O|RegexOptions.IgnoreCase);
    internal static string Label(string k,string text){
        if(text.Contains("captain",StringComparison.OrdinalIgnoreCase) && SituationKorean.Speaker(k,text) is string spoken)return spoken;
        if(text.Length>90||text.Contains('\n')||!UiKey.IsMatch(k))return null;
        string core=text.Trim().TrimEnd(':','.','!').Trim('(',')');
        if(core.Length==0 || !UI.TryGetValue(core,out string result))return SituationKorean.Label(text);
        return text.Replace(core,result,StringComparison.Ordinal);
    }
    static string Name(string s){
        if(Tagged.IsMatch(s))return s;
        if(!Proper.IsMatch(s)||s is "You" or "It" or "Your" or "Me" or "I" or "My")return null;
        string name=GameTerms.Translate("Mods.HaneulKR.NPCs.Subject.DisplayName",s)??Phrasebook.Short(s);
        return name??(s.Length>=3&&s.Length<=50&&Patterns.IsMatch(s,"[a-z]")?s:null);
    }
    internal static string Noun(string x)=> Name(x);
    static readonly Regex Storage=new(@"^(?:(?<side>left|right)[ -]click to |click to )?(?<verb>take out|withdraw|retrieve|deposit|store|craft|buy|sell|delete|destroy|discard|transfer|move|split|quick stack|restock)(?: (?<n>all|one|a|an|[0-9]+|\{[a-zA-Z0-9_.:]+\}))? (?<kind>items?|materials?|coins?|potions?|weapons?|arrows?|stacks?|blocks?|ammunition|ammo)(?: (?<dir>from|to|in|into) (?:a |the |your )?(?<target>storage|chests?|inventory|backpack|bank))?$",O|RegexOptions.IgnoreCase);
    static string Transaction(string s){
        var m=Storage.Match(s);
        if(!m.Success)return null;
        string lead=m.Groups["side"].Value.ToLowerInvariant() switch{"left"=>"좌클릭으로 ","right"=>"우클릭으로 ",_=>s.StartsWith("Click ",StringComparison.OrdinalIgnoreCase)?"클릭하여 ":""};
        string act=m.Groups["verb"].Value.ToLowerInvariant() switch{
            "take out" or "withdraw" or "retrieve"=>"꺼내기","deposit" or "store"=>"보관","craft"=>"제작","buy"=>"구매","sell"=>"판매",
            "delete"=>"삭제","destroy"=>"파괴","discard"=>"버리기","transfer" or "move"=>"이동","split"=>"나누기","restock"=>"보충",_=>"빠른 정리"};
        string kind=m.Groups["kind"].Value.ToLowerInvariant().TrimEnd('s') switch {
            "material"=>"재료","coin"=>"동전","potion"=>"물약","weapon"=>"무기","arrow"=>"화살","stack"=>"묶음","block"=>"블록","ammo" or "ammunition"=>"탄약",_=>"아이템"};
        string n=m.Groups["n"].Value;
        string num=n.ToLowerInvariant() switch {""=>"","one" or "a" or "an"=>" 한 개","all"=>" 모두",_=>" "+n+"개"};
        string where=m.Groups["target"].Value.ToLowerInvariant() switch {"chest" or "chests"=>"상자","storage"=>"저장소","inventory"=>"소지품","backpack"=>"가방","bank"=>"금고",_=>""};
        return lead+(where==""?"":where+(m.Groups["dir"].Value.ToLowerInvariant()=="from"?"에서 ":"에 "))+kind+num+" "+act;
    }
    static readonly Regex Failed=new(@"^(?:(?<user>\{[A-Za-z0-9_]+\}) )?(?:failed to|could not|couldn't|cannot|can't|unable to) (?<v>repair|craft|use|open|place|save|load|remove|sell|buy|summon|find|equip|create|upgrade|reforge|unlock|break|retrieve|deposit|withdraw|store|transfer|move) (?<obj>\{[A-Za-z0-9_]+\})$",O|RegexOptions.IgnoreCase);
    static readonly Regex Trail=new(@"^leaves? a trail of (?<what>mushrooms|fire|flames|ice|smoke|blood|sparks|poison|stars|flowers|clouds|slime|water) (?:in your wake|behind you)$",O|RegexOptions.IgnoreCase);
    static string Korean(string s){
        var error=Failed.Match(s);
        if(error.Success){
            string failedAction=error.Groups["v"].Value.ToLowerInvariant() switch{
                "repair"=>"수리","craft"=>"제작","use"=>"사용","open"=>"열기","place"=>"설치","save"=>"저장","load"=>"불러오기","remove"=>"제거","sell"=>"판매","buy"=>"구매","summon"=>"소환","find"=>"찾기","equip"=>"장착","create"=>"생성","upgrade"=>"강화","reforge"=>"재련","unlock"=>"잠금 해제","break"=>"파괴","retrieve" or "withdraw"=>"꺼내기","store" or "deposit"=>"보관",_=>"이동"};
            string fail=Patterns.IsMatch(s,@"\b(?:failed to|could not|couldn't)\b",O)?"에 실패했습니다":" 불가";
            return (error.Groups["user"].Success?error.Groups["user"].Value+" 님이 ":"")+error.Groups["obj"].Value+" "+failedAction+fail;
        }
        var trail=Trail.Match(s);
        if(trail.Success)return "지나간 자리에 "+(trail.Groups["what"].Value.ToLowerInvariant() switch {
          "mushrooms"=>"버섯이 자라납니다","fire" or "flames"=>"불길이 남습니다","ice"=>"얼음이 남습니다","smoke"=>"연기가 남습니다","blood"=>"핏자국이 남습니다","sparks"=>"불꽃이 남습니다","poison"=>"독이 남습니다","stars"=>"별이 남습니다","flowers"=>"꽃이 피어납니다","clouds"=>"구름이 남습니다","slime"=>"점액이 남습니다",_=>"물이 남습니다"});

        if(Transaction(s) is string move)return move;
        Match m=KeyValue.Match(s);
        if(m.Success){
            string word=m.Groups["head"].Value;
            string ko=UI.GetValueOrDefault(word)??StatTemplates.Metric(word)??Phrasebook.Short(word);
            if(ko!=null)return ko+m.Groups["sep"].Value+m.Groups["value"].Value+(m.Groups["end"].Value.Trim().ToLowerInvariant() switch {
                "second" or "seconds" or "s"=>"초","minute" or "minutes"=>"분","hour" or "hours"=>"시간","tile" or "tiles" or "block" or "blocks"=>"칸","stack" or "stacks"=>"중첩","coin" or "coins"=>"코인","x"=>"배",_=>""});
        }
        m=Expose.Match(s);
        if(m.Success)return CombatLanguage.KeyText(m.Groups["key"].Value,m.Groups["head"].Value);
        m=Results.Match(s);
        if(m.Success && Name(m.Groups[1].Value) is string obj){
            string result=m.Groups[2].Value.ToLowerInvariant() switch{"enabled"=>"활성화","disabled"=>"비활성화","destroyed"=>"파괴","unlocked"=>"해금",_=>"처치"};
            return obj+" "+result+(s.StartsWith("after ",StringComparison.OrdinalIgnoreCase)||s.StartsWith("once ",StringComparison.OrdinalIgnoreCase)?" 후":" 완료");
        }
        m=Entity.Match(s);
        if(!m.Success || Name(m.Groups["who"].Value) is not string name)return null;
        string tail=m.Groups["tail"].Value.ToLowerInvariant();
        string extra=tail switch {
            " to fight for you" or " to fight by your side" or " that fights for you"=>"함께 싸우는 "," to assist you"=>"전투를 돕는 ",
            " to follow you" or " that follows you"=>"플레이어를 따라다니는 "," to protect you" or " that protects you"=>"플레이어를 지키는 ",
            " that attacks enemies"=>"적을 공격하는 "," after hardmode"=>"하드모드 이후 "," in hardmode" or ", in hardmode"=>"하드모드에서 ",
            " at night"=>"밤에 "," during the day"=>"낮에 "," on hit"=>"적중 시 "," on enemies"=>"적에게 "," when equipped"=>"장착 시 ",_=>""};
        string op=m.Groups["op"].Value.ToLowerInvariant();
        string status=tail==" debuff"?" 디버프":tail==" buff"?" 버프":"";
        if(tail.StartsWith(" to ")||tail.StartsWith(" that "))if(!op.StartsWith("summon")&&!op.StartsWith("spawn"))return null;
        string action=op switch{
            "summon" or "summons" or "summoning"=>" 소환","spawn" or "spawns"=>" 생성","defeat" or "defeating"=>" 처치",
            "after defeating" or "after killing"=>" 처치 후","before defeating"=>" 처치 전","upon defeating"=>" 처치 시",
            "used to summon"=>" 소환에 사용","used to craft"=>" 제작에 사용","grants immunity to" or "immune to" or "immunity to"=>" 면역",
            "inflict" or "inflicts" or "apply" or "gives you" or "grant" or "grants"=>" 부여","open" or "opens"=>" 열기",
            "unlock" or "unlocks"=>" 해금","requires"=>" 필요","contains"=>" 포함","catch"=>" 포획","find"=>" 찾기",_=>null};
        if(action==null)return op switch{
            "dropped by" or "drops from"=>extra+"획득처: "+name,"sold by" or "purchased from"=>extra+"판매 NPC: "+name,
            "obtained from"=>extra+"획득처: "+name,"crafted at"=>extra+"제작 시설: "+name,"crafted from" or "crafted with"=>extra+"제작 재료: "+name,
            "turns into" or "transforms into" or "transform into" or "convert into" or "converts into"=>extra+"변환 결과: "+name,_=>null};
        return extra+name+status+action;
    }
    internal static string Phrase(string raw) {
        if(raw.Length is <4 or >200 || !raw.Contains(' ') || raw.Contains('\n'))return null;
        string core=raw.Trim().TrimEnd('.','!');
        if(core.Length<3)return null;
        string ko=Korean(core);
        if(ko==null)return null;
        int i=raw.Length-raw.TrimStart().Length;
        return raw[..i]+ko+raw[(i+core.Length)..];
    }
    internal static bool Split(string s,out string prefix,out string body) {
        prefix=body=null;
        if(s.Length<7 || s.Length>172 || s.Contains('\n'))return false;
        var key=Cmd.Match(s);
        if(key.Success) {
            prefix=CombatLanguage.KeyText(key.Groups["key"].Value,key.Groups["mode"].Value)+" — ";
            body=key.Groups["action"].Value;return true;
        }
        var parts=Starts.Match(s);
        if(!parts.Success)return false;
        body=parts.Groups["effect"].Value;
        prefix=parts.Groups["when"].Value.ToLowerInvariant() switch{
            "when you hit an enemy" or "upon hitting an enemy" or "hitting an enemy" or "on enemy hit" or "on hit"=>"적중 시 ",
            "when enabled" or "if enabled"=>"켰을 때 ","when disabled" or "if disabled"=>"껐을 때 ",
            "after being hit" or "after taking damage"=>"피격 후 ","while equipped"=>"장착 중 ","when used"=>"사용 시 ",
            "on critical hit"=>"치명타 적중 시 ","at night"=>"밤에 ","during the day"=>"낮에 ","on kill"=>"적 처치 시 ",_=>"피격 시 "};
        return true;
    }
}
