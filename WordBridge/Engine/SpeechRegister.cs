using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace WordBridge;

// A second decoder is allowed to change register, not the substance of an
// utterance. No affixes are appended to generated text. Ambiguous narration,
// quoted speech and unusual punctuation keep their original model prediction.
internal static class SpeechRegister
{
    static readonly Regex End=new(@"(?<=[.!?]) +(?=[가-힣A-Za-z])",RegexOptions.CultureInvariant);
    static readonly Regex Polite=new(@"(?:요|니다|시오|습니까|십시오|죠|십니까|인가요|신가요)$",RegexOptions.CultureInvariant);
    static readonly Regex Plain=new(@"(?:잖아|했지|었지|였지|했어|겠지|겠어|잖니|거든|한다|는데|던데|야지|이네|구나|겠군|구먼|예정이다|왔어|해|아|어|야|줘|가라|기다려|그래|란다|단다|시게|이군|겠니|거니|[할일을될]까|했네|[는하이]냐|[다구]나|없지|없다|왔다|[았었였됐했]다|했느냐|해 봐|거라|마라|말라|리라|하라|할래|줄래|될래)$",RegexOptions.CultureInvariant);
    static readonly Regex Strong=new(@"(?:습니다|십니다|십시오|세요|[예이]요|[했었겠았어지아든네군]요|신가요|인걸요|[입합됩]니다|시죠|합니다|[까나군]요)$",RegexOptions.CultureInvariant);
    static readonly Regex Marker=new(@"(?:않|아니|아닌|못|없|말라|지 마|지 말|(?:^| )안 |아냐|아닙|안 돼|모르|몰라|부족|불가|싫|불가능|금지)",RegexOptions.CultureInvariant);
    static readonly Regex Subject=new(@"(?:^| )(?:너는|네가|넌|네게|너한테|너를|널|너에게|당신이|그쪽이|자네가)(?: |$)",RegexOptions.CultureInvariant);
    static readonly Regex Personal=new(@"(?:^| )(?:나는|내가|난|내게|나한테|나를|날|나에게|제가|전|저는|제게|저한테|저를|절|저에게)(?: |$)",RegexOptions.CultureInvariant);
    static readonly Regex Tokens=new(@"[가-힣]+",RegexOptions.CultureInvariant);
    static readonly Regex Suspicious=new(@"(?:(?:주인님|손님|선생님|오빠|형님|할아버지|누님|아가씨|그녀|소년|아가|왕자님|자네|나리|공주님|용사님|폐하|신하|당신|그럼|여보|소녀|누나|꼬마|주군|대장님|형제)|(?:\d+(?:[.]\d+)?%?))",RegexOptions.CultureInvariant);
    static readonly Regex ProtectedMeaning=new(@"상승|감소|증가|하락|소모|삭제|제거|파괴|회복|치료|받았|주었|줬|잃|훔|죽|살리|돌려|팔았|찾았|돌아|사망|얻었|획득|피해|대미지|공격|면역|불가|허용|반드시|이전|이후|전까지|때까지|이상|이하|초과|미만|이내|동안|매일|밖에|적중|피격|처치|패배|승리|중첩|부활|차단|변경|제한|구매|판매|빌려|빌리|빌린|빌렸|닫았|열었|늘었|줄었|어제|오늘|내일|여기|거기|보냈|때문|대신|전부|최대|최소|%|[⇔↑↓↔→←]",RegexOptions.CultureInvariant);
    static readonly Regex Topic=new(@"\b(?:borrow\w*|le(?:nd|nt)|owe\w*|sell\w*|sold|bought|sells|buy\w*|give|gave|get paid|told|lied|paid|take|took|taken|send|sent)\b",RegexOptions.CultureInvariant|RegexOptions.IgnoreCase);
    internal static int Register(string text)
    {
        var s=text.TrimEnd('.',',','!','?','~','…',' ');
        if(Polite.IsMatch(s))return 4;
        if(Plain.IsMatch(s))return 5;
        return 0;
    }
    internal static bool Need(int role,string source,string answer)
    {
        if(role is not (4 or 5 or 9)||string.IsNullOrEmpty(answer)||string.IsNullOrEmpty(source) ||
            source.Length>165||answer.Length<3||answer.Length>150 ||
            source.AsSpan().IndexOfAny("\"‘“”")>=0||source.Contains("...")||Topic.IsMatch(source)||
            !SourceRules.Korean.IsMatch(answer))return false;
        return role==4? Register(answer)==5:Strong.IsMatch(answer.TrimEnd('.',',','!','?','~','…',' '));
    }
    // Check every sentence in the same position. A character bigram overlap
    // test is conservative and intentionally rejects even some good paraphrases.
    static bool Similar(string a,string b)
    {
        static string Clean(string s)=>string.Concat(Tokens.Matches(s).Select(m=>m.Value));
        string x=Clean(a),y=Clean(b);
        if(x.Length<3 || y.Length<3 || x.Length>y.Length+5 || y.Length>x.Length+6)return false;
        int prefix=0;
        while(prefix<Math.Min(x.Length,y.Length) && x[prefix]==y[prefix])prefix++;
        if(prefix>=Math.Max(2,Math.Max(x.Length,y.Length)-3) &&
            prefix*2>=Math.Min(x.Length,y.Length))return true;
        int common=0;
        for(int i=0;i+1<x.Length;i++)
            if(y.AsSpan().IndexOf(x.AsSpan(i,2))>=0)common++;
        return common*100>=60*(x.Length-1) && common*100>=54*(y.Length-1);
    }
    internal static bool Accept(int role,string source,string first,string other)
    {
        if(string.IsNullOrEmpty(first) || first==other || string.IsNullOrWhiteSpace(other) || other.Length>160 ||
            other.Contains('\n') || other.AsSpan().IndexOfAny(@"<>[]{}\▁�")>=0)return false;
        int end=Register(other);
        if(role==4?end!=4:end!=5)return false;
        if(!RetryPolicy.Numeric(source,other)||!RetryPolicy.Numeric(first,other)||
            RetryPolicy.Inverted(source,other)||MeaningCheck.ReversedEffect(source,other))return false;
        if(!Suspicious.Matches(first).Select(m=>m.Value).SequenceEqual(Suspicious.Matches(other).Select(m=>m.Value)))return false;
        if(!ProtectedMeaning.Matches(first).Select(m=>m.Value).SequenceEqual(ProtectedMeaning.Matches(other).Select(m=>m.Value)))return false;
        string[] xs=End.Split(first),ys=End.Split(other);
        if(xs.Length!=ys.Length||xs.Length>3)return false;
        for(int i=0;i<xs.Length;i++){
            string a=xs[i],b=ys[i];
            if(a==b)continue;
            if(a.Contains('?')!=b.Contains('?')||a.Contains('!')!=b.Contains('!') ||
                Marker.IsMatch(a)!=Marker.IsMatch(b) || Subject.IsMatch(a)!=Subject.IsMatch(b) ||
                Personal.IsMatch(a)!=Personal.IsMatch(b) || !Similar(a,b))return false;
            if(i+1<xs.Length && Register(b)==(role==4?5:4))return false;
        }
        return true;
    }
}
