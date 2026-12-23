using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace WordBridge;

// Only the main thread owns Lang / ModItem instances. Keep the identifiers,
// not game objects, and never infer an item ID from a translated string.
internal sealed class ItemKeys
{
    internal bool ShowDynamic;
    internal volatile RuntimeItemText Overlay;
    internal readonly HashSet<string> Registered=new(StringComparer.Ordinal);
    internal readonly Dictionary<string,string> Ids=new(StringComparer.OrdinalIgnoreCase);
    internal void Add(int id,string key,string fullName)
    {
        if(string.IsNullOrEmpty(key))return;
        Registered.Add(key);
        Ids[id.ToString(CultureInfo.InvariantCulture)]=key;
        if(!string.IsNullOrEmpty(fullName))Ids[fullName]=key;
        if(key.StartsWith("ItemName.",StringComparison.Ordinal)){
            string local=key[9..];
            Ids[local]=key;
            Ids["Terraria/"+local]=key;
        }
    }
}

// A slot contains the display text actually accepted by the client. A model
// prediction, glossary entry or old cached answer is never a substitute for it.
internal sealed class ItemLabel
{
    internal readonly string Key,Owner,English;
    internal string Visible,Accepted;
    internal ItemLabel(string key,string text)
    {
        Key=key;Owner=Mod(key);English=text;
    }
    internal static string Mod(string key)
    {
        if(key.StartsWith("Mods.",StringComparison.Ordinal)){
            int end=key.IndexOf('.',5);
            if(end>5)return key[5..end];
        }
        return "Terraria";
    }
    static readonly Regex Decoration=new(@"^(?:\[(?:i(?:/[\w,]+)?|item):[^\]\r\n]+\][ \t]*)*(?:\[c/[a-zA-Z0-9{}]+:(?<name>[^\[\]\r\n]+)\]|<color=#[0-9a-fA-F]{3,8}>(?<name>[^<>\r\n]+)</color>|(?<name>[^\[\]<>\r\n]+))$",RegexOptions.CultureInvariant);
    internal static string Plain(string value)
    {
        if(string.IsNullOrWhiteSpace(value)||value.Length>180)return null;
        value=value.Trim();
        if(value.Length<=96 && value.All(c=>char.IsAsciiLetterOrDigit(c)||c is >= '가' and <='힣'||" -'()!.,’".Contains(c)))return value;
        var match=Decoration.Match(value);
        if(!match.Success)return null;
        var name=match.Groups["name"].Value.Trim();
        return name.Length is >0 and <=96 && !SourceRules.Format.IsMatch(name) && !name.Contains('\\') && !SourceRules.Unsafe.IsMatch(name)?name:null;
    }
    internal void Learn(string value)
    {
        var name=Plain(value);
        if(name!=null && SourceRules.Korean.IsMatch(name)){Visible=name;Accepted=value;}
    }
}

