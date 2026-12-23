using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using static WordBridge.ItemReferenceScanner;

namespace WordBridge;

// Plans contain English surface forms only. A decoder and its journal see
// the same stable source regardless of which name finishes first. Final
// publication resolves the accepted Korean spelling once both are ready.
internal sealed class ItemPhrases
{
    internal readonly List<ItemMention> Words;
    internal ItemLabel Direct {get;init;}
    internal readonly List<ItemReferenceReview.Fix> Fixes;
    internal bool Binds=>Words is {Count:>0};
    internal ItemPhrases(List<ItemMention> words,List<ItemReferenceReview.Fix> fixes)
    {
        // LINQ ordering is stable for repeated names and item icons.
        Words=words is {Count:>1}?words.OrderByDescending(w=>w.Text.Length).ToList():words;Fixes=fixes;
    }
    internal bool Ready(){
        if(Direct!=null)return Direct.Visible!=null;
        if(Words!=null && Words.Any(x=>x.Candidates.Any(c=>c.Visible==null)))return false;
        return Fixes==null||Fixes.All(x=>x.Names.All(n=>n.Visible!=null));
    }
    internal string Render(string value)
    {
        int n=0,at=0;
        StringBuilder result=null;
        foreach(Match sep in Lines.Matches(value)){
            result??=new();
            result.Append(Row(value[at..sep.Index],n++)).Append(sep.Value);
            at=sep.Index+sep.Length;
        }
        string last=Row(value[at..],n);
        return result==null?last:result.Append(last).ToString();
    }
    string Row(string input,int n)
    {
        string result=ItemReferenceReview.Apply(Fixes,n,input);
        if(Words!=null){
            foreach(var word in Words){
                if(word.Line!=n || word.Display() is not string display)continue;
                if(word.Color>=0 || word.HeadingId!=null)result=ItemWording.Located(result,word,display);
            }
            result=ItemWording.English(result,Words,n);
        }
        return result;
    }

    // Predict already protects variables with per-sentence numeric slots.
    // Reuse those checks, including the exact count and order requirement.
    internal string Protect(string segment,Func<string,string> reserve)
    {
        if(!Binds||string.IsNullOrEmpty(segment))return segment;
        var all=Words.Where(x=>x.Candidates.Length==1).OrderByDescending(x=>x.Text.Length);
        foreach(var word in all){
            int at=segment.IndexOf(word.Text,StringComparison.Ordinal);
            if(at<0)continue;
            if(at==0 && word.Text.Length==segment.Length)continue;
            while(at>=0){
                int end=at+word.Text.Length;
                if((at==0||!Edge(segment[at-1]))&&(end==segment.Length||!Edge(segment[end]))){
                    var marker=reserve(word.Text);
                    segment=segment[..at]+marker+segment[end..];
                    end=at+marker.Length;
                }
                at=segment.IndexOf(word.Text,end,StringComparison.Ordinal);
            }
        }
        return segment;
        static bool Edge(char c)=>char.IsAsciiLetterOrDigit(c)||c is '_' or '-';
    }

