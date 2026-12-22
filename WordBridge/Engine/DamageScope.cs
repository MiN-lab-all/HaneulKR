using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using static WordBridge.CombatClause;

namespace WordBridge;

// Only consume complete clauses. An effect on an enemy's outgoing damage,
// an effect on its incoming damage and a bonus restricted to that enemy
// must remain distinguishable even when the source drops the second subject.
internal static class DamageScope
{
    const string Subjects=@"you|the player|your (?:minions?|sentries|sentry|summons?|projectiles?|(?:melee |magic |ranged |summon )?attacks?)|(?:an |the |this |that )?(?:enemy|target|boss|attacker|projectile|minion)|this weapon|(?:(?:marked|nearby|burning|poisoned|frozen|bleeding|stunned|debuffed|airborne) )?enemies|targets|bosses|minions|projectiles|attacks|it";
    const string Objects=@"you|the player|your (?:minions?|sentries|sentry|summons?|projectiles?|(?:melee |magic |ranged |summon )?attacks?)|(?:an |the |this |that )?(?:enemy|target|boss|attacker|projectile|minion)|(?:(?:marked|nearby|burning|poisoned|frozen|bleeding|stunned|debuffed|airborne) )?enemies|targets|bosses|minions|projectiles|attacks|melee attacks|ranged attacks|magic attacks|traps|explosions|your own explosions";
    const string Who="(?<who>"+Subjects+")";
    const string To="(?<other>"+Objects+")";
    static readonly Regex Forward=Whole("(?:"+Who+" )?(?:will )?(?<verb>deals?|takes?|receives?) (?<value>"+Value+@")(?:x|% (?<change>more|less|increased|reduced|additional|extra)) damage(?: (?<prep>to|from) "+To+")?");
    static readonly Regex Back=Whole(@"(?:your )?(?<kind>damage (?:dealt|taken|received)|outgoing damage|incoming damage)(?: (?<prep>by|to|from) "+To+@")? (?:is )?(?:(?<change>increased|reduced|decreased) by (?<value>"+Value+@")%|multiplied by (?<value>"+Value+@")x)");
    static readonly Regex Based=Whole(Who+@" (?:will )?deals? (?<value>"+Value+@")% of (?<base>(?:your |the )?weapon damage|(?:its|their|your|the) (?:normal|base|original) damage|(?:the |your )?base damage)(?: to "+To+")?");
    static readonly Regex Time=new(@" for (?<duration>"+Value+@") (?<unit>seconds?|minutes?)\z",Opt);
    static readonly Regex Stacks=new(@" (?<per>per stack|for each stack|for every stack|per nearby enemy|for each nearby enemy|for every nearby enemy)(?:,? up to (?<max>"+Value+@")%)?\z",Opt);
    static readonly Regex Low=new(@" to enemies (?:with )?(?<test>below|above|under|over|less than|more than|at or below|at or above) (?<limit>"+Value+@")% (?:health|life)\z",Opt);
    static readonly Regex Joiner=new(@",? (?<word>but|and) ",Opt);

