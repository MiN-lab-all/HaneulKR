using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace WordBridge;

// One call corresponds to a display string, never to a key, path or command.
// The caller owns the worker thread, cancellation, model lifetime and cache.
internal sealed class TranslateText : ITextTranslator
{
    private readonly string lang;
    private readonly Func<ModelInput,string> neural;
    private readonly TooltipContext labels;
    private string owner,previous;
    internal ItemReferences References {get;init;}
    public bool HasBindings(Entry item)=>References?.Plan(item.Key)?.Binds==true;
    ItemPhrases phrasing;
    public string Translate(Entry entry,int role,string mod)
    {
        phrasing=References?.Plan(entry.Key);
        try{return Translate(entry.Text,role,mod);}
        finally{phrasing=null;}
    }
    internal int Role { get; private set; }
    public string Translate(string text,int role,string mod)
    {
        Role=role; owner=mod; previous=null;
        return Run(text);
    }
    private static readonly RegexOptions Opt = Patterns.Compile | RegexOptions.CultureInvariant;
    private static readonly Regex Lines = new(@"\r\n|[\r\n]|\\n", Opt);
    // Preserve complete icon tags; color wrappers have translatable contents.
    private static readonly Regex Markup = new(
        TextTokens.Special+@"|\[(?:i(?:/[^:\]\r\n]+)?|image|item|centeritem|g|a|glyph|achieve|p|npc):[^\]\r\n]+\]|\[[A-Za-z]+(?:/[^:\]\r\n]+)?:|[\[\]]|^[%$&^]+|[\t]+| {2,}",Opt);
    private static readonly Regex Slot = new(@"\{[^{}\r\n]*\}",Opt);
    private static readonly Regex Value = new(@"(?<!\w)[+-]?\d+(?:[.]\d+)?%?|\d+(?:[.]\d+)?%?|%",Opt);
    private static readonly Regex OtherScript = new(@"[\u00c0-\u02af\u0370-\u052f\u0590-\u1fff\u3040-\u30ff\u3400-\u9fff\uac00-\ud7af]",Opt);
    private static readonly Regex LooksLikeName = new(@"^[A-Z][a-zA-Z'’\-]*(?: [A-Z][a-zA-Z'’\-]*){0,3}$",Opt);
    // In isolation 이 can introduce a noun, 가 and 와 can be commands, and 보다 can be a verb.
    // Preserve their word boundaries. BoundReference handles explicit item markers separately.
    private static readonly Regex KoJoin = new(@"(?<=[가-힣]) +(?:에게서|에서는|에게는|으로는|으로|에서|에게|이다|입니다|이었다|이라면|이고|이며|이라|이야|이죠|조차|까지|처럼|부터|은|는|을|를|의|에|과|로|도|만)(?=$|[\s\p{P}])",Opt);
    private static readonly Regex Noisy = new(@"<[^>]*>|[\[\]{}\r\n\\\u0000-\u001f\uFFFD▁]|(?:https?://|www\.)",Opt);
    private static readonly Regex Metric = new(@"^(.+?)\s*:\s+(.+)$",Opt);
    private static readonly Regex Spaces = new(@"\s+",Opt);
    private static readonly Regex English = new(@"[a-zA-Z]{2}",Opt);
    private static readonly Regex Protected = new(@"\{[^{}\r\n]*\}|\b(?:Ctrl|Shift|Alt|Esc|Spacebar|tModLoader|Terraria|Calamity|Fargo's|Magic Storage|Steam|Discord|NPCs?|DPS|HP|MP|UI|FPS|[A-Za-z]*[a-z][A-Z][A-Za-z]*|[A-Z]{2,})\b",Opt);
    private static readonly Regex UnsafeInput = new(@"https?://|[\\/]|@\w+\.|\b[A-Za-z0-9_]{50,}\b",Opt);
    private const string Numeric=@"([+-]?\d+(?:\.\d+)?|\{\d+(?::[A-Za-z0-9.]+)?\})";
    private static readonly Regex Cooldown = new(@"^This (?:effect )?has a "+Numeric+@" (second|minute) cooldown$",Opt | RegexOptions.IgnoreCase);
    private static readonly Regex DoubleStat = new(@"^"+Numeric+@"% (increased|reduced) ((?:melee |magic |ranged |summon |rogue |ritual )?damage) and (?:critical strike|crit) chance$",Opt | RegexOptions.IgnoreCase);
    private static readonly Regex Defense = new(@"^(Ignores|Grants) "+Numeric+@" (?:points of )?defense$",Opt | RegexOptions.IgnoreCase);
    private static readonly Regex Break = new(@"(?<=[.?!;])\s+",Opt);

