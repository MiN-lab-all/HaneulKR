using System;
using System.Text.RegularExpressions;

namespace WordBridge;

// Compare durations by their value as written, never convert units or round.
// A mixed expression such as "5 s ({0} ms)" must keep its slot on ms.
internal static class DurationLabels
{
    const RegexOptions R=RegexOptions.CultureInvariant|RegexOptions.IgnoreCase|RegexOptions.ExplicitCapture;
    const StringComparison CI=StringComparison.OrdinalIgnoreCase;
    const string Number=RuleLine.Amount;
    const string Precise=@"(?<![0-9.])"+Number+@"[ \t]*(?:ms|msecs?|milliseconds?)";
    static readonly Regex Original=new(Precise+@"(?![a-zA-Z0-9_])",R);
    static readonly Regex Rendered=new(@"(?<![0-9.])"+Number+@"[ \t]*(?:ms|msecs?|milliseconds?|밀리초)(?![a-zA-Z0-9_])",R);
    static readonly Regex TickContext=new(@"\b(?:ticks? (?:left|remaining)|time|takes?|interval|after|before|every|per|delay|within|duration|lasts?|wait|elapsed|refresh|cooldown|timer|expires?|late|early|lag|frames?|latency|remaining|took|ahead|behind|timeout)\b|(?:\A|[:(] *|\b(?:for|in|over) +)"+Number+@" *ticks?\b",R);
    static readonly Regex SourceTicks=new(@"(?<![0-9.])"+Number+@"[ \t]*ticks?(?![a-zA-Z0-9_])",R);
    static readonly Regex TargetTicks=new(@"(?<![0-9.])"+Number+@"[ \t]*(?:ticks?|틱)(?![a-zA-Z0-9_])",R);
    // An isolated "tick" may be a creature. A quantity converted to seconds
    // or milliseconds is never an adequate translation of a tick count.
    static readonly Regex WrongScale=new(@"(?<![0-9.])"+Number+@"[ \t]*(?:밀리초|초(?!과)|분(?!의)|시간|(?:ms|seconds?|secs?|minutes?|mins?)(?![a-zA-Z0-9_]))",R);
    internal const string Time=@"(?<space> ?)(?<unit>ms|msecs?|milliseconds?|seconds?|secs?|s|ticks?|minutes?|mins?)";
    const string Field=@"(?<key>delay|input delay|repeat delay|double-tap window|double-click window|fade duration|map fade duration|fade time|latency|ping|cooldown|duration|interval|frame time|response time|update interval|time remaining|remaining time|time elapsed|elapsed time|charge time|reload time|refresh interval|respawn time|spell cast time|cast time|use time|attack delay|spawn interval)";
    static readonly Regex Descriptor=new(@"\A"+Field+@"(?: in "+Time+@"| \("+Time+@"\))\z",R);
    static readonly Regex Remaining=new(@"\A(?:(?:remaining|current) (?<field>cooldown|charge time|duration|cast time)|(?<field>cooldown|charge time|duration|cast time) (?<state>remaining|left))(?<sep>: |:| )"+
        Number+Time+@"(?: out of (?<total>"+Number+@"))?\z",R);
    static readonly Regex Metrics=new(@"\A"+Field+@"(?<separator>: |:| )"+Number+Time+@"\z",R);
    static readonly Regex Completion=new(@"\A(?<prev>last |previous )?(?<action>compilation|loading|reload|save|download|generation|translation|shader compilation|shader re-compilation) (?:completed|finished) in "+
        Number+@"(?<space> ?)(?<unit>ms|msecs?|milliseconds?|seconds?|secs?|ticks?|minutes?)\.?\z",R);
    internal static bool Preserved(string source,string target)
    {
        if((source.Contains("ms",CI)||source.Contains("millisecond",CI))&&
           !Same(Original.Match(source),Rendered,target))return false;
        if(!source.Contains("tick",CI))return true;
        Match first=SourceTicks.Match(source);
        if(!first.Success||Same(first,TargetTicks,target))return true;
        if(TickContext.IsMatch(source))return false;
        for(Match bad=WrongScale.Match(target);bad.Success;bad=bad.NextMatch())
            for(Match from=first;from.Success;from=from.NextMatch())
                if(from.Groups["n"].Value.Equals(bad.Groups["n"].Value,StringComparison.Ordinal))return false;
        return true;
    }
    static bool Same(Match m,Regex typed,string target)
    {
        if(!m.Success)return true;
        Match r=typed.Match(target);
        while(m.Success){
            if(!r.Success||!m.Groups["n"].Value.Equals(r.Groups["n"].Value,StringComparison.Ordinal))return false;
            m=m.NextMatch(); r=r.NextMatch();
        }
        return !r.Success;
    }
    internal static string Unit(GroupCollection g)=>UnitValue(g["unit"].Value,g["space"].Value);
    internal static string UnitValue(string x,string blank)
    {
        return x.ToLowerInvariant() switch {
            "ms" or "msec" or "msecs"=>blank+x,
            "millisecond" or "milliseconds"=>"밀리초",
            "sec" or "secs" or "second" or "seconds" or "s"=>"초",
            "tick" or "ticks"=>"틱","minute" or "minutes" or "min" or "mins"=>"분",_=>null};
    }
    internal static string Caption(string term)=>term.ToLowerInvariant() switch {
        "delay"=>"지연 시간","input delay"=>"입력 지연","repeat delay"=>"반복 입력 대기 시간",
        "double-tap window"=>"두 번 누르기 인식 간격","double-click window"=>"더블 클릭 인식 간격",
        "fade duration" or "fade time"=>"점차 사라지는 시간","map fade duration"=>"지도가 점차 사라지는 시간","latency"=>"지연 시간","ping"=>"핑",
        "cooldown"=>"재사용 대기시간","duration"=>"지속 시간","interval"=>"간격","frame time"=>"프레임 시간",
        "response time"=>"응답 시간","update interval"=>"업데이트 간격",
        "time remaining" or "remaining time"=>"남은 시간","time elapsed" or "elapsed time"=>"경과 시간",
        "charge time"=>"충전 시간","reload time"=>"재장전 시간","refresh interval"=>"새로 고침 간격",
        "respawn time"=>"부활 시간","cast time"=>"시전 시간","spell cast time"=>"마법 시전 시간","use time"=>"사용 시간","attack delay"=>"공격 지연 시간",
        "spawn interval"=>"출현 간격",_=>null};
    internal static string Render(string key,string raw)
    {
        if(raw==null||raw.Length is <5 or >112)return null;
        bool numeric=raw.AsSpan().IndexOfAnyInRange('0','9')>=0||raw.Contains('{');
        if(!numeric&&!raw.Contains(" in ",CI)&&!raw.EndsWith(')'))return null;
        if(raw.AsSpan().IndexOfAny('\n','\r','[')>=0||!SelectorLanguage.IsPanel(key))return null;
        if(!numeric){
            if(PanelTiming.Setting(raw) is string caption)return caption;
            var h=Descriptor.Match(raw).Groups;
            if(!h["key"].Success)return null;
            string k=h["key"].Value;
            if(k.Equals("reload time",CI))return null;
            var suffix=Unit(h);
            var head=Caption(k);
            return suffix==null||head==null?null:head+" ("+suffix.Trim()+")";
        }
        if(PanelTiming.Sentence(raw) is string line)return line;
        var row=Remaining.Match(raw);
        if(row.Success){
            var c=row.Groups;
            string field=Caption(c["field"].Value);
            string start=raw.StartsWith("current ",CI)?"현재 ":"남은 ";
            var span=Unit(c);
            if(field==null||span==null)return null;
            return start+field+c["sep"].Value+c["n"].Captures[0].Value+span+
                (c["total"].Success?" (전체 "+c["total"].Value+")":"");
        }
        var g=Metrics.Match(raw).Groups;
        if(g["key"].Success){
            string term=g["key"].Value;
            if(term.Equals("reload time",CI)&&!(key.Contains("Weapon",CI)||key.Contains("Ammo",CI)||key.Contains("Gun",CI)))return null;
            string label=Caption(term),unit=Unit(g);
            if(label==null||unit==null)return null;
            return label+g["separator"].Value+g["n"].Value+unit;
        }
        g=Completion.Match(raw).Groups;
        if(!g["action"].Success)return null;
        string activity=g["action"].Value.ToLowerInvariant()switch{
            "compilation"=>"컴파일","loading"=>"불러오기","reload"=>"다시 불러오기","save"=>"저장",
            "download"=>"다운로드","generation"=>"생성","translation"=>"번역",
            "shader compilation"=>"셰이더 컴파일","shader re-compilation"=>"셰이더 재컴파일",_=>null};
        string timing=Unit(g);
        return activity==null||timing==null?null:(g["prev"].Success?"직전 ":"")+activity+" 완료 ("+g["n"].Value+timing+")";
    }
}
