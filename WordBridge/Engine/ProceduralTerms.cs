using System;
using System.Collections.Generic;

namespace WordBridge;

// 난수로 조립되는 문장의 어휘만 다룬다. 최종 어순과 띄어쓰기는 원본 모드가 결정한다.
// 제어값과 문법식은 번역 전에 보존하고, 미등록 단어를 일반 문장으로 추론하지 않는다.
internal static class ProceduralTerms
{
    enum Part { None, Instruction, Literal, Determiner, Adjective, Noun, Verb, Preposition }

    internal static bool IsInstruction(string key) => Classify(key) == Part.Instruction;
    internal static bool IsVocabulary(string key) => Classify(key) is not (Part.None or Part.Instruction);

    internal static string Translate(string key,string source)
    {
        if (string.IsNullOrEmpty(source) || source.Length > 40) return null;
        // 대문자 약어, 식별자, 서식, 구문 조각을 임의로 소문자화하지 않는다.
        if (!char.IsAsciiLetter(source[0])) return null;
        for (int i=1; i<source.Length; i++)
            if (source[i]!='-' && !char.IsAsciiLetterLower(source[i])) return null;
        var table=Classify(key) switch {
            Part.Determiner => Words.Determiners, Part.Adjective => Words.Adjectives,
            Part.Noun => Words.Nouns, Part.Verb => Words.Verbs, Part.Preposition => Words.Prepositions,
            _ => null
        };
        return table!=null && table.TryGetValue(source,out var translated) ? translated : null;
    }

    // Mods.<소유자>[.<분류>...].Vocabulary.<품사><십진 번호>만 허용한다.
    static Part Classify(string key)
    {
        const string marker=".Vocabulary.";
        if (key==null || key.Length>240 || !key.StartsWith("Mods.",StringComparison.Ordinal)) return Part.None;
        int cut=key.IndexOf(marker,StringComparison.Ordinal);
        if (cut<=5) return Part.None;
        var path=key.AsSpan(5,cut-5);
        int depth=0;
        while (true) {
            int end=path.IndexOf('.');
            var part=end<0 ? path : path[..end];
            if (part.Length is 0 or >64 || ++depth>8) return Part.None;
            foreach (char c in part)
                if (c!='_' && !char.IsAsciiLetterOrDigit(c)) return Part.None;
            foreach (string reserved in Reserved)
                if (part.Equals(reserved,StringComparison.OrdinalIgnoreCase)) return Part.None;
            if (end<0) break;
            path=path[(end+1)..];
        }
        var leaf=key.AsSpan(cut+marker.Length);
        if (leaf is "IncludeSpacesBetweenWords" or "PhraseStructureRules") return Part.Instruction;
        if (leaf is "EasterEggSentence") return Part.Literal;
        int n=leaf.Length;
        while (n>0 && char.IsAsciiDigit(leaf[n-1])) n--;
        if (leaf.Length-n is 0 or >5 || (leaf.Length-n>1 && leaf[n]=='0')) return Part.None;
        return leaf[..n] switch {
            "Determiner" => Part.Determiner, "Adjective" => Part.Adjective, "Noun" => Part.Noun,
            "Verb" => Part.Verb, "Preposition" => Part.Preposition, _ => Part.None
        };
    }

    static readonly string[] Reserved={
        "Command","Commands","Keybinds","HotKey","Regex","InternalName","Path","Paths",
        "FileName","FileNames","Texture","ImagePaths","URL","URLs","Link","Links","Config","Configs",
        "Tokens","APIKeys","Passwords","Debug","Error","Errors","Log","Logs"
    };

