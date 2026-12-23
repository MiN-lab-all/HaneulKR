using System;
using System.Text.RegularExpressions;

namespace WordBridge;

// Korean names used by players. Match display text before translation, never
// snippets of the translated string, localization keys or the user's dictionary.
internal static class CommunityTerms
{
    internal const string BannerFormat="{0} 배너";
    const string Brand=@"Fargo(?:['’]s|s)? ";
    const string Product=Brand+@"(?:Souls?(?: Mod)? DLC|Souls? Mod|Mutant Mod|Mods?|(?-i:Souls|Mutant))";
    const string Component=@"(?:"+Product+@"|Eternity Mode|Eternity-Revengeance)";
    const RegexOptions O=RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture;
    // Single words like "Soul", "Mutant" and "Flag" have other meanings.
    static readonly Regex Title=new(@"\A"+Product+@"\z",O|RegexOptions.IgnoreCase);
    static readonly Regex SupportedName=new(@"(?<![\w@#/\\.-])(?:"+Product+@"|[Bb]anner [Bb]ox|[Mm]onster [Bb]anners?|[Ee]nemy [Bb]anners?|[Bb]anner [Bb]uffs?)(?![\w/\\-]|\.\w)",O);
    static readonly Regex Requirement=new(@"\A(?<verb>requires?|compatible with|incompatible with|not compatible with|only works with|requires?:) (?<title>"+Component+@")[.!]?\z",O|RegexOptions.IgnoreCase);
    static readonly Regex Storage=new(@"\A[Cc]an store up to (?<n>\d{1,6}|\{(?:\d{1,2}|[A-Za-z][A-Za-z0-9_]{0,24})\}) stacks? of banners[.]?\z",O);
    static readonly Regex ModState=new(@"\A(?<title>"+Component+@") (?:is )?(?<state>required|enabled|disabled|not enabled|not installed|not supported)[.!]?\z",O|RegexOptions.IgnoreCase);

    internal static bool Relevant(string s)=>s.Contains("Fargo",StringComparison.OrdinalIgnoreCase) ||
        s.Contains("banner",StringComparison.OrdinalIgnoreCase) ||
        s.Contains("Eternity",StringComparison.OrdinalIgnoreCase) ||
        s.Contains("canon",StringComparison.OrdinalIgnoreCase);

    internal static bool ChangesPrompt(string s)=>s.Contains("Fargo",StringComparison.OrdinalIgnoreCase) ||
        s.Contains("banner",StringComparison.OrdinalIgnoreCase) ||
        s.Contains("Eternity Advisor",StringComparison.OrdinalIgnoreCase) ||
        s.Contains("Eternity Mode",StringComparison.OrdinalIgnoreCase) ||
        s.Contains("Eternity-Revengeance",StringComparison.OrdinalIgnoreCase);

    // Names can influence another string only through an exact source span.
    // For sources that cannot refer to the changed terms, retain the cache spelling
    // of these display names. This projection is never used as display text.
    internal static bool PriorCacheRow(string raw,ref string value)
    {
        if(value==null)return true;
        if((raw,value) is ("Fargo Arrow","파르고 화살") or ("Fargo Bullet","파르고 총알"))
            return false; // not registered in the previous name index
        if(raw=="Eternity Advisor" && value=="이터니티 모드 조언자")value="영원 모드 조언자";
        else if(raw=="Banner Box" && value=="배너 상자")value="깃발 상자";
        else if(raw.EndsWith(" Banner",StringComparison.Ordinal) && value.EndsWith(" 배너",StringComparison.Ordinal))
            value=value[..^2]+"깃발";
        return true;
    }

    internal static string ModTitle(string s)
    {
        if(s.Length>36 || !s.StartsWith("Fargo",StringComparison.OrdinalIgnoreCase) || !Title.IsMatch(s))return null;
        if(s.EndsWith(" DLC",StringComparison.OrdinalIgnoreCase))return "파르고 소울 DLC";
        string suffix=s.EndsWith(" Mod",StringComparison.OrdinalIgnoreCase)?" 모드":"";
        if(s.Contains(" Soul",StringComparison.OrdinalIgnoreCase))return "파르고 소울"+suffix;
        if(s.Contains(" Mutant",StringComparison.OrdinalIgnoreCase))return "파르고 뮤턴트"+suffix;
        return "파르고 모드";
    }

    static string ComponentName(string name)=>name switch{
        "Eternity Mode"=>"이터니티 모드",
        "Eternity-Revengeance"=>"이터니티·리벤전스",
        _=>ModTitle(name)
    };

    // A remark about the story is separate from an item called The Pirate Canon.
    // Only whole assertions qualify. Preserve line spacing and emphasis.
    static string CanonNote(string s)
    {
        string plain=s.EndsWith('.')||s.EndsWith('!')?s[..^1]:s;
        string line=plain.ToLowerInvariant().Replace('’','\'') switch{
            "this isn't canon" or "this is not canon"=>"이건 공식 설정이 아닙니다",
            "this is canon"=>"이건 공식 설정입니다",
            "all of this is canon" or "all this is canon"=>"이 모든 게 공식 설정입니다",
            "none of this is canon"=>"이 중 공식 설정에 포함되는 건 없습니다",
            _=>null
        };
        if(line==null)return null;
        return line+(s.EndsWith('!')?"!":".");
    }