internal sealed class ItemNameIndex
{
    internal readonly record struct Form(string Text,ItemLabel Item,bool Inflected);
    internal readonly Dictionary<string,ItemLabel> ByKey=new(StringComparer.Ordinal);
    readonly Dictionary<string,List<Form>> first=new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string,string> byId;
    internal ItemNameIndex(Entry[] entries,ItemKeys live,ItemLanguage items)
    {
        byId=live?.Ids??new(StringComparer.OrdinalIgnoreCase);
        foreach(var e in entries){
            if(string.IsNullOrEmpty(e.Key) || !(live?.Registered.Contains(e.Key) ??
                (items.IsName(e.Key)||e.Key.StartsWith("ItemName.",StringComparison.Ordinal))))continue;
            string text=ItemLabel.Plain(e.Text);
            if(text==null || text.Length<2 || !char.IsAsciiLetterOrDigit(text[0]) ||
                SourceRules.Foreign.IsMatch(text) || !SourceRules.Latin.IsMatch(text) ||
                !char.IsAsciiLetterOrDigit(text[^1]) && text[^1] is not (')' or '!' or '?' or '』' or '.'))continue;
            var label=new ItemLabel(e.Key,text);
            if(!ByKey.TryAdd(e.Key,label))continue;
            if(live==null){
                var internalName=e.Key.EndsWith(".DisplayName",StringComparison.Ordinal)?e.Key[..^12]:e.Key;
                byId.TryAdd(label.Owner+"/"+internalName[(internalName.LastIndexOf('.')+1)..],e.Key);
            }
            Add(text,label,false);
            if(Plural(text) is string plural)Add(plural,label,true);
        }
        foreach(var group in first.Values)
            group.Sort((x,y)=>y.Text.Length.CompareTo(x.Text.Length));
    }
    static string Plural(string s)
    {
        // Inflect the head of "Soul of Light", not "Light".
        int end=s.IndexOf(" of ",StringComparison.OrdinalIgnoreCase);
        if(end<0)end=s.Length;
        if(end<2 || !char.IsAsciiLetter(s[end-1]))return null;
        int start=s.LastIndexOf(' ',end-1)+1;
        string part=s[start..end].ToLowerInvariant();
        if(part.Length<2 || part is "ammo" or "mana" or "life" or "health" or "equipment" or "wood" or "grass" ||
            part.EndsWith('s') && !part.EndsWith("ss",StringComparison.Ordinal))return null;
        string add="s";
        if(part.EndsWith("knife",StringComparison.Ordinal)){end-=2;add="ves";}
        else if(part.EndsWith('y') && !"aeiou".Contains(part[^2])){end--;add="ies";}
        else if(part.EndsWith('x')||part.EndsWith('z')||part.EndsWith("ch",StringComparison.Ordinal)||
            part.EndsWith("sh",StringComparison.Ordinal)||part.EndsWith("ss",StringComparison.Ordinal))add="es";
        return s[..end]+add+s[(start+part.Length)..];
    }
    static bool Word(char ch)=>char.IsAsciiLetterOrDigit(ch)||ch=='_';
    void Add(string text,ItemLabel name,bool inflected)
    {
        int i=1;
        while(i<text.Length&&Word(text[i]))i++;
        if(!first.TryGetValue(text[..i],out var list))first[text[..i]]=list=new();
        list.Add(new(text,name,inflected));
        if(text.Contains('’'))Add(text.Replace('’','\''),name,inflected);
    }
    internal string Icon(string code)=>code!=null && byId.TryGetValue(code,out var key)?key:null;
    // A tile's map entry may use the item's verbatim name. Require both
    // the local item identifier and the English text to match. A similar
    // title on an unrelated tile, boss or biome does not qualify.
    internal ItemLabel PlacedItem(Entry e)
    {
        const string ending=".MapEntry";
        if(!e.Key.EndsWith(ending,StringComparison.Ordinal)||!e.Key.Contains(".Tiles.",StringComparison.Ordinal))return null;
        var path=e.Key[..^ending.Length];
        var tile=path[(path.LastIndexOf('.')+1)..];
        string prefix=ItemLabel.Mod(e.Key)+"/";
        foreach(string suffix in new[]{"Tile","Placed","PlacedTile",""}){
            if(tile.Length<=suffix.Length || !tile.EndsWith(suffix,StringComparison.Ordinal))continue;
            if(byId.TryGetValue(prefix+tile[..(tile.Length-suffix.Length)],out var id) &&
                ByKey.TryGetValue(id,out var label) && label.English==e.Text)return label;
        }
        return null;
    }
    // Longest complete spelling wins. Resolve a tie by explicit icon, then by
    // owning mod. Cross-mod homonyms must all have the same final display name.
    internal ItemLabel[] Lookup(string line,int at,int wordEnd,string owner,string icon,out int length)
    {
        length=0;
        if(!first.TryGetValue(line[at..wordEnd],out var forms))return null;
        List<ItemLabel> matched=null;
        var id=Icon(icon);
        int best=-1;
        foreach(var f in forms){
            if(f.Text.Length<length)break;
            int end=at+f.Text.Length;
            if(end>line.Length || end<line.Length&&(Word(line[end]) || line[end]=='-') ||
               !line.AsSpan(at,f.Text.Length).Equals(f.Text,StringComparison.OrdinalIgnoreCase))continue;
            length=f.Text.Length;
            if(id!=null && f.Item.Key!=id)continue;
            int rank=f.Item.Owner==owner?1:0;
            if(rank<best)continue;
            matched??=new();
            if(rank>best){matched.Clear();best=rank;}
            if(!matched.Contains(f.Item))matched.Add(f.Item);
        }
        return matched?.ToArray();
    }
}
