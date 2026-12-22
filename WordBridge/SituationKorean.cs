using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace WordBridge;

// A failed parse must fall through intact. Do not guess targets, amounts, or ambiguous place names.
internal static class SituationKorean {
    static readonly RegexOptions O=RegexOptions.IgnoreCase|RegexOptions.CultureInvariant;
    const string N=@"(?:[0-9]+(?:\.[0-9]+)?|\{[a-z0-9_]{1,40}(?::[a-z0-9.%-]+)?\})";
    static readonly Regex Counter=new(@"^(?:(?<before>remaining|available|total|used|stored|maximum|current|selected|equipped|collected) )?(?<obj>arrows?|bullets?|ammo|ammunition|bolts?|bombs?|charges?|rounds?|rockets?|shells?|tiles?|blocks?|items?|potions?|coins?|weapons?|materials?|enemies|targets?|kills?|bosses|players?|slots?|stacks?|waves?|attempts?|uses?|points?|tokens?|lives|crystals?|keys?|recipes?|chests?|pages?|minions?|sentries|projectiles?|mana|life|health|energy|stamina|time)(?: (?<after>left|remaining|available|used|stored|collected|equipped|selected))?(?<sep>:? +)(?<n>[+-]?"+N+@"(?: ?/ ?"+N+@")?%?)$",O);
    static readonly Regex Order=new(@"^(?<action>sort|order|filter|group|search|sort items|filter items|search items|sort recipes|sorting|sorted|sort chests|filter recipes)(?: by|:)(?: the)? (?<field>[a-z -]{2,32}?)(?: (?<direction>ascending|descending|\(ascending\)|\(descending\)))?$",O);
    static string Object(string token)=>token.ToLowerInvariant() switch{
        "arrow" or "arrows"=>"화살","bolt" or "bolts"=>"투사체","bullet" or "bullets"=>"총알","ammo" or "ammunition"=>"탄약",
        "charge" or "charges"=>"충전량","round" or "rounds"=>"탄환","shell" or "shells"=>"포탄","rocket" or "rockets"=>"로켓","bomb" or "bombs"=>"폭탄",
        "tile" or "tiles"=>"타일","block" or "blocks"=>"블록","item" or "items"=>"아이템","potion" or "potions"=>"물약","coin" or "coins"=>"동전",
        "weapon" or "weapons"=>"무기","material" or "materials"=>"재료","enemies"=>"적","target" or "targets"=>"대상","kill" or "kills"=>"처치 수",
        "bosses"=>"보스","player" or "players"=>"플레이어","slot" or "slots"=>"슬롯","stack" or "stacks"=>"중첩","wave" or "waves"=>"웨이브",
        "attempt" or "attempts"=>"시도 횟수","use" or "uses"=>"사용 횟수","point" or "points"=>"점수","token" or "tokens"=>"토큰","lives"=>"목숨",
        "crystal" or "crystals"=>"수정","key" or "keys"=>"열쇠","recipe" or "recipes"=>"제작법","chest" or "chests"=>"상자","page" or "pages"=>"페이지",
        "minion" or "minions"=>"소환수","sentries"=>"센트리","projectile" or "projectiles"=>"투사체","mana"=>"마나","life" or "health"=>"체력",
        "energy"=>"에너지","stamina"=>"기력","time"=>"시간",_=>null};
    internal static string Label(string s){
        if(s.Length is <5 or >115)return null;
        if(s.Contains('{')||char.IsAsciiDigit(s[^1])){
            var m=Counter.Match(s);
            if(m.Success&&!(m.Groups["before"].Success&&m.Groups["after"].Success)){
                var field=Object(m.Groups["obj"].Value);
                if(field==null)return null;
                var kind=(m.Groups["before"].Value+m.Groups["after"].Value).ToLowerInvariant();
                if(kind=="" && !m.Groups["sep"].Value.Contains(':'))return null;
                var prefix=kind switch {
                    "left" or "remaining"=>"남은 ","available"=>"사용 가능한 ","used"=>"사용한 ","total"=>"전체 ","stored"=>"보관 중인 ",
                    "maximum"=>"최대 ","current"=>"현재 ","equipped"=>"장착한 ","selected"=>"선택한 ","collected"=>"모은 ",_=>""};
                return prefix+field+m.Groups["sep"].Value+m.Groups["n"].Value;
            }
        }
        var o=Order.Match(s);
        if(!o.Success)return null;
        string raw=o.Groups["field"].Value.ToLowerInvariant();
        string fieldName=raw switch {
            "rarity"=>"희귀도","value"=>"가치","price"=>"가격","name"=>"이름","item name"=>"아이템 이름","type"=>"유형","category"=>"분류",
            "mod" or "mod name" or "source mod"=>"모드","source"=>"출처","color"=>"색상","id"=>"ID","item id"=>"아이템 ID","level"=>"레벨","tier"=>"등급",
            "quantity" or "amount"=>"수량","stack size"=>"묶음 크기","count"=>"개수","date"=>"날짜","time"=>"시간","distance"=>"거리",
            "damage type" or "damage class"=>"피해 유형","ingredient" or "ingredients"=>"재료","crafting station"=>"제작 시설","tooltip"=>"툴팁",
            "class"=>"직업","size"=>"크기","progress"=>"진행도","favorites"=>"즐겨찾기","default"=>"기본","alphabetical order"=>"가나다",_=>StatTemplates.Metric(raw)};
        if(fieldName==null)return null;
        string action=o.Groups["action"].Value.ToLowerInvariant();
        string item=action.EndsWith(" items")?"아이템 ":action.EndsWith(" recipes")?"제작법 ":action.EndsWith(" chests")?"상자 ":"";
        string dir=o.Groups["direction"].Value.Trim('(',')').ToLowerInvariant() switch{"ascending"=>"오름차순 ","descending"=>"내림차순 ",_=>""};
        if(action.StartsWith("sort")||action=="order")return item+fieldName+(dir==""?"순 ":" ")+dir+"정렬";
        return dir!=""?null:item+fieldName+"별 "+(action.StartsWith("search")?"검색":action=="group"?"그룹화":"필터");
    }