    internal static string Whole(string raw)
    {
        if(raw.Length>100 || !Relevant(raw))return null;
        var s=raw.Trim();
        var result=(s.Contains("canon",StringComparison.OrdinalIgnoreCase)?CanonNote(s):null)??ComponentName(s)??s switch{
            "Defeat your first boss on Eternity Mode."=>"이터니티 모드에서 첫 보스를 처치하세요.",
            "Recommended for Eternity Mode!"=>"이터니티 모드 권장!",
            "Banner" or "Banners"=>"배너",
            "Banner Box"=>"배너 상자",
            "Portable Banners"=>"휴대용 배너",
            "Banner Recipes"=>"배너 조합법",
            "Banner Buff" or "Banner Buffs"=>"배너 버프",
            "Monster Banner" or "Monster Banners" or "Enemy Banner" or "Enemy Banners"=>"몬스터 배너",
            "Stores your banners" or "Stores your banners."=>"배너를 보관합니다.",
            "Banner Box Usable"=>"배너 상자 사용 가능",
            "Banner Box is full!"=>"배너 상자가 가득 찼습니다!",
            "Number of Kills to Obtain a Banner"=>"배너 획득에 필요한 처치 수",
            "{0} Banner"=>BannerFormat,
            _=>null
        };
        if(result==null && s.Contains("stack",StringComparison.Ordinal) && Storage.Match(s) is {Success:true} store)
            result="배너를 최대 "+store.Groups["n"].Value+"묶음까지 보관할 수 있습니다.";
        if(result==null)return null;
        int offset=raw.Length-raw.TrimStart().Length;
        return raw[..offset]+result+raw[(offset+s.Length)..];
    }

    internal static string Label(string key,string raw)
    {
        if(raw.Length>124 || !Relevant(raw))return null;
        var exact=Whole(raw);
        if(exact!=null)return exact;
        if(!SelectorLanguage.IsPanel(key) && !key.Contains(".Configs.",StringComparison.Ordinal) &&
           !key.EndsWith(".Tooltip",StringComparison.Ordinal))return null;
        var m=Requirement.Match(raw);
        if(m.Success && ComponentName(m.Groups["title"].Value) is string dependency){
            string with=dependency+(dependency.EndsWith("소울",StringComparison.Ordinal)?"과":"와");
            return m.Groups["verb"].Value.ToLowerInvariant() switch{
                "compatible with"=>with+" 호환됩니다.",
                "not compatible with" or "incompatible with"=>with+" 호환되지 않습니다.",
                "only works with"=>with+" 함께 사용할 때만 작동합니다.",
                _=>dependency+(dependency.EndsWith("소울",StringComparison.Ordinal)?"이":"가")+" 필요합니다."
            };
        }
        var p=ModState.Match(raw);
        if(!p.Success||ComponentName(p.Groups["title"].Value) is not string title)return null;
        var subject=title+(title.EndsWith("소울",StringComparison.Ordinal)?"이":"가");
        return p.Groups["state"].Value.ToLowerInvariant() switch{
            "required"=>subject+" 필요합니다.",
            "enabled"=>subject+" 활성화되어 있습니다.",
            "disabled"=>subject+" 비활성화되어 있습니다.",
            "not enabled"=>subject+" 활성화되어 있지 않습니다.",
            "not installed"=>subject+" 설치되어 있지 않습니다.",
            "not supported"=>title+(title.EndsWith("소울",StringComparison.Ordinal)?"은":"는")+" 지원되지 않습니다.",
            _=>null
        };
    }

    // Called on one markup-free phrase. Never consume a tag, a slot, a URL,
    // an internal identifier or a player name. The decoder must return each
    // marker exactly once and in order before the Korean name is restored.
    internal static string Protect(string prompt,Func<string,string> reserve)
    {
        if(!Relevant(prompt) || prompt.AsSpan().IndexOfAny("[]{}<>\\/@".AsSpan())>=0 ||
           prompt.Contains("Wells Fargo",StringComparison.OrdinalIgnoreCase))return prompt;
        return SupportedName.Replace(prompt,m=>{
            var word=m.Value;
            if(word.StartsWith("Fargo",StringComparison.Ordinal)){
                if(word.EndsWith(" Mutant",StringComparison.Ordinal))return word;
                return ModTitle(word) is string label?reserve(label):word;
            }
            if(word.EndsWith("Box",StringComparison.OrdinalIgnoreCase))return reserve("배너 상자");
            return reserve(word.StartsWith("Banner",StringComparison.OrdinalIgnoreCase)?"배너 버프":"몬스터 배너");
        });
    }
}
