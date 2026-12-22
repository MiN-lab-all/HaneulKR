using System;
using System.Text.RegularExpressions;

namespace WordBridge;

// Bind the person allowed to act before interpreting the object of the action.
// "Only A may do X" does not mean "A may only do X".
internal static class PanelAction
{
    const RegexOptions R=RegexOptions.CultureInvariant|RegexOptions.IgnoreCase|RegexOptions.ExplicitCapture;
    const StringComparison CI=StringComparison.OrdinalIgnoreCase;
    // Match the complete action, never a received invitation or a negated instruction.
    const string Invitee=@"(?:@[A-Za-z_][A-Za-z0-9_]{0,31}|\{(?:\d{1,2}|[A-Za-z_][A-Za-z0-9_]{0,31})\}|%s)";
    static readonly Regex Invitation=new(@"\Ainvite (?<target>"+Invitee+@"|\[c/[a-f0-9]{6}:"+Invitee+@"\]) to (?:join )?(?:the |your |our )?(?<group>party|team|group)[.!]?\z",R);
    // A titled dependency in a short UI prompt is a name. Keep it searchable.
    static readonly Regex RequiredMod=new(@"\A[Ii]nstall (?<mod>[A-Z][A-Za-z0-9_'-]{1,31}(?: [A-Z][A-Za-z0-9_'-]{0,31}){0,5}) to use(?: this (?:feature|option))?[.!]?\z",RegexOptions.CultureInvariant);
    static readonly Regex Owner=new(@"\AOnly (?:the |an? )?(?<actor>server owner|server admin|server admins|server host|owner|owners|host|admins?|administrators?|team leader|team members|moderators?|party leader|creator) "+
        @"(?:can|may) (?<op>create|rename|edit|change|use|remove|delete|move|open|close|save|load|share|reset|update|enable|disable|access|toggle|copy|view) "+
        @"(?:(?<det>a|an|this|the|these|that) )?(?:(?<state>shared|locked|private|public|custom|global) )?"+
        @"(?<thing>settings?|server settings?|world settings?|presets?|profiles?|items?|chests?|containers?|doors?|options?|weapons?|tools?|menus?|loadouts?|permissions?|map|world|configuration|filters?|buttons?|switches?|mechanisms?|storage|storage units?|files?|rules?)\.?\z",R);
    static readonly Regex Camera=new(@"\A(?<op>follow|center (?:the )?camera on|lock (?:the )?camera (?:to|on)|focus (?:the )?camera on) (?:the )?(?:(?<sort>nearest|closest|farthest|furthest|selected|current) )?"+
        @"(?:(?<attr>moving|visible|living|dead|active|hostile|friendly|stationary|injured) )?"+
        @"(?<type>player|pet|projectile|npc|enemy|ally|boss|target|monster|minion|teammate|creature|object)\.?\z",R);
    static string Object(string token)
    {
        string subject=token.ToLowerInvariant();
        if(subject.EndsWith("switches",StringComparison.Ordinal))return "스위치";
        if(subject.EndsWith('s'))subject=subject[..^1];
        return subject switch{
            "setting"=>"설정","server setting"=>"서버 설정","world setting"=>"월드 설정","preset"=>"프리셋",
            "profile"=>"프로필","item"=>"아이템","chest"=>"상자","container"=>"보관함","door"=>"문",
            "option"=>"옵션","weapon"=>"무기","tool"=>"도구","menu"=>"메뉴","loadout"=>"장비 세트",
            "permission"=>"권한","map"=>"지도","world"=>"월드","configuration"=>"환경 설정","filter"=>"필터",
            "button"=>"버튼","switch"=>"스위치","mechanism"=>"장치","storage"=>"저장소","storage unit"=>"저장 장치",
            "file"=>"파일","rule"=>"규칙",_=>null};
    }
    static string Direct(string text)=>text+((text[^1]-'가')%28==0?"를 ":"을 ");
    static string Permission(GroupCollection g)
    {
        string who=g["actor"].Value.ToLowerInvariant() switch{
            "server owner"=>"서버 소유자","server admin" or "server admins"=>"서버 관리자","server host"=>"서버 호스트",
            "owner" or "owners"=>"소유자","host"=>"호스트","admin" or "admins" or "administrator" or "administrators"=>"관리자",
            "team leader"=>"팀장","team members"=>"팀원","moderator" or "moderators"=>"운영자","party leader"=>"파티장",
            "creator"=>"제작자",_=>null};
        string obj=Object(g["thing"].Value);
        if(obj==null||who==null)return null;
        string modifier=g["state"].Value.ToLowerInvariant() switch{
            "shared"=>"공유 ","locked"=>"잠긴 ","private"=>"비공개 ","public"=>"공개 ",
            "custom"=>"사용자 지정 ","global"=>"전역 ",_=>""};
        string det=g["det"].Value.ToLowerInvariant() switch{"this" or "these"=>"이 ","that"=>"해당 ",_=>""};
        obj=det+modifier+obj;
        string act=g["op"].Value.ToLowerInvariant() switch{
            "create"=>Direct(obj)+"만들","rename"=>obj+"의 이름을 변경할","edit"=>Direct(obj)+"편집할",
            "change"=>Direct(obj)+"변경할","use"=>Direct(obj)+"사용할","remove"=>Direct(obj)+"제거할",
            "delete"=>Direct(obj)+"삭제할","move"=>Direct(obj)+"옮길","open"=>Direct(obj)+"열",
            "close"=>Direct(obj)+"닫을","save"=>Direct(obj)+"저장할","load"=>Direct(obj)+"불러올",
            "share"=>Direct(obj)+"공유할","reset"=>Direct(obj)+"초기화할","update"=>Direct(obj)+"업데이트할",
            "enable"=>Direct(obj)+"활성화할","disable"=>Direct(obj)+"비활성화할","access"=>obj+"에 접근할",
            "toggle"=>Direct(obj)+"켜거나 끌","copy"=>Direct(obj)+"복사할","view"=>Direct(obj)+"볼",_=>null};
        return act==null?null:who+"만 "+act+" 수 있습니다.";
    }
    static string Target(GroupCollection g)
    {
        string who=g["type"].Value.ToLowerInvariant() switch{
            "player"=>"플레이어","pet"=>"펫","projectile"=>"투사체","npc"=>"NPC","enemy"=>"적","ally"=>"아군",
            "boss"=>"보스","target"=>"대상","monster"=>"몬스터","minion"=>"소환수","teammate"=>"팀원",
            "creature"=>"생물","object"=>"개체",_=>null};
        if(who==null)return null;
        string action=g["attr"].Value.ToLowerInvariant() switch{
            "moving"=>"움직이는 ","stationary"=>"움직이지 않는 ","visible"=>"보이는 ","active"=>"활성 상태인 ",
            "living"=>"살아 있는 ","dead"=>"사망한 ","hostile"=>"적대적인 ","friendly"=>"우호적인 ",
            "injured"=>"부상당한 ",_=>""};
        string location=g["sort"].Value.ToLowerInvariant() switch{
            "nearest" or "closest"=>"가장 가까운 ","farthest" or "furthest"=>"가장 먼 ",
            "selected"=>"선택한 ","current"=>"현재 ",_=>""};
        string obj=action+location+who;
        if(location!=""&&action!=""&&location.StartsWith("가장 ",StringComparison.Ordinal))obj=action+who+" 중 "+location+"대상";
        string op=g["op"].Value;
        if(op.Equals("follow",CI))return obj+(obj.EndsWith("NPC",StringComparison.Ordinal)?"를":(obj[^1]-'가')%28==0?"를":"을")+" 따라갑니다.";
        if(op.StartsWith("lock",CI))return obj+"에 카메라를 고정합니다.";
        if(op.StartsWith("center",CI))return obj+((obj[^1]-'가')%28==0||obj.EndsWith("NPC",StringComparison.Ordinal)?"가":"이")+" 화면 중앙에 오도록 카메라를 옮깁니다.";
        return obj+"에 카메라 초점을 맞춥니다.";
    }
    const string Noun=@"(?<what>items?|food items?|equipment|accessor(?:y|ies)|weapons?|chests?|potions?|tools?|recipes?|entries|entry|blocks?|ingredients?|markers?|waypoints?|signs?|locations?|pylons?|targets?|players?|enemies|inventory slots?|inventory items?|tokens?|presets?|maps?|profiles?|loadouts?|tabs?|filters?|fishing spots?|destinations?|torches|statues?|portals?|pets?|mounts?)";
    static readonly Regex ModifiedClick=new(@"\A(?<modifier>Shift|Ctrl|Alt)(?:-| )(?<click>click|left-click|right-click) (?:an? |the |this |your )?"+Noun+
        @" to (?<operation>add|move|send|transfer|copy|remove) (?:it|them) (?:to|from|into) (?:(?:your|the|this) )?(?<where>inventory|favorites|favourites|chest|storage|crafting queue|queue|shopping list|meal plan|hotbar|trash|list|filter|map|quick slots?|loadout|recipe list)\.?\z",R);
    static readonly Regex NextOption=new(@"\A(?:(?:press|use) (?<key>Shift|Ctrl|Alt|Tab|Esc|Space|Enter|Spacebar|[a-zA-Z]|\{[A-Za-z_0-9]+\})|(?<assign>bind|assign) a key) to (?<cycle>cycle through|switch between|scroll through|toggle between) (?:(?:the|your) )?(?<attr>active |nearby |visible |saved |available |selected |current )?"+Noun+@"\.?\z",R);
    static readonly Regex Prefix=new(@"\A(?:re-?roll|randomize) (?:(?<det>a|an|the|this|that|your) )?(?:(?<owner>item|weapon|tool|accessory)(?:'s)? )?(?<stat>prefix|prefixes|modifier|modifiers|rarity|stats|bonuses)\.?\z",R);
    static readonly Regex Handles=new(@"\Adrag (?<how>either|both|the|any) (?<kind>handles?|sliders?|corners?|edges?) to (?<action>resize|move|rotate|adjust) (?:the )?(?<resource>area|preview|detection area|selection|window|panel|box|range|region|map|frame|interface|overlay)\.?\z",R);
    static string TargetNoun(GroupCollection g)=>g["what"].Value.ToLowerInvariant() switch{
        "item" or "items"=>"아이템","food item" or "food items"=>"음식 아이템","equipment"=>"장비",
        "accessory" or "accessories"=>"장신구","weapon" or "weapons"=>"무기","chest" or "chests"=>"상자",
        "potion" or "potions"=>"물약","tool" or "tools"=>"도구","recipe" or "recipes"=>"제작법",
        "entry" or "entries"=>"항목","block" or "blocks"=>"블록","ingredient" or "ingredients"=>"재료",
        "marker" or "markers"=>"표식","waypoint" or "waypoints"=>"경유지","sign" or "signs"=>"표지판",
        "location" or "locations"=>"위치","pylon" or "pylons"=>"파일런","target" or "targets"=>"대상",
        "player" or "players"=>"플레이어","enemies"=>"적","inventory slot" or "inventory slots"=>"인벤토리 칸",
        "inventory item" or "inventory items"=>"인벤토리 아이템","token" or "tokens"=>"토큰",
        "preset" or "presets"=>"프리셋","map" or "maps"=>"지도","profile" or "profiles"=>"프로필",
        "loadout" or "loadouts"=>"장비 세트","tab" or "tabs"=>"탭","filter" or "filters"=>"필터",
        "fishing spot" or "fishing spots"=>"낚시터","destination" or "destinations"=>"목적지","torches"=>"횃불",
        "statue" or "statues"=>"조각상","portal" or "portals"=>"차원문","pet" or "pets"=>"펫",
        "mount" or "mounts"=>"탈것",_=>null};
    static string Keys(string raw)
    {
        var g=ModifiedClick.Match(raw).Groups;
        if(g["modifier"].Success){
            var place=g["where"].Value.ToLowerInvariant()switch{
                "inventory"=>"인벤토리","favorites" or "favourites"=>"즐겨찾기","chest"=>"상자","storage"=>"보관함",
                "crafting queue"=>"제작 대기열","queue"=>"대기열","shopping list"=>"구매 목록","meal plan"=>"식단",
                "hotbar"=>"단축바","trash"=>"휴지통","list"=>"목록","filter"=>"필터","map"=>"지도",
                "quick slot" or "quick slots"=>"빠른 사용 칸","loadout"=>"장비 세트","recipe list"=>"제작법 목록",_=>null};
            string goal=g["operation"].Value.ToLowerInvariant()switch{
                "remove"=>"에서 제거합니다.","add"=>"에 추가합니다.","move" or "transfer"=>"에 옮깁니다.",
                "copy"=>"에 복사합니다.","send"=>"에 보냅니다.",_=>null};
            bool source=raw.Contains(" from ",CI);
            string click=g["click"].Value.ToLowerInvariant() switch{"left-click"=>"좌클릭","right-click"=>"우클릭",_=>"클릭"};
            string item=TargetNoun(g);
            if(place==null||goal==null||item==null||source!=g["operation"].Value.Equals("remove",CI))return null;
            return g["modifier"].Value+" 키를 누른 채 "+Direct(item)+click+"하면 "+place+goal;
        }
        g=NextOption.Match(raw).Groups;
        if(!g["cycle"].Success)return null;
        string thing=TargetNoun(g);
        string attribute=g["attr"].Value.ToLowerInvariant() switch{
            "active "=>"활성화된 ","nearby "=>"주변의 ","visible "=>"화면에 보이는 ","saved "=>"저장한 ",
            "available "=>"사용 가능한 ","selected "=>"선택한 ","current "=>"현재 ",_=>""};
        string verb=g["cycle"].Value.ToLowerInvariant()switch{
            "cycle through"=>"차례로 전환","scroll through"=>"차례로 탐색",_=>"전환"};
        if(thing==null)return null;
        var target=attribute+Direct(thing)+verb;
        return g["assign"].Success?target+"할 키를 지정하세요.":g["key"].Value+" 키를 누르면 "+target+"합니다.";
    }
    static string Adjust(string raw)
    {
        var g=Prefix.Match(raw).Groups;
        if(g["stat"].Success){
            string obj=g["owner"].Value.ToLowerInvariant()switch{
                "item"=>"아이템 ","weapon"=>"무기 ","tool"=>"도구 ","accessory"=>"장신구 ",_=>""};
            string det=g["det"].Value.ToLowerInvariant()switch{"this"=>"이 ","that"=>"해당 ","your"=>"내 ",_=>""};
            string stat=g["stat"].Value.ToLowerInvariant()switch{
                "prefix" or "prefixes"=>"접두사","modifier" or "modifiers"=>"수식어","rarity"=>"희귀도",
                "stats"=>"능력치","bonuses"=>"추가 효과",_=>null};
            return stat==null?null:det+obj+stat+" 무작위 재설정";
        }
        g=Handles.Match(raw).Groups;
        if(!g["kind"].Success)return null;
        string control=g["kind"].Value.ToLowerInvariant().TrimEnd('s')switch{
            "handle"=>"손잡이","slider"=>"슬라이더","corner"=>"모서리","edge"=>"가장자리",_=>null};
        string what=g["resource"].Value.ToLowerInvariant()switch{
            "area"=>"영역","preview"=>"미리 보기","detection area"=>"감지 영역","selection"=>"선택 영역",
            "window"=>"창","panel"=>"패널","box"=>"상자","range"=>"범위","region"=>"영역","map"=>"지도",
            "frame"=>"프레임","interface"=>"인터페이스","overlay"=>"오버레이",_=>null};
        if(control==null||what==null)return null;
        string which=g["how"].Value.ToLowerInvariant()switch{
            "either"=>control+" 둘 중 하나를 ","any"=>control+" 중 아무거나 하나를 ","both"=>control+" 두 개를 모두 ",_=>Direct(control)};
        string effect=g["action"].Value.ToLowerInvariant()switch{
            "resize"=>what+" 크기를 조절합니다.","move"=>Direct(what)+"옮깁니다.",
            "rotate"=>Direct(what)+"회전합니다.","adjust"=>Direct(what)+"조정합니다.",_=>null};
        return effect==null?null:which+"드래그해 "+effect;
    }
    internal static string Render(string key,string raw)
    {
        if(raw==null||raw.Length is <10 or >144)return null;
        if(raw.StartsWith("Invite ",CI) && SelectorLanguage.IsPanel(key)){
            var match=Invitation.Match(raw);
            if(!match.Success)return null;
            string to=match.Groups["group"].Value.ToLowerInvariant() switch {
                "team"=>"팀", "group"=>"그룹", _=>"파티"
            };
            var target=match.Groups["target"].Value;
            if(target.Equals("@everyone",CI) || target.Equals("@here",CI) || target.EndsWith(":@everyone]",CI) || target.EndsWith(":@here]",CI))return target+" "+to+" 초대";
            return target+" 님을 "+to+"에 초대";
        }
        if(raw.StartsWith("Install ",CI) && (SelectorLanguage.IsPanel(key) ||
           (key?.StartsWith("Mods.",StringComparison.Ordinal)==true && key.EndsWith("ToUse",StringComparison.Ordinal) &&
            key.Contains(".Common.Install",StringComparison.Ordinal)))){
            var match=RequiredMod.Match(raw);
            if(match.Success)return "이 기능은 "+match.Groups["mod"].Value+" 설치 후 사용할 수 있습니다.";
        }
        if(raw.Contains("click ",CI)||raw.StartsWith("press ",CI)||raw.StartsWith("use ",CI)||raw.StartsWith("bind ",CI)||raw.StartsWith("assign ",CI))
            return SelectorLanguage.IsPanel(key)?Keys(raw):null;
        if(raw.StartsWith("re-roll ",CI)||raw.StartsWith("reroll ",CI)||raw.StartsWith("randomize ",CI)||raw.StartsWith("drag ",CI))
            return SelectorLanguage.IsPanel(key)?Adjust(raw):null;
        if((!raw.StartsWith("Only ",CI)&&!raw.StartsWith("follow ",CI)&&!raw.Contains("camera ",CI))||
           !SelectorLanguage.IsPanel(key))return null;
        var m=Owner.Match(raw);
        if(m.Success)return Permission(m.Groups);
        m=Camera.Match(raw);
        return m.Success?Target(m.Groups):null;
    }
}