    internal TranslateText(string lang,Func<ModelInput,string> neural,TooltipContext context)
    {
        this.lang=lang;
        this.neural=neural;
        labels=context;
    }

    internal string Run(string text)
    {
        if(lang is not ("ko" or "ja" or "es" or "zh" or "fr" or "de" or "ru" or "pt" or "it" or "pl"))return null;
        if(string.IsNullOrWhiteSpace(text) || text.Length>4096 || text.TrimStart().StartsWith('/'))return null;
        if(NpcText.HasScript(text)){
            int remaining=24;
            string translated=Split(text,Lines,ScriptLine,ref remaining);
            return translated==text ? null:translated;
        }
        if(lang=="ko" && ControlLiterals.SeedRow(text) is string seed)return seed;
        string exact=phrasing?.Template(text)??Speech(text)??(lang=="ko" && RuleLine.Candidate(text)?RuleLine.Line(Role,text):null)??Known(text);
        if(exact!=null)return exact==text?null:exact;
        int budget=24;
        var context=lang=="ko" && !text.Contains("\\n") && !Patterns.IsMatch(text,@"\r(?!\n)") ? TooltipContext.Link(text):null;
        string result=lang=="ko"?Siblings(text,Lines,Line,ref budget,context):Split(text,Lines,Line,ref budget);
        return result==text ? null : result;
    }

    // Split/Line/Phrase can immediately revisit the same value. Memoize one pure rule lookup per worker.
    string lastInput,lastAnswer;
    private string Known(string value){
        if(value==lastInput)return lastAnswer;
        var answer=Lookup(value);
        lastInput=value;lastAnswer=answer;
        return answer;
    }
    private string Lookup(string value) {
        if(lang!="ko")return Lexicon.Translate(value,lang);
        if(value.Contains('\n') || value.Contains('\r'))return Lexicon.Translate(value,lang);
        return CommunityTerms.Whole(value) ?? MechanicRules.Translate(value) ?? WeaponText.Line(value) ?? SituationKorean.Phrase(value) ?? CommonLines.Find(value) ?? Phrasebook.Short(value) ?? Lexicon.Translate(value,lang) ?? StatTemplates.Translate(value) ?? CombatLanguage.Translate(value) ?? ContextKorean.Phrase(value);
    }

    private delegate string Part(string s,ref int budget);
    private string Siblings(string text,Regex delimiter,Part part,ref int budget,string[] reviewed=null)
    {
        var first=delimiter.Match(text);
        if(!first.Success)return part(text,ref budget);
        string saved=previous;
        var line=new StringBuilder(text.Length);
        int offset=0,index=0;
        try {
            for(var sep=first;;sep=sep.NextMatch()){
                int end=sep.Success?sep.Index:text.Length;
                var current=text[offset..end];
                if(current.Length>0)line.Append(reviewed?[index]??part(current,ref budget));
                if(!sep.Success)break;
                previous=string.IsNullOrWhiteSpace(current)?null:current;
                index++;
                line.Append(sep.Value);
                offset=sep.Index+sep.Length;
            }
            return line.ToString();
        }finally{previous=saved;}
    }
    private static string Split(string s,Regex delimiter,Part part,ref int budget)
    {
        int start=0;
        StringBuilder output=null;
        foreach(Match m in delimiter.Matches(s)) {
            output??=new StringBuilder(s.Length);
            if(m.Index>start)output.Append(part(s[start..m.Index],ref budget));
            output.Append(m.Value);
            start=m.Index+m.Length;
        }
        if(output==null)return part(s,ref budget);
        if(start<s.Length)output.Append(part(s[start..],ref budget));
        return output.ToString();
    }

    static readonly Regex Icons=new(@"^(?:(?:\[(?:i|i/[^:\]]+|item|npc):[^\]]+\]) *)+",Opt);
    private string ScriptLine(string s,ref int budget){
        if(s.StartsWith("! ",StringComparison.Ordinal))return s;
        if(s.StartsWith("- ",StringComparison.Ordinal))return "- "+Line(s[2..],ref budget);
        return Line(s,ref budget);
    }

    private string Speech(string s)=>lang=="ko" && Role is KoreanRole.Dialogue or KoreanRole.Casual or KoreanRole.Commanding
        ?Conversation.Translate(s,Role,labels,owner):null;

