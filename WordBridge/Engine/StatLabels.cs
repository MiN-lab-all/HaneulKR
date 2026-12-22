using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace WordBridge;

// A sorting control is an ordering preference. "The cage is descending"
// and verbs in dialogue must never take the list-control sense.
internal static class StatLabels
{
    const StringComparison CI=StringComparison.OrdinalIgnoreCase;
    static readonly Dictionary<string,string> Fields=new(StringComparer.OrdinalIgnoreCase) {
        ["ID"]="ID",["Item ID"]="아이템 ID",["Mod ID"]="모드 ID",["NPC ID"]="NPC ID",
        ["Name"]="이름",["Item Name"]="아이템 이름",["Mod Name"]="모드 이름",["Rarity"]="희귀도",
        ["Damage"]="피해량",["Defense"]="방어력",["DPS"]="초당 피해량",["Value"]="가치",
        ["Price"]="가격",["Quantity"]="수량",["Count"]="개수",["Stack Size"]="중첩 수",
        ["Date"]="날짜",["Time"]="시간",["Level"]="레벨",["Size"]="크기",["Weight"]="무게",
        ["Distance"]="거리",["Duration"]="지속 시간",["Cooldown"]="재사용 대기시간"
    };
    static readonly Regex Numbered=new(@"\APinned Stat Display ?(?<index>[0-9]{1,4}|\{[0-9]{1,3}\})\z",
        RegexOptions.CultureInvariant|RegexOptions.IgnoreCase);

    internal static string Render(string key,string text)
    {
        if(text.Length is <9 or >42)return null;
        if(text.StartsWith("Pinned Stat Display",CI)){
            if(!key.Contains(".InfoDisplays.",CI) && !key.Contains(".Stats.",CI) &&
               KoreanRole.Classify(key,text)!=KoreanRole.Menu)return null;
            if(text.Length==19)return "고정 능력치 표시";
            var match=Numbered.Match(text);
            return match.Success?"고정 능력치 표시 "+match.Groups["index"].Value:null;
        }
        if(text.Equals("Life Steal Remaining",CI)||text.Equals("Lifesteal Remaining",CI))
            return KoreanRole.Classify(key,text)==KoreanRole.Menu?"남은 생명력 흡수량":null;
        bool asc=text.EndsWith(" Ascending",CI);
        if(!asc&&!text.EndsWith(" Descending",CI))return null;
        if(!Fields.TryGetValue(text[..^(asc?10:11)],out string label))return null;
        if(!key.Contains(".Sort.",CI) && !key.Contains(".Sorting.",CI) &&
           KoreanRole.Classify(key,text)!=KoreanRole.Menu)return null;
        return label+(asc?" 오름차순":" 내림차순");
    }
}
