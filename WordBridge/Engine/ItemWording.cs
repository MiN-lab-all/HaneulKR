using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using static WordBridge.ItemReferenceScanner;

namespace WordBridge;

internal static class ItemWording
{
    // Limit changes to the suffix immediately following a verified name.
    // In [c/...:name] the suffix belongs outside the closing bracket.
    static readonly Regex Suffix=new(@"\G(?<end>(?:\]|</color>|['""’”」])*)(?<case>을\(를\)|이\(가\)|은\(는\)|와\(과\)|과\(와\)|\(으\)로|으로|로|이랑|랑|이나|나|이든|든|이든지|든지|이라도|라도|을|를|과|와|이|가|은|는)(?=$|[\s\p{P}\p{S}]|(?:만|도|는|서|써|부터|까지|의|만큼|조차|부터는)(?:$|[\s\p{P}]))",RegexOptions.CultureInvariant);
    internal static string Change(string line,int start,int length,string value,bool suffix=true)
    {
        int end=start+length;
        int last=value.Length-1;
        while(last>0 && value[last] is '』' or '」' or '”' or ')' or '’')last--;
        if(!suffix||last<0||value[last] is <'가' or >'힣')return line[..start]+value+line[end..];
        var after=Suffix.Match(line,end);
        if(!after.Success)return line[..start]+value+line[end..];
        int jong=(value[last]-'가')%28;
        bool tail=jong!=0;
        string particle=after.Groups["case"].Value switch {
            "이(가)" or "이" or "가"=>tail?"이":"가",
            "을(를)" or "을" or "를"=>tail?"을":"를",
            "은(는)" or "은" or "는"=>tail?"은":"는",
            "와(과)" or "과(와)" or "와" or "과"=>tail?"과":"와",
            "이랑" or "랑"=>tail?"이랑":"랑",
            "이나" or "나"=>tail?"이나":"나",
            "이든" or "든"=>tail?"이든":"든",
            "이든지" or "든지"=>tail?"이든지":"든지",
            "이라도" or "라도"=>tail?"이라도":"라도",
            _=>jong is 0 or 8?"로":"으로"
        };
        return line[..start]+value+after.Groups["end"].Value+particle+line[(after.Index+after.Length)..];
    }
    static bool Edge(char c)=>char.IsAsciiLetterOrDigit(c)||c is '_' or '-';
    // Bind against the same unmodified line. A short name must not change
    // the start of a longer one, nor be matched inside its Korean spelling.
    internal static string English(string line,List<ItemMention> words,int number)
    {
        if(string.IsNullOrEmpty(line))return line;
        List<(int Start,int Length,string Value)> edits=null;
        MatchCollection hidden=null;
        HashSet<string> done=null;
        foreach(var w in words){
            if(w.Line!=number||w.Color>=0||w.HeadingId!=null||w.Display() is not string value)continue;
            string term=w.Text;
            int start=line.IndexOf(term,StringComparison.OrdinalIgnoreCase);
            if(start<0 || !(done??=new(StringComparer.OrdinalIgnoreCase)).Add(term))continue;
            hidden??=Protected.Matches(line);
            var same=words.Count<2?null:words.Where(x=>x.Line==number && x.Color<0 && x.HeadingId==null &&
                x.Text.Equals(term,StringComparison.OrdinalIgnoreCase)).ToList();
            int ordinal=0;
            do{
                int end=start+term.Length;
                if((start==0||!Edge(line[start-1])) && (end==line.Length||!Edge(line[end])) &&
                   !hidden.Any(m=>m.Index<end && m.Index+m.Length>start) &&
                   (edits==null||!edits.Any(x=>x.Start<end && x.Start+x.Length>start))){
                    string label=same is {Count:>1} ? (ordinal<same.Count?same[ordinal++].Display():null) : value;
                    if(label!=null && !WithinVisible(line,start,end,words,number))
                        (edits??=new()).Add((start,term.Length,label));
                }
                start=line.IndexOf(term,end,StringComparison.OrdinalIgnoreCase);
            }while(start>=0);
        }
        if(edits==null)return line;
        edits.Sort((a,b)=>b.Start.CompareTo(a.Start));
        foreach(var edit in edits)line=Change(line,edit.Start,edit.Length,edit.Value);
        return line;
    }
    static bool WithinVisible(string line,int start,int end,List<ItemMention> words,int number)
    {
        foreach(var w in words){
            if(w.Line!=number||w.Display() is not string value||value.Length<end-start)continue;
            int at=Math.Max(0,end-value.Length);
            int pos=line.IndexOf(value,at,StringComparison.Ordinal);
            while(pos>=0 && pos<=start){
                if(pos+value.Length>=end)return true;
                pos=line.IndexOf(value,pos+1,StringComparison.Ordinal);
            }
        }
        return false;
    }
    static readonly Regex Continued=new(@"[.!?。！？,;:…]|(?:효과를|사용하면|있습니다|합니다|됩니다|하세요|하십시오|필요합니다|소모해|버튼을|키를|돌아갑니다|해제|활성화|비활성화)(?:\s|$)");
    internal static string Located(string line,ItemMention mention,string value)
    {
        if(mention.HeadingId!=null){
            var row=Heading.Match(line);
            if(!row.Success || row.Groups["id"].Value!=mention.HeadingId)return line;
            var caption=row.Groups["body"];
            var before=caption.Value.TrimEnd();
            if(before==value || Protected.IsMatch(before) || before.Length==0)return line;
            return Change(line,caption.Index,before.Length,value,false);
        }
        if(mention.Color<0)return line;
        var spans=Colors.Matches(line);
        if(mention.Color>=spans.Count)return line;
        var body=spans[mention.Color].Groups["body"];
        if(body.Value.Contains(value,StringComparison.Ordinal)||body.Value.Length>110||
           Protected.IsMatch(body.Value)||Continued.IsMatch(body.Value))return line;
        // Some human translations placed the grammatical suffix inside the
        // colour span. Do not discard it when re-binding a label.
        return Change(line,body.Index,body.Length,value);
    }
}