    private string Line(string s,ref int budget)
    {
        if(lang=="ko" && ControlLiterals.SeedRow(s) is string seed)return seed;
        if(lang=="ko" && Role==KoreanRole.Menu && ControlLiterals.Instruction(s) is string format)return format;
        if(lang=="ko" && Role==KoreanRole.Menu && s.Contains('|')){
            string prior=previous;
            try{
                previous=null;
                string options=ControlLiterals.Options(s,Line,ref budget);
                if(options!=null)return options;
            }finally{previous=prior;}
        }
        if(phrasing?.Template(s) is string linked)return linked;
        if(lang=="ko" && RuleLine.Line(Role,s) is string mechanism)return mechanism;
        if(lang=="ko" && Role==KoreanRole.Effect && s.Contains("[i",StringComparison.Ordinal) &&
            EquipmentLines.Line(s) is string equipment)return equipment;
        string result=Speech(s)??Known(s);
        if(result!=null)return result;
        if(lang=="ko"){
            string instruction=NamedActions.Line(s,labels,owner)??InterfaceLanguage.Line(s);
            if(instruction!=null)return instruction;
            var icons=Icons.Match(s);
            if(icons.Success && icons.Length<s.Length){
                string inner=s[icons.Length..];
                string term=RuleLine.Line(Role,inner)??Known(inner)??NamedActions.Line(inner,labels,owner)??InterfaceLanguage.Line(inner);
                if(term!=null)return icons.Value+term;
            }
            if(s.StartsWith("[c/",StringComparison.Ordinal)&&s.Length>11&&s[9]==':'&&s.EndsWith(']')&&s.IndexOf(']')>=10){
                string inner=s[10..^1];
                var core=RuleLine.Line(Role,inner)??Known(inner)??NamedActions.Line(inner,labels,owner)??InterfaceLanguage.Line(inner);
                if(core!=null)return s[..10]+core+"]";
            }
        }
        if(OtherScript.IsMatch(lang=="ko"?Invented.Replace(s,""):s) || UnsafeInput.IsMatch(Markup.Replace(s,"")))return s;
        if(lang=="ko" && budget>0 && InlineFormat.Prepare(s) is { } mask){
            var preserved=mask.Restore(Phrase(mask.Masked,ref budget));
            if(preserved!=null)return preserved;
        }
        if(lang=="ko" && ContextKorean.Split(s,out var lead,out var body)){
            string act=Split(body,Markup,Phrase,ref budget);
            if(act!=body && Patterns.IsMatch(act,"[가-힣]"))return lead+act;
        }
        return Split(s,Markup,Phrase,ref budget);
    }

    static readonly Regex Sentence=new(@"(?<!\bMr\.)(?<!\bMrs\.)(?<!\bDr\.)(?<!\bMs\.)(?<!\bSt\.)(?<!\b[A-Z]\.)(?<=[.?!]) +(?=[A-Z][a-z]|I\b|[A-Z]{2,}\b)",Opt);
    static readonly Regex Invented=new(@"(?:[a-zA-Z'’ʌʈɽ]*[ʌʈɽ][a-zA-Z'’ʌʈɽ]*)",Opt);
    private string Phrase(string raw,ref int budget)
    {
        string s=raw.Trim();
        if(!English.IsMatch(s))return raw;
        string translated=Speech(s)??Known(s);
        if(translated==null) {
            int a=0,b=s.Length;
            while(a<b && "•*'\"‘“「".Contains(s[a]))a++;
            while(b>a && "'\"’”」".Contains(s[b-1]))b--;
            // A trailing parenthesis may belong to a subtitle or an identifier.
            // Only unwrap a pair if it encloses the entire phrase.
            if(b-a>2 && s[a]=='(' && s[b-1]==')'){
                int level=1;
                for(int i=a+1;i<b-1&&level>0;i++)
                    level+=s[i]=='('?1:s[i]==')'?-1:0;
                if(level==1){a++;b--;}
            }
            if(a!=0 || b!=s.Length)
                translated=s[..a]+Phrase(s[a..b],ref budget)+s[b..];
            else if(lang=="ko" && s.Length>=12 && Sentence.IsMatch(s) && (s.Length>=44 || s.Contains('!') || s.Contains('?')) && !s.Contains('{') && !s.Contains('}'))
                translated=DialogueBundle(s,ref budget)??Siblings(s,Sentence,Phrase,ref budget);
            else if(s.Length<=165)
                translated=ShortText(s,ref budget);
            else if(Break.IsMatch(s))
                translated=Split(s,Break,Phrase,ref budget);
            else {
                // No mid-word split, nor one through a formatting token.
                int end=s.LastIndexOf(", ",159,StringComparison.Ordinal);
                if(end<65)end=s.LastIndexOf(' ',159);
                if(end<35 || s.LastIndexOf('{',end)>s.LastIndexOf('}',end))return raw;
                translated=Phrase(s[..end],ref budget)+Phrase(s[end..],ref budget);
            }
        }
        if(translated==null || translated==s)return raw;
        int start=raw.Length-raw.TrimStart().Length;
        return raw[..start]+translated+raw[(start+s.Length)..];
    }

