using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace WordBridge;

// "x of y" uses current first. A literal "x개 중 y개" would be wrong even
// though all format tokens appear in a valid order. Keep distinct labels,
// never swap slots, never assume the first value is the remaining amount.
internal static class ProgressCount
{
    const string N=@"(?:[0-9]{1,12}|\{(?:[0-9]{1,3}|[A-Za-z_][A-Za-z_0-9]{0,35})(?::[A-Za-z0-9.#]{1,10})?\})";
    const string Span=@"(?<now>"+N+@") (?:out )?of (?<all>"+N+@")";
    const string Action=@"collected|gathered|obtained|recovered|found|defeated|slain|killed|caught|destroyed|unlocked|rescued|repaired|completed|delivered|crafted|opened|examined|visited|discovered|activated|cleared|built";
    static Regex Rule(string pattern)=>new(pattern,RegexOptions.CultureInvariant|RegexOptions.IgnoreCase|RegexOptions.ExplicitCapture);
    static readonly Regex Counter=Rule(@"\A(?:(?<label>progress|quest progress|objective progress|page|wave|stage|round|step|phase|slot|level|chapter|floor|room|item|task|challenge|objective|question|entry|reward|player|part|boss|mission|quest|score|total collected|"+Action+@")(?<separator>:? ))?"+Span+@"(?<suffix> complete| completed| remaining| left| collected| found| defeated| cleared| done)?(?<p>[.!]?)\z");
    static readonly Regex Item=Rule(@"\A(?:(?<prefix>"+Action+@")(?<sep>:? )|(?<you>You (?:have )?)(?<prefix>"+Action+@") )?"+Span+@" (?<noun>[A-Za-z]+(?: [A-Za-z]+){0,2}?)(?: (?<suffix>"+Action+@"|remaining|left|done|complete))?(?<p>[.!]?)\z");
    static readonly Regex Bar=Rule(@"\A(?<noun>[A-Za-z]+(?: [A-Za-z]+){0,2}?)(?: (?<prefix>"+Action+@"|remaining|left|done|complete))?: "+Span+@"(?<p>[.!]?)\z");
    static readonly Regex Relative=Rule(@"(?<![A-Za-z0-9_])"+Span+@"(?![A-Za-z0-9_%])");
    static readonly Regex Of=Rule(@"(?<first>"+N+@") *(?:개|마리|명|번|회|점|장|곳|단계|쪽|층|발|부|개소)? *(?:중|가운데|중에서|중에|중의|중에는|중에서도|중에서만|가운데서) *(?<last>"+N+@")");
    static readonly Regex Whole=Rule(@"(?:전체|총|총합|총수|합계) *(?<first>"+N+@") *(?:개|마리|명|번|회|점|장|곳|단계|쪽|층|발|부)? *(?:중|가운데|에서|중에|중에서|, *현재|, *완료|, *진행) *(?<last>"+N+@")");
    static readonly Dictionary<string,(string name,string unit)> Nouns=new(StringComparer.OrdinalIgnoreCase);
    static ProgressCount()
    {
        void Register(string unit,params string[] entries)
        {
            foreach(var entry in entries){
                var pair=entry.Split('|');
                Nouns.Add(pair[0],(pair[1],unit));
            }
        }
        Register("개","items|아이템","crystals|수정","shards|파편","fragments|조각","keys|열쇠","coins|동전","chests|상자","gems|보석","diamonds|다이아몬드","rubies|루비","sapphires|사파이어","stars|별","fallen stars|별똥별","relics|유물","swords|검","orbs|구슬","souls|영혼","bones|뼈","hearts|하트","seeds|씨앗","potions|물약","apples|사과","mushrooms|버섯","pearls|진주","shells|조개껍데기","feathers|깃털","lanterns|등불","torches|횃불","blocks|블록","doors|문","rooms|방","switches|스위치","levers|레버","altars|제단","objectives|목표","tasks|과제","quests|퀘스트","missions|임무","achievements|도전 과제","recipes|제작법","rewards|보상","slots|슬롯");
        Register("마리","slimes|슬라임","zombies|좀비","skeletons|해골","bats|박쥐","worms|지렁이","fish|물고기","monsters|몬스터","creatures|생물","rabbits|토끼","critters|동물");
        Register("명","enemies|적","foes|적","bosses|보스","villagers|주민","players|플레이어","NPCs|NPC","guards|경비병","survivors|생존자");
        Register("곳","locations|장소","areas|지역","biomes|지형","sites|지점","caves|동굴","islands|섬");
        Register("장","pages|페이지","maps|지도","cards|카드");
        Register("회","waves|웨이브","rounds|라운드","attempts|시도","wins|승리","uses|사용 횟수");
        Register("점","points|점수");
    }
    static string Text(string english)=>english.ToLowerInvariant() switch {
        "progress"=>"진행도","quest progress"=>"퀘스트 진행도","objective progress"=>"목표 진행도","page"=>"페이지",
        "wave"=>"웨이브","stage"=>"스테이지","round"=>"라운드","step"=>"단계","phase"=>"페이즈","slot"=>"슬롯","level"=>"레벨",
        "chapter"=>"챕터","floor"=>"층","room"=>"방","item"=>"아이템","task"=>"과제","challenge"=>"도전","objective"=>"목표",
        "question"=>"질문","entry"=>"항목","reward"=>"보상","player"=>"플레이어","part"=>"파트","boss"=>"보스","mission"=>"임무",
        "quest"=>"퀘스트","score"=>"점수","total collected"=>"누적 수집","collected" or "gathered"=>"수집",
        "obtained"=>"획득","recovered"=>"회수","found"=>"발견","defeated" or "slain" or "killed"=>"처치","caught"=>"포획",
        "destroyed"=>"파괴","unlocked"=>"잠금 해제","rescued"=>"구출","repaired"=>"수리","completed" or "complete" or "done"=>"완료",
        "delivered"=>"전달","crafted"=>"제작","opened"=>"열기","examined"=>"조사","visited"=>"방문","discovered"=>"발견",
        "activated"=>"활성화","cleared"=>"완료","built"=>"건설","remaining" or "left"=>"남은 수",""=>"",_=>null
    };
    internal static string Render(string source)
    {
        if(source.Length is <6 or >185 || !source.Contains(" of ",StringComparison.OrdinalIgnoreCase))return null;
        var row=Counter.Match(source);
        string P(string k)=>row.Groups[k].Value;
        string RenderCount(string unit)=>P("now")+unit+" (전체 "+P("all")+unit+")"+P("p");
        if(row.Success){
            string first=Text(P("label")),tail=Text(P("suffix").Trim());
            if(first==null || tail==null)return null;
            if(first==""&&tail=="")return "현재 "+RenderCount("");
            if(first!=""&&tail!="")first+=" ";
            return first+tail+(P("separator").StartsWith(':')?": ":" ")+RenderCount("");
        }
        row=Item.Match(source);
        if(!row.Success || !Nouns.ContainsKey(P("noun")))row=Bar.Match(source);
        if(!row.Success||!Nouns.TryGetValue(P("noun"),out var noun))return null;
        if(P("suffix")!="" && P("prefix")!="")return null;
        string verb=Text(P("prefix")+P("suffix"));
        if(verb==null)return null;
        string title=verb==""?noun.name:verb=="남은 수"?"남은 "+noun.name:noun.name+" "+verb;
        if(P("you")!=""){
            string ending=verb switch {
                "열기"=>"열었습니다","건설" or "처치" or "수집" or "획득" or "수리" or "완료" or "구출" or "조사" or "회수" or "발견" or
                "포획" or "파괴" or "잠금 해제" or "전달" or "제작" or "방문" or "활성화"=>verb+"했습니다",_=>null
            };
            if(ending==null)return null;
            bool consonant=noun.name[^1] is >='가' and <='힣' && (noun.name[^1]-'가')%28!=0;
            return noun.name+(consonant?"을 ":"를 ")+P("now")+noun.unit+" "+ending+" (전체 "+P("all")+noun.unit+")"+P("p");
        }
        return title+" "+RenderCount(noun.unit);
    }
    internal static bool Reversed(string source,string korean)
    {
        if(!source.Contains(" of ",StringComparison.OrdinalIgnoreCase) || !korean.Contains('중')&&!korean.Contains("가운데",StringComparison.Ordinal)&&!korean.Contains('총')&&!korean.Contains("전체",StringComparison.Ordinal))return false;
        foreach(Match english in Relative.Matches(source)){
            string current=english.Groups["now"].Value,total=english.Groups["all"].Value;
            if(current==total)continue;
            foreach(var pattern in new[]{Of,Whole})
                foreach(Match m in pattern.Matches(korean))
                    if(m.Groups["first"].Value==current && m.Groups["last"].Value==total)return true;
        }
        return false;
    }
}