    // Only complete conversational templates are resolved. No model-generated entity may replace a named location.
    static readonly Dictionary<string,string> Places=new(StringComparer.OrdinalIgnoreCase){
        ["lighthouse"]="등대",["mine"]="광산",["mines"]="광산",["quarry"]="채석장",["dock"]="부두",["docks"]="부두",["harbor"]="항구",["harbour"]="항구",
        ["shop"]="상점",["store"]="가게",["market"]="시장",["library"]="도서관",["forge"]="대장간",["inn"]="여관",["tavern"]="술집",["temple"]="사원",
        ["forest"]="숲",["castle"]="성",["town"]="마을",["village"]="마을",["farm"]="농장",["bridge"]="다리",["tower"]="탑",["gate"]="성문",
        ["house"]="집",["home"]="집",["cabin"]="오두막",["camp"]="야영지",["workshop"]="작업장",["warehouse"]="창고",["port"]="항구",["bank"]="은행",
        ["dungeon"]="던전",["prison"]="감옥",["station"]="정거장",["cave"]="동굴",["tunnel"]="터널",["church"]="교회",["island"]="섬",["beach"]="해변",
        ["ocean"]="바다",["sea"]="바다",["desert"]="사막",["snow biome"]="설원",["jungle"]="정글",["underworld"]="지하세계",["hallow"]="신성지대",
        ["corruption"]="오염지대",["crimson"]="진홍지대",["sky"]="하늘",["surface"]="지상",["arena"]="투기장",["graveyard"]="묘지",["caverns"]="대동굴",
        ["cave entrance"]="동굴 입구",["desert temple"]="사막 사원",["old mine"]="옛 광산",["gold mine"]="금광",["railway"]="철도"
    };
    static string Loc(string s)=>Places.GetValueOrDefault(s);
    static string Topic(string x)=>x+WeaponText.Part(x,"은","는");
    static string Subject(string x)=>x+WeaponText.Part(x,"이","가");
    static string Acc(string x)=>x+WeaponText.Part(x,"을","를");
    static readonly Regex PlaceTime=new(@"^(?<w>my|our|this|that|the) (?<a>[a-z ]{3,23}) was here (?<extent>long )?before the (?<b>[a-z ]{3,23})(?: was built| existed| was here)?$",O);
    static readonly Regex PlaceQuery=new(@"^is (?:the |that |this )(?<a>[a-z ]{3,23}?) (?<still>still )?(?<open>open|closed)(?:,? or did (?<b>the mayor|the king|the queen|the guards|the captain|the owner|the merchant|the guide|you|they|someone|he|she) (?<action>open|close|shut|reopen) it(?: down)?)?$",O);
    static readonly Regex Warning=new(@"^(?<never>never|don't|do not) (?<v>trust|follow|approach|touch|fight|wake|feed|anger|attack|chase|ignore) (?:a |an |the |that )?(?<desc>smiling |angry |sleeping |hungry |strange |lost |wounded |friendly |talking |glowing |wild |wandering )?(?<who>ghost|spirit|pirate|guard|stranger|merchant|slime|zombie|skeleton|demon|witch|dragon|guide|goblin|wolf|shark|monster|bird|fairy|wizard|chest|golem|mimic|cat|dog|king|queen|captain)s?$",O);
    static readonly Regex Danger=new(@"^(?:mind|watch out for|beware of) the (?<d>gap|pit|hole|trap|lava|spikes)(?: between the (?<two>two )?(?<what>platforms|bridges|islands|houses|trees|walls|rocks|buildings))?$",O);
    static readonly Regex Greeting=new(@"^(?<g>welcome back|welcome|hello|hey|good morning|good evening|good night|farewell|thank you|thanks), (?<a>captain|sailor|adventurer|traveler|traveller|hero|friend|stranger|boss|sir|chief|buddy|partner|\{[a-z0-9_]+\})$",O);
    static string Conversation(string s){
        var m=PlaceTime.Match(s);
        if(m.Success&&Loc(m.Groups["a"].Value) is string first&&Loc(m.Groups["b"].Value) is string reference){
            var who=m.Groups["w"].Value.ToLowerInvariant() switch {"our" =>"우리 ","my"=>first=="집"?"우리 ":"내 ","this"=>"이 ","that"=>"저 ",_=>""};
            return who+Topic(first)+" "+Subject(reference)+" 생기기 "+(m.Groups["extent"].Success?"훨씬 ":"")+"전부터 여기 있었어";
        }
        m=PlaceQuery.Match(s);
        if(m.Success&&Loc(m.Groups["a"].Value) is string place){
            var q=Topic(place)+" "+(m.Groups["still"].Success?"아직 ":"")+(m.Groups["open"].Value.StartsWith("open",StringComparison.OrdinalIgnoreCase)?"열려 있나":"닫혀 있나");
            if(!m.Groups["b"].Success)return q;
            var who=m.Groups["b"].Value.ToLowerInvariant() switch {"the mayor"=>"시장","the king"=>"왕","the queen"=>"여왕","the guards"=>"경비병들","the captain"=>"대장","the owner"=>"주인","the merchant"=>"상인","the guide"=>"가이드","you"=>"자네","they"=>"그들","he"=>"그","she"=>"그녀",_=>"누군가"};
            return q+"? 아니면 "+(who=="누군가"?who:Subject(who))+" "+(m.Groups["action"].Value.ToLowerInvariant() switch{"open"=>"열었나","reopen"=>"다시 열었나",_=>"닫았나"});
        }
        m=Warning.Match(s);
        if(m.Success){
            string attr=m.Groups["desc"].Value.ToLowerInvariant() switch{"smiling "=>"웃는 ","angry "=>"화난 ","sleeping "=>"잠든 ","hungry "=>"굶주린 ","strange "=>"수상한 ","lost "=>"길 잃은 ","wounded "=>"다친 ","friendly "=>"우호적인 ","talking "=>"말하는 ","glowing "=>"빛나는 ","wild "=>"야생의 ","wandering "=>"떠도는 ",_=>""};
            string who=m.Groups["who"].Value.ToLowerInvariant() switch{"ghost"=>"유령","spirit"=>"정령","pirate"=>"해적","guard"=>"경비병","stranger"=>"낯선 사람","merchant"=>"상인","slime"=>"슬라임","zombie"=>"좀비","skeleton"=>"해골","demon"=>"악마","witch"=>"마녀","dragon"=>"용","guide"=>"가이드","goblin"=>"고블린","wolf"=>"늑대","shark"=>"상어","monster"=>"괴물","bird"=>"새","fairy"=>"요정","wizard"=>"마법사","chest"=>"상자","golem"=>"골렘","mimic"=>"미믹","cat"=>"고양이","dog"=>"개","king"=>"왕","queen"=>"여왕",_=>"대장"};
            string verb=m.Groups["v"].Value.ToLowerInvariant();
            return attr+(verb switch{"approach" or "feed"=>who+"에게","fight"=>who+WeaponText.Part(who,"과","와"),_=>Acc(who)})+
                (m.Groups["never"].Value.Equals("never",StringComparison.OrdinalIgnoreCase)?" 절대 ":" ")+
                (verb switch{"trust"=>"믿지","follow"=>"따라가지","approach"=>"다가가지","touch"=>"건드리지","fight"=>"싸우지","wake"=>"깨우지","feed"=>"먹이를 주지","anger"=>"화나게 하지","attack"=>"공격하지","chase"=>"쫓아가지",_=>"무시하지"})+" 마";
        }
        m=Danger.Match(s);
        if(m.Success){
            var gap=m.Groups["d"].Value.ToLowerInvariant() switch{"gap"=>"틈","pit"=>"구덩이","hole"=>"구멍","trap"=>"함정","lava"=>"용암",_=>"가시"};
            string spot=m.Groups["what"].Value.ToLowerInvariant() switch{"platforms"=>"발판","bridges"=>"다리","islands"=>"섬","houses"=>"집","trees"=>"나무","walls"=>"벽","rocks"=>"바위","buildings"=>"건물",_=>""};
            return (m.Groups["two"].Success?"두 ":"")+(spot!=""?spot+" 사이의 ":"")+Acc(gap)+" 조심해";
        }
        m=Greeting.Match(s);
        if(m.Success){
            var role=m.Groups["a"].Value.ToLowerInvariant() switch{"captain"=>"대장님","sailor"=>"선원","adventurer"=>"모험가님","traveler" or "traveller"=>"여행자님","hero"=>"영웅님","friend"=>"친구","stranger"=>"낯선 이","boss"=>"대장님","sir"=>"선생님","chief"=>"대장님","buddy"=>"친구","partner"=>"동료",_=>m.Groups["a"].Value};
            string greeting=m.Groups["g"].Value.ToLowerInvariant() switch{"welcome back"=>"돌아오셨군요","welcome"=>"어서 오세요","hello" or "hey"=>"안녕하세요","good morning"=>"좋은 아침이에요","good evening"=>"좋은 저녁이에요","good night"=>"잘 자요","farewell"=>"잘 가요",_=>"고마워요"};
            return role+", "+greeting;
        }
        return null;
    }