    // 어휘를 쓰지 않는 모드에서는 이 표를 초기화하지 않는다.
    // 원본 엔진이 관사·형용사·명사를 이어 붙이므로 명사에는 조사를 고정하지 않는다.
    static class Words
    {
        internal static readonly Dictionary<string,string> Determiners=new(StringComparer.OrdinalIgnoreCase) {
            {"a","어느"}, {"an","어느"}, {"another","또 다른"}, {"both","두"}, {"each","각각의"}, {"every","모든"},
            {"many","수많은"}, {"some","몇몇"}, {"that","저"}, {"the","그"}, {"these","이"}, {"this","이"},
            {"those","저"},
        };
        internal static readonly Dictionary<string,string> Verbs=new(StringComparer.OrdinalIgnoreCase) {
            {"abolishes","폐지한다"}, {"accedes","동의한다"}, {"accepts","받아들인다"}, {"acknowledges","인정한다"},
            {"acquiesces","묵묵히 동의한다"}, {"annuls","무효로 한다"}, {"anticipates","예견한다"},
            {"appears","나타난다"}, {"ascends","오른다"}, {"aspires","열망한다"}, {"attacks","공격한다"},
            {"awakens","눈을 뜬다"}, {"awakes","깨어난다"}, {"bathes","몸을 담근다"}, {"beckons","손짓한다"},
            {"betrays","배신한다"}, {"births","낳는다"}, {"blazes","타오른다"}, {"blossoms","꽃핀다"},
            {"blows","분다"}, {"breathes","숨을 쉰다"}, {"broods","골똘히 생각한다"}, {"builds","세운다"},
            {"burns","불탄다"}, {"casts","시전한다"}, {"celebrates","기린다"}, {"cherishes","소중히 여긴다"},
            {"coalesces","하나로 합쳐진다"}, {"collapses","무너진다"}, {"composes","지어낸다"},
            {"confesses","고백한다"}, {"contemplates","깊이 생각한다"}, {"controls","지배한다"},
            {"crawls","기어간다"}, {"creates","창조한다"}, {"cures","치료한다"}, {"decays","썩어 간다"},
            {"deceives","속인다"}, {"decides","결정한다"}, {"decomposes","분해된다"}, {"defends","지킨다"},
            {"demeans","깎아내린다"}, {"demolishes","허문다"}, {"devours","집어삼킨다"}, {"dies","죽는다"},
            {"differentiates","구별한다"}, {"discovers","발견한다"}, {"dissevers","갈라놓는다"},
            {"dissolves","녹아든다"}, {"distills","정수를 뽑아낸다"}, {"divines","점친다"}, {"docks","정박한다"},
            {"dotes","애지중지한다"}, {"dreams","꿈꾼다"}, {"drifts","표류한다"}, {"drinks","마신다"},
            {"dwells","깃든다"}, {"eats","먹는다"}, {"eclipses","가린다"}, {"elucidates","밝혀낸다"},
            {"embarks","길을 떠난다"}, {"emerges","모습을 드러낸다"}, {"energizes","활력을 불어넣는다"},
            {"enlightens","깨우친다"}, {"erases","지운다"}, {"evades","피한다"}, {"excels","두각을 나타낸다"},
            {"excises","도려낸다"}, {"exempts","면제한다"}, {"expands","넓어진다"}, {"experiences","경험한다"},
            {"faces","마주한다"}, {"falls","떨어진다"}, {"fears","두려워한다"}, {"fights","싸운다"},
            {"finds","찾아낸다"}, {"flagellates","채찍질한다"}, {"flies","날아간다"}, {"flows","흐른다"},
            {"flutters","나부낀다"}, {"foresees","내다본다"}, {"freezes","얼어붙는다"}, {"fuses","융합한다"},
            {"gasps","숨을 헐떡인다"}, {"gazes","바라본다"}, {"generates","만들어 낸다"}, {"glimpses","언뜻 본다"},
            {"graces","빛낸다"}, {"grasps","움켜쥔다"}, {"grins","싱긋 웃는다"}, {"grows","자란다"},
            {"haunts","떠돈다"}, {"heals","치유한다"}, {"ignores","무시한다"}, {"illuminates","밝게 비춘다"},
            {"immortalizes","영원히 남긴다"}, {"kowtows","머리를 조아린다"}, {"laughs","웃는다"},
            {"lives","살아간다"}, {"marches","행진한다"}, {"materializes","모습을 드러낸다"}, {"melts","녹는다"},
            {"mourns","애도한다"}, {"navigates","길을 찾는다"}, {"nods","고개를 끄덕인다"},
            {"obliterates","흔적도 없이 없앤다"}, {"opens","연다"}, {"orbits","궤도를 돈다"},
            {"palpitates","두근거린다"}, {"performs","수행한다"}, {"perorates","열변을 토한다"},
            {"petrifies","돌로 만든다"}, {"ponders","숙고한다"}, {"prays","기도한다"}, {"projects","투영한다"},
            {"promises","약속한다"}, {"protects","보호한다"}, {"pulses","맥동한다"}, {"purifies","정화한다"},
            {"qualifies","자격을 갖춘다"}, {"quivers","떨린다"}, {"radiates","내뿜는다"}, {"realizes","깨닫는다"},
            {"reanimates","되살린다"}, {"reels","비틀거린다"}, {"refracts","굴절시킨다"}, {"rejects","거부한다"},
            {"remembers","기억한다"}, {"repents","뉘우친다"}, {"resonates","공명한다"}, {"returns","돌아온다"},
            {"reveals","드러낸다"}, {"roars","포효한다"}, {"rules","다스린다"}, {"runs","달린다"},
            {"savors","음미한다"}, {"sectarianizes","분파로 나눈다"}, {"seeks","찾는다"}, {"senses","감지한다"},
            {"shatters","산산이 부순다"}, {"shines","빛난다"}, {"silences","침묵시킨다"}, {"sings","노래한다"},
            {"slays","쓰러뜨린다"}, {"sleeps","잠든다"}, {"soars","솟구친다"}, {"speaks","말한다"},
            {"states","말한다"}, {"steals","훔친다"}, {"strikes","내리친다"}, {"subjugates","굴복시킨다"},
            {"succumbs","굴복한다"}, {"summons","소환한다"}, {"surpasses","뛰어넘는다"},
            {"telegraphs","신호를 보낸다"}, {"terminates","끝낸다"}, {"tests","시험한다"}, {"times","시간을 잰다"},
            {"traces","자취를 좇는다"}, {"transcends","초월한다"}, {"treads","발을 내딛는다"},
            {"triumphs","승리한다"}, {"understands","이해한다"}, {"unfolds","펼쳐진다"}, {"unforms","형태를 잃는다"},
            {"unfurls","펼친다"}, {"unifies","하나로 모은다"}, {"unlocks","잠금을 푼다"}, {"unveils","드러낸다"},
            {"vanishes","사라진다"}, {"walks","걷는다"}, {"wanders","떠돈다"}, {"warns","경고한다"},
            {"watches","지켜본다"}, {"weaves","엮는다"}, {"weeps","흐느낀다"}, {"whispers","속삭인다"},
            {"wields","휘두른다"}, {"wishes","소망한다"}, {"writes","기록한다"}, {"writhes","몸부림친다"},
        };
        internal static readonly Dictionary<string,string> Adjectives=new(StringComparer.OrdinalIgnoreCase) {
            {"abandoned","버려진"}, {"abstract","추상적인"}, {"achromatic","무채색의"}, {"acoustic","음향의"},
            {"aeronautical","항공학의"}, {"aged","오래된"}, {"algebraic","대수학의"}, {"alkaline","알칼리성의"},
            {"ancient","고대의"}, {"annexable","병합할 수 있는"}, {"antediluvian","태고의"},
            {"apotheotic","신격화된"}, {"appellate","항소에 관한"}, {"apropos","시의적절한"}, {"barmy","얼빠진"},
            {"beastly","짐승 같은"}, {"beautiful","아름다운"}, {"bejeweled","보석으로 장식한"},
            {"benevolent","자비로운"}, {"betrayed","배신당한"}, {"bicameral","두 부분으로 나뉜"},
            {"bitheistic","두 신을 섬기는"}, {"bizarre","기묘한"}, {"black","검은"}, {"blessed","축복받은"},
            {"blind","눈먼"}, {"blissful","더없이 행복한"}, {"blittable","변환 없이 복사할 수 있는"},
            {"blocky","각진"}, {"blue","푸른"}, {"brave","용감한"}, {"bright","밝은"}, {"broken","부서진"},
            {"brutal","잔혹한"}, {"bucolic","목가적인"}, {"burning","불타는"}, {"callous","냉혹한"},
            {"caramelized","캐러멜화된"}, {"ceaseless","끊임없는"}, {"chivalric","기사도 정신을 지닌"},
            {"clandestine","은밀한"}, {"clever","영리한"}, {"cloudy","흐릿한"}, {"complete","완전한"},
            {"complex","복잡한"}, {"contemptable","경멸스러운"}, {"contemptible","경멸스러운"}, {"content","만족한"},
            {"contraband","밀수된"}, {"cosmic","우주의"}, {"coterminous","경계를 공유하는"}, {"creative","창의적인"},
            {"crimson","진홍빛"}, {"cromulent","그럴듯한"}, {"cruel","잔혹한"}, {"curious","호기심 많은"},
            {"cursed","저주받은"}, {"customary","관습적인"}, {"dark","어두운"}, {"dazzling","눈부신"},
            {"debonair","멋스럽고 세련된"}, {"defensive","방어적인"}, {"demoded","시대에 뒤떨어진"},
            {"determined","결연한"}, {"devoted","헌신적인"}, {"diegetic","작품 세계 안의"},
            {"digital","디지털 방식의"}, {"dilapidated","낡고 허물어진"}, {"disappointing","실망스러운"},
            {"dismal","음울한"}, {"dispiteous","무자비한"}, {"dissappointing","실망스러운"}, {"distilled","정제된"},
            {"disturbed","불안한"}, {"dreamy","꿈결 같은"}, {"eccentric","별난"}, {"ecstatic","황홀한"},
            {"edenic","낙원 같은"}, {"efficient","효율적인"}, {"effulgent","눈부신"}, {"eldritch","기괴하고 섬뜩한"},
            {"elementary","기초적인"}, {"eloquent","언변이 뛰어난"}, {"elusive","붙잡기 힘든"}, {"elven","엘프의"},
            {"eminent","저명한"}, {"emphatic","단호한"}, {"empty","텅 빈"}, {"enigmatic","수수께끼 같은"},
            {"enticing","마음을 사로잡는"}, {"entombed","무덤에 묻힌"}, {"ephemeral","덧없는"},
            {"episodical","간헐적인"}, {"erudite","학식이 깊은"}, {"eschatological","종말론적인"},
            {"esteemed","존경받는"}, {"eternal","영원한"}, {"ethereal","이 세상 것 같지 않은"},
            {"eulerian","오일러의"}, {"excellent","탁월한"}, {"exorbitant","터무니없는"}, {"exothermic","열을 내는"},
            {"faded","빛바랜"}, {"fallen","쓰러진"}, {"farsighted","앞을 내다보는"}, {"fated","운명으로 정해진"},
            {"fateful","운명적인"}, {"fearless","두려움 없는"}, {"fervorless","열정이 식은"}, {"fierce","사나운"},
            {"flagrant","노골적인"}, {"flawed","흠이 있는"}, {"flickering","깜빡이는"}, {"forceful","강력한"},
            {"foreign","이방의"}, {"forgotten","잊힌"}, {"forsaken","버림받은"}, {"frigid","얼음처럼 차가운"},
            {"frontal","정면의"}, {"frozen","얼어붙은"}, {"gaudy","요란하게 화려한"}, {"gilded","금박을 입힌"},
            {"glorious","영광스러운"}, {"golden","황금빛"}, {"grandiose","웅장한"}, {"green","초록빛"},
            {"grotesque","기괴한"}, {"halcyon","평온한"}, {"hallowed","성스러운"}, {"happy","행복한"},
            {"harmonic","조화로운"}, {"harmonious","조화로운"}, {"haunted","귀신이 깃든"},
            {"hellenistic","헬레니즘 시대의"}, {"hexadecimal","십육진법의"}, {"hexagonal","육각형의"},
            {"hidden","숨겨진"}, {"hijacked","탈취당한"}, {"holy","성스러운"}, {"honest","정직한"},
            {"hopeful","희망에 찬"}, {"hunted","쫓기는"}, {"iconoclastic","우상을 깨뜨리는"}, {"idyllic","목가적인"},
            {"impassioned","열정에 찬"}, {"impious","불경한"}, {"impressive","인상 깊은"}, {"inaccurate","부정확한"},
            {"inalienable","빼앗을 수 없는"}, {"indignant","분개한"}, {"ineffable","말로 다 할 수 없는"},
            {"inevitable","피할 수 없는"}, {"infallible","결코 틀리지 않는"}, {"infamous","악명 높은"},
            {"infinite","무한한"}, {"injured","다친"}, {"innocent","순수한"}, {"insipid","무미건조한"},
            {"insouciant","태평한"}, {"inspired","영감을 받은"}, {"insular","폐쇄적인"},
            {"insuperable","넘을 수 없는"}, {"intoxicating","황홀하게 하는"}, {"intriguing","흥미로운"},
            {"introspective","내면을 돌아보는"}, {"knighted","기사 작위를 받은"}, {"knowledgeable","박식한"},
            {"labyrinthine","미로처럼 복잡한"}, {"languid","나른한"}, {"legendary","전설의"},
            {"linguistic","언어의"}, {"lithe","유연한"}, {"livid","격노한"}, {"lonely","외로운"},
            {"lordless","주인 없는"}, {"lost","길 잃은"}, {"lurid","자극적인"}, {"maladaptive","적응에 해로운"},
            {"malignant","악의에 찬"}, {"maltese","몰타의"}, {"mighty","강대한"}, {"mirrored","거울에 비친"},
            {"misdirected","방향을 잘못 잡은"}, {"monochromatic","단색의"}, {"monosynaptic","단일 시냅스의"},
            {"muddled","뒤죽박죽인"}, {"murderous","살기 어린"}, {"mystifying","불가사의한"}, {"natural","자연의"},
            {"nimble","날렵한"}, {"obdurate","완고한"}, {"obscured","가려진"}, {"obstreperous","소란스러운"},
            {"odd","기이한"}, {"omnilingual","모든 언어를 아는"}, {"omnipotent","전능한"},
            {"omniscient","모든 것을 아는"}, {"opulent","호화로운"}, {"oriental","동방의"}, {"pagan","이교도의"},
            {"pallid","창백한"}, {"paralyzing","마비시키는"}, {"pavlovian","파블로프식의"}, {"peaceful","평화로운"},
            {"penitent","죄를 뉘우치는"}, {"perennial","끊임없이 이어지는"}, {"pernicious","해로운"},
            {"persuasive","설득력 있는"}, {"picayune","하찮은"}, {"poetic","시적인"}, {"posh","귀티 나는"},
            {"pre-programmed","미리 프로그래밍된"}, {"premature","때 이른"}, {"procreant","생명을 낳는"},
            {"puelline","소녀 같은"}, {"pyrrhic","큰 희생을 치른"}, {"quiescent","잠잠한"},
            {"rapacious","탐욕스러운"}, {"reclusive","은둔하는"}, {"red","붉은"}, {"refulgent","찬란한"},
            {"remiss","태만한"}, {"resolute","단호한"}, {"resplendent","눈부시게 빛나는"}, {"resurrected","부활한"},
            {"reverent","경건한"}, {"sacred","신성한"}, {"scarlet","선홍빛"}, {"scientific","과학적인"},
            {"scintillating","반짝이는"}, {"scurrilous","상스러운"}, {"sempiternal","영원불멸의"},
            {"shadowy","어스름한"}, {"shattered","산산이 부서진"}, {"shrewd","빈틈없는"}, {"silent","고요한"},
            {"silken","비단결 같은"}, {"sinuous","구불구불한"}, {"slanderous","남을 헐뜯는"}, {"sleeping","잠든"},
            {"sleepy","졸음에 겨운"}, {"solemn","장엄한"}, {"sordid","추잡한"}, {"stained","얼룩진"},
            {"stalwart","굳건한"}, {"stellular","작은 별 같은"}, {"stygian","칠흑 같은"}, {"sublime","숭고한"},
            {"supercharged","과충전된"}, {"supercilious","거만한"}, {"supple","유연한"}, {"supreme","지극히 높은"},
            {"swift","날쌘"}, {"syllogistic","삼단 논법의"}, {"symbolic","상징적인"}, {"temporary","일시적인"},
            {"tinted","물든"}, {"torrid","작열하는"}, {"tranquil","고요한"}, {"transcribed","옮겨 적은"},
            {"transient","덧없는"}, {"translucent","반투명한"}, {"treasured","소중한"}, {"trite","진부한"},
            {"twisted","뒤틀린"}, {"uncaring","무심한"}, {"uncoronated","아직 왕관을 쓰지 않은"},
            {"uncouth","무례한"}, {"undulating","물결치는"}, {"unexpected","뜻밖의"},
            {"unforgettable","잊을 수 없는"}, {"unholy","불경한"}, {"unified","하나로 합쳐진"},
            {"unnamed","이름 없는"}, {"unobstructed","가로막히지 않은"}, {"unrecursive","재귀적이지 않은"},
            {"unspun","아직 자아내지 않은"}, {"unstoppable","막을 수 없는"}, {"unsullied","티 없이 깨끗한"},
            {"untested","검증되지 않은"}, {"unwieldy","다루기 힘든"}, {"unyielding","굽히지 않는"},
            {"vainglorious","허영에 찬"}, {"venomous","독을 품은"}, {"vigorous","활기찬"}, {"vile","사악한"},
            {"vilified","비방받는"}, {"violet","보랏빛"}, {"visionary","선견지명이 있는"}, {"vivid","생생한"},
            {"wanton","방종한"}, {"warm","따뜻한"}, {"whimsical","변덕스러운"}, {"white","하얀"},
            {"willing","기꺼이 나서는"}, {"wise","지혜로운"}, {"wistful","그리움에 잠긴"}, {"withered","시든"},
            {"witty","재치 있는"}, {"worried","근심에 잠긴"}, {"woven","짜인"}, {"wrathful","분노에 찬"},
            {"wretched","비참한"}, {"zealous","열정적인"},
        };
        internal static readonly Dictionary<string,string> Nouns=new(StringComparer.OrdinalIgnoreCase) {
            {"aether","에테르"}, {"affection","애정"}, {"agent","대리인"}, {"alchemist","연금술사"},
            {"alderman","시의원"}, {"alphabet","알파벳"}, {"amaryllis","아마릴리스"}, {"ambrosia","암브로시아"},
            {"angel","천사"}, {"ankh","앙크"}, {"annal","연대기"}, {"antiderivative","원시함수"}, {"antigen","항원"},
            {"apple","사과"}, {"arc","호"}, {"aristocrat","귀족"}, {"ark","방주"}, {"arpeggio","아르페지오"},
            {"arrow","화살"}, {"ash","재"}, {"assailant","습격자"}, {"astigmatism","난시"}, {"asymptote","점근선"},
            {"attuner","조율사"}, {"automata","자동 기계"}, {"avarice","탐욕"}, {"axe","도끼"}, {"azalea","진달래"},
            {"beacon","봉화"}, {"beast","짐승"}, {"being","존재"}, {"bell","종"}, {"blade","칼날"}, {"blood","피"},
            {"boffin","과학자"}, {"bone","뼈"}, {"bones","뼈"}, {"bow","활"}, {"braille","점자"}, {"brain","두뇌"},
            {"brimstone","유황"}, {"buttercup","미나리아재비"}, {"byte","바이트"}, {"cadaver","시신"},
            {"calamity","재앙"}, {"camellia","동백꽃"}, {"campfire","모닥불"}, {"cannon","대포"},
            {"caregiver","돌보는 이"}, {"carnation","카네이션"}, {"castle","성"}, {"cell","세포"}, {"censer","향로"},
            {"cerise","체리빛"}, {"christogram","그리스도 상징 문자"}, {"chrysanthemum","국화"},
            {"cinquain","오행시"}, {"circle","원"}, {"city","도시"}, {"cleric","성직자"}, {"cloak","망토"},
            {"cloth","옷감"}, {"cloud","구름"}, {"cognate","동계어"}, {"commander","지휘관"}, {"concert","연주회"},
            {"conquerer","정복자"}, {"conqueror","정복자"}, {"content","내용"}, {"coprolite","분변 화석"},
            {"coral","산호"}, {"corner","모퉁이"}, {"cosine","코사인"}, {"covenant","언약"}, {"crocus","크로커스"},
            {"crown","왕관"}, {"cyanide","시안화물"}, {"cynosure","시선을 끄는 존재"}, {"dagger","단검"},
            {"dahlia","달리아"}, {"daisy","데이지"}, {"dawn","새벽"}, {"day","낮"}, {"death","죽음"}, {"deity","신"},
            {"demesne","직할 영지"}, {"demon","악마"}, {"despair","절망"}, {"despot","폭군"}, {"destiny","운명"},
            {"digit","숫자"}, {"dragon","용"}, {"dream","꿈"}, {"dreams","꿈"}, {"duma","두마"}, {"dusk","황혼"},
            {"dust","먼지"}, {"dynasty","왕조"}, {"edict","칙령"}, {"edifice","건축물"},
            {"egotheist","자신을 신으로 여기는 자"}, {"egyptian","이집트인"}, {"empire","제국"}, {"empress","여제"},
            {"enjambment","행 걸침"}, {"entropy","엔트로피"}, {"epiphany","깨달음"}, {"epoch","시대"},
            {"equinox","분점"}, {"espionage","첩보 활동"}, {"executioner","사형 집행인"}, {"experiment","실험"},
            {"explorer","탐험가"}, {"extraterrestrial","외계인"}, {"extremist","극단주의자"}, {"eye","눈"},
            {"fabulist","우화 작가"}, {"farm","농장"}, {"fear","공포"}, {"ferrofluid","자성 유체"}, {"fire","불"},
            {"flagstone","판석"}, {"flotsam","표류물"}, {"flute","피리"}, {"fly","파리"}, {"forest","숲"},
            {"fortitude","불굴의 의지"}, {"fossil","화석"}, {"freesia","프리지어"}, {"frigate","호위함"},
            {"fruit","열매"}, {"galaxy","은하"}, {"gale","강풍"}, {"gate","관문"}, {"gatekeeper","문지기"},
            {"gene","유전자"}, {"gift","선물"}, {"glade","숲속 빈터"}, {"glass","유리"}, {"gloss","광택"},
            {"glue","접착제"}, {"god","신"}, {"gonad","생식샘"}, {"granite","화강암"}, {"hammer","망치"},
            {"hand","손"}, {"hate","증오"}, {"hedge","생울타리"}, {"hegemony","패권"}, {"heir","후계자"},
            {"helmsman","조타수"}, {"highway","대로"}, {"home","고향"}, {"hope","희망"}, {"hunter","사냥꾼"},
            {"hymn","찬가"}, {"inselberg","고립 구릉"}, {"insignia","휘장"}, {"integer","정수"},
            {"interpolant","보간 함수"}, {"invention","발명품"}, {"ion","이온"}, {"iris","붓꽃"}, {"jade","옥"},
            {"jaunt","짧은 여행"}, {"jubilee","희년"}, {"judge","심판관"}, {"junta","군사 정권"}, {"karat","캐럿"},
            {"key","열쇠"}, {"king","왕"}, {"knight","기사"}, {"knot","매듭"}, {"lacquer","옻칠"}, {"lamp","등불"},
            {"language","언어"}, {"lantana","란타나"}, {"laser","레이저"}, {"lava","용암"}, {"leaf","잎"},
            {"legend","전설"}, {"life","생명"}, {"light","빛"}, {"lightyear","광년"}, {"lilac","라일락"},
            {"lily","백합"}, {"lime","라임"}, {"limerick","오행 희시"}, {"limmerick","오행 희시"},
            {"logarithm","로그"}, {"lotus","연꽃"}, {"love","사랑"}, {"macaw","금강앵무"}, {"mage","마법사"},
            {"magnesium","마그네슘"}, {"maker","창조자"}, {"man","인간"}, {"mantel","벽난로 선반"},
            {"matter","물질"}, {"maxim","격언"}, {"medley","모음곡"}, {"megafauna","거대 동물군"},
            {"merchant","상인"}, {"mercury","수은"}, {"mist","안개"}, {"mistletoe","겨우살이"}, {"moire","물결무늬"},
            {"monarch","군주"}, {"moon","달"}, {"moratorium","유예 기간"}, {"mother","어머니"}, {"mountain","산"},
            {"muse","뮤즈"}, {"nature","자연"}, {"nebula","성운"}, {"necromancer","강령술사"},
            {"nepenthe","망각의 약"}, {"night","밤"}, {"nightmare","악몽"}, {"nougat","누가"}, {"observer","관찰자"},
            {"obsidian","흑요석"}, {"ocean","바다"}, {"offspring","자손"}, {"oni","오니"}, {"oracle","신탁"},
            {"orator","웅변가"}, {"orchid","난초"}, {"paean","찬가"}, {"painting","그림"}, {"parable","우화"},
            {"paradise","낙원"}, {"patron","후원자"}, {"pen","펜"}, {"peony","모란"}, {"petunia","페튜니아"},
            {"philosopher","철학자"}, {"plane","평면"}, {"plasma","플라스마"}, {"platinum","백금"},
            {"pomegranate","석류"}, {"pond","연못"}, {"portrait","초상화"}, {"priest","사제"}, {"primrose","앵초"},
            {"prince","왕자"}, {"princess","공주"}, {"progeny","후손"}, {"quadrant","사분면"}, {"quandary","곤경"},
            {"quarry","채석장"}, {"queen","여왕"}, {"quip","재치 있는 말"}, {"racer","경주자"}, {"rain","비"},
            {"rainforest","열대 우림"}, {"ranger","순찰자"}, {"raven","까마귀"}, {"reagent","시약"},
            {"realist","현실주의자"}, {"reaper","사신"}, {"remit","소관"}, {"ring","반지"}, {"ritual","의식"},
            {"river","강"}, {"robot","로봇"}, {"rock","바위"}, {"rose","장미"}, {"rotation","회전"},
            {"roulette","룰렛"}, {"saffron","사프란"}, {"sand","모래"}, {"sapphire","사파이어"},
            {"satellite","위성"}, {"scales","비늘"}, {"scientist","과학자"}, {"scrap","조각"}, {"sea","바다"},
            {"season","계절"}, {"semaphore","수기 신호"}, {"serf","농노"}, {"shadow","그림자"}, {"shell","껍데기"},
            {"shield","방패"}, {"shore","기슭"}, {"singularity","특이점"}, {"sinner","죄인"}, {"sky","하늘"},
            {"slime","슬라임"}, {"snake","뱀"}, {"snow","눈"}, {"soldier","병사"}, {"song","노래"},
            {"sorcerer","마도사"}, {"soul","영혼"}, {"spear","창"}, {"specialist","전문가"}, {"spell","주문"},
            {"spirit","영혼"}, {"stamen","꽃의 수술"}, {"star","별"}, {"stardust","별가루"}, {"stone","돌"},
            {"stork","황새"}, {"sun","태양"}, {"sunshine","햇살"}, {"sword","검"}, {"synth","신시사이저"},
            {"table","탁자"}, {"tapestry","벽걸이 융단"}, {"temple","사원"}, {"terrain","지형"}, {"text","글"},
            {"theremin","테레민"}, {"thief","도둑"}, {"thread","실"}, {"tiger","호랑이"}, {"time","시간"},
            {"titan","거신"}, {"tomb","무덤"}, {"tonic","강장제"}, {"torch","횃불"}, {"tower","탑"},
            {"train","기차"}, {"tree","나무"}, {"trial","시련"}, {"tritone","삼전음"}, {"tulip","튤립"},
            {"vagrant","방랑자"}, {"valley","계곡"}, {"vane","풍향계"}, {"vassal","봉신"}, {"village","마을"},
            {"vine","덩굴"}, {"visage","얼굴"}, {"void","공허"}, {"wand","마법 지팡이"}, {"warrior","전사"},
            {"wax","밀랍"}, {"wellspring","원천"}, {"wind","바람"}, {"wish","소원"}, {"witch","마녀"},
            {"wizard","마법사"}, {"wolf","늑대"}, {"word","말"}, {"world","세계"}, {"yttrium","이트륨"},
            {"zinnia","백일홍"},
        };
        // 뒤 명사에 붙는 한국어 조사만으로 옮길 수 있는 전치사는 원문을 유지한다.
        internal static readonly Dictionary<string,string> Prepositions=new(StringComparer.OrdinalIgnoreCase) {
            {"about","관하여"}, {"above","위에"}, {"across","가로질러"}, {"after","뒤에"}, {"against","맞서"},
            {"along","따라"}, {"among","사이에"}, {"around","주위에"}, {"before","앞에"}, {"behind","뒤에"},
            {"below","아래에"}, {"beneath","밑에"}, {"beside","곁에"}, {"between","사이에"}, {"betwixt","사이에"},
            {"beyond","너머에"}, {"during","동안"}, {"except","제외하고"}, {"inside","안에"}, {"into","안으로"},
            {"like","마치"}, {"near","가까이"}, {"opposite","맞은편에"}, {"outside","바깥에"}, {"over","위로"},
            {"past","지나서"}, {"through","가로질러"}, {"toward","향해"}, {"towards","향해"}, {"under","아래에"},
            {"up","위로"}, {"upon","위에"}, {"with","함께"}, {"within","안에"}, {"without","없이"},
        };
    }
}
