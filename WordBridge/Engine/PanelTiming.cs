using System;
using System.Text.RegularExpressions;

namespace WordBridge;

// Only complete UI clauses qualify. A request to retry, a past failure,
// a time to wait before starting and a duration are distinct events.
internal static class PanelTiming
{
    const RegexOptions R=RegexOptions.CultureInvariant|RegexOptions.IgnoreCase|RegexOptions.ExplicitCapture;
    const string Span=RuleLine.Amount+DurationLabels.Time;
    static readonly Regex Lag=new(@"\A(?:the )?(?:(?<which>first|next|last|previous|current) )?(?<object>frame|packet|response|request|update|message) (?:arrived|was received|was sent|was delivered|was displayed) "+Span+@" (?<side>late|early)\.?\z",R);
    static readonly Regex Retry=new(@"\A(?<op>retry|resend|repeat) (?:the )?(?<failed>failed |timed out )?(?<noun>requests?|operations?|actions?|downloads?|uploads?|updates?|messages?|commands?|transactions?|packets?|jobs?|tasks?) (?<when>after|in|every) "+Span+@"\.?\z",R);
    static readonly Regex Hold=new(@"\Ahold(?: (?<button>left click|right click|the left mouse button|the right mouse button|shift|ctrl|alt|space|enter|the button|the key|the down key|the up key|the left key|the right key|the jump key|the attack button|the use key|the mount key|the interact key|\{[A-Z0-9_]+\}))? for "+Span+
        @" to (?<act>confirm|cancel|activate|enable|disable|delete|reset|select|apply|save|continue|skip|unlock|lock|open|close|remove|charge|fire|revert|detach|attach|drop down|jump|dismount|mount|interact|equip|unequip|use|throw|block|dash|release|repeat)\.?\z",R);
    static readonly Regex Cycle=new(@"\A(?:(?<pending>queued|pending|new|saved|unsaved) )?(?<noun>edits|changes|items|updates|settings|messages|requests|packets|files|entries|tasks|jobs|backups|filters|commands) are (?<action>checked|applied|saved|sent|cleared|updated|processed|removed|validated) (?<once>once )?every "+Span+@"\.?\z",R);
    static readonly Regex Label=new(@"\Aset (?:the )?(?<field>cooldown|delay|interval|duration|cast time|charge time|refresh interval|respawn time)(?: for (?<task>switching|swapping|changing|using|saving|loading|opening|closing|casting|crafting) (?<object>loadouts?|weapons?|items?|presets?|profiles?|menus?|spells?|skills?|abilities|equipment|tools?|accessories|worlds?))? in "+DurationLabels.Time+@"\.?\z",R);
    static readonly Regex Begin=new(@"\A(?:the )?(?<next>next )?(?<name>charge|stack|slot) (?:begins|starts) (?<verb>filling|charging|refilling|recharging|regenerating) "+Span+
        @" after (?:a |an |the )?(?<success>successful |failed )?(?<event>cast|attack|hit|block|dodge|parry|kill|use)\.?\z",R);
    static readonly Regex HoldRepeat=new(@"\Ahold(?: (?<button>the button|the key|shift|alt|ctrl|enter|space))? to repeat after "+Span+
        @",? then (?<once>once )?every "+Span+@"\.?\z",R);
    static readonly Regex Until=new(@"\A(?:time|time remaining|time left) (?:until|to|before) (?:the )?(?<next>next )?(?<event>delivery|arrival|refresh|restock|reset|update|wave|invasion|attack|day|night|event|spawn|respawn|save|autosave|round|teleport|check|scan|reward)(?<sep>: ?| )"+Span+@"\.?\z",R);
    static readonly Regex IntervalCheck=new(@"\Acheck for (?<thing>coins|loose coins|dropped coins|nearby coins|dropped items|nearby items|updates|changes|items|players|nearby players|enemies|nearby enemies|bosses|nearby chests|chests|new messages|messages) (?<once>once )?every "+Span+@"\.?\z",R);
    static readonly Regex Allow=new(@"\Aallow (?:an? |one )?(?<what>second jump|double jump|extra jump|jump|second dash|another jump|dash|parry|dodge|second attack|extra attack) within "+Span+
        @" (?:of|after) (?<when>landing|jumping|dashing|falling|being hit|taking damage|attacking|dodging|blocking)\.?\z",R);
    static readonly Regex Windows=new(@"\A(?<act>release|let go|click|press again|block|attack|jump|dodge) within "+Span+
        @" for (?:a |an )?(?<result>perfect block|perfect parry|perfect dodge|perfect hit|perfect shot|critical hit|critical strike|second jump|counterattack|combo attack|bonus attack)\.?\z",R);
    static readonly Regex Included=new(@"\A(?<work>processing|compilation|loading|saving|translation|rendering|generation|download|upload|validation|execution) took "+Span+
        @",? including "+Span+@" (?:in (?:the )?queue|of (?:queue|wait|waiting) time|waiting in (?:the )?queue)\.?\z",R);
    static readonly Regex DelayPair=new(@"\Aset (?:the )?(?<field>delay|interval) in "+DurationLabels.Time+
        @" between (?<first>placing|removing|breaking|selecting|updating|loading) (?:a|the|an) (?<item>tile|block|wall|item|chest|object) and (?<second>checking its neighbou?rs|updating its neighbou?rs|checking for changes|updating the map|saving the world|sending an update)\.?\z",R);
    internal static string Setting(string line)
    {
        var pair=DelayPair.Match(line).Groups;
        if(pair["first"].Success){
            string target=pair["item"].Value.ToLowerInvariant()switch{
                "tile"=>"타일을","block"=>"블록을","wall"=>"벽을","item"=>"아이템을","chest"=>"상자를","object"=>"개체를",_=>null};
            string first=pair["first"].Value.ToLowerInvariant()switch{
                "placing"=>"배치한","removing"=>"제거한","breaking"=>"파괴한","selecting"=>"선택한","updating"=>"업데이트한","loading"=>"불러온",_=>null};
            string last=pair["second"].Value.ToLowerInvariant()switch{
                "checking its neighbors" or "checking its neighbours"=>"주변을 확인할",
                "updating its neighbors" or "updating its neighbours"=>"주변을 업데이트할",
                "checking for changes"=>"변경 사항을 확인할","updating the map"=>"지도를 업데이트할",
                "saving the world"=>"월드를 저장할","sending an update"=>"업데이트를 보낼",_=>null};
            if(target==null||first==null||last==null)return null;
            return target+" "+first+" 후 "+last+" 때까지의 시간을 "+DurationLabels.Unit(pair).Trim()+" 단위로 설정합니다.";
        }
        var g=Label.Match(line).Groups;
        if(!g["field"].Success)return null;
        string caption=DurationLabels.Caption(g["field"].Value);
        string unit=DurationLabels.Unit(g)?.Trim();
        if(unit==null||caption==null)return null;
        var obj=g["object"].Value.ToLowerInvariant() switch{
            "loadout" or "loadouts"=>"장비 세트","weapon" or "weapons"=>"무기","item" or "items"=>"아이템",
            "preset" or "presets"=>"프리셋","profile" or "profiles"=>"프로필","menu" or "menus"=>"메뉴",
            "spell" or "spells"=>"마법","skill" or "skills"=>"스킬","abilities"=>"능력",
            "equipment"=>"장비","tool" or "tools"=>"도구","accessories"=>"장신구","world" or "worlds"=>"월드",_=>null};
        var act=g["task"].Value.ToLowerInvariant()switch{
            "switching" or "swapping" or "changing"=>"전환","using"=>"사용","saving"=>"저장","loading"=>"불러오기",
            "opening"=>"열기","closing"=>"닫기","casting"=>"시전","crafting"=>"제작",_=>null};
        if(g["task"].Success&&(obj==null||act==null))return null;
        string operation=obj==null?"":obj+" "+(act=="사용"&&caption=="재사용 대기시간"?"":act+" ");
        return operation+caption+" 설정 ("+unit+" 단위)";
    }
    static string Value(GroupCollection g)=>g["n"].Value+DurationLabels.Unit(g);
    static string TimedAction(string raw)
    {
        var g=HoldRepeat.Match(raw).Groups;
        if(g["unit"].Success){
            string key=g["button"].Value.ToLowerInvariant()switch{
                "the button"=>"버튼을 ","the key"=>"키를 ",""=>"",_=>g["button"].Value+" 키를 "};
            string SpanAt(int i)=>g["n"].Captures[i].Value+DurationLabels.UnitValue(g["unit"].Captures[i].Value,g["space"].Captures[i].Value);
            return key+"누르고 있으면 "+SpanAt(0)+" 후부터 "+SpanAt(1)+"마다 "+(g["once"].Success?"한 번씩 ":"")+"반복합니다.";
        }
        g=Until.Match(raw).Groups;
        if(g["event"].Success){
            var task=g["event"].Value.ToLowerInvariant()switch{
                "delivery"=>"배달","arrival"=>"도착","refresh"=>"새로 고침","restock"=>"재입고","reset"=>"초기화",
                "update"=>"업데이트","wave"=>"공세","invasion"=>"침공","attack"=>"공격","day"=>"낮","night"=>"밤",
                "event"=>"이벤트","spawn"=>"출현","respawn"=>"부활","save"=>"저장","autosave"=>"자동 저장",
                "round"=>"라운드","teleport"=>"순간이동","check"=>"확인","scan"=>"탐색","reward"=>"보상",_=>null};
            if(task==null)return null;
            return (g["next"].Success?"다음 ":"")+task+"까지 남은 시간"+g["sep"].Value+Value(g);
        }
        g=IntervalCheck.Match(raw).Groups;
        if(g["thing"].Success){
            var goal=g["thing"].Value.ToLowerInvariant() switch{
                "coins"=>"동전이","loose coins" or "dropped coins"=>"떨어진 동전이","nearby coins"=>"주변에 동전이",
                "dropped items"=>"떨어진 아이템이","nearby items"=>"주변에 아이템이","updates"=>"업데이트가","changes"=>"변경 사항이",
                "items"=>"아이템이","players"=>"플레이어가","nearby players"=>"주변에 플레이어가","enemies"=>"적이",
                "nearby enemies"=>"주변에 적이","bosses"=>"보스가","nearby chests"=>"주변에 상자가","chests"=>"상자가",
                "new messages"=>"새 메시지가","messages"=>"메시지가",_=>null};
            return goal==null?null:Value(g)+"마다 "+(g["once"].Success?"한 번씩 ":"")+goal+" 있는지 확인합니다.";
        }
        g=Allow.Match(raw).Groups;
        if(g["when"].Success){
            var from=g["when"].Value.ToLowerInvariant()switch{
                "landing"=>"착지","jumping"=>"점프","dashing"=>"돌진","falling"=>"낙하","being hit"=>"피격",
                "taking damage"=>"피해를 입은","attacking"=>"공격","dodging"=>"회피","blocking"=>"방어",_=>null};
            string action=g["what"].Value.ToLowerInvariant()switch{
                "second jump"=>"두 번째 점프를 할","double jump"=>"이단 점프를 할","extra jump" or "another jump"=>"한 번 더 점프할",
                "jump"=>"점프할","second dash"=>"두 번째 돌진을 할","dash"=>"돌진할","parry"=>"받아칠",
                "dodge"=>"회피할","second attack"=>"두 번째 공격을 할","extra attack"=>"추가 공격을 할",_=>null};
            return action==null||from==null?null:from+" 후 "+Value(g)+" 이내에 "+action+" 수 있습니다.";
        }
        g=Windows.Match(raw).Groups;
        if(!g["result"].Success)return null;
        string condition=g["act"].Value.ToLowerInvariant() switch{
            "release" or "let go"=>"놓으면 ","click"=>"클릭하면 ","press again"=>"다시 누르면 ",
            "block"=>"막으면 ","attack"=>"공격하면 ","jump"=>"점프하면 ","dodge"=>"회피하면 ",_=>null};
        string effect=g["result"].Value.ToLowerInvariant()switch{
            "perfect block"=>"완벽하게 막습니다.","perfect parry"=>"완벽하게 받아칩니다.","perfect dodge"=>"완벽하게 회피합니다.",
            "perfect hit"=>"완벽하게 적중합니다.","perfect shot"=>"완벽한 사격이 발동합니다.",
            "critical hit" or "critical strike"=>"치명타가 발생합니다.","second jump"=>"두 번째 점프를 합니다.",
            "counterattack"=>"반격합니다.","combo attack"=>"연계 공격이 발동합니다.","bonus attack"=>"추가 공격이 발동합니다.",_=>null};
        return condition==null||effect==null?null:Value(g)+" 이내에 "+condition+effect;
    }
    internal static string Sentence(string raw)
    {
        if(raw.Contains("including",StringComparison.OrdinalIgnoreCase)){
            var parts=Included.Match(raw).Groups;
            if(parts["work"].Success){
                string work=parts["work"].Value.ToLowerInvariant()switch{
                    "processing"=>"처리","compilation"=>"컴파일","loading"=>"불러오기","saving"=>"저장",
                    "translation"=>"번역","rendering"=>"렌더링","generation"=>"생성","download"=>"다운로드",
                    "upload"=>"업로드","validation"=>"검증","execution"=>"실행",_=>null};
                string Slice(int i)=>parts["n"].Captures[i].Value+
                    DurationLabels.UnitValue(parts["unit"].Captures[i].Value,parts["space"].Captures[i].Value);
                if(work!=null)return work+"에 걸린 시간은 총 "+Slice(0)+"입니다. 이 중 대기 시간은 "+Slice(1)+"입니다.";
            }
        }
        if(TimedAction(raw) is string timed)return timed;
        var g=Lag.Match(raw).Groups;
        if(g["side"].Success){
            var item=g["object"].Value.ToLowerInvariant() switch{
                "frame"=>"프레임이","packet"=>"패킷이","response"=>"응답이","request"=>"요청이",
                "update"=>"업데이트가","message"=>"메시지가",_=>null};
            var which=g["which"].Value.ToLowerInvariant() switch{
                "first"=>"첫 번째 ","next"=>"다음 ","last"=>"마지막 ","previous"=>"이전 ","current"=>"현재 ",_=>""};
            var action=raw.Contains("was sent",StringComparison.OrdinalIgnoreCase)?"전송":
                raw.Contains("was displayed",StringComparison.OrdinalIgnoreCase)?"표시":
                raw.Contains("was received",StringComparison.OrdinalIgnoreCase)?"수신":
                raw.Contains("was delivered",StringComparison.OrdinalIgnoreCase)?"전달":null;
            var side=g["side"].Value.Equals("late",StringComparison.OrdinalIgnoreCase)?" 늦게 ":" 일찍 ";
            return item==null?null:which+item+" "+Value(g)+side+(action==null?"도착했습니다.":action+"됐습니다.");
        }
        g=Retry.Match(raw).Groups;
        if(g["op"].Success){
            string action=g["op"].Value.ToLowerInvariant()switch{
                "retry"=>"다시 시도합니다.","resend"=>"다시 보냅니다.","repeat"=>"반복합니다.",_=>null};
            string noun=g["noun"].Value.ToLowerInvariant().TrimEnd('s')switch{
                "request"=>"요청을","operation" or "task" or "job"=>"작업을","action"=>"동작을","download"=>"다운로드를",
                "upload"=>"업로드를","update"=>"업데이트를","message"=>"메시지를","command"=>"명령을",
                "transaction"=>"거래를","packet"=>"패킷을",_=>null};
            string flag=g["failed"].Value.ToLowerInvariant()switch{"failed "=>"실패한 ","timed out "=>"시간이 초과된 ",_=>""};
            return noun==null||action==null?null:flag+noun+" "+Value(g)+(g["when"].Value.Equals("every",StringComparison.OrdinalIgnoreCase)?"마다 ":" 후 ")+action;
        }
        g=Hold.Match(raw).Groups;
        if(g["act"].Success){
            string goal=g["act"].Value.ToLowerInvariant()switch{
                "confirm"=>"확정합니다.","cancel"=>"취소합니다.","activate" or "enable"=>"활성화합니다.",
                "disable"=>"비활성화합니다.","delete"=>"삭제합니다.","reset"=>"초기화합니다.",
                "select"=>"선택합니다.","apply"=>"적용합니다.","save"=>"저장합니다.","continue"=>"계속합니다.",
                "skip"=>"건너뜁니다.","unlock"=>"잠금을 해제합니다.","lock"=>"잠급니다.","open"=>"엽니다.",
                "close"=>"닫습니다.","remove"=>"제거합니다.","charge"=>"충전합니다.","fire"=>"발사합니다.",
                "detach"=>"분리됩니다.","attach"=>"부착합니다.","drop down"=>"아래로 내려갑니다.",
                "jump"=>"점프합니다.","dismount"=>"탈것에서 내립니다.","mount"=>"탈것에 탑니다.",
                "interact"=>"상호작용합니다.","equip"=>"장착합니다.","unequip"=>"장착을 해제합니다.",
                "use"=>"사용합니다.","throw"=>"던집니다.","block"=>"막습니다.","dash"=>"돌진합니다.",
                "release"=>"해제합니다.","repeat"=>"반복합니다.","revert"=>"되돌립니다.",_=>null};
            var button=g["button"].Value;
            var key=button.ToLowerInvariant()switch{
                ""=>"","left click" or "the left mouse button"=>"마우스 왼쪽 버튼을 ","right click" or "the right mouse button"=>"마우스 오른쪽 버튼을 ",
                "the down key"=>"아래 방향키를 ","the up key"=>"위 방향키를 ","the left key"=>"왼쪽 방향키를 ",
                "the right key"=>"오른쪽 방향키를 ","the jump key"=>"점프 키를 ","the attack button"=>"공격 버튼을 ",
                "the use key"=>"사용 키를 ","the mount key"=>"탑승 키를 ","the interact key"=>"상호작용 키를 ",
                "the key"=>"키를 ","the button"=>"버튼을 ",_=>button+" 키를 "};
            return goal==null?null:key+Value(g)+" 동안 누르고 있으면 "+goal;
        }
        g=Cycle.Match(raw).Groups;
        if(g["action"].Success){
            string flag=g["pending"].Value.ToLowerInvariant()switch{
                "queued"=>"대기열에 있는 ","pending"=>"대기 중인 ","new"=>"새 ","saved"=>"저장한 ","unsaved"=>"저장하지 않은 ",_=>""};
            string noun=g["noun"].Value.ToLowerInvariant()switch{
                "edits"=>"편집 내용을","changes"=>"변경 사항을","items"=>"아이템을","updates"=>"업데이트를",
                "settings"=>"설정을","messages"=>"메시지를","requests"=>"요청을","packets"=>"패킷을",
                "files"=>"파일을","entries"=>"항목을","tasks" or "jobs"=>"작업을","backups"=>"백업을",
                "filters"=>"필터를","commands"=>"명령을",_=>null};
            string action=g["action"].Value.ToLowerInvariant()switch{
                "checked"=>"확인합니다.","applied"=>"적용합니다.","saved"=>"저장합니다.","sent"=>"보냅니다.",
                "cleared"=>"지웁니다.","updated"=>"업데이트합니다.","processed"=>"처리합니다.","removed"=>"제거합니다.",
                "validated"=>"검증합니다.",_=>null};
            return action==null||noun==null?null:Value(g)+"마다 "+(g["once"].Success?"한 번씩 ":"")+flag+noun+" "+action;
        }
        g=Begin.Match(raw).Groups;
        if(!g["event"].Success)return null;
        var trigger=g["event"].Value.ToLowerInvariant()switch{
            "cast"=>"시전","attack"=>"공격","hit"=>"적중","block"=>"방어","dodge"=>"회피",
            "parry"=>"받아치기","kill"=>"처치","use"=>"사용",_=>null};
        var status=g["success"].Value.ToLowerInvariant()switch{"successful "=>" 성공","failed "=>" 실패",_=>""};
        var kind=g["name"].Value.ToLowerInvariant()switch{"charge"=>"충전 횟수가","stack"=>"중첩이","slot"=>"칸이",_=>null};
        var verb=g["verb"].Value.ToLowerInvariant()switch{
            "filling"=>"차기","refilling"=>"다시 차기","recharging"=>"다시 충전되기","charging"=>"충전되기","regenerating"=>"회복되기",_=>null};
        return kind==null||verb==null||trigger==null?null:trigger+status+" "+Value(g)+" 후 "+(g["next"].Success?"다음 ":"")+kind+" "+verb+" 시작합니다.";
    }
}
