using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace WordBridge;

// A bounded grammar for recurring in-game speech acts. Templates are not looked
// up by mod or localization key. Typed fields prevent a place from being used
// as a person or a verb, and distinguish giver, receiver and grammatical voice.
internal static class Conversation
{
    const RegexOptions CI=RegexOptions.IgnoreCase|RegexOptions.CultureInvariant|RegexOptions.ExplicitCapture;
    static readonly Regex Field=new(@"\{(?<key>[a-z0-9]+)\}",RegexOptions.CultureInvariant);
    static readonly Regex Interval=new(@"\A(?<n>[1-9][0-9]{0,7}|0|\{[A-Za-z0-9_]{1,32}\}) (?<unit>seconds?|minutes?|hours?|days?|weeks?|months?|years?)\z",CI);
    static readonly Regex Money=new(@"^(?<n>[0-9]{1,8}|\{[A-Za-z0-9_]{1,32}\}) (?<unit>copper|silver|gold|platinum|coins?|(?:copper|silver|gold|platinum) coins?)$",CI);
    static readonly Dictionary<string,string> terms=new(StringComparer.OrdinalIgnoreCase);
    static readonly Dictionary<string,string[]> sayings=new(StringComparer.OrdinalIgnoreCase);
    static readonly Dictionary<string,List<Frame>> patterns=new(StringComparer.OrdinalIgnoreCase);

    internal static bool IsSpeech(int role)=>role is KoreanRole.Dialogue or KoreanRole.Casual or KoreanRole.Commanding;
    static int Voice(int role)=>role==KoreanRole.Casual?1:role==KoreanRole.Commanding?2:0;
    static string Head(string s)
    {
        int p=s.IndexOf(' ');
        return p<0?s:s[..p];
    }
    static string Normalize(string text)=>text.Replace('’','\'');
    static string Identity(string group,string word,string feature)=>group+"\t"+word+"\t"+feature;
    static string Term(string group,string word,string feature)=>terms.GetValueOrDefault(Identity(group,word,feature));
    static Conversation()
    {
        foreach(var s in ConversationData.Forms){
            var r=s.Split('\t');
            terms.Add(Identity(r[0],r[1],r[2]),r[3]);
        }
        foreach(var s in ConversationData.Idioms){
            var r=s.Split('\t');
            sayings.Add(Normalize(r[0]),r[1..]);
        }
        foreach(var s in ConversationData.Sentences){
            var r=s.Split('\t');
            var first=Head(r[1]);
            if(!patterns.TryGetValue(first,out var list))patterns[first]=list=new();
            list.Add(new Frame(r[0],r[1],r[2..]));
        }
    }

    // A normal Korean sentence can move an item after a place or person.
    // With two format variables tML must see their original order. Use an
    // equally natural construction that keeps the pair in source order.
    static string FixedOrder(string text)=>text switch {
        "{z}에 있는 {o} 가져다주시겠어요?"=>"{o} {z}에서 가져다주시겠어요?",
        "{z}에 있는 {o} 나한테 가져다줄래?"=>"{o} {z}에서 좀 가져다줄래?",
        "{z}에서 제 {o} 찾으셨나요?"=>"제 {o} {z}에서 찾으셨나요?",
        "{z}에서 내 {o} 찾았어?"=>"내 {o} {z}에서 찾았어?",
        "{z}에서 내 {o} 찾았느냐?"=>"내 {o} {z}에서 찾았느냐?",
        "{h}에게 {o} 건네셨나요?"=>"{o} {h}에게 건네셨나요?",
        "{h}한테 {o} 줬어?"=>"{o} {h}한테 줬어?",
        "제가 {o} 잃어버렸다는 건 {h}에게 비밀이에요."=>"{h}한테는 제가 {o} 잃어버렸다고 말하지 마세요.",
        "나 {o} 잃어버린 거 {h}한테 이르지 마."=>"{h}한테 나 {o} 잃어버린 거 이르지 마.",
        "{z}에 쓰실 {o} 두고 왔어요." or "{z}에 받으실 {o} 두고 왔어요."=>"쓰시라고 {o} {z}에 두고 왔어요.",
        "널 위해 {z}에 {o} 두고 왔어."=>"너 쓰라고 {o} {z}에 두고 왔어.",
        "제가 {h}에게 {o} 전할게요."=>"제가 {o} {h}에게 전할게요.",
        "내가 {h}한테 {o} 줄게."=>"내가 {o} {h}한테 줄게.",
        "{z}에 {o} 두고 가셨어요."=>"{o} {z}에 두고 가셨어요.",
        "너 {z}에 {o} 두고 갔어."=>"너 {o} {z}에 두고 갔어.",
        _=>text
    };

