using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using static WordBridge.CombatClause;

namespace WordBridge;

// Keep a trigger separate from its consequence. In "taking damage cancels
// X but dealing damage does not", 'does not' negates cancellation, not damage.
internal static class TriggeredChanges
{
    const string Cause=@"taking damage|dealing damage|getting hit|being hit|hitting an enemy|moving|attacking|dashing|jumping|firing|shooting|reloading|switching weapons|using an item|taking a hit|landing a hit";
    const string Thing=@"(?:this |the |your )?(?:effect|buff|debuff|ability|skill|attack|cooldown|charge|combo|shield|counter|timer|stacks?)|charging|channeling|reloading|firing";
    static readonly Regex Opposite=Whole("(?<x>"+Cause+@") (?:(?<not>does not|doesn't) )?(?<v>cancels?|interrupts?|resets?|removes?) (?<what>"+Thing+@")(?:,? but (?<y>"+Cause+@") (?<end>does|does not|doesn't))?");
    static readonly Regex Passive=Whole("(?<what>"+Thing+@") (?:(?:is|are|will be)|(?<not>is not|isn't|are not|aren't|will not be|cannot be)) (?<v>cancelled|canceled|interrupted|reset|removed) by (?<x>"+Cause+")");
    static readonly Regex Heal=Whole(@"(?<who>you|your minions?|the player|the target|the attacker|your sentries) (?:recover|regain|restore)s? (?<n>"+Value+@") (?<resource>mana|health|life|hp)");
    static readonly Regex Thorns=Whole(@"(?:the |your )?attacker (?:takes|receives) (?<n>"+Value+@")% of (?:the )?damage (?:it )?(?<origin>dealt|dealt to you)");
    static readonly Regex Reflect=Whole(@"(?:(?:you |this shield )?reflects? )(?<n>"+Value+@")% of (?<origin>(?:the )?damage (?:you take|taken)|incoming damage)(?: back)? to (?:the |your )?attacker");
    static readonly Regex Gain=Whole(@"(?:you )?(?<act>gain|lose) (?<n>"+Value+@") stacks? (?<cue>on hit|on kill|when hit|on critical hit|when struck|when you take damage)(?:,? up to (?<max>"+Value+@") stacks?)?");
    static readonly Regex CancelCharge=Whole(@"(?:if|when) you (?<stop>stop firing|stop charging|release the attack button) before (?:(?:reaching )?full charge|the weapon is fully charged|fully charged), (?:you lose (?:the |your )?charge|(?:your |the )?charge is (?:lost|reset))");
    static readonly Regex EndCharge=Whole(@"(?<action>firing|shooting|the weapon|this weapon|you) (?<event>stops?|stops? firing|automatically stops? firing|stops? shooting) (?:when (?:the weapon is |it is )?fully charged|at full charge)");
    static readonly Dictionary<string,(string when,string despite)> Events=new(StringComparer.OrdinalIgnoreCase){
        ["taking damage"]=("피해를 받으면","피해를 받아도"),["dealing damage"]=("피해를 주면","피해를 줘도"),
        ["being hit"]=("공격을 받으면","공격을 받아도"),["getting hit"]=("공격을 받으면","공격을 받아도"),
        ["taking a hit"]=("공격을 받으면","공격을 받아도"),["hitting an enemy"]=("적을 맞히면","적을 맞혀도"),
        ["landing a hit"]=("공격이 적중하면","공격이 적중해도"),["moving"]=("이동하면","이동해도"),
        ["attacking"]=("공격하면","공격해도"),["dashing"]=("돌진하면","돌진해도"),
        ["jumping"]=("점프하면","점프해도"),["firing"]=("발사하면","발사해도"),
        ["shooting"]=("발사하면","발사해도"),["reloading"]=("재장전하면","재장전해도"),
        ["switching weapons"]=("무기를 바꾸면","무기를 바꿔도"),["using an item"]=("아이템을 사용하면","아이템을 사용해도")
    };
    static string Get(Match m,string key)=>m.Groups[key].Value;
    static string Effect(Match m)
    {
        string what=Get(m,"what").ToLowerInvariant();
        string noun=what[(what.LastIndexOf(' ')+1)..]switch{
            "effect"=>"효과가","buff"=>"버프가","debuff"=>"디버프가","ability"=>"능력이",
            "skill"=>"스킬이","attack"=>"공격이","cooldown"=>"재사용 대기시간이","charge"=>"충전이",
            "combo"=>"연속 공격이","shield"=>"보호막이","counter"=>"카운터가","timer"=>"타이머가",
            "stack" or "stacks"=>"중첩이","charging"=>"충전이","channeling"=>"정신 집중이",
            "reloading"=>"재장전이","firing"=>"발사가",_=>null
        };
        return noun==null?null:(what.StartsWith("this ",StringComparison.Ordinal)?"이 ":"")+noun;
    }
    internal static string Contrast(string text)
    {
        if(!text.Contains("cancel",CI)&&!text.Contains("interrupt",CI)&&!text.Contains("reset",CI)&&!text.Contains("remove",CI))return null;
        var m=Opposite.Match(text);
        if(!m.Success)m=Passive.Match(text);
        if(!m.Success||Effect(m)is not string effect)return null;
        string v=Get(m,"v");
        bool neg=m.Groups["not"].Success;
        if(neg&&v.EndsWith("s",CI))return null;
        string stem=Starts(v,"interrupt")?"중단":Starts(v,"reset")?"초기화":
            Starts(v,"remove")||effect is "효과가" or "이 효과가" or "버프가" or "이 버프가" or "디버프가" or "이 디버프가"?"해제":"취소";
        var first=Events[Get(m,"x")];
        string prefix=(neg?first.despite:first.when)+" "+effect+" "+stem;
        if(!m.Groups["y"].Success)return prefix+(neg?"되지 않습니다.":"됩니다.");
        var second=Events[Get(m,"y")];
        if(neg!=Same(Get(m,"end"),"does")||first==second)return null;
        return prefix+(neg?"되지 않지만, "+second.when+" "+stem+"됩니다.":"되지만, "+second.despite+" "+stem+"되지 않습니다.");
    }
    static string Restored(Context scope,Match m)
    {
        string actor=Get(m,"who").ToLowerInvariant()switch{
            "your minion" or "your minions"=>"소환수가","the target"=>"대상이","the attacker"=>"공격자가",
            "your sentries"=>"센트리가",_=>"플레이어가"
        };
        string what=Same(Get(m,"resource"),"mana")?"마나를":"생명력을";
        return (actor=="플레이어가"&&!scope.Minion?"":actor+" ")+what+" "+Get(m,"n")+" 회복합니다.";
    }
    static string Counter(Match m)
    {
        string n=Get(m,"n"),cap=Get(m,"max"),act=Get(m,"act");
        string when=Get(m,"cue").ToLowerInvariant()switch{
            "on hit"=>"적중 시","on critical hit"=>"치명타 적중 시","on kill"=>"처치 시","when you take damage"=>"피해를 받으면",_=>"피격 시"
        };
        if(Same(act,"lose"))return cap.Length==0?when+" 중첩 수가 "+n+" 감소합니다.":null;
        return when+" 중첩을 "+n+"개"+(cap.Length==0?" 얻습니다.":"씩 얻으며, 최대 "+cap+"개까지 쌓을 수 있습니다.");
    }
    internal static string Event(Context scope,string text)
    {
        if(scope.Qualified){
            if(scope.Hit&&Thorns.Match(text)is { Success:true } t)
                return "공격자는 플레이어에게 가한 피해의 "+Get(t,"n")+"%만큼 피해를 받습니다.";
            if((scope.Attack||scope.Minion)&&Heal.Match(text)is { Success:true } h)
                return Restored(scope,h);
            if(Same(text,"your attacks do not deal damage")||Same(text,"your attacks deal no damage"))return "공격해도 피해를 주지 않습니다.";
        }
        if(text.Contains("reflect",CI)&&Reflect.Match(text)is { Success:true } r){
            string basis=Starts(Get(r,"origin"),"incoming")?"받는 피해의 ":"받은 피해의 ";
            return (Starts(text,"this shield ")?"이 방패는 ":"")+basis+Get(r,"n")+"%를 공격자에게 반사합니다.";
        }
        if(Same(text,"you do not take damage from your own explosions"))return "자신이 일으킨 폭발로는 피해를 받지 않습니다.";
        if(scope.Qualified)return null;
        if(text.Contains("stack",CI)&&Gain.Match(text)is { Success:true } g)return Counter(g);
        if(text.Contains("charg",CI)){
            var m=CancelCharge.Match(text);
            if(m.Success){
                string action=Get(m,"stop").ToLowerInvariant()switch{
                    "stop firing"=>"발사를 멈추면","stop charging"=>"충전을 멈추면",_=>"공격 버튼을 놓으면"
                };
                return "완전히 충전되기 전에 "+action+" 쌓인 충전량이 사라집니다.";
            }
            m=EndCharge.Match(text);
            if(m.Success){
                bool firing=Get(m,"action").ToLowerInvariant() is "firing" or "shooting";
                string evt=Get(m,"event");
                if(firing!=(!evt.Contains(' ')))return null;
                return "완전히 충전되면 발사가 "+(Starts(evt,"automatically")?"자동으로 ":"")+"멈춥니다.";
            }
        }
        return null;
    }
}