    // A coherent, short utterance may share its subject and tone. Never join
    // lines, markup, commands, or a pair with an unambiguous registered referent.
    // All normal validation still applies if the combined pass is declined.
    string DialogueBundle(string s,ref int budget)
    {
        if(!Conversation.IsSpeech(Role)||budget<5||neural==null||
            !SpeechLines.Eligible(s))return null;
        string[] parts=Sentence.Split(s);
        if(parts.Length is <2 or >3)return null;
        for(int i=0;i<parts.Length;i++){
            if(Speech(parts[i])!=null || Known(parts[i])!=null)return null;
            if(i>0 && BoundReference.TryCreate(Role,parts[i-1],parts[i],n=>labels?.QuestName(owner,n))!=null)return null;
        }
        string answer=ShortText(s,ref budget);
        if(answer==null || !SpeechLines.Sound(parts,answer))return null;
        return answer;
    }

    static readonly Regex Emphasis=new(@"\b(?:YOU|WE|YOUR|CANNOT|DOES|DO|THE|IS|ARE|HAS|HAVE|SHALL|ATTACK|HIT|MUST|WHERE|ARE|NOT|WILL|GET|OUR|BE|ARE|ISN'T|DOESN'T|DON'T|CAN'T)\b",Opt);
    static readonly Regex ShoutToken=new(@"\b[A-Z][A-Z']*\b",Opt);
    // An all-capital sentence is often battle dialogue, not a sequence of keyboard
    // shortcuts. Only normalize ordinary words, never placeholders or identifiers.
    static string SentenceCase(string text) {
        if(text.Length<12||text.Length>165||text.Any(char.IsAsciiLetterLower)||text.IndexOfAny(new[]{'_', '/', '\\', '{', '}', '[', ']', '<','>'})>=0||
            !Emphasis.IsMatch(text)||ShoutToken.Matches(text).Count<3)return text;
        return ShoutToken.Replace(text,m=>{
            if(m.Value is "I" or "AI" or "UI" or "DPS" or "HP" or "MP" or "NPC" or "FPS" or "LMB" or "RMB" or "SHIFT" or "TAB" or "CTRL" or "ALT" or "ESC" or "SHPC" or "MOAB" or "SDFMG" or "RAM" or "HUD" or "API" or "TNT" or "PVP" or "BGM" or "WASD" or "CC" or "VIP" or "EX" or "XP" or "EXP" or "SP" || m.Length==1)return m.Value;
            return m.Index==0?m.Value[..1]+m.Value[1..].ToLowerInvariant():m.Value.ToLowerInvariant();
        });
    }
    private string ShortText(string s,ref int budget)
    {
        if(lang is "ko" or "ja") {
            string game=GamePhrase(s,lang);
            if(game!=null)return game;
        }
        var pair=Metric.Match(s);
        if(pair.Success) {
            string label=pair.Groups[1].Value;
            string known=lang=="ko" && label=="Reforged"?"재련 효과":Lexicon.Translate(label,lang);
            if(known!=null) {
                int cut=pair.Groups[2].Index;
                return known+s[label.Length..cut]+Phrase(s[cut..],ref budget);
            }
        }

        if(lang=="ko") {
            var stat=KoreanStat(s);
            if(stat!=null)return stat;
            int join=s.IndexOf(" and ",StringComparison.Ordinal);
            if(join>0 && char.IsAsciiDigit(s[0])) {
                var first=Lexicon.Translate(s[..join],lang);
                var second=Lexicon.Translate(s[(join+5)..],lang);
                if(first!=null && second!=null)return first+", "+second;
            }
        }
        if(lang=="ko"&&!s.Any(char.IsAsciiLetterLower)){
            string normalized=SentenceCase(s);
            if(normalized!=s){
                string reviewed=Known(normalized)??ItemMechanics.Translate(normalized);
                if(reviewed!=null)return reviewed;
                s=normalized;
            }
        }
        if(LooksLikeName.IsMatch(s.TrimEnd('.','!','?',':',','))) {
            int space=s.IndexOf(' ');
            if(space<0)return lang=="ko"?KoreanReview.Single(s):null; // Keep a novel title-cased name, e.g. a boss, verbatim.
            string head=Lexicon.Translate(s[(space+1)..],lang);
            if(s[..space] is "The" or "A" or "An")return lang=="ko"?head??ContextKorean.Noun(s[(space+1)..]):null;
            if(head!=null && Lexicon.Translate(s[..space],lang)==null)
                return s[..(space+1)]+head;
        }
        if(neural==null || budget<=0 || !English.IsMatch(Protected.Replace(s,"")))return null;
        if(s.Contains('_') || s.Contains("{{") || s.Contains("}}"))return null;
        string body=Slot.Replace(s,"");
        if(body.Contains('{') || body.Contains('}'))return null;
        var reference=lang=="ko" && previous!=null?
            BoundReference.TryCreate(Role,previous,s,n=>labels?.QuestName(owner,n)):null;
        if(reference!=null){
            if(Role==KoreanRole.Effect && ImpactLanguage.Resolve(reference) is string collision)return collision;
            var contextual=Predict(s,reference,ref budget);
            if(contextual!=null)return contextual;
        }
        if(budget>1 && lang=="ko" && Role==KoreanRole.Effect && s.Contains(" melee ",StringComparison.OrdinalIgnoreCase)){
            var constrained=Predict(s,null,ref budget,true);
            if(constrained!=null)return constrained;
        }
        return budget>0?Predict(s,null,ref budget):null;
    }
    private string Predict(string s,BoundReference reference,ref int budget,bool protectClasses=false)
    {
        var replacements=new List<(string marker,string original)>();
        int seed=721;
        if(reference!=null){
            replacements.Add(("721",reference.Label));
            seed++;
        }
        string Reserve(string display){
            string marker;
            do {marker=(seed++).ToString(System.Globalization.CultureInfo.InvariantCulture);}
            while(s.Contains(marker,StringComparison.Ordinal));
            replacements.Add((marker,display));
            return marker;
        }
        string Marker(Match m)=>Reserve(m.Value);
        string current=reference?.Current??s;
        if(phrasing!=null)current=phrasing.Protect(current,Reserve);
        string prompt=lang=="ko" && Role!=KoreanRole.Name && labels!=null?
            labels.MarkNames(owner,current,Reserve):current;
        if(lang=="ko")prompt=CommunityTerms.Protect(prompt,Reserve);
        if(protectClasses){
            var marked=WeaponClass.Protect(prompt,Reserve);
            if(marked==prompt)return null;
            prompt=marked;
        }
        prompt=Protected.Replace(prompt,Marker);
        if(lang=="ko")prompt=Invented.Replace(prompt,Marker);
        if(replacements.Count>8 || prompt.Length>190 || lang=="ko" && replacements.Count>0 && !English.IsMatch(prompt))return null;
        budget--;
        string answer=neural(new ModelInput(Role,prompt,reference?.Prior))?.Trim();
        if(reference!=null && !MeaningCheck.FitsCurrent(prompt,answer))return null;
        if(string.IsNullOrEmpty(answer) || answer.Length>Math.Max(24,prompt.Length*3) ||
            answer.Length*7<prompt.Length || Noisy.IsMatch(answer) ||
            string.Equals(answer,prompt,StringComparison.OrdinalIgnoreCase))return null;
        if(!Value.Matches(prompt).Select(m=>m.Value).SequenceEqual(Value.Matches(answer).Select(m=>m.Value)))return null;
        if(Repeats(answer))return null;
        if(lang=="ko")answer=KoreanReview.Polish(prompt,answer);
        if(Unreliable(prompt,answer,lang))return null;
        if(lang=="ko") {
            if(prompt.Contains("damage",StringComparison.OrdinalIgnoreCase))
                answer=answer.Replace("손상을","피해를").Replace("손상이","피해가").Replace("손상에","피해에");
            if(prompt.Contains("item",StringComparison.OrdinalIgnoreCase))
                answer=answer.Replace("이 제품","이 아이템").Replace("이 상품","이 아이템");
            answer=Phrasebook.Polish(prompt,answer);
            answer=KoJoin.Replace(answer,m=>m.Value.TrimStart());
            answer=Patterns.Replace(answer,@"(?<=[가-힣]) +([,\.!?])","$1");
        }
        foreach(var item in replacements){
            int i=answer.IndexOf(item.marker,StringComparison.Ordinal);
            if(i<0 || answer.IndexOf(item.marker,i+item.marker.Length,StringComparison.Ordinal)>=0)return null;
            answer=lang=="ko"?BoundReference.Restore(answer,i,item.marker,item.original):
                answer[..i]+item.original+answer[(i+item.marker.Length)..];
        }
        return lang=="ko"?KoreanReview.Josa(answer):answer;
    }

