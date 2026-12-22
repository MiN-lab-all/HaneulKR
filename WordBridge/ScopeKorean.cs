using System;
using System.Text.RegularExpressions;

namespace WordBridge;

// Anchor both sides of a restriction. Partial translations must not move "no" onto the attack itself.
internal static class ScopeKorean {
    const RegexOptions O=RegexOptions.IgnoreCase|RegexOptions.CultureInvariant;
    const string N=@"(?:[0-9]+(?:\.[0-9]+)?|\{[a-z0-9_]{1,40}(?::[a-z0-9.%-]+)?\})";
    const string Aura=@"(?:\[(?:cebuff|cbuff|cbuffplr):[a-z0-9./_-]+\]|\{[a-z0-9_]{1,40}\})";
    static readonly Regex CannotApply=new(@"^(?:(?:your |this |the )?(?<who>(?:(?:melee|ranged|magic|summon|rogue|stealth|critical) )?(?:attacks?|hits?|strikes?|weapons?|arrows?|bullets?|projectiles?|minions?|sentries|sentry|spells?|shots?)|you|it) )?(?<negative>can no longer|no longer|cannot|can't|do not|does not|won't|will not|don't|doesn't|never|are unable to|is unable to) (?<v>inflicts?|appl(?:y|ies)|causes?|grants?|removes?) (?:the )?(?<tag>"+Aura+@"(?: (?:and|or) "+Aura+@")?)(?: (?<buff>buff|debuff|effect))?(?: (?:on|to|from) (?:the )?(?<target>targets?|enemies|enemy|you|allies|players?|bosses|hit|critical hit))?$",O);
    static readonly Regex Reflect=new(@"^(?:(?<can>can) )?(?<mode>only |does not |cannot |can no longer |no longer |never )?reflects? (?<only>only )?(?<kind>projectiles?|bullets?|arrows?|lasers?|missiles?|rockets?|attacks?|spells?|shots?)(?: (?:(?:fired|shot|launched|cast|thrown|created) by|from) (?:the |an? )?(?<by>enemies|enemy|bosses|boss|players?|allies|you|other players|monsters?|hostile npcs?|npcs?))?(?<end> back at (?:the )?(?:attacker|sender)| back to (?:the )?(?:attacker|sender))?$",O);
    const string Source=@"(?:traps?|enemies|enemy attacks|players|other players|bosses|projectiles|melee attacks|magic attacks|ranged attacks|lava|fire|spikes|falling|poison|explosions|monsters|hostile npcs|damage over time effects)";
    static readonly Regex Receive=new(@"^(?:(?:you |the player )?(?:take|takes|receive|receives)|damage taken is) (?<n>"+N+@"%) (?<op>more|less|increased|reduced) damage from (?<a>"+Source+@")(?:(?:,? (?:and|but|while)|,) (?:(?:you )?(?:take|receive) )?(?<m>"+N+@"%) (?<next>more|less|increased|reduced)(?: damage)? from (?<b>"+Source+@"))?$",O);
    static readonly Regex NoUse=new(@"^(?:(?:you |it |this weapon |this item |shots |attacks )?(?:have|has|there is|grants?) (?:an? )?)?(?:(?<p>"+N+@"%) chance (?:to |of ))?(?:consume|consumes|consuming|spend|spends|spending|use|uses|using|cost|costs|costing|require|requires|requiring) no (?<item>ammo|arrows?|ammunition|bullets?|mana|energy|bait|rockets?|potions?|materials?|ingredients?|life|health|stamina|charges?)(?<when> on use| per shot| on hit| when hit| when firing| while firing| while charging| at full charge| when fully charged)?$",O);
    static readonly Regex Turn=new(@"^(?<how>click|tap|press|select|use|left[ -]click|right[ -]click) (?:the |a |an )?(?<dir>left |right |up |down )?(?<obj>arrow|arrows|arrow button|button|icon|tab) to (?:see|view|show|open|go to|move to|switch to|turn to|navigate to) (?:the )?(?<where>previous|next|last|first|following) (?<page>page|tab|menu|section|item|recipe)$",O);
    static readonly Regex Disclaim=new(@"^I (?<mode>asked for|ordered|wanted|requested|said|needed) (?:an? |the )?(?<one>[a-z -]{2,28}),? not (?:an? |the )?(?<two>[a-z -]{2,28})$",O);
    static readonly Regex Block=new(@"^(?:nobody|no one|none of us) (?<v>leaves?|can leave|may leave|is allowed to leave|enters?|can enter|may enter|is allowed to enter|gets past|passes through) (?:the |this |that )?(?<place>gate|gates|city|town|castle|bridge|camp|village|mine|shop|building|house|cave|forest|tower|fort|dungeon|island|harbor|temple|room|post|wall|ship) (?<pre>before|until|after|at) (?<t>dawn|sunrise|sunset|dusk|noon|midnight|nightfall|morning|night|daybreak)$",O);
    static readonly Regex Thanks=new(@"^(?:thanks|thank you) for (?<gift>the ride|the lift|the help|your help|the rescue|the gift|the advice|the tip|the food|the warning|saving me|your time), (?<who>captain|boss|sir|friend|buddy|doctor|chief|merchant|hero|traveler|stranger|\{[a-z0-9_]+\})$",O);
    static readonly Regex Last=new(@"^is (?<x>this|that) your last (?<obj>arrow|bullet|rocket|potion|bomb|coin|weapon|key|chance|wish|request|meal|shot)$",O);
    static readonly Regex Memory=new(@"^i was (?:an? )?(?<role>sailor|soldier|miner|knight|fisherman|farmer|warrior|merchant|chef|guard|pilot|pirate|hunter|mage|wizard|adventurer) once\. now i (?<only>just |only )?(?:watch|look at) (?:the )?(?<obj>waves|stars|sky|sea|ocean|clouds|sunset|sunrise|rain|snow|moon|water|birds|ships|trees)$",O);
    static string Acc(string v)=>v+WeaponText.Part(v,"을","를");
    static string Origin(string token)=>token.ToLowerInvariant() switch{
        "traps" or "trap"=>"함정으로 받는 피해","enemies"=>"적에게 받는 피해","enemy attacks"=>"적의 공격으로 받는 피해","players"=>"플레이어에게 받는 피해",
        "other players"=>"다른 플레이어에게 받는 피해","bosses"=>"보스에게 받는 피해","projectiles"=>"투사체로 받는 피해","melee attacks"=>"근접 공격으로 받는 피해",
        "magic attacks"=>"마법 공격으로 받는 피해","ranged attacks"=>"원거리 공격으로 받는 피해","lava"=>"용암으로 받는 피해","fire"=>"불로 받는 피해",
        "spikes"=>"가시에 받는 피해","falling"=>"낙하 피해","poison"=>"독으로 받는 피해","explosions"=>"폭발로 받는 피해","monsters"=>"몬스터에게 받는 피해",
        "hostile npcs"=>"적대적인 NPC에게 받는 피해",_=>"받는 지속 피해"};
    static string Term(string token)=>token.ToLowerInvariant() switch{
        "projectile"=>"투사체","arrow"=>"화살","bullet"=>"총알","attack"=>"공격","shot"=>"사격","spell"=>"주문","rocket"=>"로켓","laser"=>"레이저","missile"=>"미사일",
        "hit"=>"적중","strike"=>"공격","weapon"=>"무기","minion"=>"소환수","sentry" or "sentrie"=>"센트리","ammo" or "ammunition"=>"탄약","ingredient" or "material"=>"재료",
        "potion"=>"물약","charge"=>"충전량","bait"=>"미끼","energy"=>"에너지","health" or "life"=>"체력","mana"=>"마나","stamina"=>"기력",
        "bomb"=>"폭탄","coin"=>"동전","key"=>"열쇠","chance"=>"기회","wish"=>"소원","request"=>"부탁","meal"=>"식사",
        "rat trap" or "mouse trap" or "mousetrap"=>"쥐덫","trap"=>"함정","pet rat" or "pet mouse"=>"애완용 쥐","rat" or "mouse"=>"쥐",
        "pet fish"=>"애완용 물고기","fish"=>"물고기","fishing rod"=>"낚싯대","pet bird"=>"애완용 새","bird"=>"새","bird cage"=>"새장",
        "cat"=>"고양이","dog"=>"개","pet cat"=>"애완 고양이","pet dog"=>"반려견","dog food"=>"개 사료","cat food"=>"고양이 사료",
        "shield"=>"방패","sword"=>"검","pickaxe"=>"곡괭이","axe"=>"도끼","bow"=>"활","pie"=>"파이","cake"=>"케이크","lantern"=>"등불",
        "map"=>"지도","boat"=>"배","treasure chest"=>"보물 상자","chest"=>"상자","gold coin"=>"금화","silver coin"=>"은화","health potion"=>"회복 물약",
        "mana potion"=>"마나 물약","rope"=>"밧줄","torch"=>"횃불","bucket"=>"양동이","hammer"=>"망치","helmet"=>"투구","lock"=>"자물쇠",_=>null};
    static string Say(string s){
        var m=Disclaim.Match(s);
        if(m.Success&&Term(m.Groups["one"].Value) is string a&&Term(m.Groups["two"].Value) is string b&&a!=b){
            return m.Groups["mode"].Value.ToLowerInvariant() switch{
                "ordered"=>Acc(a)+" 주문했지, "+Acc(b)+" 주문한 게 아니야",
                "said"=>a+WeaponText.Part(a,"이라고","라고")+" 했지, "+b+WeaponText.Part(b,"이라고","라고")+" 한 게 아니야",
                "needed"=>a+WeaponText.Part(a,"이","가")+" 필요했지, "+b+WeaponText.Part(b,"이","가")+" 필요했던 게 아니야",
                "wanted"=>Acc(a)+" 원했지, "+Acc(b)+" 원한 게 아니야",_=>Acc(a)+" 달라고 했지, "+Acc(b)+" 달라고 한 게 아니야"};
        }
        m=Block.Match(s);
        if(m.Success){
            var time=m.Groups["t"].Value.ToLowerInvariant() switch{"dawn" or "daybreak"=>"새벽","sunrise"=>"일출","sunset"=>"일몰","dusk" or "nightfall"=>"해 질 녘","noon"=>"정오","midnight"=>"자정","morning"=>"아침",_=>"밤"};
            var action=m.Groups["v"].Value.ToLowerInvariant();
            bool leave=action.Contains("leav");
            string where=m.Groups["place"].Value.ToLowerInvariant() switch{"gate" or "gates"=>"문","city"=>"도시","town" or "village"=>"마을","castle"=>"성","bridge"=>"다리","camp"=>"야영지","mine"=>"광산","shop"=>"가게","building"=>"건물","house"=>"집","cave"=>"동굴","forest"=>"숲","tower"=>"탑","fort"=>"요새","dungeon"=>"던전","island"=>"섬","harbor"=>"항구","temple"=>"사원","room"=>"방","post"=>"초소","wall"=>"성벽",_=>"배"};
            var prefix=m.Groups["pre"].Value.ToLowerInvariant() switch {"before"=>" 전에는 ","after"=>" 이후에는 ","until"=>"까지는 ",_=>"에는 "};
            bool allow=action.Contains(' ')&&action!="gets past"&&action!="passes through";
            string stem=leave?Acc(where)+(where=="문"?" 나서":" 떠나"):action.Contains("enter")?where+"에 들어가":Acc(where)+" 지나";
            return time+prefix+(s.StartsWith("none of us",StringComparison.OrdinalIgnoreCase)?"우리 중 누구도 ":"아무도 ")+
                (allow?stem[..^1]+(stem[^1] switch {'서'=>"설",'가'=>"갈",_=>"날"})+" 수 없다":stem+"지 않는다");
        }
        m=Thanks.Match(s);
        if(m.Success){
            var who=m.Groups["who"].Value.ToLowerInvariant() switch{
                "captain"=>"캡틴","boss" or "chief"=>"대장님","sir"=>"선생님","friend" or "buddy"=>"친구","doctor"=>"의사 선생님","merchant"=>"상인님","hero"=>"영웅님","traveler"=>"여행자님","stranger"=>"낯선 이",_=>m.Groups["who"].Value};
            string reason=m.Groups["gift"].Value.ToLowerInvariant() switch{
                "the ride" or "the lift"=>"태워 주셔서","the help" or "your help"=>"도와주셔서","the rescue" or "saving me"=>"구해 주셔서","the gift"=>"선물을 주셔서","the advice"=>"조언해 주셔서","the tip"=>"알려 주셔서","the food"=>"음식을 주셔서","the warning"=>"미리 경고해 주셔서",_=>"시간을 내 주셔서"};
            return who.StartsWith('{')?reason+" 고마워요, "+who:who+", "+reason+" 고마워요";
        }
        m=Last.Match(s);
        if(m.Success&&Term(m.Groups["obj"].Value) is string thing){
            return (m.Groups["x"].Value.Equals("this",StringComparison.OrdinalIgnoreCase)?"이게":"그게")+" 네 마지막 "+thing+WeaponText.Part(thing,"이야","야");
        }
        m=Memory.Match(s);
        if(m.Success){
            string job=m.Groups["role"].Value.ToLowerInvariant() switch{
                "sailor"=>"뱃사람","soldier"=>"군인","miner"=>"광부","knight"=>"기사","fisherman"=>"어부","farmer"=>"농부","warrior"=>"전사","merchant"=>"상인","chef"=>"요리사","guard"=>"경비병","pilot"=>"조종사","pirate"=>"해적","hunter"=>"사냥꾼","mage" or "wizard"=>"마법사",_=>"모험가"};
            string sight=m.Groups["obj"].Value.ToLowerInvariant() switch{
                "waves"=>"파도","stars"=>"별","sky"=>"하늘","sea" or "ocean"=>"바다","clouds"=>"구름","sunset"=>"노을","sunrise"=>"해돋이","rain"=>"비","snow"=>"눈","moon"=>"달","water"=>"물","birds"=>"새","ships"=>"배",_=>"나무"};
            return "한때는 "+job+WeaponText.Part(job,"이었지","였지")+". 지금은 "+sight+(m.Groups["only"].Success?"만 바라봐":WeaponText.Part(sight,"을","를")+" 바라봐");
        }
        return null;
    }