    static readonly Regex Cast=new(@"^(?:you |it |the player |this (?:item|weapon|spell|ability) )?(?<mode>cannot|can't|can only|may only|must not|are unable to|is unable to|can|may) (?<action>be used|be equipped|cast spells|use magic|use potions|use items|attack|jump|fly|heal|dash|teleport|move|use wings|jump or use wings|be placed|be activated|be crafted|be summoned|be opened|be fired|fire|shoot|be sold|be broken|be reforged) (?:(?:anywhere |everywhere )?except (?:in |on |at )?(?:the )?(?<except>[a-z ]+)|(?<where>in|on|at|outside|inside|near) (?:the )?(?<place>[a-z ]+)|(?<state>until (?:the |this )?(?:curse|buff|debuff|effect|spell|cooldown) (?:wears off|expires|ends)|while airborne|while (?:a )?boss is alive|while fishing(?: in (?:lava|honey|water))?|during (?:a )?boss fights?|during (?:the )?day|at night|when wet|while moving|while standing still|while mounted|while in combat|in combat|in hardmode|in water|in lava|in honey|underground|underwater|unless fully charged|while charging|at full charge|when fully charged))$",O);
    static string Permission(Match m){
        var mode=m.Groups["mode"].Value.ToLowerInvariant();
        bool only=mode.EndsWith("only"), negative=!(only||mode=="can"||mode=="may");
        var action=m.Groups["action"].Value.ToLowerInvariant() switch{
            "be used"=>"사용","be equipped"=>"장착","cast spells"=>"주문을 시전","use magic"=>"마법을 사용","use potions"=>"물약을 사용","use items"=>"아이템을 사용",
            "attack"=>"공격","jump"=>"점프","fly"=>"비행","heal"=>"회복","dash"=>"돌진","teleport"=>"순간이동","move"=>"이동","use wings"=>"날개를 사용",
            "jump or use wings"=>"점프하거나 날개를 사용","be placed"=>"설치","be activated"=>"활성화","be crafted"=>"제작","be summoned"=>"소환",
            "be opened"=>"개방","be sold"=>"판매","be broken"=>"파괴","be reforged"=>"재련",_=>"발사"};
        string cond;
        if(m.Groups["except"].Success){
            if(negative||only||Loc(m.Groups["except"].Value) is not string exception)return null;
            cond=Acc(exception)+" 제외한 모든 곳에서";
        }else if(m.Groups["where"].Success){
            if(Loc(m.Groups["place"].Value) is not string place)return null;
            cond=place+(m.Groups["where"].Value.ToLowerInvariant() switch{"near"=>" 근처에서","outside"=>" 밖에서","inside"=>" 안에서",_=>"에서"});
        }else{
            string state=m.Groups["state"].Value.ToLowerInvariant();
            if(state.StartsWith("until ")){
                string subject=state.Contains("curse")?"저주가 풀릴":state.Contains("debuff")?"디버프가 끝날":state.Contains("buff")?"버프가 끝날":state.Contains("cooldown")?"재사용 대기시간이 끝날":state.Contains("spell")?"주문이 풀릴":"효과가 끝날";
                cond=subject+" 때까지";
            }else cond=state switch{
                "during a boss fight" or "during boss fights" or "during boss fight"=>"보스전 중","while airborne"=>"공중에서",
                "during the day" or "during day"=>"낮에","at night"=>"밤에","while boss is alive" or "while a boss is alive"=>"보스가 살아 있는 동안",
                "when wet"=>"물에 젖었을 때","while moving"=>"이동 중","while standing still"=>"가만히 있을 때","while mounted"=>"탈것에 탔을 때",
                "while in combat" or "in combat"=>"전투 중","in hardmode"=>"하드모드에서","in water" or "underwater"=>"물속에서","in lava"=>"용암 속에서","in honey"=>"꿀 속에서",
                "while fishing in lava"=>"용암에서 낚시할 때","while fishing in honey"=>"꿀에서 낚시할 때","while fishing in water"=>"물에서 낚시할 때","while fishing"=>"낚시할 때",
                "unless fully charged" when !only=>"완전히 충전되지 않으면","while charging"=>"충전 중","at full charge" or "when fully charged"=>"완전히 충전된 상태에서",
                "underground"=>"지하에서",_=>null};
            if(cond==null)return null;
        }
        return cond+(only?"만 ":negative&&cond.EndsWith("에서")?"는 ":" ")+action+(mode=="must not"?"하면 안 됩니다":negative?"할 수 없습니다":"할 수 있습니다");
    }

