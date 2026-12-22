using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace WordBridge;

// A mod can place an item's LocalizedText anywhere, even outside its Items subtree.
// Snapshot the keys used by Lang on the main thread. Do not touch the item's NameOverride.
internal sealed class ItemLanguage {
    readonly KoreanCatalog catalog;
    readonly HashSet<string> customNames=new(StringComparer.Ordinal);
    readonly HashSet<string> customTips=new(StringComparer.Ordinal);
    internal ItemLanguage(KoreanCatalog book,IEnumerable<string> keys){
        catalog=book;
        if(keys==null)return;
        foreach(string key in keys){
            if(!key.StartsWith("Mods.",StringComparison.Ordinal)||key.StartsWith("Mods.ModLoader.",StringComparison.Ordinal))continue;
            if(!key.EndsWith(".DisplayName",StringComparison.Ordinal))continue;
            customNames.Add(key);
            customTips.Add(key[..^11]+"Tooltip");
        }
    }
    internal bool IsName(string key)=>KoreanCatalog.ItemKey(key)||customNames.Contains(key);
    internal bool IsTip(string key){
        if(KoreanCatalog.TipKey(key)||customTips.Contains(key))return true;
        if(key.Contains(".ActiveSkills.",StringComparison.Ordinal)||key.Contains(".Skills.",StringComparison.Ordinal))
            return key.EndsWith(".Tooltip",StringComparison.Ordinal)||key.EndsWith(".Description",StringComparison.Ordinal);
        if(!key.Contains(".Items.",StringComparison.Ordinal))return false;
        // Mods often store hold-Shift text, set effects or a second firing mode separately.
        var field=key.AsSpan(key.LastIndexOf('.')+1);
        return field.EndsWith("Tooltip",StringComparison.Ordinal) || field.StartsWith("Tooltip",StringComparison.Ordinal)
            || field.StartsWith("SetBonus",StringComparison.Ordinal)
            || (field.Length is 12 or 13 && field.StartsWith("SpiritLevel",StringComparison.Ordinal) && char.IsAsciiDigit(field[11]) && char.IsAsciiDigit(field[^1]))
            || field is "WizardEffect" or "DripEffect" or "MainInfo" or "AltInfo" or "FullDescription";
    }
    static readonly RegexOptions O=Patterns.Compile|RegexOptions.CultureInvariant;
    const string Val=@"(?:\d+(?:\.\d+)?|\{(?:\d{1,2}|[a-zA-Z_][a-zA-Z_0-9]{0,31})(?::[a-zA-Z0-9.]+)?\})";
    static readonly Regex Num=new(Val,O);
    static readonly Regex Marker=new(@"~([0-2])~",O);
    static readonly Regex Title=new(@"^(?:(?<adj>Extreme|Reinforced|Broken|Damaged|Ancient|Enchanted|Cursed|Blessed|Improved|Upgraded|Greater|Lesser|Ethereal|Frosted|Golden|Crimson|Hallowed|Corrupted|Charged|Portable|Armored|Mechanical|Spectral|Mini|Prototype|Celestial|Glowing|Angelic|Demonic|Savage|Shattered|Eternal|Shadow|Heavy|Lightweight) )?(?<base>[A-Z][A-Za-z' -]{2,52}?)(?<end> \((?:EX|[IVX]{1,4}|Mk\. ?[0-9]{1,2})\)| (?:EX|[IVX]{1,4}|Mk\. ?[0-9]{1,2}))?$",O);
    static readonly Regex Decoration=new(@"^(?<icons>(?:\[(?:i(?:/[A-Za-z0-9]+)?|npc|item):[a-zA-Z0-9_./-]+\][ \t]*)*)(?<color>\[c/[0-9A-Fa-f]{6}:)?(?<body>[^\r\n\[\]]+)(?(color)\])$",O);
    static readonly Regex RichText=new(@"^(?:<(?<tag>color)=#[0-9A-Fa-f]{3,8}>|<(?<tag>size)=[0-9]{1,3}>|<(?<tag>[bisu])>)(?<body>[^<>\r\n]+)</\k<tag>>$",O);
    static readonly Regex ShortCaption=new(@"^My (?<acronyms>(?:[A-Z]{2,6} ){0,4}[A-Z]{2,6})$",O);
    static readonly Regex Breaks=new(@"(\r\n|\r|\n|\\n)",O);
    static readonly Regex Ignored=new(@"^(?:\s*|(?:\[(?:i(?:/[A-Za-z0-9]+)?|npc|item|cebuff|cbuff|glyph):[a-zA-Z0-9_./-]+\]\s*)+|(?:\[Lang4\]|legend_Text))$",O);
    static readonly Regex Code=new(@"^(?:[0-9]{1,5}(?:\.[0-9]+)?(?:mm|cm|kg|lb|mL|ml|kW|HP|MP)|[A-Z]{1,10}[-.]?[0-9]{1,7}[A-Z]{0,4})$",O);
    internal static bool IsModelNumber(string v)=>v.Length<=26 && Code.IsMatch(v);
    static readonly Regex HasHangul=new("[가-힣]",O);
    internal string Name(string input){
        if(input.Length is <3 or >80)return null;
        if(input=="{0} Banner")return "{0} 깃발";
        if(input=="{0} Locator")return "{0} 탐지기";
        string direct=catalog.ItemName(input);
        if(direct!=null)return direct;
        // The full subject must be a known NPC. Split the suffix before translating
        // so "Eye of … Banner" cannot be parsed as the eye of a banner.
        if(input.EndsWith(" Banner",StringComparison.Ordinal)){
            string target=catalog.NpcName(input[..^7]);
            if(!string.IsNullOrEmpty(target)&&HasHangul.IsMatch(target))return target+" 깃발";
        }
        var m=Title.Match(input);
        if(!m.Success||!m.Groups["adj"].Success&&!m.Groups["end"].Success)return null;
        string core=catalog.ItemName(m.Groups["base"].Value);
        if(core==null||!HasHangul.IsMatch(core))return null;
        string adj=m.Groups["adj"].Value switch{
            "Extreme"=>"극한의","Reinforced"=>"강화","Broken"=>"부서진","Damaged"=>"손상된","Ancient"=>"고대의","Enchanted"=>"마법에 걸린","Cursed"=>"저주받은",
            "Blessed"=>"축복받은","Improved"=>"개량형","Upgraded"=>"강화된","Greater"=>"상급","Lesser"=>"하급","Ethereal"=>"영묘한",
            "Frosted"=>"서리 낀","Golden"=>"황금","Crimson"=>"진홍빛","Hallowed"=>"신성한","Corrupted"=>"오염된","Charged"=>"충전된",
            "Portable"=>"휴대용","Armored"=>"장갑을 두른","Mechanical"=>"기계","Spectral"=>"유령","Mini"=>"소형","Prototype"=>"시제형",
            "Celestial"=>"천상의","Glowing"=>"빛나는","Angelic"=>"천사의","Demonic"=>"악마의","Savage"=>"야만적인","Shattered"=>"산산이 부서진",
            "Eternal"=>"영원의","Shadow"=>"그림자","Heavy"=>"무거운","Lightweight"=>"경량",_=>""};
        if(adj=="마법에 걸린" && core.StartsWith("마법 ",StringComparison.Ordinal))adj="마력이 깃든";
        return (adj.Length==0?"":adj+" ")+core+m.Groups["end"].Value;
    }
    string Template(string s){
        if(s.Length is <8 or >184)return null;
        string direct=catalog.Line(s);
        if(direct!=null)return direct;
        if(s.EndsWith(".",StringComparison.Ordinal)){
            s=s[..^1];direct=catalog.Line(s);
            if(direct!=null)return direct;
        }
        if(!s.Any(char.IsAsciiDigit)&&!s.Contains('{')||s.Contains('~'))return null;
        var values=Num.Matches(s);
        if(values.Count is <1 or >3)return null;
        int count=0;
        var mask=Num.Replace(s,_=>"~"+(count++).ToString(CultureInfo.InvariantCulture)+"~");
        string row=catalog.Match(SourceRules.Id("@Stat",mask));
        if(row==null)return null;
        int seen=0;
        string rendered=Marker.Replace(row,m=>{
            int i=m.Groups[1].Value[0]-'0';
            return i==seen++ && i<values.Count?values[i].Value:m.Value;
        });
        return seen==values.Count && !rendered.Contains('~') ? rendered:null;
    }
    string Line(string input){
        if(input.Length is <3 or >340)return null;
        string s=input.Trim();
        if(s.Length<3)return null;
        string lead="",tail="";
        if(s.Contains('[')){
            var deco=Decoration.Match(s);
            if(!deco.Success)return null;
            var body=deco.Groups["body"];
            lead=s[..body.Index];
            tail=s[(body.Index+body.Length)..];
            s=body.Value;
            if(s.Length!=s.Trim().Length)return null;
        }
        if(s.StartsWith('<')){
            var m=RichText.Match(s);
            if(!m.Success)return null;
            var body=m.Groups["body"];
            lead+=s[..body.Index];tail=s[(body.Index+body.Length)..]+tail;
            s=body.Value;
            if(s.Length!=s.Trim().Length)return null;
        }
        string word=null;
        if(s.StartsWith("My ",StringComparison.Ordinal)){
            var label=ShortCaption.Match(s);
            if(label.Success)word="내 "+label.Groups["acronyms"].Value;
        }
        word??=Template(s)??MechanicRules.Translate(s)??ItemMechanics.Translate(s)??WeaponText.Line(s);
        if(word==null)return null;
        return input[..(input.Length-input.TrimStart().Length)]+lead+word+tail+input[input.TrimEnd().Length..];
    }
    // Full: all display lines are independently known, so the model can be skipped.
    // Repair: retain a working translation in every line that cannot be safely improved.
    internal string Tooltip(string raw,string previous=null){
        if(raw.Length is <3 or >4096)return null;
        var input=Breaks.Split(raw);
        var output=previous==null?null:Breaks.Split(previous);
        if(output!=null && input.Length!=output.Length)return null;
        bool any=false;
        for(int i=0;i<input.Length;i+=2){
            string line=input[i];
            if(Ignored.IsMatch(line))continue;
            string found=Line(line);
            if(found==null){
                if(output==null)return null;
                continue;
            }
            if(output!=null && found==output[i])continue;
            (output??input)[i]=found;any=true;
        }
        return any?string.Concat(output??input):null;
    }
}