    sealed class Frame
    {
        readonly string kind;
        // Many first words share a large set of frames. Reject an impossible
        // literal prefix before paying to construct the matching expression.
        readonly Lazy<Regex> source;
        readonly string prefix;
        readonly string[] choices;
        public Frame(string kind,string english,string[] outputs)
        {
            this.kind=kind;choices=outputs;
            int first=english.IndexOf('{');
            prefix=first>0?english[..first]:"";
            source=new Lazy<Regex>(()=>Compile(english));
        }
        static Regex Compile(string english)
        {
            var seen=new HashSet<string>();
            int pos=0;
            var rx=new StringBuilder(@"\A");
            foreach(Match m in Field.Matches(english)){
                rx.Append(Regex.Escape(english[pos..m.Index]));
                string key=m.Groups["key"].Value;
                if(key=="art")rx.Append(@"(?:a|an)");
                else if(!seen.Add(key))rx.Append(@"\k<"+key+">");
                else {
                    string shape=key switch {
                        "m" or "d"=>@"(?:\d{1,8}|\{[A-Za-z0-9_]{1,32}\}) [a-zA-Z ]{2,18}",
                        "a" or "do"=>@"[a-zA-Z' -]{2,54}?",
                        _=>@"(?:[a-zA-Z][a-zA-Z' -]{0,61}?|\{[A-Za-z0-9_]{1,32}\})"
                    };
                    rx.Append("(?<"+key+">"+shape+")");
                }
                pos=m.Index+m.Length;
            }
            string tail=english[pos..];
            if(tail.EndsWith('.'))rx.Append(Regex.Escape(tail[..^1])).Append(@"\.?");
            else rx.Append(Regex.Escape(tail));
            return new Regex(rx.Append(@"\z").ToString(),CI);
        }