    // Actor names and noun particles are never looked up in generated text.
    static readonly Dictionary<string,string> Names=new(StringComparer.OrdinalIgnoreCase) {
        ["you"]="플레이어",["the player"]="플레이어",["enemy"]="적",["an enemy"]="적",["enemies"]="적",
        ["the enemy"]="적",["this enemy"]="이 적",["that enemy"]="해당 적",
        ["target"]="대상",["targets"]="대상",["the target"]="대상",["that target"]="해당 대상",["this target"]="이 대상",
        ["attacker"]="공격자",["an attacker"]="공격자",["the attacker"]="공격자",["that attacker"]="해당 공격자",
        ["boss"]="보스",["the boss"]="보스",["bosses"]="보스",["this boss"]="이 보스",
        ["minion"]="소환수",["minions"]="소환수",["your minion"]="소환수",["your minions"]="소환수",
        ["the minion"]="소환수",["this minion"]="이 소환수",["your summons"]="소환수",["your summon"]="소환수",
        ["your sentry"]="센트리",["your sentries"]="센트리",["this weapon"]="이 무기",
        ["projectile"]="투사체",["the projectile"]="투사체",["this projectile"]="이 투사체",
        ["projectiles"]="투사체",["your projectile"]="투사체",["your projectiles"]="투사체",
        ["your attack"]="공격",["your attacks"]="공격",["attacks"]="공격",
        ["your melee attacks"]="근접 공격",["your magic attacks"]="마법 공격",["your ranged attacks"]="원거리 공격",
        ["your summon attacks"]="소환 공격",["melee attacks"]="근접 공격",["magic attacks"]="마법 공격",["ranged attacks"]="원거리 공격",
        ["marked enemies"]="표식이 있는 적",["nearby enemies"]="주변 적",["burning enemies"]="불타는 적",
        ["poisoned enemies"]="중독된 적",["frozen enemies"]="얼어붙은 적",["bleeding enemies"]="출혈 상태인 적",
        ["stunned enemies"]="기절한 적",["debuffed enemies"]="디버프에 걸린 적",["airborne enemies"]="공중에 있는 적",
        ["traps"]="함정",["explosions"]="폭발",["your own explosions"]="자신이 일으킨 폭발"
    };
    static string Name(string key,Context context)=>Same(key,"it")?context.Target?"해당 적":null:Names.GetValueOrDefault(key);
    static bool Instrument(string s)=>s is "투사체" or "이 투사체" or "함정" or "폭발" or "자신이 일으킨 폭발" or "이 무기" ||
        s.EndsWith("공격",StringComparison.Ordinal);
    static bool Final(string s)=>(s[^1]-'가')%28!=0;
    static string Subject(string s)=>s+(Final(s)?"이 ":"가 ");
    static string From(string s)=>s+(Instrument(s)?(Final(s)?"으로 ":"로 "):"에게서 ");
    static string G(Match m,string key)=>m.Groups[key].Value;
    readonly record struct Term(string Actor,string Other,bool Incoming,string Number,string Change)
    {
        internal bool Factor=>Change==null;
        internal string Amount=>Number+(Factor?"배":"%");
        internal string Verb=>Factor?"됩니다.":Change+"합니다.";
        internal string Basic=>Factor?Amount+"가 됩니다.":Amount+" "+Verb;
        internal string Phrase(bool player)
        {
            bool attack=Actor.EndsWith("공격",StringComparison.Ordinal)&&!Incoming;
            if(attack&&Other==null)return Actor+" 피해량";
            string agent=Actor=="플레이어"&&!player?"":attack?Actor+"으로 ":Subject(Actor);
            string counterpart=Other==null?"":Incoming?From(Other):Other+"에게 ";
            return agent+counterpart+(Incoming?"받는":"주는")+" 피해량";
        }
    }

    static Term? Parse(Context scope,string text,bool omit)
    {
        Match m=Forward.Match(text);
        bool passive=!m.Success;
        if(passive)m=Back.Match(text);
        if(!m.Success)return null;
        string prep=G(m,"prep").ToLowerInvariant();
        bool via=prep=="by",incoming=passive?G(m,"kind").ToLowerInvariant() is "incoming damage" or "damage taken" or "damage received":
            !Starts(G(m,"verb"),"deal");
        if(prep=="from"&&!incoming||prep=="to"&&incoming||via&&!passive)return null;
        string who=G(m,via?"other":"who");
        string agent=who.Length==0?(passive||omit?"플레이어":null):Name(who,scope);
        if(agent==null||incoming&&Instrument(agent))return null;
        string obj=via?"":G(m,"other");
        string other=obj.Length==0?null:Name(obj,scope);
        if(obj.Length>0&&(other==null||other==agent||!incoming&&Instrument(other)))return null;
        string change=G(m,"change").ToLowerInvariant()switch{
            ""=>null,"less" or "reduced" or "decreased"=>"감소",_=>"증가"
        };
        return new Term(agent,other,incoming,G(m,"value"),change);
    }

