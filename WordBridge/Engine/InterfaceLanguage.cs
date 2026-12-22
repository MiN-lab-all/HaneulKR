using System;
using System.Text.RegularExpressions;

namespace WordBridge;

// Interface and cooldown phrases with explicit subjects. Every capture must
// match a complete supported instruction, not just contain the action verb.
internal static class InterfaceLanguage
{
    const string N=@"(?:[0-9]+(?:\.[0-9]+)?|\{[A-Za-z_0-9]+\})";
    static Regex Rule(string pattern)=>new(pattern,RegexOptions.CultureInvariant|RegexOptions.ExplicitCapture|RegexOptions.IgnoreCase);
    static readonly Regex Hold=Rule(@"^Hold (?<side>Left |Right )?(?<key>Alt|Shift|Ctrl|Control|Tab|Spacebar) to (?<direct>directly )?(?<what>read|view|show|inspect|preview) (?:the |an? )?(?<thing>ability|skill|tooltip|description|effect|item|recipe|details), (?:then )?press (?<click>Left|Right)[ -]Click to (?<action>switch|toggle|confirm|cancel|select|go back|reset)$");
    static readonly Regex Lock=Rule(@"^(?:You )?(?:Cannot|Can't|Can not) (?<verb>be stealthy|enter stealth|dash|dodge|parry|jump|fly|teleport|attack|fire|shoot|use this ability|use this skill|heal|summon|be summoned) again yet$");
    static readonly Regex Price=Rule(@"^(?<n>"+N+@") is (?<value>"+N+@") (?<coin>silver|copper|gold|platinum)(?: coins?)? (?:price )?by default$");
    static readonly Regex Slider=Rule(@"^The (?<dir>lower|higher) (?:this|the) slider is, the (?<change>happier|less happy|faster|slower|stronger|weaker) (?<subject>NPCs|enemies|minions|projectiles|bosses|players) will be$");
    static readonly Regex Disused=Rule(@"^Any (?<what>item|NPC|projectile|tile|wall|buff) that is (?<state>deprecated|disabled|enabled|hidden|unobtainable|unused) \((?<id>[A-Za-z_][A-Za-z0-9_]*(?:\.[A-Za-z_][A-Za-z0-9_]*){1,6})\)$");
    static readonly Regex Window=Rule(@"^Enable to use the (?<age>old|older|legacy|new|newer) UI for (?<act>crafting|building|trading|shopping|fishing|research) in the (?<where>Crafting|Building|Trading|Shop|Fishing|Research) GUI$");
    static readonly Regex Shell=Rule(@"^A (?<part>box|button|window|menu|panel|tooltip) style similar to the (?<skin>vanilla|default|classic) (?:GUI|UI)$");
    static readonly Regex Connect=Rule(@"^Connects (?:to|with) (?<first>elevator rails|elevator stations|platforms|wires|teleporters|tracks|storage units|storage connectors|storage access points) and (?<second>elevator rails|elevator stations|platforms|wires|teleporters|tracks|storage units|storage connectors|storage access points)$");
    static readonly Regex NotLoaded=Rule(@"^(?<name>[A-Z][A-Za-z0-9 ]{1,38}) (?<file>audit log|translation file|configuration file|config file|item list) (?:was|has) not (?:been )?loaded yet, forcing load before (?<action>translation|saving|loading|crafting)\.{3}$");
    static readonly Regex Updated=Rule(@"^The (?<what>[A-Z][A-Za-z ]{1,32}) Mod Call has been last updated on (?<mod>[A-Za-z0-9_]{2,64}) \((?<slot>\{[0-9]+\})\)\. Check out the GitHub Wiki guide to stay updated on the latest changes!$");
    static readonly Regex Time=Rule(@"^tick tock(?: tick tock){0,4}$");
    static readonly Regex More=Rule(@"^(?<mode>Press|Hold) (?<key>Shift|Alt|Ctrl|Tab) (?:for|to (?:see|show|view)) (?:more (?:info|information|details)|details|additional information)(?<end>\.{1,3}|!|…)?$");
    static readonly Regex Notice=Rule(@"^(?:I've |I have )?Never seen (?:an? |the )?(?<actor>pile of rocks|slime|worm|ghost|skeleton|zombie|tree|fish|dragon|bird|rabbit|cat|dog|frog) (?<action>dance|swim|fly|run|sing|talk|jump) before$");
    static string Text(string name)=>name.ToLowerInvariant() switch {
        "ability"=>"능력","skill"=>"스킬","tooltip"=>"툴팁","description"=>"설명","effect"=>"효과","details"=>"상세 정보",
        "item"=>"아이템","tile"=>"타일","wall"=>"벽","buff"=>"버프","recipe"=>"제작법","npc" or "npcs"=>"NPC",
        "enemies"=>"적","minions"=>"소환수","projectile" or "projectiles"=>"투사체","players"=>"플레이어","bosses"=>"보스",
        "box"=>"상자","button"=>"버튼","window"=>"창","menu"=>"메뉴","panel"=>"패널","default"=>"기본","vanilla"=>"기본 게임","classic"=>"클래식",
        "audit log"=>"감사 기록","translation file"=>"번역 파일","configuration file" or "config file"=>"설정 파일","item list"=>"아이템 목록",
        "translation"=>"번역","saving"=>"저장","loading"=>"불러오기","crafting"=>"제작","building"=>"건축","trading"=>"거래","shopping"=>"구매","shop"=>"상점","fishing"=>"낚시","research"=>"연구",
        "elevator rails"=>"승강기 레일","elevator stations"=>"승강기 정거장","wires"=>"전선","platforms"=>"플랫폼","teleporters"=>"순간이동기","tracks"=>"선로","storage units"=>"저장 장치","storage connectors"=>"저장소 연결기","storage access points"=>"저장소 접근 장치",
        "pile of rocks"=>"돌무더기","slime"=>"슬라임","worm"=>"지렁이","ghost"=>"유령","skeleton"=>"해골","zombie"=>"좀비","tree"=>"나무","fish"=>"물고기","dragon"=>"용","bird"=>"새","rabbit"=>"토끼","cat"=>"고양이","dog"=>"개","frog"=>"개구리",_=>null
    };
    static bool Final(string word)=>word[^1] is >= '가' and <= '힣' && (word[^1]-'가')%28!=0;
    static string Particle(string word,string pair)=>word+pair[Final(word)?0:1];
    internal static string Line(string s)
    {
        if(s.Length is <3 or >255||s.Contains('\n')||s.Contains('\r'))return null;
        switch(s){
            case "Call Draw":return "Draw 호출";
            case "By ID":return "ID순";
            case "And thank you, for playing our mod!":return "그리고 저희 모드를 플레이해 주셔서 감사합니다!";
            case "Mod is not loaded from source, reloading this asset will have no effect.":return "소스에서 불러온 모드가 아니므로 이 리소스를 다시 불러와도 변경 사항이 적용되지 않습니다.";
        }
        if(s.Length<8)return null;
        string line=s.EndsWith('.')&&!s.EndsWith("..",StringComparison.Ordinal)?s[..^1]:s;
        if(line.StartsWith("Press ",StringComparison.OrdinalIgnoreCase)||line.StartsWith("Hold ",StringComparison.OrdinalIgnoreCase)){
            var more=More.Match(s);
            if(more.Success){
                var key=more.Groups["key"].Value.ToLowerInvariant() switch{"shift"=>"Shift","ctrl"=>"Ctrl","tab"=>"Tab",_=>"Alt"};
                var act=more.Groups["mode"].Value.Equals("Hold",StringComparison.OrdinalIgnoreCase)?"누르고 있으면":"누르면";
                return key+" 키를 "+act+" 자세한 정보를 볼 수 있습니다"+(more.Groups["end"].Success?more.Groups["end"].Value:".");
            }
        }
        if(line.StartsWith("Hold ",StringComparison.OrdinalIgnoreCase)){
            var m=Hold.Match(line);
            if(!m.Success)return null;
            string side=m.Groups["side"].Value.ToLowerInvariant() switch {"left "=>"왼쪽 ","right "=>"오른쪽 ",_=>""};
            string click=m.Groups["click"].Value.ToLowerInvariant()=="left"?"좌클릭":"우클릭";
            string action=m.Groups["action"].Value.ToLowerInvariant() switch{
                "confirm"=>"확정합니다","cancel"=>"취소합니다","select"=>"선택합니다","reset"=>"초기화합니다","go back"=>"돌아갑니다","toggle"=>"켜거나 끕니다",_=>"전환합니다"
            };
            string target=Text(m.Groups["thing"].Value);
            string verb=m.Groups["what"].Value.ToLowerInvariant() switch{
                "read"=>"읽을","preview"=>"미리 볼","show"=>"표시할",_=>"확인할"
            };
            return side+m.Groups["key"].Value+" 키를 누르고 있으면 "+Particle(target,"을를")+" "+
                (m.Groups["direct"].Success?"바로 ":"")+verb+" 수 있습니다. "+click+"하면 "+action+".";
        }
        if(line.EndsWith(" again yet",StringComparison.OrdinalIgnoreCase)){
            var m=Lock.Match(line);
            if(!m.Success)return null;
            string verb=m.Groups["verb"].Value.ToLowerInvariant() switch {
                "enter stealth" or "be stealthy"=>"은신할","dash"=>"돌진할","dodge"=>"회피할","parry"=>"받아칠","jump"=>"점프할","fly"=>"날","teleport"=>"순간이동할","attack"=>"공격할","fire" or "shoot"=>"발사할","heal"=>"회복할","summon"=>"소환할","be summoned"=>"소환될","use this ability"=>"이 능력을 사용할",_=>"이 스킬을 사용할"
            };
            return "아직 다시 "+verb+" 수 없습니다.";
        }
        if(line.StartsWith("The ",StringComparison.OrdinalIgnoreCase)){
            if(line.Contains(" slider ",StringComparison.OrdinalIgnoreCase)){
                var m=Slider.Match(line);
                if(!m.Success)return null;
                string change=m.Groups["change"].Value.ToLowerInvariant() switch{
                    "happier"=>"행복해집니다","less happy"=>"덜 행복해집니다","faster"=>"빨라집니다","slower"=>"느려집니다","stronger"=>"강해집니다",_=>"약해집니다"
                };
                string dir=m.Groups["dir"].Value.ToLowerInvariant()=="lower"?"낮을수록":"높을수록";
                return "슬라이더 값이 "+dir+" "+Particle(Text(m.Groups["subject"].Value),"이가")+" "+(change.StartsWith("덜 ")?change:"더 "+change)+".";
            }
            if(line.Contains(" Mod Call ",StringComparison.Ordinal)){
                var m=Updated.Match(line);
                if(m.Success){
                    string what=m.Groups["what"].Value;
                    return (what=="Boss Log"?"보스 기록부":what)+"의 모드 호출 방식은 "+m.Groups["mod"].Value+" ("+m.Groups["slot"].Value+")에서 마지막으로 변경되었습니다. 최신 변경 사항은 GitHub 위키 안내를 확인하세요!";
                }
            }
        }
        if(line.EndsWith(" by default",StringComparison.OrdinalIgnoreCase)){
            var m=Price.Match(line);
            if(!m.Success)return null;
            string coin=m.Groups["coin"].Value.ToLowerInvariant() switch{"silver"=>"은화","gold"=>"금화","copper"=>"동화",_=>"백금화"};
            return "기본값 "+m.Groups["n"].Value+" ("+coin+" "+m.Groups["value"].Value+"개)";
        }
        if(line.StartsWith("Any ",StringComparison.OrdinalIgnoreCase) && line.Contains('(')){
            var m=Disused.Match(line);
            if(!m.Success)return null;
            string state=m.Groups["state"].Value.ToLowerInvariant() switch {
                "hidden"=>"숨겨진","enabled"=>"활성화된","disabled"=>"비활성화된","unobtainable"=>"획득할 수 없는","unused"=>"사용되지 않는",_=>"더 이상 사용되지 않는"
            };
            return state+" 모든 "+Text(m.Groups["what"].Value)+" ("+m.Groups["id"].Value+")";
        }
        if(line.StartsWith("Enable to use ",StringComparison.OrdinalIgnoreCase)){
            var m=Window.Match(line);
            if(!m.Success)return null;
            string where=Text(m.Groups["where"].Value),action=Text(m.Groups["act"].Value);
            string age=m.Groups["age"].Value.ToLowerInvariant() is "new" or "newer"?"새":"이전";
            return "활성화하면 "+where+" 화면에서 "+(action==where?"":action+"할 때 ")+age+" UI를 사용합니다.";
        }
        if(line.StartsWith("A ",StringComparison.OrdinalIgnoreCase) && line.Contains(" style ",StringComparison.OrdinalIgnoreCase)){
            var m=Shell.Match(line);
            if(m.Success)return Text(m.Groups["skin"].Value)+" UI와 비슷한 "+Text(m.Groups["part"].Value)+" 스타일";
        }
        if(line.StartsWith("Connects ",StringComparison.OrdinalIgnoreCase)){
            var m=Connect.Match(line);
            if(m.Success)return Particle(Text(m.Groups["first"].Value),"과와")+" "+Text(m.Groups["second"].Value)+"에 연결됩니다.";
        }
        if(line.Contains("forcing load before ",StringComparison.OrdinalIgnoreCase)){
            var m=NotLoaded.Match(line);
            if(m.Success)return "아직 "+m.Groups["name"].Value+" "+Particle(Text(m.Groups["file"].Value),"을를")+" 불러오지 않아 "+Text(m.Groups["action"].Value)+" 전에 강제로 불러옵니다...";
        }
        if(line.StartsWith("tick tock",StringComparison.OrdinalIgnoreCase) && Time.IsMatch(line)){
            int ticks=(line.Length+1)/10;
            return string.Join(" ",System.Linq.Enumerable.Repeat("째깍째깍",ticks));
        }
        if(line.EndsWith(" before",StringComparison.OrdinalIgnoreCase)||line.EndsWith(" before!",StringComparison.OrdinalIgnoreCase)){
            var m=Notice.Match(line.EndsWith('!')?line[..^1]:line);
            if(!m.Success)return null;
            string verb=m.Groups["action"].Value.ToLowerInvariant() switch{
                "dance"=>"춤추는","swim"=>"헤엄치는","fly"=>"나는","run"=>"달리는","sing"=>"노래하는","talk"=>"말하는",_=>"뛰는"
            };
            return Particle(Text(m.Groups["actor"].Value),"이가")+" "+verb+" 건 처음 보네요"+(s.EndsWith('!')?"!":".");
        }
        return null;
    }
}
