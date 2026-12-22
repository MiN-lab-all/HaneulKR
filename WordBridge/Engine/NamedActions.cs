using System;
using System.Text.RegularExpressions;

namespace WordBridge;

// Combine a verified same-mod name with a grammatical role. In particular,
// "dropped by X after defeating Y" must not turn Y into the source of the drop.
// A missing argument defers the entire instruction to the ordinary translator.
internal static class NamedActions
{
    const string Value=@"(?:\d+(?:\.\d+)?|\{(?:\d+|[A-Za-z_][A-Za-z_0-9]*)(?::[A-Za-z0-9.]+)?\})";
    const string Title=@"[A-Z][A-Za-z.'’ -]{0,58}?[A-Za-z]";
    static Regex R(string s)=>new(s,RegexOptions.CultureInvariant|RegexOptions.ExplicitCapture);
    static readonly Regex Summon=R(@"^Summons (?:a |an |the )?(?<size>chibi |tiny |small |baby |giant |miniature )?(?<what>"+Title+@")(?<end> to fight for you| that fights for you| to follow you| that follows you| to protect you| that protects you)?\.?$");
    static readonly Regex Damage=R(@"^(?<kind>Heat|Cold|Sickness|Typeless|Electricity|Water) - (?<n>"+Value+@") DPS (?:for each|per) (?<x>"+Title+@")(?<unit> minion| stack)?(?: / (?<n>"+Value+@") DPS (?:for each|per) (?<x>"+Title+@")(?<unit2> minion| stack)?)?\.?$");
    static readonly Regex Charge=R(@"^(?<key>Right|Left)[- ]click to recharge (?<value>[+-]?"+Value+@") (?<bar>Energy|Mana|Health|Life|Charge|Shield) if (?:an? |the )?(?<what>"+Title+@") is in your inventory\.?$");
    static readonly Regex Drop=R(@"^Dropped by (?:the |an? )?(?<monster>"+Title+@")(?: with a (?<n>"+Value+@")% chance)? after (?:the )?(?<boss>"+Title+@") has been defeated\.?$");
    static readonly Regex Tier=R(@"^After (?:defeating|completing|clearing) the (?<tier>first|second|third|fourth|fifth|final|last) (?:tier|stage|phase) of (?:the )?(?<name>"+Title+@")\.?$");
    static readonly Regex Pay=R(@"^You (?:don't|do not) have enough (?<payment>"+Title+@") to (?<verb>pay tribute to|summon|challenge) (?:the )?(?<who>"+Title+@")(?<suffix>\.{1,3}|!|…)?$");
    static readonly Regex Toggle=R(@"^Exists solely to be displayed in the (?<menu>[A-Z][A-Za-z ]{1,36}) UI when you have (?:the )?(?<effect>"+Title+@")\.?$");
    static readonly Regex Label=R(@"^(?<action>Unveil|Reveal|Learn|Unlock|Activate|Deactivate|Disable|Enable|Reset) (?:the )?(?<obj>"+Title+@")$");
    static readonly Regex Projectile=R(@"^(?<what>"+Title+@") (?:N P C|NPC) (?:Projectile|Proj)(?<n>\d{0,3})$");
    static readonly Regex Reticle=R(@"^(?<id>[A-Z](?: [A-Z]){1,7}) (?<type>Adaptive |Targeting )?Reticle (?:Projectile|Proj)(?<n>\d{0,3})$");
    static readonly Regex Variant=R(@"^(?<base>[A-Z][A-Za-z '-]{2,58}) \(Type (?<type>[A-Z0-9]{1,5})\)$");
    static readonly Regex Hunt=R(@"^Locate and destroy (?:the )?(?<target>"+Title+@") (?:on|in|at) (?:the )?(?<where>"+Title+@") or summon using (?<item>\{[A-Za-z_0-9]+\}|"+Title+@")$");
    static readonly Regex Fishing=R(@"^Increases fishing power by (?<n>"+Value+@")x (?:when|while) in (?:the )?(?<a>"+Title+@")(?: or (?:the )?(?<b>"+Title+@"))?$");
    static readonly Regex Wind=R(@"^(?<value>"+Value+@")% increased (?<stat>movement speed|attack speed|damage|melee damage|ranged damage) and immunity to (?:the )?(?<effect>"+Title+@") debuff$");
    static string Term(string source,TooltipContext names,string owner)
    {
        string label=string.IsNullOrEmpty(owner)?null:names?.QuestName(owner,source);
        if(!string.IsNullOrEmpty(label))return label;
        return source switch{
            "Hallowed Mimic" or "Hallowed Mimics"=>"신성한 미믹","Mimic" or "Mimics"=>"미믹",
            "Crimson Mimic" or "Crimson Mimics"=>"진홍지대 미믹","Corrupt Mimic" or "Corrupt Mimics"=>"오염지대 미믹",
            "Bloody Tear" or "Bloody Tears"=>"피눈물","Crimson King"=>"진홍의 왕","Slime God"=>"슬라임 신",
            "Eye of Cthulhu"=>"크툴루의 눈","King Slime"=>"킹 슬라임","Queen Slime"=>"퀸 슬라임",
            "Moon Lord"=>"달의 군주","Plantera"=>"플랜테라","Skeletron"=>"스켈레트론","Wall of Flesh"=>"월 오브 플레시",
            "Toggler"=>"효과 전환","Crafting"=>"제작","Inventory"=>"소지품",
            "Energy Pack"=>"에너지 팩","Mana Crystal"=>"마나 수정","Life Crystal"=>"생명 수정",
            "Battery"=>"배터리","Revelation"=>"계시","Stealth"=>"은신","Shield"=>"보호막",
            "Dragon" or "Dragons"=>"용","Fairy"=>"요정","Wolf" or "Wolves"=>"늑대","Slime" or "Slimes"=>"슬라임","Bat" or "Bats"=>"박쥐",
            "Raven"=>"까마귀","Sword"=>"검","Guardian"=>"수호자","Spirit"=>"정령","Bee"=>"벌",
            "Snow Biome"=>"설원","Desert"=>"사막","Jungle"=>"정글","Ocean"=>"바다",
            "Mighty Wind"=>"강풍","Frostburn"=>"서리 화상","Chilled"=>"오한","Frozen"=>"빙결","Confused"=>"혼란","Poisoned"=>"중독",
            "Servants of the Scourge"=>"재앙의 종복","Scourge of the Universe"=>"우주의 재앙",
            _=>null
        };
    }
    static bool Final(string word)=>word[^1] is >= '가' and <= '힣' && (word[^1]-'가')%28!=0;
    static string Obj(string word)=>word+(Final(word)?"을":"를");
    static string Subject(string word)=>word+(Final(word)?"이":"가");