        static string Entity(Match match,string key,TooltipContext context,string mod)
        {
            if(!match.Groups[key].Success)return null;
            string name=match.Groups[key].Value;
            if(name[0]=='{')return name;
            if(context!=null && context.Registered(mod,name,out var exact))return exact;
            return Term(key,name,"base");
        }
        static string Time(string text)
        {
            var value=Interval.Match(text);
            if(!value.Success)return null;
            string unit=value.Groups["unit"].Value.ToLowerInvariant().TrimEnd('s') switch {
                "second"=>"초","minute"=>"분","hour"=>"시간","day"=>"일",
                "week"=>"주","month"=>"개월","year"=>"년",_=>null
            };
            return unit==null?null:value.Groups["n"].Value+unit;
        }
        static string Cost(string text)
        {
            var m=Money.Match(text);
            if(!m.Success)return null;
            string count=m.Groups["n"].Value;
            string unit=m.Groups["unit"].Value.ToLowerInvariant();
            if(unit.EndsWith('s'))unit=unit[..^1];
            string label=unit switch {
                "copper coin"=>"동화","silver coin"=>"은화","gold coin"=>"금화","platinum coin"=>"백금화",
                "coin"=>"동전","copper"=>"코퍼","silver"=>"실버","gold"=>"골드","platinum"=>"플래티넘",_=>null
            };
            return label==null?null:unit.Contains("coin",StringComparison.Ordinal)?label+" "+count+"개":count+label;
        }
        static string Inflect(string noun,string mark)
        {
            if(string.IsNullOrEmpty(noun))return null;
            if(mark is "k" or "h" or "z")return noun;
            if(noun[^1]=='}'){
                // The final sound of an unreplaced variable is unknown.
                return mark switch {
                    "o" or "ho"=>noun+"을(를)","t" or "ht"=>noun+"은(는)","u" or "hu" or "u2"=>noun+"이(가)",
                    "c" or "hc"=>noun+"과(와)","l"=>noun+"(으)로",_=>null
                };
            }
            if(noun[^1] is <'가' or >'힣')return null;
            int j=(noun[^1]-'가')%28;
            return mark switch {
                "o" or "ho"=>noun+(j==0?"를":"을"),"t" or "ht"=>noun+(j==0?"는":"은"),
                "u" or "hu" or "u2"=>noun+(j==0?"가":"이"),
                "c" or "hc"=>noun+(j==0?"와":"과"),"l"=>noun+(j is 0 or 8?"로":"으로"),_=>null
            };
        }
        internal string Render(string english,int voice,TooltipContext context,string mod)
        {
            string output=choices[voice];
            if(output.Length==0)return null;
            if(prefix.Length>0 && !english.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))return null;
            var m=source.Value.Match(english);
            if(!m.Success)return null;
            string Token(string key)=>m.Groups[key].Value;
            string word=null,person=null,place=null,act=null;
            if(kind=="noun"){
                word=Entity(m,"w",context,mod);person=Entity(m,"n",context,mod);place=Entity(m,"p",context,mod);
                if(m.Groups["w"].Success && word==null || m.Groups["n"].Success && person==null ||
                    m.Groups["p"].Success && place==null)return null;
            }else if(kind=="interval"){
                if(Time(Token("d")) is not string time)return null;
                word=time;
                person=Entity(m,"n",context,mod);
                if(m.Groups["n"].Success && person==null)return null;
            }else if(kind=="amount"){
                word=Cost(Token("m"));
                if(word==null)return null;
            }else {
                act=Token(kind=="agency"?"do":"a");
                if(act.Length==0)return null;
            }
            if(kind=="noun" && english.Count(c=>c=='{')>1)output=FixedOrder(output);
            bool ok=true;
            string result=Field.Replace(output,slot=>{
                string name=slot.Groups["key"].Value;
                if(kind=="interval" && name is "d" or "di")return name=="d"?word:Inflect(word,"u");
                string value=act!=null?Term(kind,act,name):
                    Inflect(name=="z"?place:name[0]=='h'||name=="u2"?person:word,name);
                if(value==null)ok=false;
                return value??"";
            });
            return ok?result:null;
        }
    }
    internal static string Translate(string text,int role,TooltipContext context,string owner)
    {
        if(!IsSpeech(role) || text.Length is <3 or >224 || text.AsSpan().IndexOfAny("\t\r\n[]<>\\")>=0)return null;
        string stripped=Normalize(text);
        int voice=Voice(role);
        if(sayings.TryGetValue(stripped,out var idiom) && idiom[voice].Length>0)return idiom[voice];
        if(!patterns.TryGetValue(Head(stripped),out var group))return null;
        foreach(var frame in group){
            var answer=frame.Render(stripped,voice,context,owner);
            if(answer!=null)return answer;
        }
        if(stripped.EndsWith('!') && !stripped.EndsWith("!!",StringComparison.Ordinal)){
            var period=stripped[..^1]+".";
            foreach(var frame in group){
                var answer=frame.Render(period,voice,context,owner);
                if(answer!=null && answer.EndsWith('.'))return answer[..^1]+"!";
            }
        }
        return null;
    }
}
