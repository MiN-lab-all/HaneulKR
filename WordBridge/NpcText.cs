using System;
using System.Text.RegularExpressions;

namespace WordBridge;

// 창작마당 모드가 쓰는 NPC 전용 키에만 대사 사전을 적용한다.
// 다른 모드의 인물별 말투가 섞이지 않도록 재사용은 문맥이 독립적인 문구로 한정한다.
internal static class NpcText {
    static readonly Regex MoodKey=new(@"\AMods\.[A-Za-z0-9_]+\.NPCs\.[A-Za-z0-9_]+\.TownNPCMood\.(?:Love|Like|Dislike|Hate)NPC_[A-Za-z0-9_]+/[A-Za-z0-9_]+\z",RegexOptions.CultureInvariant);
    internal static bool Relationship(string key)=>key.Contains(".TownNPCMood.",StringComparison.Ordinal) && MoodKey.IsMatch(key);
    internal static bool Native(string k,int dot){
        var group=k.AsSpan(0,dot);
        return group is "Friends" or "TownNPCMood" or "TownNPCMoodBiomes" or "TownNPCHousingFailureReasons"
            or "Currency" or "BestiaryInfo" or "CommonBestiaryFlavor" or "AnglerQuestText" or "StardewTalk"
            or "GuideHelpText" or "GuideHelpTextSpecific" or "BartenderHelpText"
            || group.StartsWith("TownNPCMood_",StringComparison.Ordinal)
            || group.EndsWith("SpecialText",StringComparison.Ordinal)
            || group.EndsWith("Chatter",StringComparison.Ordinal)
            || group.StartsWith("GolferQuestsChatter",StringComparison.Ordinal);
    }
    internal static bool Dialogue(string k)=> k.Contains(".NPCs.",StringComparison.Ordinal)
        || k.Contains(".TownNPCs.",StringComparison.Ordinal) || k.Contains(".TownNPCMood.",StringComparison.Ordinal)
        || k.Contains(".Dialogue.",StringComparison.Ordinal) || k.Contains(".DialogueBox.",StringComparison.Ordinal)
        || k.Contains(".Dialog.",StringComparison.Ordinal) || k.Contains(".Chat.",StringComparison.Ordinal)
        || k.Contains(".NPC.",StringComparison.Ordinal) || k.Contains(".Quest.",StringComparison.Ordinal)
        || k.Contains(".Quests.",StringComparison.Ordinal) || k.Contains(".DialogueTree.",StringComparison.Ordinal)
        || k.Contains(".Chatter.",StringComparison.Ordinal) || k.Contains(".GetChat.",StringComparison.Ordinal);
    // Standalone labels in a specific display widget, never embedded in another string.
    // Never remove or translate matching markup in arbitrary dialogue or unknown mods.
    internal static bool VisibleStatus(string key,string raw,string translated)=>(key,raw,translated) switch{
        ("Mods.CalamityOverhaul.NPCModifys.ModifyCrabulon.StatusRestText","[REST]","[휴식]")=>true,
        ("Mods.CalamityOverhaul.NPCModifys.ModifyCrabulon.StatusMountText","[MOUNT]","[탑승]")=>true,
        ("Mods.CalamityOverhaul.NPCModifys.ModifyCrabulon.StatusFollowText","[FOLLOW]","[따라오는 중]")=>true,
        ("Mods.CalamityOverhaul.UI.SHPCSoulSelectUI.StatusActive","[ACTIVE]","[활성]")=>true,
        ("Mods.CalamityEntropy.LOCKED"," [LOCKED]:"," [잠김]:")=>true,
        ("Mods.CalamityEntropy.LegendaryAbility.General.Locked","[LOCKED]:","[잠김]:")=>true,
        ("Mods.Split.Items.HolographicBoardItem.Offline","[OFFLINE]","[오프라인]")=>true,
        ("Mods.CalamityOverhaul.UI.HackTime.LowRam","! LOW RAM !","! RAM 부족 !")=>true,
        _=>false
    };
    const RegexOptions Opt=RegexOptions.CultureInvariant|RegexOptions.ExplicitCapture;
    const string Amount=@"(?:\d{1,6}|\{(?:\d{1,3}|[A-Za-z][A-Za-z0-9_]{0,32})\})";
    // A count is mandatory here. This deliberately excludes conditions and incomplete clauses.
    static readonly Regex Request=new(
        @"\A(?<negative>Do not |Don't |Never )?(?<task>Bring me|Bring|Give me|Collect|Find|Gather|Kill|Slay|Defeat|Reward:|Rewards:) (?<num>"+Amount+@") (?<what>[A-Za-z][A-Za-z' -]{1,55})(?<punct>[.!]?)\z",Opt|RegexOptions.IgnoreCase);
    static readonly Regex Definite=new(@"\A(?<negative>Do not |Don't |Never )?(?<task>Talk to|Speak to|Defeat|Slay|Kill) (?:the )?(?<what>[A-Za-z][A-Za-z' -]{1,55})(?<punct>[.!]?)\z",Opt|RegexOptions.IgnoreCase);
    static readonly Regex Address=new(@"\A(?<line>[A-Za-z' ,]{3,85}), (?<name>\{(?:PlayerName|Player|Name|0)\})(?<end>[.?!]?)\z",Opt);
    static readonly Regex TimeLeft=new(@"\AYou have (?<n>"+Amount+@") (?<unit>seconds?|minutes?|hours?|days?) left(?<p>[.!]?)\z",Opt|RegexOptions.IgnoreCase);
    static readonly Regex Welcome=new(@"\A(?<g>Hi|Hello|Greetings|Welcome|Welcome back|Thank you|Good morning|Good evening|Good night|Goodbye|See you later|Good luck), (?<who>\{(?:PlayerName|Player|Name|0)\})(?<p>[.!]?)\z",Opt);
    static readonly Regex Icon=new(@"\A(?:\[(?:i|item|npc)(?:/[^:\]\r\n]+)?:[^\]\r\n]+\] *)+",Opt);
    static readonly Regex Color=new(@"\A(?<open>\[c/[a-fA-F0-9]{6}:)(?<text>[^\[\]\r\n]+)\]\z",Opt);
    static bool Final(string v)=>v[^1] is >= '가' and <= '힣' && (v[^1]-'가')%28!=0;
    // Reuse unambiguous town roles for cross-mod dialogue goals only, never to
    // relabel an unrelated mod's own NPC or to change the stored resident name.
    static string QuestRole(string name)=>name.ToLowerInvariant() switch{
        "archmage"=>"대마법사","bandit"=>"도적","brimstone witch"=>"유황 마녀","sea king"=>"바다의 왕",
        "alchemist"=>"연금술사","architect"=>"건축가","brewer"=>"양조사","young brewer"=>"어린 양조사",
        "jeweler" or "jeweller"=>"보석상","musician"=>"음악가","operator"=>"오퍼레이터","tinkerer"=>"땜장이",
        "lumberjack"=>"벌목꾼","cyberware doctor"=>"사이버웨어 의사","forest nymph"=>"숲의 님프","oracle"=>"예언자",
        "wayfarer"=>"나그네","collector"=>"수집가","magician"=>"마술사","calavia"=>"칼라비아",
        "solyn"=>"솔린","amidias"=>"아미디아스","calamitas"=>"칼라미타스","permafrost"=>"퍼마프로스트",
        _=>null};
    readonly record struct Vocabulary(KoreanCatalog Book,ItemLanguage Items,TooltipContext Context,string Owner);
    static readonly Regex ItemWords=new(@"\A[A-Z][a-zA-Z'-]+(?: [A-Z][a-zA-Z'-]+){0,4}\z",Opt);
    static readonly Regex Qualifier=new(@"\b(?:before|after|no|not|without|with|in|on|at|during|when|while|except|if|only|until|unless|or|and|by|near|from|as|then|to|for)\b",Opt|RegexOptions.IgnoreCase);
    static string ItemPhrase(Vocabulary terms,string title){
        // Use a fully recognized item title, not a partial translation of a condition.
        if(!ItemWords.IsMatch(title) || Qualifier.IsMatch(title))return null;
        var candidate=GameTerms.Translate("Mods."+terms.Owner+".Items.QuestTarget.DisplayName",title);
        if(string.IsNullOrEmpty(candidate))return null;
        foreach(char ch in candidate)if(ch!=' ' && (ch<'가'||ch>'힣'))return null;
        return candidate;
    }
    static string Noun(Vocabulary terms,string name,bool npc){
        if(npc && name.Equals("slimes",StringComparison.OrdinalIgnoreCase))return "슬라임";
        string lookup(string x)=>terms.Context?.QuestName(terms.Owner,x)
            ??(npc?terms.Book.NpcName(x):terms.Items.Name(x));
        string value=lookup(name);
        if(value!=null)return value;
        string title=System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(name.ToLowerInvariant());
        value=lookup(title);
        if(value!=null)return value;
        // Try a plural only if the singular noun exists in the game's own dictionary.
        if(!title.EndsWith('s') || title.Length<4)return npc?null:ItemPhrase(terms,title);
        value=lookup(title[..^1]);
        if(value==null && title.EndsWith("es",StringComparison.Ordinal))value=lookup(title[..^2]);
        if(value==null && title.EndsWith("ies",StringComparison.Ordinal))value=lookup(title[..^3]+"y");
        if(value!=null || npc)return value;
        value=ItemPhrase(terms,title);
        if(value==null && !title.EndsWith("ss",StringComparison.Ordinal))value=ItemPhrase(terms,title[..^1]);
        if(value==null && title.EndsWith("ies",StringComparison.Ordinal))value=ItemPhrase(terms,title[..^3]+"y");
        return value;
    }
    static readonly Regex Condition=new(
        @"\A(?<base>(?:Bring me|Bring|Give me|Collect|Find|Gather|Kill|Slay|Defeat|Talk to|Speak to) [A-Za-z0-9{}' _-]{1,94}?) (?<condition>(?:only )?(?:at night|at dawn|at dusk|during the day|during a blood moon|during a solar eclipse|while it is raining|while it's raining|in the rain|in the desert|in the jungle|in the dungeon|in the snow biome|in the ocean|in the underworld|in the corruption|in the crimson|in the hallow|underground|in hardmode|before hardmode)|without (?:taking (?:any )?damage|getting hit|being hit|dying|using (?:any )?(?:potions|healing potions)))(?<p>[.!]?)\z",Opt|RegexOptions.IgnoreCase);
    // Fishing hints may be on the fish item rather than on the Angler. Match a
    // complete place name only. Time, depth and other conditions must not disappear.
    static readonly Regex FishingHint=new(
        @"\A(?<open>\()?Caught in (?:the )?(?<region>[a-zA-Z ]{2,34}?)(?<time> (?:only )?(?:at night|during the day|at dawn|at dusk|while it is raining|while it's raining|during a blood moon))?(?<dot>[.!]?)(?<close>\)?)\z",Opt|RegexOptions.IgnoreCase);
    static bool FishingKey(string key)=>key.Contains("Fish",StringComparison.OrdinalIgnoreCase)
        || key.Contains("Angler",StringComparison.OrdinalIgnoreCase) || key.Contains("CatchLocation",StringComparison.OrdinalIgnoreCase)
        || key.Contains("CaughtIn",StringComparison.OrdinalIgnoreCase);
    static readonly Regex CatchFragment=new(@"\A(?<place>[가-힣][가-힣 ]{0,34}?)에서 잡힌(?: 사람 ?들)?\z",Opt);
    // Only repair a place-only Angler hint. Never rewrite a condition or full sentence.
    internal static string FinishHint(string key,string raw,string value){
        if(value==null||raw.Length>55||!raw.StartsWith("Caught in ",StringComparison.OrdinalIgnoreCase)||!FishingKey(key))return null;
        var candidate=FishingHint.Match(raw);
        if(!candidate.Success||candidate.Groups["time"].Success||candidate.Groups["close"].Length!=0
            ||candidate.Groups["dot"].Length!=0)return null;
        var place=CatchFragment.Match(value);
        return place.Success?place.Groups["place"].Value+"에서 낚을 수 있음":null;
    }
    static string FishingLocation(string key,string raw){
        if(raw.Length>60 || !(raw.StartsWith("Caught in ",StringComparison.OrdinalIgnoreCase)
            || raw.StartsWith("(Caught in ",StringComparison.OrdinalIgnoreCase)))return null;
        if(!FishingKey(key))return null;
        var hint=FishingHint.Match(raw);
        if(!hint.Success||hint.Groups["open"].Success!=(hint.Groups["close"].Length>0))return null;
        string place=hint.Groups["region"].Value.ToLowerInvariant() switch{
            "ocean" or "ocean biome"=>"바다","sky lake" or "sky lakes"=>"하늘 호수","sky"=>"하늘",
            "jungle" or "jungle biome"=>"정글","underground jungle"=>"지하 정글","forest"=>"숲",
            "desert" or "desert biome"=>"사막","underground desert"=>"지하 사막","snow biome"=>"설원",
            "tundra"=>"툰드라","underground snow biome"=>"지하 설원","ice biome"=>"얼음 지대",
            "hallow"=>"신성지대","underground hallow"=>"지하 신성지대","corruption"=>"오염지대","crimson"=>"진홍지대",
            "cavern layer"=>"동굴층","underground layer"=>"지하층","surface layer"=>"지상층",
            "honey"=>"꿀","lava"=>"용암","underworld"=>"지하세계","dungeon"=>"던전",
            "sunken sea"=>"가라앉은 바다","brimstone crag" or "brimstone crags"=>"유황 암벽","astral infection"=>"아스트랄 감염지",
            _=>null};
        if(place==null)return null;
        string time=hint.Groups["time"].Value.Trim().ToLowerInvariant();
        bool only=time.StartsWith("only ",StringComparison.Ordinal);
        string when=(only?time[5..]:time) switch{
            ""=>"","at night"=>"밤에","during the day"=>"낮에","at dawn"=>"새벽에","at dusk"=>"해 질 무렵에",
            "while it is raining" or "while it's raining"=>"비가 내릴 때",
            "during a blood moon"=>"핏빛 달이 뜬 동안에", _=>null};
        if(when==null)return null;
        if(when.Length>0)when+=only?"만 ":" ";
        string dot=hint.Groups["dot"].Value;
        return hint.Groups["open"].Value+when+place+(dot.Length==0?"에서 낚을 수 있음":"에서 낚을 수 있습니다")+dot+hint.Groups["close"].Value;
    }
    static readonly Regex ChargeState=new(
        @"\A(?<only>Only )?(?:when|if|while) (?:you are |you're |you are currently )?(?<no>not )?(?<act>firing|shooting|charging|fully charged)(?: (?<full>at full charge|while fully charged|when fully charged))?(?<end>[.!]?)\z",Opt|RegexOptions.IgnoreCase);
    static string ChargeHint(string s){
        if(!s.Contains("charg",StringComparison.OrdinalIgnoreCase) && !s.Contains("firing",StringComparison.OrdinalIgnoreCase)
            && !s.Contains("shooting",StringComparison.OrdinalIgnoreCase))return null;
        var m=ChargeState.Match(s);
        if(!m.Success)return WeaponText.Line(s);
        string action=m.Groups["act"].Value.ToLowerInvariant();
        bool full=m.Groups["full"].Success,negative=m.Groups["no"].Success;
        if(full && (action is "charging" or "fully charged"))return null;
        string state=action switch{
            "charging"=>negative?"충전 중이 아닐 때":"충전 중일 때",
            "fully charged"=>negative?"완전히 충전되지 않았을 때":"완전히 충전된 상태일 때",
            _=>negative?"발사 중이 아닐 때":"발사 중일 때"};
        return (full?"완전히 충전된 상태에서 ":"")+state+(m.Groups["only"].Success?"만":"")+m.Groups["end"].Value;
    }
    static string TaskLine(Vocabulary terms,string s){
        var match=Condition.Match(s);
        if(!match.Success)return PlainTask(terms,s)??ChargeHint(s);
        string action=PlainTask(terms,match.Groups["base"].Value);
        if(action==null)return null;
        string restriction=match.Groups["condition"].Value.ToLowerInvariant();
        bool only=restriction.StartsWith("only ",StringComparison.Ordinal);
        string context=(only?restriction[5..]:restriction) switch{
            "at night"=>"밤에","at dawn"=>"새벽에","at dusk"=>"해 질 무렵에","during the day"=>"낮에",
            "during a blood moon"=>"핏빛 달이 뜬 동안에","during a solar eclipse"=>"일식이 진행되는 동안에",
            "while it is raining" or "while it's raining" or "in the rain"=>"비가 내릴 때",
            "in the desert"=>"사막에서","in the jungle"=>"정글에서","in the dungeon"=>"던전에서",
            "in the snow biome"=>"설원에서","in the ocean"=>"바다에서","in the underworld"=>"지하세계에서",
            "in the corruption"=>"오염지대에서","in the crimson"=>"진홍지대에서","in the hallow"=>"신성지대에서",
            "underground"=>"지하에서","in hardmode"=>"하드모드에서","before hardmode"=>"하드모드 진입 전에",
            "without taking damage" or "without taking any damage"=>"피해를 입지 않고",
            "without getting hit" or "without being hit"=>"한 번도 피격되지 않고",
            "without dying"=>"한 번도 죽지 않고","without using potions" or "without using any potions"=>"포션을 사용하지 않고",
            "without using healing potions" or "without using any healing potions"=>"치유 포션을 사용하지 않고",_=>null};
        if(context==null)return null;
        if(only)context+="만";
        return context+" "+action+match.Groups["p"].Value;
    }
    static string PlainTask(Vocabulary terms,string s){
        var m=Request.Match(s);
        if(m.Success){
            string verb=m.Groups["task"].Value.ToLowerInvariant(),num=m.Groups["num"].Value;
            bool enemy=verb is "defeat" or "slay" or "kill";
            string word=m.Groups["what"].Value;
            // Time is not an inventory item even when another mod has an item called Day.
            if(verb=="give me" && Patterns.IsMatch(word,@"^(?:seconds?|minutes?|hours?|days?|weeks?|months?|years?)$",Opt|RegexOptions.IgnoreCase))return null;
            string name=enemy?Noun(terms,word,true):word.ToLowerInvariant() switch{
                "coin" or "coins"=>"동전","potion" or "potions"=>"포션","arrow" or "arrows"=>"화살",
                _=>Noun(terms,word,false)};
            if(string.IsNullOrEmpty(name)||name[^1] is <'가' or >'힣')return null;
            string amount=name+" "+num+(enemy?"마리":"개");
            if(m.Groups["negative"].Success){
                if(verb.StartsWith("reward",StringComparison.Ordinal))return null;
                string prohibition=verb switch{
                    "bring me" or "bring"=>"가져오지 마세요","give me"=>"주지 마세요",
                    "collect" or "gather"=>"모으지 마세요","find"=>"찾지 마세요",_=>"처치하지 마세요"};
                return (m.Groups["negative"].Value.Trim().Equals("never",StringComparison.OrdinalIgnoreCase)?"절대 ":"")+amount+"를 "+prohibition+m.Groups["punct"].Value;
            }
            string result=verb switch{
                "bring me" or "bring"=>amount+"를 가져다주세요",
                "give me"=>amount+"를 주세요",
                "collect" or "gather"=>amount+"를 모으세요",
                "find"=>amount+"를 찾으세요",
                "reward:" or "rewards:"=>"보상: "+amount,
                _=>amount+"를 처치하세요"};
            return result+m.Groups["punct"].Value;
        }
        m=Definite.Match(s);
        if(m.Success){
            string name=Noun(terms,m.Groups["what"].Value,true);
            if(name==null && s.Contains(" the ",StringComparison.OrdinalIgnoreCase))name=Noun(terms,"The "+m.Groups["what"].Value,true);
            bool talk=m.Groups["task"].Value.ToLowerInvariant() is "talk to" or "speak to";
            if(talk && name==null)name=QuestRole(m.Groups["what"].Value);
            if(string.IsNullOrEmpty(name)||name[^1] is <'가' or >'힣')return null;
            if(m.Groups["negative"].Success){
                string stop=talk?"에게 말을 걸지 마세요":Final(name)?"을 처치하지 마세요":"를 처치하지 마세요";
                return (m.Groups["negative"].Value.Trim().Equals("never",StringComparison.OrdinalIgnoreCase)?"절대 ":"")+name+stop+m.Groups["punct"].Value;
            }
            return name+(talk?"에게 말을 거세요":Final(name)?"을 처치하세요":"를 처치하세요")+m.Groups["punct"].Value;
        }
        m=TimeLeft.Match(s);
        if(m.Success){
            var unit=char.ToLowerInvariant(m.Groups["unit"].Value[0]) switch{'s'=>"초",'m'=>"분",'h'=>"시간",_=>"일"};
            return m.Groups["n"].Value+unit+(Final(unit)?"이":"가")+" 남았습니다"+m.Groups["p"].Value;
        }
        m=Address.Match(s);
        if(m.Success){
            string line=m.Groups["line"].Value switch{
                "The moon is bright tonight"=>"오늘 밤은 달이 밝네요","It's a beautiful day"=>"오늘 날씨가 참 좋네요",
                "What can I do for you" or "How can I help you"=>"무엇을 도와드릴까요",
                "You did it"=>"해내셨군요","You made it"=>"무사히 도착하셨군요","Nice to meet you"=>"만나서 반가워요",
                "Good to see you"=>"반가워요","Thank you for your help"=>"도와주셔서 고마워요",_=>null};
            if(line!=null)return m.Groups["name"].Value+" 님, "+line+m.Groups["end"].Value;
        }
        m=Welcome.Match(s);
        if(m.Success){
            string greet=m.Groups["g"].Value switch{
                "Greetings"=>"반갑습니다","Welcome"=>"어서 오세요","Welcome back"=>"다시 오셨군요",
                "Thank you"=>"고마워요","Good morning"=>"좋은 아침이에요","Good evening"=>"좋은 저녁이에요",
                "Good night"=>"안녕히 주무세요","Goodbye"=>"안녕히 가세요","See you later"=>"다음에 또 봐요",
                "Good luck"=>"행운을 빌어요",_=>"안녕하세요"};
            return m.Groups["who"].Value+" 님, "+greet+m.Groups["p"].Value;
        }
        return null;
    }
    // Recognize an entire label or a complete sequence of known utterances. If any line
    // is unfamiliar, leave the whole exchange to the ordinary translation pipeline.
    internal static string Common(KoreanCatalog catalog,ItemLanguage items,TooltipContext context,string owner,string key,string raw) {
        if(raw.Length>1024 || key.EndsWith(".DisplayName",StringComparison.Ordinal))return null;
        string fishing=FishingLocation(key,raw);
        if(fishing!=null)return fishing;
        if(!Dialogue(key))return null;
        if(key.Contains(".TownNPCMood.",StringComparison.Ordinal)){
            var mood=catalog.Match(SourceRules.Id("@NpcMood",raw));
            if(mood!=null)return mood;
        }
        // Keep a literal backslash-n distinct from a real line break.
        string join=raw.Contains('\n')?"\n":raw.Contains("\\n",StringComparison.Ordinal)?"\\n":"\n";
        var lines=raw.Split(join,StringSplitOptions.None);
        if(lines.Length>28)return null;
        bool changed=false;
        int role=KoreanRole.Classify(key,raw);
        for(int i=0;i<lines.Length;i++){
            string line=lines[i],text=line.Trim();
            if(text.Length==0||text=="..."||line.StartsWith("! ",StringComparison.Ordinal))continue;
            int pos=line.IndexOf(text,StringComparison.Ordinal);
            if(text.StartsWith("- ",StringComparison.Ordinal)){pos+=2;text=text[2..];}
            var icon=Icon.Match(text);
            if(icon.Success){pos+=icon.Length;text=text[icon.Length..];}
            var color=Color.Match(text);
            if(color.Success){pos+=color.Groups["open"].Length;text=color.Groups["text"].Value;}
            if(text.Length==0||text.Length>180)return null;
            // Source-key-specific translations have already won. Prefer a
            // speaker's own register over the shared fallback text here.
            var target=Conversation.Translate(text,role,context,owner)??
                catalog.Match(SourceRules.Id("@NpcText",text))??TaskLine(new Vocabulary(catalog,items,context,owner),text);
            if(target==null)return null;
            lines[i]=line[..pos]+target+line[(pos+text.Length)..];
            changed=true;
        }
        return changed?string.Join(join,lines):null;
    }