    static readonly Regex Debuff=new(@"^(?<actor>(?:your )?(?:critical strikes?|critical hits?|crits?|attacks?|hits?|ranged attacks?|melee attacks?|magic attacks?|summon attacks?|projectiles?|arrows?|bullets?|stealth strikes?) )?(?:(?:have|has|with) (?:an? )?)?(?<n>"+N+@"%) chance (?:to |of )(?<status>freeze|freezing|stun|stunning|burn|burning|poison|poisoning|slow|slowing|electrocute|confuse|blind|silence|immobilize|knock back|bleed) (?:the |an? )?(?<target>target|enemy|enemies|attacker|opponent)(?: for (?<time>"+N+@") seconds?)?$",O);
    static readonly Regex Consume=new(@"^(?:(?:you |it |this weapon |this item )?(?:have|has) (?:a |an )?)?(?<p>"+N+@"%) chance (?<neg>to not|not to|to|of not|of) (?:consume|consuming|save|saving|use|using) (?<what>ammo|arrows?|ammunition|bullets?|mana|energy|bait|rockets?|potions?|materials?|ingredients?)(?<when> on use| per shot| on hit| when hit| when firing| while firing)?$",O);
    static readonly Regex Side=new(@"^(?:your |the )?(?<what>arrows|bullets|rockets|projectiles|spells|shots|attacks|lasers|beams|bolts|minions|sentries) (?<v>heal|hurt|damage) (?<a>allies|enemies|teammates|players|friendly npcs) (?:but|and) (?<w>heal|hurt|damage) (?<b>allies|enemies|teammates|players|friendly npcs)$",O);
    static readonly Regex Preserve=new(@"^(?:using (?:this |the |a |an )?(?<item>item|flask|potion|weapon|ability|skill|spell|buff|accessory)|this (?<item>item|flask|potion|weapon|ability|skill|spell|buff|accessory)) (?:will not|does not|won't|doesn't) (?:remove|clear|cancel) (?<prev>existing |active |other |your )?(?<what>buffs?|debuffs?|effects?|stacks?|summons?|minions?)$",O);
    static readonly Regex Repeat=new(@"^(?:when |upon |after )?(?:you )?(?<v>dodge|dodging|block|blocking|parry|parrying|kill an enemy|killing an enemy|taking damage|take damage|getting hit|are hit|landing a critical hit|hit an enemy|hitting an enemy|dash|dashing), your next (?<x>shot|attack|spell|hit|arrow|bullet|projectile) (?:will )?deals? (?<power>double|triple|half|"+N+@"% (?:more|less)) damage$",O);
    static string SideName(string t)=>t.ToLowerInvariant() switch{"enemies"=>"적","allies"=>"아군","teammates"=>"팀원","players"=>"플레이어",_=>"우호적인 NPC"};
    static readonly Regex Call=new(@"^summons? (?:an? |the )?(?<adj>blue |red |green |golden |white |black |purple |pink |yellow |friendly |baby |small |tiny |little |young |giant |miniature |flying |spectral |magic |ancient |wulfrum )?(?<obj>moth|firefly|wisp|gull|seagull|eagle|owl|crow|raven|dragon|wolf|demon|slime|zombie|squirrel|skeleton|deer|bee|bird|turtle|fish|shark|valkyrie|robot|droid|drone|ghost|spirit|knight|wizard|archer|sentry|turret|minion|guardian|bat|fairy|golem|spider|cat|dog|bunny|rabbit|angel|bee hive|butterfly|familiar|imp|hound|dinosaur|frog|horse|unicorn|snake|chicken|penguin|rat|mouse|crab|rockpile|flak hermit|squirrel mech)(?: (?:that |which |to )(?:(?:will )?(?<v>follow|protect|defend|guard|attack|dances? for|fights? for|fights? alongside|assist|floats? towards|stays? near)s? you(?<passive> but (?:never|doesn't|does not) attacks?)?|(?<light>lights? (?:up )?your (?:path|way)|illuminates? your (?:path|way))|(?<shoot>shoots?|fires?|launches?|throws?) (?<kind>sparks|arrows|lasers|bullets|lightning|bolts|flames|fireballs|rockets|missiles|projectiles|bombs|stars|ice shards|poison|spikes) at (?<near>nearby )?enemies))?$",O);
    static readonly Regex Simple=new(@"^(?<x>double[ -]tap|double[ -]click|click|tap|right[ -]click|left[ -]click) to (?<y>zoom in|zoom out|reset|open|close|select|expand|collapse|confirm|cancel|equip|unequip|buy|sell|craft|attack|dash|jump|activate|deactivate|claim|claim your reward|view details|show details|show more|hide|toggle|inspect|sort|edit|change|remove|delete|copy|paste|reset zoom)$",O);
    static readonly Regex CountShots=new(@"^(?:(?:this weapon|it|you) )?(?<v>fires?|shoots?|launches?|throws?) (?<n>two|three|four|five|six|seven|eight|nine|ten|"+N+@") (?<adj>homing |piercing |flaming |explosive |bouncing |charged |magic |poisoned |frozen )?(?<obj>sparks|arrows|lasers|bullets|lightning|bolts|flames|fireballs|rockets|missiles|projectiles|bombs|stars|ice shards|poison|spikes|beams|rays|spears|javelins|lines|knives|daggers)(?<when> at once| simultaneously| per shot| per use| at a time| in a spread| in rapid succession| towards the cursor| at nearby enemies)?$",O);
    static string Munition(string s)=>Object(s)??s.ToLowerInvariant() switch {
        "lasers"=>"레이저","flames"=>"불길","sparks"=>"불꽃","lightning"=>"번개","fireballs"=>"화염구","missiles"=>"미사일","stars"=>"별","ice shards"=>"얼음 파편",
        "poison"=>"독","spikes"=>"가시","beams" or "rays"=>"광선","spears"=>"창","javelins"=>"투창","lines"=>"줄","knives"=>"칼","daggers"=>"단검",_=>null};
    static string Companion(Match m){
        string noun=m.Groups["obj"].Value.ToLowerInvariant() switch {
            "moth"=>"나방","firefly"=>"반딧불이","wisp"=>"도깨비불","gull" or "seagull"=>"갈매기","eagle"=>"독수리","owl"=>"부엉이","crow"=>"까마귀","raven"=>"큰까마귀","dragon"=>"용","wolf"=>"늑대","demon"=>"악마",
            "slime"=>"슬라임","zombie"=>"좀비","squirrel"=>"다람쥐","skeleton"=>"해골","deer"=>"사슴","bee"=>"벌","bird"=>"새","turtle"=>"거북이","fish"=>"물고기",
            "shark"=>"상어","valkyrie"=>"발키리","robot"=>"로봇","droid"=>"드로이드","drone"=>"드론","ghost"=>"유령","spirit"=>"정령","knight"=>"기사","wizard"=>"마법사",
            "archer"=>"궁수","sentry"=>"센트리","turret"=>"포탑","minion"=>"소환수","guardian"=>"수호자","bat"=>"박쥐","fairy"=>"요정","golem"=>"골렘","spider"=>"거미",
            "cat"=>"고양이","dog"=>"개","bunny" or "rabbit"=>"토끼","angel"=>"천사","bee hive"=>"벌집","butterfly"=>"나비","familiar"=>"사역마","imp"=>"임프",
            "hound"=>"사냥개","dinosaur"=>"공룡","frog"=>"개구리","horse"=>"말","unicorn"=>"유니콘","snake"=>"뱀","chicken"=>"닭","penguin"=>"펭귄","rat"=>"쥐",
            "mouse"=>"생쥐","crab"=>"게","rockpile"=>"돌무더기","flak hermit"=>"대공포 소라게","squirrel mech"=>"다람쥐 로봇",_=>null};
        if(noun==null)return null;
        var adj=m.Groups["adj"].Value.ToLowerInvariant() switch{
            "blue "=>"푸른 ","red "=>"붉은 ","green "=>"초록색 ","golden "=>"황금빛 ","white "=>"흰 ","black "=>"검은 ","purple "=>"보라색 ","pink "=>"분홍색 ","yellow "=>"노란 ","friendly "=>"우호적인 ","baby "=>"아기 ","small " or "little "=>"작은 ","tiny "=>"조그만 ","young "=>"어린 ","giant "=>"거대한 ","miniature "=>"소형 ",
            "flying "=>"날아다니는 ","spectral "=>"유령 ","magic "=>"마법 ","ancient "=>"고대의 ","wulfrum "=>"울프럼 ",_=>""};
        var role=m.Groups["v"].Value.ToLowerInvariant().Replace("s "," ") switch{
            "follow"=>"플레이어를 따라다니","protect" or "defend" or "guard"=>"플레이어를 지키","attack"=>"플레이어를 공격하","dance for"=>"플레이어를 위해 춤추",
            "fight for"=>"대신 싸우","fight alongside"=>"함께 싸우","assist"=>"플레이어를 돕","float towards"=>"플레이어 쪽으로 떠오","stay near"=>"플레이어 곁에 머무",_=>""};
        if(role!="")role+=m.Groups["passive"].Success?"지만 공격하지 않는 ":"는 ";
        if(m.Groups["light"].Success)role="앞길을 밝혀 주는 ";
        if(m.Groups["shoot"].Success)role=(m.Groups["near"].Success?"주변 ":"")+"적에게 "+Acc(Munition(m.Groups["kind"].Value))+(m.Groups["shoot"].Value.StartsWith("throw",StringComparison.OrdinalIgnoreCase)?" 던지는 ":" 쏘는 ");
        return role+adj+Acc(noun)+" 소환합니다";
    }
    static string Extra(string s){
        var act=Simple.Match(s);
        if(act.Success){
            string verb=act.Groups["x"].Value.ToLowerInvariant().Replace('-',' ') switch {"double tap"=>"두 번 탭","double click"=>"더블클릭","right click"=>"우클릭","left click"=>"좌클릭","tap"=>"탭",_=>"클릭"};
            string target=act.Groups["y"].Value.ToLowerInvariant() switch{
                "zoom in"=>"확대","zoom out"=>"축소","reset"=>"초기화","open"=>"열기","close"=>"닫기","select"=>"선택","expand"=>"펼치기","collapse"=>"접기",
                "confirm"=>"확인","cancel"=>"취소","equip"=>"장착","unequip"=>"장착 해제","buy"=>"구매","sell"=>"판매","craft"=>"제작","attack"=>"공격","dash"=>"돌진",
                "jump"=>"점프","activate"=>"활성화","deactivate"=>"비활성화","claim"=>"받기","claim your reward"=>"보상 받기","view details" or "show details"=>"세부 정보 표시",
                "show more"=>"더 보기","hide"=>"숨기기","toggle"=>"전환","inspect"=>"살펴보기","sort"=>"정렬","edit"=>"편집","change"=>"변경","remove"=>"제거",
                "delete"=>"삭제","copy"=>"복사","paste"=>"붙여넣기",_=>"배율 초기화"};
            return verb+" — "+target;
        }
        if(s.StartsWith("summon",StringComparison.OrdinalIgnoreCase)){
            var pet=Call.Match(s);
            if(pet.Success)return Companion(pet);
        }
        var release=Patterns.Match(s,@"^(?:release|release the (?:button|attack button)|on release|when released|upon release|release at full charge) (?:to |, )?(?<shot>(?:launch|shoot|throw|fire)s? .+)$",O);
        if(release.Success){
            var shot=release.Groups["shot"].Value;
            var attack=WeaponText.Line(shot)??(CountShots.IsMatch(shot)?Extra(shot):null);
            if(attack!=null)return (s.StartsWith("release at full charge",StringComparison.OrdinalIgnoreCase)?"완전히 충전된 상태에서 ":"")+(s.Contains("attack button",StringComparison.OrdinalIgnoreCase)?"공격 버튼을 놓으면 ":"버튼을 놓으면 ")+attack.TrimEnd('.');
        }
        var burst=CountShots.Match(s);
        if(burst.Success){
            string when=burst.Groups["when"].Value.ToLowerInvariant() switch{" at once" or " simultaneously"=>"동시에 "," per shot"=>"발사할 때마다 "," per use"=>"사용할 때마다 "," at a time"=>"한 번에 "," in a spread"=>"부채꼴로 "," in rapid succession"=>"빠르게 연달아 "," towards the cursor"=>"커서를 향해 "," at nearby enemies"=>"주변 적에게 ",_=>""};
            string adj=burst.Groups["adj"].Value.ToLowerInvariant() switch{"homing "=>"유도 ","piercing "=>"관통 ","flaming "=>"화염 ","explosive "=>"폭발성 ","bouncing "=>"튕기는 ","charged "=>"충전된 ","magic "=>"마법 ","poisoned "=>"독이 묻은 ","frozen "=>"얼어붙은 ",_=>""};
            string num=burst.Groups["n"].Value;
            string amount=num.ToLowerInvariant() switch{"two"=>"두 ","three"=>"세 ","four"=>"네 ","five"=>"다섯 ","six"=>"여섯 ","seven"=>"일곱 ","eight"=>"여덟 ","nine"=>"아홉 ","ten"=>"열 ",_=>num};
            string obj=Munition(burst.Groups["obj"].Value);
            bool thrown=burst.Groups["v"].Value.StartsWith("throw",StringComparison.OrdinalIgnoreCase);
            if(obj=="줄")return when+adj+amount.TrimEnd()+" 줄을 쏩니다";
            string unit=obj is "칼" or "단검" or "창" or "투창" or "가시" or "별" or "폭탄" or "얼음 파편"?"개":obj is "광선" or "레이저" or "번개"?"줄기":"발";
            return when+adj+obj+" "+amount+Acc(unit)+(thrown?" 던집니다":" 발사합니다");
        }
        if(s.Contains("chance ",StringComparison.OrdinalIgnoreCase)){
            var hit=Debuff.Match(s);
            if(hit.Success){
                string actor=hit.Groups["actor"].Value.Trim().ToLowerInvariant().Replace("your ","").TrimEnd('s') switch {
                    "critical strike" or "critical hit" or "crit"=>"치명타 적중 시 ","attack"=>"공격 시 ","hit"=>"적중 시 ","melee attack"=>"근접 공격 시 ",
                    "magic attack"=>"마법 공격 시 ","summon attack"=>"소환 공격 시 ","ranged attack"=>"원거리 공격 시 ","stealth strike"=>"은신 공격 시 ",
                    "arrow"=>"화살이 ","projectile"=>"투사체가 ","bullet"=>"총알이 ",_=>""};
                string target=hit.Groups["target"].Value.ToLowerInvariant() switch{"target"=>"대상","attacker"=>"공격자",_=>"적"};
                var effect=hit.Groups["status"].Value.ToLowerInvariant() switch{
                    "freeze" or "freezing"=>"빙결","stun" or "stunning"=>"기절","poison" or "poisoning"=>"중독","burn" or "burning"=>"화상","slow" or "slowing"=>"둔화",
                    "confuse"=>"혼란","blind"=>"실명","silence"=>"침묵","immobilize"=>"속박","electrocute"=>"감전","bleed"=>"출혈",_=>null};
                string time=hit.Groups["time"].Success?hit.Groups["time"].Value+"초 동안 ":"";
                return actor+hit.Groups["n"].Value+" 확률로 "+time+(effect==null?Acc(target)+" 밀쳐냅니다":target+"에게 "+effect+" 효과를 부여합니다");
            }
            var c=Consume.Match(s);
            if(c.Success){
                var item=Object(c.Groups["what"].Value)??(c.Groups["what"].Value.ToLowerInvariant()=="bait"?"미끼":"재료");
                bool neg=c.Groups["neg"].Value.Contains("not",StringComparison.OrdinalIgnoreCase);
                bool save=Patterns.IsMatch(s,@"\b(?:save|saving) ",O);
                if(save&&neg)return null;
                var when=c.Groups["when"].Value.ToLowerInvariant() switch{" on use"=>"사용 시 "," per shot"=>"발사할 때마다 "," on hit"=>"적중 시 "," when hit"=>"피격 시 "," when firing"=>"발사 시 "," while firing"=>"발사 중 ",_=>""};
                return when+c.Groups["p"].Value+" 확률로 "+Acc(item)+(save||neg?" 소모하지 않습니다":" 소모합니다");
            }
        }
        var side=Side.Match(s);
        if(side.Success){
            var topic=Object(side.Groups["what"].Value)??(side.Groups["what"].Value.ToLowerInvariant() switch{"lasers"=>"레이저","beams"=>"광선","attacks"=>"공격","shots"=>"사격",_=>"주문"});
            var first=SideName(side.Groups["a"].Value); var second=SideName(side.Groups["b"].Value);
            return Topic(topic)+" "+(side.Groups["v"].Value.Equals("heal",StringComparison.OrdinalIgnoreCase)?Acc(first)+" 치유하고 ":first+"에게 피해를 주고 ")+
                (side.Groups["w"].Value.Equals("heal",StringComparison.OrdinalIgnoreCase)?Acc(second)+" 치유합니다":second+"에게 피해를 줍니다");
        }
        var keep=Preserve.Match(s);
        if(keep.Success){
            string item=keep.Groups["item"].Value.ToLowerInvariant() switch {"flask"=>"플라스크","potion"=>"물약","weapon"=>"무기","spell"=>"주문","ability"=>"능력","skill"=>"스킬","buff"=>"버프","accessory"=>"장신구",_=>"아이템"};
            string effect=keep.Groups["what"].Value.ToLowerInvariant().TrimEnd('s') switch{"buff"=>"버프","debuff"=>"디버프","effect"=>"효과","stack"=>"중첩",_=>"소환수"};
            string prev=keep.Groups["prev"].Value.ToLowerInvariant() switch {"existing "=>"기존 ","active "=>"활성화된 ","other "=>"다른 ","your "=>"자신의 ",_=>""};
            return Acc(item)+" 사용해도 "+prev+Subject(effect)+" 사라지지 않습니다";
        }
        var rep=Repeat.Match(s);
        if(rep.Success){
            string tr=rep.Groups["v"].Value.ToLowerInvariant() switch{"dodge" or "dodging"=>"회피","block" or "blocking"=>"방어","parry" or "parrying"=>"받아넘기기","kill an enemy" or "killing an enemy"=>"적 처치","taking damage" or "take damage"=>"피해를 입은","getting hit" or "are hit"=>"피격","landing a critical hit"=>"치명타 적중","hit an enemy" or "hitting an enemy"=>"적중",_=>"돌진"};
            string obj=rep.Groups["x"].Value.ToLowerInvariant() switch{"shot"=>"사격","attack"=>"공격","spell"=>"주문","hit"=>"적중","arrow"=>"화살","bullet"=>"총알",_=>"투사체"};
            string power=rep.Groups["power"].Value;
            return tr+" 후 다음 "+obj+" 피해가 "+(power.ToLowerInvariant() switch {"double"=>"두 배가 됩니다","triple"=>"세 배가 됩니다","half"=>"절반이 됩니다",_=>power.Split(' ')[0]+(power.EndsWith("more",StringComparison.OrdinalIgnoreCase)?" 증가합니다":" 감소합니다")});
        }
        var cast=Cast.Match(s);
        return cast.Success?Permission(cast):null;
    }
    internal static string Speaker(string key,string s){
        if(!key.Contains("Sailor",StringComparison.OrdinalIgnoreCase) && !key.Contains("Pirate",StringComparison.OrdinalIgnoreCase) && !key.Contains("Ship",StringComparison.OrdinalIgnoreCase))return null;
        if(!s.Contains("captain",StringComparison.OrdinalIgnoreCase)||s.Length>120)return null;
        int cut=s.IndexOf("! ",StringComparison.Ordinal);
        string head=cut<0?s:s[..(cut+1)];
        var greeting=Greeting.Match(head.TrimEnd('.','!','?'));
        if(!greeting.Success)return null;
        string second=cut<0?"":s[(cut+2)..].ToLowerInvariant() switch{
            "did the fog lift?"=>" 안개는 걷혔나요?","has the fog lifted?"=>" 안개는 걷혔나요?", "is the storm over?"=>" 폭풍은 그쳤나요?",
            "how was the voyage?"=>" 항해는 어떠셨나요?","how was the trip?"=>" 여행은 어떠셨나요?",_=>null};
        if(second==null)return null;
        return Phrase(head) is string opener ? opener.Replace("대장님","선장님").Replace("캡틴","선장님")+second:null;
    }
    internal static string Phrase(string raw){
        if(raw.Length is <4 or >180||!raw.Contains(' ')||raw.Contains('\n')||raw.Contains('\r'))return null;
        string s=raw.Trim().TrimEnd('.','!','?');
        if(s.Length<3)return null;
        string value=Label(s)??ScopeKorean.Read(s)??Extra(s)??Conversation(s);
        if(value==null)return null;
        int i=raw.Length-raw.TrimStart().Length;
        string suffix=raw[(i+s.Length)..];
        if(suffix.Length==0&&value.EndsWith("다"))suffix=".";
        return raw[..i]+value+suffix;
    }
}