    // Only complete grammatical patterns are generated. Anything with an
    // unrecognized condition, negation or additional effect goes through
    // the normal translator with its item names protected.
    static readonly Regex Shape=new(
        @"^(?<lead>[\t ]*)(?<set>set bonus[ \t]*:[ \t]*)?(?<verb>consumes?|uses?|requires?|needs?|costs?|grants? (?:the )?effects? of|provides? (?:the )?effects? of|has (?:the )?effects? of|material for|crafted with|made from|can be crafted (?:with|from)|crafting material for|upgrades? to|used to craft|turns? into|opens? with|can be opened with|equip|equips|grants?) +(?:(?<num>\{[\w:.-]+\}|\d+|one|an?|the)(?: +pieces? of)? +)?(?<target>~)(?: +(?<after>as (?:ammo|ammunition|fuel|bait)|to (?:fire|activate|use|open)|on (?:use|hit)|when (?:used|equipped)|per (?:shot|use|hit|second)))?(?<end>[.!]?)(?<trail>[\t ]*)$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    static readonly Regex Prefix=new(@"(?:\[(?:i(?:/[\w,]+)?|item|centeritem):[\w./]+\][ \t]*)+$",RegexOptions.CultureInvariant);
    static readonly Regex Convert=new(@"^(?<lead>[ \t]*)(?<set>set bonus: )?(?<verb>converts?|turns?|transforms?|upgrades?|combines?) +~ +(?<prep>into|to|with) +~(?<end>[.!]?)(?<tail>[ \t]*)$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    internal string Document(string source,bool resolved=false)
    {
        if(!Binds||source.Length>2100)return null;
        if(Fixes!=null&&!source.StartsWith("Effects of ",StringComparison.OrdinalIgnoreCase))return null;
        var parts=Lines.Split(source);
        if(parts.Length==1)return Template(source,resolved);
        var result=new StringBuilder();
        int offset=0;
        foreach(var row in parts){
            int next=source.IndexOf(row,offset,StringComparison.Ordinal);
            if(next<0)return null;
            result.Append(source,offset,next-offset);
            if(string.IsNullOrWhiteSpace(row))result.Append(row);
            else{
                string line=Template(row,resolved);
                if(line==null)return null;
                result.Append(line);
            }
            offset=next+row.Length;
        }
        return result.Append(source,offset,source.Length-offset).ToString();
    }
    static readonly Regex Limit=new(@"^(?<lead>[ \t]*)(?<kind>cannot fire without|can't fire without|unable to fire without|does not consume|doesn't consume|will not consume|does not require|doesn't require)(?: (?:an?|the))? +~(?<end>[.!]?)(?<trail>[ \t]*)$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    static readonly Regex Condition=new(@"^(?<lead>[ \t]*)(?:(?<trigger>when hit|on hit|on kill|when fully charged|while charging|when equipped|on use|when used|on attack|when attacking),? +)?(?:the item |this item )?consumes? +(?:(?<num>\d+|one|an?|\{[\w:.-]+\}) +)?~(?: +when your (?<stat>life|health|mana) is (?<compare>below|above|at least|at most) (?<limit>(?:\d+|\{[\w:.-]+\})%))?(?<end>[.!]?)(?<trail>[ \t]*)$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    static string Units(string number)=>number.ToLowerInvariant() switch {
        "" or "a" or "an" or "the"=>"",
        "one"=>" 한 개",_=>" "+number+"개"
    };
    static string Triggered(Match m,string name)
    {
        string intro=m.Groups["trigger"].Value.ToLowerInvariant() switch {
            "when hit"=>"피격 시 ","on hit"=>"적중 시 ","on kill"=>"처치 시 ",
            "when fully charged"=>"완전히 충전되면 ","while charging"=>"충전 중에는 ",
            "when equipped"=>"장착 시 ","on use" or "when used"=>"사용 시 ",
            "on attack" or "when attacking"=>"공격 시 ",_=>""
        };
        if(m.Groups["stat"].Success){
            if(intro.Length>0)return null;
            string stat=m.Groups["stat"].Value.Equals("mana",StringComparison.OrdinalIgnoreCase)?"마나가 ":"체력이 ";
            intro=stat+m.Groups["limit"].Value+(m.Groups["compare"].Value.ToLowerInvariant() switch {
                "below"=>" 미만이면 ","above"=>"를 초과하면 ","at least"=>" 이상이면 ", _=>" 이하면 "
            });
        }
        string count=Units(m.Groups["num"].Value);
        return m.Groups["lead"].Value+intro+name+(count.Length>0?count+"를":"을")+" 소모합니다"+m.Groups["end"].Value+m.Groups["trail"].Value;
    }
    static readonly Regex Chance=new(
        @"^(?<lead>[ \t]*)(?:(?<when>on hit|when hit|on kill|when attacking|when struck|when firing|when used|on use|when fully charged),? +)?(?:(?:you )?have +|has +)?(?:a +)?(?<chance>(?:\d+(?:\.\d+)?|\{[a-zA-Z0-9_.:-]+\})%) +chance to +(?<not>not +)?consume +(?:(?<num>\d+|one|an?|\{[\w:.-]+\}) +)?~(?<end>[.!]?)(?<trail>[ \t]*)$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    static readonly Regex Input=new(
        @"^(?<lead>[ \t]*)(?<verb>hold|press|release|double tap) +(?<key>Shift|Ctrl|Alt|LMB|RMB|\{[a-zA-Z0-9_.:-]+\}) +to +consume +(?:(?<num>\d+|one|an?|\{[\w:.-]+\}) +)?~(?<end>[.!]?)(?<trail>[ \t]*)$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    static string Consumption(string form,string name)
    {
        var m=Chance.Match(form);
        string intro;
        if(m.Success){
            string trigger=m.Groups["when"].Value.ToLowerInvariant() switch {
                "on hit"=>"적중 시 ","when hit" or "when struck"=>"피격 시 ","on kill"=>"처치 시 ",
                "when attacking"=>"공격 시 ","when firing"=>"발사 시 ","when fully charged"=>"완전히 충전되면 ",
                "when used" or "on use"=>"사용 시 ",_=>""
            };
            intro=trigger+m.Groups["chance"].Value+" 확률로 ";
        }else{
            m=Input.Match(form);
            if(!m.Success)return null;
            string action=m.Groups["verb"].Value.ToLowerInvariant() switch {
                "hold"=>" 길게 누르면 ","double tap"=>" 두 번 누르면 ","release"=>" 놓으면 ",_=>" 누르면 "
            };
            intro=m.Groups["key"].Value+" 키를"+action;
        }
        string count=Units(m.Groups["num"].Value);
        return m.Groups["lead"].Value+intro+name+(count.Length>0?count+"를":"을")+
            (m.Groups["not"].Success?" 소모하지 않습니다":" 소모합니다")+m.Groups["end"].Value+m.Groups["trail"].Value;
    }
    internal string Template(string line,bool resolved=false)
    {
        if(!Binds||line.Length>420||line.Contains('~')||line.Contains('\n')||line.Contains('\r'))return null;
        var parts=new List<string>();
        var unique=new HashSet<string>();
        foreach(var w in Words){
            if((w.Candidates.Length!=1 && (!resolved||w.Display()==null)))continue;
            if(line==w.Text)return null;
            if(!line.Contains(w.Text,StringComparison.Ordinal))continue;
            string literal=w.Text;
            if(w.Color>=0){
                // The same English label can follow two different item icons.
                // Use the colour at this occurrence, even if both labels match.
                var spans=Colors.Matches(line);
                var span=w.Color<spans.Count && spans[w.Color].Groups["body"].Value==w.Text
                    ?spans[w.Color]:spans.FirstOrDefault(m=>m.Groups["body"].Value==w.Text);
                if(span==null)continue;
                literal=span.Value;
            }
            
            if(unique.Add(literal))parts.Add(literal);
        }
        if(parts.Count==0)return null;
        parts.Sort((a,b)=>b.Length.CompareTo(a.Length));
        var tokens=new List<string>();
        string form=line;
        for(int i=0;i<3;i++){
            int next=form.Length;
            string name=null;
            // A short label may also be the internal ID in an icon. Only
            // reserve visible text and keep full colour spans together.
            var hidden=form.AsSpan().IndexOfAny("[<{\\%")<0 ? null:Protected.Matches(form);
            foreach(var part in parts){
                int pos=form.IndexOf(part,StringComparison.Ordinal);
                while(pos>=0 && pos<next){
                    int end=pos+part.Length;
                    bool colored=part[0] is '[' or '<';
                    if((pos==0||!Edge(form[pos-1])) && (end==form.Length||!Edge(form[end])) &&
                       (colored||hidden==null||!hidden.Any(m=>m.Index<end&&m.Index+m.Length>pos))){
                        next=pos;name=part;break;
                    }
                    pos=form.IndexOf(part,end,StringComparison.Ordinal);
                }
            }
            static bool Edge(char c)=>char.IsAsciiLetterOrDigit(c)||c is '_' or '-';
            if(name==null)break;
            int finish=next+name.Length;
            var icon=Prefix.Match(form[..next]);
            if(icon.Success)next=icon.Index;
            tokens.Add(form[next..finish]);
            form=form[..next]+"~"+form[finish..];
        }
        if(tokens.Count!=0 && ItemActionPhrases.Try(form,tokens) is string expanded)return expanded;
        if(tokens.Count==2){
            var pair=Convert.Match(form);
            if(!pair.Success)return null;
            string verb=pair.Groups["verb"].Value.ToLowerInvariant();
            bool combine=verb.StartsWith("combine",StringComparison.Ordinal);
            if(combine!=(pair.Groups["prep"].Value.Equals("with",StringComparison.OrdinalIgnoreCase)))return null;
            string op=combine?"와 결합합니다":verb.StartsWith("upgrade",StringComparison.Ordinal)?"로 업그레이드합니다":"로 바꿉니다";
            return pair.Groups["lead"].Value+(pair.Groups["set"].Success?"세트 효과: ":"")+tokens[0]+"을 "+tokens[1]+op+pair.Groups["end"].Value+pair.Groups["tail"].Value;
        }
        if(tokens.Count!=1)return null;
        if(form.Equals("Effects of ~",StringComparison.OrdinalIgnoreCase))return tokens[0]+" 효과";
        if(Consumption(form,tokens[0]) is string effect)return effect;
        var negative=Limit.Match(form);
        if(negative.Success){
            var prefix=negative.Groups["kind"].Value.ToLowerInvariant();
            string result=prefix.EndsWith("without",StringComparison.Ordinal)?" 없이는 발사할 수 없습니다":
                prefix.EndsWith("require",StringComparison.Ordinal)?"이 필요하지 않습니다":"을 소모하지 않습니다";
            return negative.Groups["lead"].Value+tokens[0]+result+negative.Groups["end"].Value+negative.Groups["trail"].Value;
        }
        var trigger=Condition.Match(form);
        if(trigger.Success && (trigger.Groups["trigger"].Success || trigger.Groups["stat"].Success))return Triggered(trigger,tokens[0]);
        var m=Shape.Match(form);
        if(!m.Success)return null;
        string v=m.Groups["verb"].Value.ToLowerInvariant();
        string quantity=m.Groups["num"].Value;
        string target=tokens[0];
        string count=Units(quantity);
        string noun=target+count;
        string obj=count.Length==0?"을":"를",subject=count.Length==0?"이":"가";
        string clause=m.Groups["after"].Value.ToLowerInvariant();
        string body;
        if(v is "consume" or "consumes" or "use" or "uses" or "require" or "requires" or "needs" or "need" or "cost" or "costs"){
            bool needs=v is "require" or "requires" or "need" or "needs";
            bool use=v is "use" or "uses";
            string intro=clause switch {
                ""=>"",
                "to fire"=>"발사하려면 ","to activate"=>"발동하려면 ","to use"=>"사용하려면 ","to open"=>"열려면 ",
                "on use" or "when used"=>"사용 시 ","when equipped"=>"장착 시 ","on hit"=>"적중 시 ",
                "per use"=>"사용할 때마다 ","per shot"=>"발사할 때마다 ","per hit"=>"적중할 때마다 ","per second"=>"매초 ",
                "as ammo" or "as ammunition" or "as fuel" or "as bait"=>"", _=>null
            };
            if(intro==null)return null;
            string purpose=clause switch {
                "as ammo" or "as ammunition"=>"탄약으로 ","as bait"=>"미끼로 ","as fuel"=>"연료로 ",_=>""
            };
            if(needs && purpose.Length!=0)return null;
            if(!needs && clause.StartsWith("to ",StringComparison.Ordinal)){
                body=noun+obj+(use?" 사용해 ":" 소모해 ")+(clause switch {
                    "to fire"=>"발사합니다","to activate"=>"발동합니다","to open"=>"엽니다",_=>null
                });
                if(clause=="to use")return null;
            }else body=intro+noun+(needs?subject+" 필요합니다":obj+" "+purpose+(use?"사용합니다":"소모합니다"));
        }else{
            if(count.Length!=0||clause.Length!=0)return null;
            body=v switch{
                "material for" or "used to craft" or "crafting material for"=>target+" 제작에 사용합니다",
                "crafted with" or "made from" or "can be crafted with" or "can be crafted from"=>target+"로 제작할 수 있습니다",
                "upgrades to" or "upgrade to"=>target+"로 업그레이드할 수 있습니다",
                "turns into" or "turn into"=>target+"로 바뀝니다",
                "can be opened with" or "open with" or "opens with"=>target+"로 열 수 있습니다",
                "equip" or "equips"=>target+"을 장착합니다",
                "grants" or "grant"=>target+"을 지급합니다",
                _=>target+"의 효과를 받습니다"
            };
        }
        return m.Groups["lead"].Value+(m.Groups["set"].Success?"세트 효과: ":"")+body+m.Groups["end"].Value+m.Groups["trail"].Value;
    }
}