    private static readonly Regex Restores = new(@"^(?:restores?|recovers?|heals?) (?:up to )?"+Numeric+@"(%?) (?:of (?:your )?(?:maximum )?)?(life|health|hp|mana|mp)(?: points?)?$",Opt|RegexOptions.IgnoreCase);
    private static readonly Regex Action = new(@"^(?:(open|close|view|show|hide|toggle|enable|disable|search|refresh|reset|select) (?:a |an |the |your )?)?([A-Za-z -]+?)(?: (window|panel|interface|menu|list))?$",Opt|RegexOptions.IgnoreCase);
    private static readonly Regex Proc = new(@"^(when (?:struck|hit|hurt|taking damage)|upon taking damage|(?:hitting|striking|attacking) (?:an enemy|enemies)|when (?:hitting|striking) (?:an enemy|enemies))(?:,)? (?:you )?(?:will )?(?:(rarely|occasionally|sometimes|always) |(?:have |has )?a "+Numeric+@"% chance to )?(heal you|restore your health|gain a shield|gain immunity|heal yourself|restore mana|grant you a shield)$",Opt|RegexOptions.IgnoreCase);
    private static readonly Regex Summon = new(@"^summons? (?:a |an )?(?:(tiny|small|little|large|giant|baby|flying|fire|ice|magic|fierce) )?(companion|dragon|wolf|slime|skeleton|fairy|spirit|sword|bee|minion|bat|bird|shark|eye|ghost|guardian|spider|sentry|demon)(?: (?:that|which|to) (protects?|guards?|defends?|fights? for|follows?) you)?$",Opt|RegexOptions.IgnoreCase);
    private static readonly Regex Violent = new(@"殺|死ぬ|死なせ|倒す|害する|傷つけ|攻撃し|죽이|죽입|죽여|살해|사망|해치|해칩|파괴합니다",Opt);
    private static readonly Regex Harm = new(@"\b(?:kill|die|dead|death|attack|hurt|slay|destroy|damage|defeat|murder|harm|strike|shoot)\w*\b",Opt|RegexOptions.IgnoreCase);
    private static readonly Regex Protective = new(@"\b(?:protect|defend|guard|heal|save|rescue|shield|restore|summon)\w*\b",Opt|RegexOptions.IgnoreCase);
    private static readonly Regex Fragments = new(@"\b[a-zA-Z]{3,}",Opt);
    private static readonly Regex Trigger = new(@"\b(?:when|if|upon being|being|after being|when you are|if you are) (?:struck|hit|hurt|damaged|attacked)\b",Opt|RegexOptions.IgnoreCase);