    static string Shift(string word)=>word.ToLowerInvariant() is "less" or "reduced"?"감소":"증가";
    static string Render(string s){
        var m=CannotApply.Match(s);
        if(m.Success){
            var name=m.Groups["who"].Value.ToLowerInvariant().TrimEnd('s');
            int space=name.IndexOf(' ');
            var actor=name switch{"" or "you" or "it"=>"",_=>Term(name[(space+1)..])};
            if(actor==null)return null;
            if(space>0){
                string school=name[..space] switch {"melee"=>"근접","ranged"=>"원거리","magic"=>"마법","summon"=>"소환","rogue"=>"로그","stealth"=>"은신","critical"=>"치명타",_=>""};
                actor=school=="치명타"&&actor is "적중" or "공격"?school:school+" "+actor;
            }
            var neg=m.Groups["negative"].Value.ToLowerInvariant();
            var move=m.Groups["v"].Value.ToLowerInvariant().StartsWith("remove")?"제거":"부여";
            var target=m.Groups["target"].Value.ToLowerInvariant() switch{"you"=>"자신","allies"=>"아군","players" or "player"=>"플레이어","target" or "targets"=>"대상","enemy" or "enemies"=>"적","bosses"=>"보스",_=>""};
            var trigger=m.Groups["target"].Value.ToLowerInvariant() switch{"hit"=>"적중 시 ","critical hit"=>"치명타 적중 시 ",_=>""};
            var tag=m.Groups["tag"].Value;
            if(tag.Contains(" or ",StringComparison.OrdinalIgnoreCase))return null;
            tag=tag.Replace(" and ",", ",StringComparison.OrdinalIgnoreCase);
            var effect=m.Groups["buff"].Value.ToLowerInvariant() switch{"buff"=>" 버프","debuff"=>" 디버프",_=>" 효과"};
            bool cannot=neg.StartsWith("can")||neg.Contains("unable");
            return (actor==""?"":actor+(actor=="적중"?" 시 ":WeaponText.Part(actor,"으로는 ","로는 ")))+trigger+(neg.Contains("no longer")?"더 이상 ":neg=="never"?"절대 ":"")+
                (target==""?"":target+(move=="제거"?"에게서 ":"에게 "))+tag+Acc(effect)+" "+move+(cannot?"할 수 없습니다":"하지 않습니다");
        }
        m=NoUse.Match(s);
        if(m.Success&&Term(m.Groups["item"].Value.ToLowerInvariant().TrimEnd('s')) is string material){
            var cond=m.Groups["when"].Value.ToLowerInvariant() switch{" on use"=>"사용 시 "," per shot"=>"발사할 때마다 "," on hit"=>"적중 시 "," when hit"=>"피격 시 "," when firing"=>"발사 시 "," while firing"=>"발사 중 "," while charging"=>"충전 중 "," at full charge" or " when fully charged"=>"완전히 충전되면 ",_=>""};
            return cond+(m.Groups["p"].Success?m.Groups["p"].Value+" 확률로 ":"")+Acc(material)+(s.Contains("require",StringComparison.OrdinalIgnoreCase)?" 필요로 하지 않습니다":" 소모하지 않습니다");
        }
        m=Reflect.Match(s);
        if(m.Success){
            var mode=m.Groups["mode"].Value.ToLowerInvariant();
            string projectile=Term(m.Groups["kind"].Value.ToLowerInvariant().TrimEnd('s'));
            if(projectile==null||mode!=""&&m.Groups["only"].Success)return null;
            var actor=m.Groups["by"].Value.ToLowerInvariant() switch{"enemy" or "enemies"=>"적","boss" or "bosses"=>"보스","player" or "players"=>"플레이어","allies"=>"아군","other players"=>"다른 플레이어","you"=>"자신","monster" or "monsters"=>"몬스터","hostile npcs"=>"적대적인 NPC","npc" or "npcs"=>"NPC",_=>""};
            var src=actor==""?"":actor+WeaponText.Part(actor,"이 ","가 ")+(projectile=="주문"?"시전한 ":projectile=="공격"?"가한 ":"발사한 ");
            return (mode.Contains("no longer")?"더 이상 ":mode=="never "?"절대 ":"")+src+projectile+(mode=="only "||m.Groups["only"].Success?"만 ":WeaponText.Part(projectile,"을 ","를 "))+(m.Groups["end"].Success?"공격자에게 ":"")+
                (mode.StartsWith("can")?"반사할 수 없습니다":mode is "never " or "does not " or "no longer "?"반사하지 않습니다":m.Groups["can"].Success?"반사할 수 있습니다":"반사합니다");
        }
        m=Receive.Match(s);
        if(m.Success)return Origin(m.Groups["a"].Value)+" "+m.Groups["n"].Value+" "+Shift(m.Groups["op"].Value)+
            (m.Groups["b"].Success?", "+Origin(m.Groups["b"].Value)+" "+m.Groups["m"].Value+" "+Shift(m.Groups["next"].Value):"");
        m=Turn.Match(s);
        if(m.Success){
            var dir=m.Groups["dir"].Value.ToLowerInvariant() switch{"left "=>"왼쪽 ","right "=>"오른쪽 ","up "=>"위쪽 ","down "=>"아래쪽 ",_=>""};
            var item=m.Groups["obj"].Value.ToLowerInvariant() switch{"icon"=>"아이콘","tab"=>"탭","button"=>"버튼","arrow button"=>"화살표 버튼",_=>"화살표"};
            var how=m.Groups["how"].Value.ToLowerInvariant().Replace('-',' ') switch{"press" or "tap"=>"누르면","select"=>"선택하면","use"=>"사용하면","left click"=>"좌클릭하면","right click"=>"우클릭하면",_=>"클릭하면"};
            var idx=m.Groups["where"].Value.ToLowerInvariant() switch{"first"=>"첫 ","last"=>"마지막 ","previous"=>"이전 ",_=>"다음 "};
            var page=m.Groups["page"].Value.ToLowerInvariant() switch{"tab"=>"탭","page"=>"페이지","menu"=>"메뉴","section"=>"구간","item"=>"아이템",_=>"제작법"};
            return dir+Acc(item)+" "+how+" "+idx+page+WeaponText.Part(page,"이","가")+" 표시됩니다";
        }
        return Say(s);
    }
    internal static string Read(string s)=>Render(s);
}