// Approved exceptions for old Korean paraphrases and abbreviations. Both
// the exact source ID and the original translated line must match. Offsets
// cannot escape their line. Each replacement still resolves the current
// item name, including one supplied by a player, at publication time.
internal sealed class ItemReferenceReview
{
    internal sealed record Fix(string SourceId,int Line,int Start,int Length,string Prior,string Format,ItemLabel[] Names);
    readonly Dictionary<string,List<Fix>> data=new(StringComparer.Ordinal);
    internal ItemReferenceReview(Stream stream,ItemNameIndex index)
    {
        if(stream==null)return;
        using var reader=new StreamReader(stream,Encoding.UTF8);
        while(reader.ReadLine() is string row){
            if(row.Length<65 || row[0]=='#')continue;
            string[] r=row.Split('\t');
            if(r.Length!=9||!int.TryParse(r[1],out int line)||!int.TryParse(r[2],out int start)||!int.TryParse(r[3],out int length) ||
               line<0||start<0||length<1||start>4096||length>4096)continue;
            var targets=r[6].Split('|',StringSplitOptions.RemoveEmptyEntries).Select(k=>index.ByKey.GetValueOrDefault(k)).ToArray();
            if(targets.Length==0||targets.Any(x=>x==null) || targets.Length!=r[7].Split('|').Length)continue;
            if(!targets.Select(x=>SourceRules.Id(x.Key,x.English)).SequenceEqual(r[7].Split('|')))continue;
            if(!data.TryGetValue(r[8],out var fixes))data[r[8]]=fixes=new();
            fixes.Add(new(r[0],line,start,length,r[4],r[5],targets));
        }
        foreach(var group in data.Values)group.Sort((a,b)=>b.Start.CompareTo(a.Start));
    }
    internal List<Fix> Find(Entry item)
    {
        if(!data.TryGetValue(item.Key,out var rules))return null;
        string id=SourceRules.Id(item.Key,item.Text);
        return rules.TrueForAll(x=>x.SourceId.Equals(id,StringComparison.Ordinal))?rules:null;
    }
    internal static string Apply(List<Fix> fixes,int number,string line){
        if(fixes==null)return line;
        string prior=null;
        int limit=line.Length;
        foreach(var fix in fixes){
            if(fix.Line!=number || fix.Start+fix.Length>limit || fix.Prior!=(prior??=SourceRules.Id("",line)))continue;
            if(fix.Names.Any(x=>x.Visible==null))continue;
            string replacement=fix.Format;
            for(int i=0;i<fix.Names.Length;i++){
                string token="@"+i+"@";
                int offset=replacement.LastIndexOf(token,StringComparison.Ordinal);
                while(offset>=0){
                    replacement=ItemWording.Change(replacement,offset,token.Length,fix.Names[i].Visible);
                    offset=offset>0?replacement.LastIndexOf(token,offset-1,StringComparison.Ordinal):-1;
                }
            }
            line=ItemWording.Change(line,fix.Start,fix.Length,replacement);
            limit=fix.Start;
        }
        return line;
    }
}