    private bool Unreliable(string prompt,string answer,string language)
    {
        if(language is not ("ko" or "ja"))return false;
        if(Fragments.Matches(answer).Count>0 && (language!="ko" || !Phrasebook.AllowMixed(prompt,answer)))return true;
        if(language=="ko" && Phrasebook.UnsafeMeaning(prompt,answer,Conversation.IsSpeech(Role)))return true;
        if(Patterns.IsMatch(answer,"상품문의|장바구니|무료 배송|중고나라|쇼핑몰|판매자 문의|판매가격|구매후기|商品のお問い合わせ|カートに入|送料無料"))return true;
        if(language=="ja" && prompt.Contains("chest",StringComparison.OrdinalIgnoreCase) && answer.Contains('胸'))return true;
        if(language=="ja" && prompt.StartsWith("Summons ",StringComparison.OrdinalIgnoreCase) && !Patterns.IsMatch(answer,"召喚|呼び出|呼ぶ"))return true;
        if(Protective.IsMatch(prompt) && Violent.IsMatch(answer) && !Harm.IsMatch(prompt))return true;
        if(Trigger.IsMatch(prompt) &&
            !(language=="ko"?Patterns.IsMatch(answer,"피격|피해를? 받|공격(?:을)? 받|맞으|맞을|당하|당할"):Patterns.IsMatch(answer,"被弾|受け|攻撃され|ダメージを負")))return true;
        if(language=="ko") {
            if(KoreanReview.Unsafe(prompt,answer)||MeaningCheck.ReversedEffect(prompt,answer))return true;
            if(prompt.Contains("chest",StringComparison.OrdinalIgnoreCase) && answer.Contains("가슴"))return true;
            if(prompt.Contains("inventory",StringComparison.OrdinalIgnoreCase) && answer.Contains("재고"))return true;
            if(Patterns.IsMatch(prompt,@"\b(?:life|health)\b",RegexOptions.IgnoreCase) && answer.Contains("명의"))return true;
            if(Patterns.IsMatch(prompt,@"\b(?:hitting|striking|attacking) enemies\b",RegexOptions.IgnoreCase) &&
                Patterns.IsMatch(answer,"적들?(?:이|은|가) "))return true;
        }
        return false;
    }

