using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace WordBridge;

// Resolve a singular pronoun only when a single explicit, translatable object is
// available. The binding stays in the same localization entry and the same mod.
// The raw noun is replaced in both segments and restored only from the verified
// glossary. Never let the model propose a different missing item on its own.
internal sealed record BoundReference(string Current,string Prior,string Label)
{
    static readonly RegexOptions Opt=RegexOptions.None|RegexOptions.IgnoreCase|RegexOptions.CultureInvariant;
    const string Noun=@"(?<noun>[A-Za-z][A-Za-z'’-]*(?: [A-Za-z][A-Za-z'’-]*){0,3}?)";
    static readonly Regex Launched=new(@"^(?:(?:this |the )?(?:weapon|bow|gun|wand|staff|sword|launcher|crossbow) |(?:you |it )?|(?:left|right)[- ]click to |when fully charged, )(?:(?:fire|shoot|throw|summon|create|release|emit|generate)s?|launch(?:es)?) (?:an?|one|the) "+Noun+@"(?: (?:at (?:your |the )?(?:cursor|enemy|target|mouse)|in a straight line|towards? (?:the )?(?:closest |nearest )?(?:enemy|target)|when (?:hit|you attack)|on hit|at full charge|in front of you|for [0-9.]+ seconds?|upon firing))?[.!]?$",Opt);
    static readonly Regex Owned=new(@"^(?:(?:I|you|we|he|she|they|someone|a thief|the thief|an enemy|the merchant) (?:lost|left|dropped|bought|found|forgot|need|saw|stole|took|hid|borrowed|picked up|misplaced|recovered|sold|had|have|smashed|broke|made|crafted|discovered) (?:an?|my|your|the|our|his|her) "+Noun+@"(?: (?:at|in|near|on|under|beside|from|behind|inside|outside) (?:the |a |my |our |your )?[a-zA-Z '-]{2,26})?|(?:my|your|the) "+Noun+@" (?:is missing|was stolen|is gone|is broken|has disappeared|is lost))[.!?]?$",Opt);
    static readonly Regex Pronoun=new(@"\bit\b",Opt);
    static readonly Regex Relevant=new(@"^(?:it (?:can(?:not)?|does(?:n't)?|will|won't|deals?|ignores?|passes?|pierces?|hits?|bounces?|flies|travels?|vanishes?|explodes?|splits?|burns?|shoots?|lasts?|targets?|tracks?|returns?|disappears?|homes?|blocks?|grants?|gives?|prevents?|damages?|heals?|sets? |inflicts?|also|reduces?|is destroyed|is made|was made|was destroyed|was covered|was never)\b)|\b(?:need|bring|touch|see|seen|find|found|take|keep|repair|return|give|sell|drop|use|get|equip|wear|want|buy|pick|lost|recover|fetch|carry|open|hold|store|fix|borrow|deliver|destroy|throw|put|hide|save) it\b",Opt);
    static readonly Regex Multiple=new(@"\b(?:and|or|another|other|but|they|them|his own|hers|these|those)\b|[,;:]",Opt);
    static readonly Dictionary<string,string> Names=new(StringComparer.OrdinalIgnoreCase){
        ["arrow"]="화살",["frost arrow"]="서리 화살",["flaming arrow"]="불화살",["poisoned dart"]="독침",["dart"]="다트",
        ["spear"]="창",["sword"]="검",["axe"]="도끼",["staff"]="지팡이",["whip"]="채찍",["bow"]="활",["crossbow"]="석궁",
        ["hammer"]="망치",["dagger"]="단검",["knife"]="단검",["piercing bullet"]="관통탄",["bullet"]="총알",
        ["fireball"]="화염구",["snowball"]="눈덩이",["beam"]="광선",["projectile"]="투사체",["laser"]="레이저",
        ["missile"]="미사일",["homing missile"]="유도 미사일",["grenade"]="수류탄",["minion"]="소환수",["crystal shard"]="수정 파편",
        ["shield"]="방패",["magic shield"]="마법 보호막",["barrier"]="방벽",["aura"]="오라",["force field"]="역장",
        ["key"]="열쇠",["map"]="지도",["ruby"]="루비",["coin"]="동전",["ring"]="반지",["silver ring"]="은반지",
        ["amulet"]="부적",["necklace"]="목걸이",["lantern"]="등불",["mask"]="가면",["mirror"]="거울",
        ["bottle"]="병",["pearl"]="진주",["compass"]="나침반",["feather"]="깃털",["book"]="책",
        ["helmet"]="투구",["torch"]="횃불",["fishing rod"]="낚싯대",["potion"]="물약",["chest"]="상자"
    };
    internal static BoundReference TryCreate(int role,string previous,string text,Func<string,string> glossary)
    {
        var prior=AdjacentText.Select(role,previous,text);
        if(prior==null||!Relevant.IsMatch(text)||Multiple.IsMatch(prior)||
           Multiple.IsMatch(text.StartsWith("Go and ",StringComparison.OrdinalIgnoreCase)?text[7..]:text)||
           text.Contains("721",StringComparison.Ordinal) || prior.Contains("721",StringComparison.Ordinal))return null;
        var refWord=Pronoun.Match(text);
        if(!refWord.Success||refWord.NextMatch().Success)return null;
        var subject=Launched.Match(prior).Groups["noun"];
        bool effect=subject.Success;
        if(!effect)subject=Owned.Match(prior).Groups["noun"];
        if(!subject.Success)return null;
        var key=subject.Value;
        var label=glossary?.Invoke(key);
        if(label==null){
            if(!Names.TryGetValue(key,out label))return null;
            if(effect && key.Equals("shield",StringComparison.OrdinalIgnoreCase))label="보호막";
        }
        if(!Patterns.IsMatch(label,@"^[가-힣][가-힣 ]{0,40}$"))return null;
        return new(text[..refWord.Index]+"721"+text[(refWord.Index+refWord.Length)..],
            prior[..subject.Index]+"721"+prior[(subject.Index+subject.Length)..],label);
    }

    // Recompute a single attached case marker only after an exact noun is restored.
    internal static string Restore(string text,int index,string marker,string noun)
    {
        string tail=text[(index+marker.Length)..];
        if(noun.Length!=0 && noun[^1] is >= '가' and <= '힣' && tail.Length>0){
            int final=(noun[^1]-'가')%28;
            var m=Patterns.Match(tail,@"^ *(은|는|이|가|을|를|와|과|으로|로|의|도|만|에|에게|에서)(?=$|[\s,?!;.])");
            // A spaced demonstrative may introduce the next phrase. Do not
            // rewrite "이 책" to "가 책" when a preceding label ends in a vowel.
            bool demonstrative=m.Success && m.Groups[1].Index>0 && m.Groups[1].Value=="이"
                && m.Length+1<tail.Length && tail[m.Length]==' ' && tail[m.Length+1] is >= '가' and <= '힣'
                && !Patterns.IsMatch(tail[m.Length..],@"^ +[가-힣]{1,16}(?:니다|해요|있다|없다|한다|된다)(?=$|[\s.!?,])");
            if(m.Success && !demonstrative){
                string particle=m.Groups[1].Value switch {
                    "은" or "는" => final==0?"는":"은",
                    "이" or "가" => final==0?"가":"이",
                    "을" or "를" => final==0?"를":"을",
                    "과" or "와" => final==0?"와":"과",
                    "으로" or "로" => final==0||final==8?"로":"으로",
                    _=>m.Groups[1].Value
                };
                tail=particle+tail[m.Length..];
            }
        }
        return text[..index]+noun+tail;
    }
}