    static string Relative(Context scope,string s)
    {
        var m=Based.Match(s);
        if(!m.Success)return null;
        string actor=Name(G(m,"who"),scope),obj=G(m,"other");
        string other=obj.Length==0?null:Name(obj,scope);
        if(actor==null||obj.Length>0&&(other==null||Instrument(other)||actor==other))return null;
        string origin=G(m,"base").ToLowerInvariant();
        if(origin.StartsWith("their ",StringComparison.Ordinal) && actor=="플레이어" ||
           origin.StartsWith("your ",StringComparison.Ordinal) && actor!="플레이어" && !origin.Contains("weapon"))return null;
        string prefix=actor=="플레이어"?"":Subject(actor);
        string target=other==null?"":other+"에게 ";
        string amount=G(m,"value")+"%";
        if(origin.Contains("normal"))return prefix+target+"주는 피해량은 평소의 "+amount+"입니다.";
        string basis=origin.Contains("weapon")?"무기 피해량":origin.Contains("original")?"원래 피해량":"기본 피해량";
        return prefix+target+basis+"의 "+amount+"에 해당하는 피해를 줍니다.";
    }


    static string Combined(Context scope,string s,Match join)
    {
        string tail=s[(join.Index+join.Length)..];
        if(Joiner.IsMatch(tail))return null;
        if(Parse(scope,s[..join.Index],false)is not Term first||
           Parse(scope,tail,first.Actor=="플레이어")is not Term second)return null;
        bool actors=first.Actor!=second.Actor;
        if(!actors&&first.Incoming==second.Incoming&&first.Other==second.Other)return null;
        bool but=Same(G(join,"word"),"but");
        string left=first.Phrase(actors),right=second.Phrase(actors);
        string start=left+(scope.Prefix.EndsWith("는 ",StringComparison.Ordinal)?"이 ":"은 ");
        if(first.Factor&&second.Factor&&!but)return start+first.Amount+", "+right+"은 "+second.Basic;
        string t=first.Factor?first.Amount+(but?"가 되지만":"가 되고"):
            first.Amount+" "+first.Change+(but?"하지만":"하고");
        return start+t+(actors?", ":" ")+right+(!second.Factor&&first.Change==second.Change&&but?"도 ":"은 ")+second.Basic;
    }

    internal static string Render(Context context,string text)
    {
        if(!text.Contains('%')&&!text.Contains("x damage",CI)&&!text.Contains("multiplied by",CI))return null;
        if(text.Contains(" of ",CI))return Relative(context,text);
        var join=Joiner.Match(text);
        if(join.Success)return Combined(context,text,join);
        var timer=Time.Match(text);
        if(timer.Success)text=text[..timer.Index];
        var scale=Stacks.Match(text);
        if(scale.Success)text=text[..scale.Index];
        var target=Low.Match(text);
        if(target.Success)text=text[..target.Index];
        if(target.Success&&scale.Success || Parse(context,text,false)is not Term term)return null;
        string prefix=term.Phrase(false);
        string duration=timer.Success?" 이 효과는 "+G(timer,"duration")+(Starts(G(timer,"unit"),"minute")?"분":"초")+" 동안 지속됩니다.":"";
        if(target.Success){
            if(term.Incoming||term.Other!=null)return null;
            string bound=G(target,"test").ToLowerInvariant()switch{
                "below" or "under" or "less than"=>"미만", "above" or "over" or "more than"=>"초과",
                "at or below"=>"이하",_=>"이상"
            };
            string modifier=term.Factor?term.Amount+"가 되는":term.Amount+" "+term.Change+"하는";
            return prefix+"이 "+modifier+" 효과는 생명력이 "+G(target,"limit")+"% "+bound+"인 적을 공격할 때 적용됩니다."+duration;
        }
        if(scale.Success){
            if(term.Factor)return null;
            string each=G(scale,"per").Contains("nearby",CI)?"주변 적 한 명당":"중첩당";
            string cap=G(scale,"max");
            return prefix+"이 "+each+" "+term.Amount+"씩"+(cap.Length==0?" ":", 최대 "+cap+"%까지 ")+term.Verb+duration;
        }
        // Do not shadow ordinary one-part stat descriptions outside the
        // new role, duration, target and condition handling.
        if(term.Actor=="플레이어"&&term.Other==null&&!context.Qualified&&!timer.Success)return null;
        return prefix+"이 "+term.Basic+duration;
    }
}