    // Split 등에서 한 줄 단위로 처리하는 이름, 초상화, 대기, 흔들림 명령.
    // 명령의 철자/수치/위치를 원문과 대조한다. 미검수 명령은 원문 그대로 둔다.
    internal static bool HasScript(string s)=>s.Contains("! ",StringComparison.Ordinal)
        && (s.StartsWith("! ",StringComparison.Ordinal) || s.Contains("\n! ",StringComparison.Ordinal));
    static readonly Regex Cues=new(@"\^+|\*{2,}",Opt);
    internal static bool PreservesScript(string from,string to){
        bool cue=from.Contains('^')||to.Contains('^')||from.Contains("**",StringComparison.Ordinal)||to.Contains("**",StringComparison.Ordinal);
        if(!cue&&!HasScript(from)&&!HasScript(to))return true;
        var a=from.Split('\n');var b=to.Split('\n');
        if(a.Length!=b.Length)return false;
        for(int i=0;i<a.Length;i++){
            if(cue){
                var x=Cues.Matches(a[i]);var y=Cues.Matches(b[i]);
                if(x.Count!=y.Count)return false;
                for(int j=0;j<x.Count;j++)if(x[j].Value!=y[j].Value)return false;
            }
            if((a[i].StartsWith("! ",StringComparison.Ordinal)||b[i].StartsWith("! ",StringComparison.Ordinal))&&a[i]!=b[i])return false;
            if(a[i].StartsWith("- ",StringComparison.Ordinal)!=b[i].StartsWith("- ",StringComparison.Ordinal))return false;
        }
        return true;
    }
}
