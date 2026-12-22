using System;
using System.Collections.Concurrent;
using System.Text.RegularExpressions;
namespace WordBridge;
// Fixed engine patterns only. Do not resize the process-wide regular expression cache.
// A scoped cache avoids evicting and recompiling patterns on every translated sentence.
internal static class Patterns {
    // 작은 팩에서는 정규식 JIT 비용이 반복 실행 이득보다 크다.
    // ModSystem이 읽은 최초 사전의 크기를 기준으로 신규 패턴에만 적용한다.
    internal static RegexOptions Compile {get; private set;}
    internal static void SetInputSize(int entries) {
        Compile=entries>=12000?RegexOptions.Compiled:RegexOptions.None;
    }
    static readonly ConcurrentDictionary<(string,RegexOptions),Regex> rules=new();
    static Regex Rule(string pattern,RegexOptions options)=>rules.GetOrAdd((pattern,options),static p=>new Regex(p.Item1,p.Item2|RegexOptions.CultureInvariant));
    internal static bool IsMatch(string s,string pattern,RegexOptions options=RegexOptions.None)=>Rule(pattern,options).IsMatch(s);
    internal static Match Match(string s,string pattern,RegexOptions options=RegexOptions.None)=>Rule(pattern,options).Match(s);
    internal static MatchCollection Matches(string s,string pattern,RegexOptions options=RegexOptions.None)=>Rule(pattern,options).Matches(s);
    internal static string Replace(string s,string pattern,string text,RegexOptions options=RegexOptions.None)=>Rule(pattern,options).Replace(s,text);
}