    internal static string TitleText(string key,string text,TooltipContext names,string owner)
    {
        if(text.Length is <3 or >86)return null;
        if(text.StartsWith("Drops from ",StringComparison.Ordinal)||text.StartsWith("Dropped by ",StringComparison.Ordinal)){
            string subject=text[11..].TrimEnd('.');
            if(subject.StartsWith("the ",StringComparison.Ordinal))subject=subject[4..];
            if(Term(subject,names,owner) is string who)return "획득처: "+who;
        }
        if(key.Contains(".MusicDisplay.SongNames.",StringComparison.Ordinal)){
            var song=Variant.Match(text);
            if(song.Success && Term(song.Groups["base"].Value,names,owner) is string track)
                return track+" ("+song.Groups["type"].Value+"형)";
            if(text=="Scourge of the Universe (Eulogy for the Ego)")return "우주의 재앙 (자아를 위한 추도사)";
        }
        if(key.EndsWith(".DisplayName",StringComparison.Ordinal)){
            if(string.Equals(text,"to be determined",StringComparison.OrdinalIgnoreCase))return "미정";
            if(key.Contains(".Projectiles.",StringComparison.Ordinal)){
                var p=Projectile.Match(text);
                if(p.Success && Term(p.Groups["what"].Value,names,owner) is string actor)
                    return actor+" NPC 투사체"+(p.Groups["n"].Length==0?"":" "+p.Groups["n"].Value);
                var r=Reticle.Match(text);
                if(r.Success)return r.Groups["id"].Value+" "+(r.Groups["type"].Value switch{
                    "Adaptive "=>"적응형 ","Targeting "=>"표적 지정용 ",_=>""
                })+"조준선 투사체"+(r.Groups["n"].Length==0?"":" "+r.Groups["n"].Value);
            }
        }
        if(key.Contains("Skill",StringComparison.OrdinalIgnoreCase)||key.Contains("Ability",StringComparison.OrdinalIgnoreCase)||
           key.EndsWith(".Label",StringComparison.Ordinal)||key.Contains(".Actions.",StringComparison.Ordinal)){
            var use=Label.Match(text);
            if(use.Success && Term(use.Groups["obj"].Value,names,owner) is string target){
                var action=use.Groups["action"].Value switch{
                    "Unveil" or "Reveal"=>"드러내기","Learn"=>"습득","Unlock"=>"잠금 해제",
                    "Activate" or "Enable"=>"활성화","Deactivate" or "Disable"=>"비활성화",_=>"초기화"
                };
                return target+" "+action;
            }
        }
        return null;
    }
    internal static string Line(string input,TooltipContext names,string owner)
    {
        if(input.Length is <8 or >264)return null;
        string Noun(string s)=>Term(s,names,owner);
        string text=input.EndsWith('.')&&!input.EndsWith("..",StringComparison.Ordinal)?input[..^1]:input;
        if(!char.IsAsciiLetterUpper(input[0])){
            if(!input.Contains(" and immunity to ",StringComparison.Ordinal))return null;
            var wind=Wind.Match(text);
            if(!wind.Success||Noun(wind.Groups["effect"].Value) is not string effect)return null;
            var stat=wind.Groups["stat"].Value switch{
                "movement speed"=>"이동 속도","attack speed"=>"공격 속도","melee damage"=>"근접 피해량",
                "ranged damage"=>"원거리 피해량",_=>"피해량"
            };
            return Subject(stat)+" "+wind.Groups["value"].Value+"% 증가하고 "+effect+" 디버프에 면역이 됩니다.";
        }
        if(text.StartsWith("Locate and destroy ",StringComparison.Ordinal)){
            var m=Hunt.Match(text);
            if(!m.Success||Noun(m.Groups["target"].Value) is not string target||Noun(m.Groups["where"].Value) is not string place)return null;
            var item=m.Groups["item"].Value;
            string use=item.StartsWith('{')?item+"을":Noun(item) is string known?Obj(known):null;
            if(use!=null)return place+"에서 "+Obj(target)+" 찾아 파괴하거나 "+use+" 사용해 소환하세요.";
        }
        if(text.StartsWith("Increases fishing power ",StringComparison.Ordinal)){
            var m=Fishing.Match(text);
            // Disambiguate a biome and a debuff which share an English name.
            string Biome(string s)=>s=="Astral Infection"?"아스트랄 감염지":Noun(s);
            if(!m.Success||Biome(m.Groups["a"].Value) is not string first)return null;
            if(m.Groups["b"].Success){
                if(Biome(m.Groups["b"].Value) is not string second)return null;
                first+=(Final(first)?"이나 ":"나 ")+second;
            }
            return first+"에서는 낚시력이 "+m.Groups["n"].Value+"배로 증가합니다.";
        }
        if(text.StartsWith("Summons ",StringComparison.Ordinal)){
            var m=Summon.Match(text);
            if(m.Success && Noun(m.Groups["what"].Value) is string what){
                string kind=m.Groups["size"].Value switch{
                    "chibi "=>"꼬마 ","baby "=>"아기 ","tiny "=>"아주 작은 ","small "=>"작은 ",
                    "giant "=>"거대한 ","miniature "=>"미니어처 ",_=>""
                };
                string task=m.Groups["end"].Value switch{
                    " to fight for you" or " that fights for you"=>"대신 싸워 주는 ",
                    " to follow you" or " that follows you"=>"플레이어를 따라다니는 ",
                    " to protect you" or " that protects you"=>"플레이어를 지키는 ",_=>""
                };
                return task+kind+Obj(what)+" 소환합니다.";
            }
        }
        if(text.Contains(" DPS ",StringComparison.Ordinal)){
            var m=Damage.Match(text);
            if(!m.Success)return null;
            string element=m.Groups["kind"].Value switch{
                "Heat"=>"열기","Cold"=>"냉기","Sickness"=>"질병","Water"=>"물","Electricity"=>"전기",_=>"무속성"
            };
            string result=element+" - ";
            for(int i=0;i<m.Groups["x"].Captures.Count;i++){
                string thing=Noun(m.Groups["x"].Captures[i].Value);
                if(thing==null)return null;
                var counter=m.Groups[i==0?"unit":"unit2"].Value switch {
                    " minion"=>" 소환수 한 마리당"," stack"=>" 한 중첩당",
                    _=>thing is "용" or "늑대" or "슬라임" or "박쥐" or "벌" or "까마귀"?" 한 마리당":" 하나당"
                };
                if(i>0)result+=" / ";
                result+=thing+counter+" 초당 피해 "+m.Groups["n"].Captures[i].Value;
            }
            return result;
        }
        if(text.Contains("click to recharge ",StringComparison.Ordinal)){
            var m=Charge.Match(text);
            if(m.Success && Noun(m.Groups["what"].Value) is string pack){
                string click=m.Groups["key"].Value=="Right"?"우클릭":"좌클릭";
                string stat=m.Groups["bar"].Value switch {
                    "Mana"=>"마나","Life" or "Health"=>"체력","Shield"=>"보호막","Charge"=>"충전량",_=>"에너지"
                };
                string n=m.Groups["value"].Value;
                return "소지품에 "+Subject(pack)+" 있을 때 "+click+"하면 "+Obj(stat)+" "+n+
                    (stat is "체력" or "마나"?" 회복합니다.":" 충전합니다.");
            }
        }
        if(text.StartsWith("Dropped by ",StringComparison.Ordinal)){
            var m=Drop.Match(text);
            if(m.Success && Noun(m.Groups["boss"].Value) is string boss && Noun(m.Groups["monster"].Value) is string monster){
                var chance=m.Groups["n"].Value;
                return Obj(boss)+" 처치한 후 "+Subject(monster)+(chance.Length==0?"":" "+chance+"% 확률로")+" 떨어뜨립니다.";
            }
        }
        if(text.StartsWith("After ",StringComparison.Ordinal)){
            var m=Tier.Match(text);
            if(m.Success && Noun(m.Groups["name"].Value) is string title){
                var tier=m.Groups["tier"].Value switch{
                    "first"=>"첫 번째","second"=>"두 번째","third"=>"세 번째","fourth"=>"네 번째",
                    "fifth"=>"다섯 번째",_=>"마지막"
                };
                return title+" "+tier+" 단계를 완료한 후";
            }
        }
        if(text.StartsWith("You do",StringComparison.Ordinal)){
            var m=Pay.Match(text);
            if(m.Success && Noun(m.Groups["payment"].Value) is string cost && Noun(m.Groups["who"].Value) is string who){
                var reason=m.Groups["verb"].Value switch{
                    "pay tribute to"=>who+"에게 공물을 바치기",
                    "challenge"=>who+"에게 도전하기",_=>Obj(who)+" 소환하기"
                };
                return reason+"에 "+Subject(cost)+" 부족합니다"+(m.Groups["suffix"].Success?m.Groups["suffix"].Value:".");
            }
        }
        if(text.StartsWith("Exists solely ",StringComparison.Ordinal)){
            var m=Toggle.Match(text);
            if(m.Success && Noun(m.Groups["effect"].Value) is string effect && Noun(m.Groups["menu"].Value) is string menu)
                return "'"+effect+"' 효과가 있을 때 "+menu+" UI에 표시하는 용도로만 쓰입니다.";
        }
        return null;
    }
}
