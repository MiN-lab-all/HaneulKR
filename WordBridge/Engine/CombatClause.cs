using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace WordBridge;

// State and event qualifiers are parsed separately. A singular enemy pronoun
// is only resolvable with an explicit antecedent in the same short sentence.
internal static class CombatClause
{
    internal const StringComparison CI=StringComparison.OrdinalIgnoreCase;
    internal const RegexOptions Opt=RegexOptions.CultureInvariant|RegexOptions.IgnoreCase|RegexOptions.ExplicitCapture;
    internal static readonly string Value=RuleLine.Amount.Replace("(?<n>","(?:",StringComparison.Ordinal);
    internal static Regex Whole(string expression)=>new(@"\A(?:"+expression+@")\z",Opt);

    static readonly Dictionary<string,string> Events=new(StringComparer.OrdinalIgnoreCase) {
        ["on hit"]="적중 시",["on a hit"]="적중 시",["on hitting an enemy"]="적을 맞히면",
        ["on a critical hit"]="치명타 적중 시",["on critical hit"]="치명타 적중 시",
        ["on a critical strike"]="치명타 적중 시",["on critical strike"]="치명타 적중 시",
        ["after a critical hit"]="치명타 적중 후",["on kill"]="처치 시",
        ["when hit"]="피격 시",["when struck"]="피격 시",["on being hit"]="피격 시",
        ["when you are hit"]="피격 시",["if you are hit"]="피격 시",
        ["after you are hit"]="피격 후",["after being hit"]="피격 후",
        ["after taking damage"]="피해를 받은 후",["when taking damage"]="피해를 받으면",
        ["when you take damage"]="피해를 받으면",["if you take damage"]="피해를 받으면",
        ["after dealing damage"]="피해를 준 후",["when you deal damage"]="피해를 주면",
        ["when you hit an enemy"]="적을 맞히면",["if you hit an enemy"]="적을 맞히면",
        ["when hitting an enemy"]="적을 맞히면",["after hitting an enemy"]="적을 맞힌 후",
        ["when a minion hits an enemy"]="소환수가 적을 맞히면",
        ["when your minions hit an enemy"]="소환수가 적을 맞히면",
        ["when a projectile hits an enemy"]="투사체가 적에게 적중하면",
        ["when you kill an enemy"]="적을 처치하면",["after killing an enemy"]="적을 처치한 후",
        ["when fully charged"]="완전히 충전되면",["at full charge"]="완전히 충전된 상태에서는",
        ["before reaching full charge"]="완전히 충전되기 전에는",
        ["when you start charging"]="충전을 시작하면",["when you stop charging"]="충전을 멈추면",
        ["while you are standing still"]="가만히 서 있는 동안",["while you are moving"]="이동 중에는",
        ["while you are charging"]="충전 중에는",["while you are firing"]="발사 중에는",
        ["while you are airborne"]="공중에 있을 때는",["while you are dashing"]="돌진 중에는"
    };
    internal readonly record struct Context(string Prefix,bool Target,bool Hit,bool Attack,bool Minion)
    {
        internal bool Qualified=>Prefix.Length!=0;
        internal string Join(string result)=>result==null?null:Prefix+result;
    }
    internal static bool Starts(string s,string value)=>s.StartsWith(value,CI);
    internal static bool Same(string s,string value)=>s.Equals(value,CI);
    internal static Context Begin(ref string text)
    {
        int at=text.IndexOf(", ",StringComparison.Ordinal);
        if(at is >1 and <60){
            var clause=text[..at];
            string phrase=AbilityLimit.State(clause)??Events.GetValueOrDefault(clause);
            if(phrase!=null){
                text=text[(at+2)..];
                bool target=phrase=="적을 맞히면"||phrase=="적을 맞힌 후";
                return new(phrase+" ",target,phrase=="피격 시"||phrase=="피격 후"||phrase=="피해를 받으면"||phrase=="피해를 받은 후",
                    phrase=="적을 맞히면"||phrase=="적을 맞힌 후",clause.Contains("minion",CI));
            }
        }
        // Only ongoing states may be moved from a trailing clause. An event
        // after a conjunction or a multiplier would have ambiguous scope.
        int tail=text.LastIndexOf(" while ",CI);
        if(tail>0 && text.IndexOf(',')<0 && !text.Contains(" and ",CI)&& !text.Contains(" but ",CI)){
            var clause=text[(tail+1)..];
            var phrase=AbilityLimit.State(clause)??Events.GetValueOrDefault(clause);
            if(phrase!=null){
                text=text[..tail];return new(phrase+" ",false,false,false,false);
            }
        }
        return new("",false,false,false,false);
    }
    internal static bool WorthTrying(string s)=>s.Contains("damage",CI) || s.Contains("stack",CI) ||
        s.Contains("charg",CI) || s.Contains("cancel",CI) || s.Contains("interrupt",CI) || s.Contains("reset",CI) || s.Contains("remove",CI) ||
        (s.Contains(" hit",CI)&&s.Contains("recover",CI));

    internal static string Render(string s)
    {
        if(s.EndsWith(".",StringComparison.Ordinal))s=s[..^1];
        if(s.Length is <12 or >275)return null;
        // A contrastive ellipsis needs both its event and its verb intact.
        var direct=TriggeredChanges.Contrast(s)??ChargeCycle.Render(s);
        if(direct!=null)return direct;
        var context=Begin(ref s);
        var action=TriggeredChanges.Event(context,s);
        if(action!=null)return context.Join(action);
        if(!s.Contains("damage",CI))return null;
        return context.Join(DamageScope.Render(context,s));
    }
}