    private static string GamePhrase(string text,string lang)
    {
        string s=text.TrimEnd('.','!');
        string dot=text[s.Length..];
        var heal=Restores.Match(s);
        if(heal.Success) {
            var amount=heal.Groups[1].Value+heal.Groups[2].Value;
            bool mana=heal.Groups[3].Value.StartsWith("m",StringComparison.OrdinalIgnoreCase);
            bool max=s.Contains("maximum",StringComparison.OrdinalIgnoreCase);
            bool upto=s.Contains("up to",StringComparison.OrdinalIgnoreCase);
            if(lang=="ko")return (max?"최대 ":"")+(mana?"마나":"체력")+(max?"의 ":" ")+(upto?"최대 ":"")+amount+" 회복"+dot;
            if(lang=="ja")return (max?"最大":"")+(mana?"マナ":"ライフ")+(max?"の":"を")+(upto?"最大":"")+amount+(max?"を":"")+"回復"+dot;
        }
        var lockText=Patterns.Match(s,@"^(?:the |this )?chest is (locked|unlocked|empty|full)$",Opt|RegexOptions.IgnoreCase);
        if(lockText.Success){
            int mode=Array.IndexOf(new[]{"locked","unlocked","empty","full"},lockText.Groups[1].Value.ToLowerInvariant());
            if(lang=="ko")return new[]{"상자가 잠겨 있습니다","상자의 잠금이 풀렸습니다","상자가 비어 있습니다","상자가 가득 찼습니다"}[mode]+dot;
            if(lang=="ja")return new[]{"宝箱には鍵がかかっています","宝箱の鍵が開いています","宝箱は空です","宝箱がいっぱいです"}[mode]+(dot=="."?"。":dot);
        }
        var store=Patterns.Match(s,@"^(left|right)[ -]click to (store|deposit|withdraw|craft|buy|sell) ("+Numeric+@") items?$",Opt|RegexOptions.IgnoreCase);
        if(store.Success){
            var itemVerb=store.Groups[2].Value.ToLowerInvariant();
            var amount=store.Groups[3].Value;
            bool left=store.Groups[1].Value.ToLowerInvariant()=="left";
            if(lang=="ko")return (left?"좌클릭":"우클릭")+"으로 아이템 "+amount+"개 "+(itemVerb switch{"craft"=>"제작","buy"=>"구매","sell"=>"판매","withdraw"=>"꺼내기",_=>"보관"})+dot;
            if(lang=="ja")return (left?"左":"右")+"クリックでアイテムを"+amount+"個"+(itemVerb switch{"craft"=>"作成","buy"=>"購入","sell"=>"売却","withdraw"=>"取り出す",_=>"預ける"})+(dot=="."?"。":dot);
        }
        var summon=Summon.Match(Patterns.Replace(s,@"\bfights? (?:by|at) your side$","fight for you",RegexOptions.IgnoreCase));
        if(summon.Success) {
            string adj=summon.Groups[1].Value.ToLowerInvariant(), noun=summon.Groups[2].Value.ToLowerInvariant();
            string act=summon.Groups[3].Value.ToLowerInvariant();
            if(lang=="ko"){
                string unit=Lexicon.Translate(System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(noun),"ko");
                if(unit==null)unit=noun switch { "companion"=>"동료","bird"=>"새","spider"=>"거미",_=>null };
                if(unit==null)return null;
                string before=adj switch {"tiny" or "small" or "little"=>"작은 ","large"=>"큰 ","giant"=>"거대한 ","baby"=>"아기 ","flying"=>"날아다니는 ","fire"=>"화염 ","ice"=>"얼음 ","fierce"=>"사나운 ","magic"=>"마법 ",_=>""};
                string job=act switch { ""=>"", "fight for" or "fights for"=>"대신 싸워 주는 ","follow" or "follows"=>"플레이어를 따라다니는 ",_=>"플레이어를 보호하는 " };
                return job+before+unit+((unit[^1]-'가')%28==0?"를":"을")+" 소환합니다"+dot;
            }
            if(lang=="ja"){
                string unit=noun switch { "companion"=>"仲間","dragon"=>"ドラゴン","wolf"=>"オオカミ","slime"=>"スライム","skeleton"=>"スケルトン","fairy"=>"妖精","spirit"=>"精霊","sword"=>"剣","bee"=>"ハチ","minion"=>"ミニオン","bat"=>"コウモリ","bird"=>"鳥","shark"=>"サメ","eye"=>"目","ghost"=>"幽霊","guardian"=>"守護者","spider"=>"クモ","sentry"=>"セントリー","demon"=>"悪魔",_=>null };
                if(unit==null)return null;
                string before=adj switch {"tiny" or "small" or "little"=>"小さな","large"=>"大きな","giant"=>"巨大な","baby"=>"赤ちゃん","flying"=>"空飛ぶ","fire"=>"炎の","ice"=>"氷の","fierce"=>"獰猛な","magic"=>"魔法の",_=>""};
                string job=act switch { ""=>"", "fight for" or "fights for"=>"味方として戦う","follow" or "follows"=>"プレイヤーについてくる",_=>"プレイヤーを守る" };
                return job+before+unit+"を召喚する"+(dot=="."?"。":dot);
            }
        }
        if(lang!="ko")return null;
        var proc=Proc.Match(s);
        if(proc.Success) {
            bool hit=Patterns.IsMatch(proc.Groups[1].Value,"enemy|enemies",RegexOptions.IgnoreCase);
            string chance=proc.Groups[3].Success?proc.Groups[3].Value+"% 확률로 ":proc.Groups[2].Value.ToLowerInvariant() switch {
                "rarely"=>"낮은 확률로 ","occasionally" or "sometimes"=>"가끔 ","always"=>"항상 ",_=>"" };
            string effect=proc.Groups[4].Value.ToLowerInvariant() switch {
                "gain a shield" or "grant you a shield"=>"보호막을 얻습니다","gain immunity"=>"면역을 얻습니다","restore mana"=>"마나를 회복합니다",_=>"체력을 회복합니다"};
            return (hit?"적을 타격하면 ":"피격 시 ")+chance+effect+dot;
        }
        var action=Action.Match(s);
        if(!action.Success)return null;
        string verb=action.Groups[1].Value.ToLowerInvariant();
        string name=action.Groups[2].Value;
        string tail=action.Groups[3].Value;
        if(verb.Length==0 && tail.Length==0)return null;
        string obj=Lexicon.Translate(name,"ko")??Lexicon.Translate(System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(name),"ko");
        if(obj==null)return null;
        if(tail.Length>0)obj+=" "+Lexicon.Translate(tail,"ko");
        string cmd=verb switch {"open"=>" 열기","close"=>" 닫기","view"=>" 보기","show"=>" 표시","hide"=>" 숨기기","toggle"=>" 표시 전환","enable"=>" 켜기","disable"=>" 끄기","search"=>" 검색","refresh"=>" 새로 고침","reset"=>" 초기화","select"=>" 선택",_=>""};
        return obj+cmd+dot;
    }

    private static string KoreanStat(string text)
    {
        string s=text.EndsWith('.')?text[..^1]:text;
        string dot=text.Length!=s.Length?".":"";
        if(s=="No health regeneration")return "체력 재생 불가"+dot;
        if(s=="Greatly increased life regeneration")return "체력 재생 속도 대폭 증가"+dot;
        if(s=="Increases mana regeneration")return "마나 재생 속도 증가"+dot;
        var timer=Cooldown.Match(s);
        if(timer.Success)return "이 효과의 재사용 대기시간은 "+timer.Groups[1].Value+
            (timer.Groups[2].Value.StartsWith("s",StringComparison.OrdinalIgnoreCase)?"초":"분")+"입니다"+dot;
        var two=DoubleStat.Match(s);
        if(two.Success) {
            var metric=Lexicon.Translate(two.Groups[3].Value,"ko");
            if(metric!=null)return metric+" 및 치명타 확률 "+two.Groups[1].Value+"% "+
                (two.Groups[2].Value.StartsWith("inc",StringComparison.OrdinalIgnoreCase)?"증가":"감소")+dot;
        }
        var defense=Defense.Match(s);
        if(defense.Success)return "방어력 "+defense.Groups[2].Value+
            (defense.Groups[1].Value.StartsWith("Ig",StringComparison.OrdinalIgnoreCase)?" 무시":" 부여")+dot;
        return null;
    }

    private static bool Repeats(string s)
    {
        // Bounded scan catches both repeated tokens and longer decoder loops.
        string flat=Spaces.Replace(s,"");
        for(int n=1;n<=Math.Min(40,flat.Length/3);n++) {
            int run=0;
            for(int i=n;i<flat.Length;i++) {
                run=flat[i]==flat[i-n]?run+1:0;
                if(run>=(n==1?5:2*n))return true;
            }
        }
        return false;
    }
}
