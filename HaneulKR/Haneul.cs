using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace HaneulKR;
public sealed class Haneul : Mod { }
public enum PlaySpeed { Eco, MenuOnly, Full }
public enum Destination { Korean, Japanese, Chinese, Spanish, French, German, Italian, Portuguese, Russian, Polish }
public sealed class Options : ModConfig
{
    public override ConfigScope Mode=>ConfigScope.ClientSide;
    [DefaultValue(Destination.Korean),ReloadRequired] public Destination TargetLanguage=Destination.Korean;
    [DefaultValue(true),ReloadRequired] public bool AutoTranslate=true;
    [DefaultValue(true),ReloadRequired] public bool BaseGameKorean=true;
    [DefaultValue(PlaySpeed.Eco),ReloadRequired] public PlaySpeed DuringPlay=PlaySpeed.Eco;
    [DefaultValue(0),Range(0,8),ReloadRequired] public int MenuWorkers=0;
    [DefaultValue(true),ReloadRequired] public bool LocalMemory=true;
    [DefaultValue(true),ReloadRequired] public bool LiteralUI=true;
    [DefaultValue(true),ReloadRequired] public bool Captions=true;
}
public sealed class StatusCommand : ModCommand
{
    public override string Command=>"haneul";
    public override CommandType Type=>CommandType.Chat;
    public override string Description=>"Translation status / 번역 진행 상황";
    public override void Action(CommandCaller caller,string input,string[] args)=>
        caller.Reply(ModContent.GetInstance<Hangul>().Status);
}

[Autoload(Side=ModSide.Client)]
public sealed partial class Hangul : ModSystem
{
    internal static string Target=>ModContent.GetInstance<Options>()?.TargetLanguage switch {
        Destination.Japanese=>"ja",Destination.Chinese=>"zh",Destination.Spanish=>"es",Destination.French=>"fr",
        Destination.German=>"de",Destination.Italian=>"it",Destination.Portuguese=>"pt",Destination.Russian=>"ru",
        Destination.Polish=>"pl",_=>"ko"
    };
    static readonly Regex Korean=new(@"[가-힣ㄱ-ㅎㅏ-ㅣ]", RegexOptions.Compiled);
    // 서식, 특수 아이콘, 대화 조건, 줄바꿈과 모든 색상 시작/종료를 보존한다.
    static readonly Regex Format=new(TextTokens.Special+@"|\\n|(?m:^[%$&^]+)|\{[^{}\r\n]*\}|[{}]|\[(?:i(?:/[^:\]]+)?|image|item|centeritem|g|a|glyph|achieve|p|npc):[^\]\r\n]+\]|\[[A-Za-z]+(?:/[^:\]\r\n]+)?:|[\[\]\n]", RegexOptions.Compiled);
    static readonly Regex Number=new(@"(?<!\w)[+-]?\d+(?:[.]\d+)?%?|\d+(?:[.]\d+)?%?|%",RegexOptions.Compiled);
    static readonly Regex Operations=new(@"(?:<=|>=|==|!=|×|÷|±|≤|≥|→|↑|↓)|(?<=\d) *(?:[*/+=]|-(?= *\d)) *(?=[\d{])|(?<![a-zA-Z0-9])(?:[+-])(?=\{\d+)",RegexOptions.Compiled);
    static readonly Regex HexValue=new(@"^\s*#?(?:[0-9a-fA-F]{3,4}|[0-9a-fA-F]{6}|[0-9a-fA-F]{8})\s*$",RegexOptions.Compiled);
    static readonly Regex HexKey=new(@"(?:colou?r|palette|hex|tint|rgba?)",RegexOptions.Compiled|RegexOptions.IgnoreCase);
    static readonly Regex StandaloneId=new(@"^(?:\w+(?::|/|\\)[a-zA-Z0-9_]+(?:[./\\][a-zA-Z0-9_-]+)+|[a-zA-Z][a-zA-Z0-9_]*_[a-zA-Z0-9_]+|[A-Za-z0-9_]+(?:\.[a-zA-Z_][a-zA-Z_0-9]*){2,})$",RegexOptions.Compiled);
    static readonly Regex SafeKey=new(@"^Mods\.[A-Za-z0-9_]+\.[A-Za-z0-9_.-]+$",RegexOptions.Compiled);
    static readonly Regex Unsafe=new(@"(?<![vV])(?:\d{1,3}\.){3}\d{1,3}\b|\b\d{3}[- ]\d{3,4}[- ]\d{4}\b|\b(?:[A-Fa-f0-9]{32,}|[A-Za-z0-9+/]{48,})\b|https?://|[\\/]{2}|[A-Za-z]:\\|@\w+\.\w+|(?:sk-|Bearer )[A-Za-z0-9_-]{10,}|<[^>]+>|\p{Cs}|[\x00-\x08\x0b\x0c\x0e-\x1F]", RegexOptions.Compiled|RegexOptions.IgnoreCase);
    static readonly Regex Control=new(@"(?:^|\.)(?:Commands?|Regex|InternalName|Paths?|Texture|ImagePaths|FileNames?|URLs?|Links?|Discord|HotKey|Credits|Authors?|ModNameOverride|ModName|Passwords?|Tokens?|ServerIP|APIKeys?|Debug|Errors?|Logs?)(?:\.|$)",RegexOptions.IgnoreCase|RegexOptions.Compiled);
    static readonly HashSet<string> Ignore=new(StringComparer.Ordinal) {
        "Mods.Fargowiltas.Items.SkeletonMerchant.DisplayName","Mods.CalamityMod.Items.SummonItems.OverloadedSludge.Tooltip","Mods.CalamityHunt.Items.OverloadedSludge.Tooltip"
    };
    static readonly Action<LocalizedText,string> Set=typeof(LocalizedText).GetMethod("SetValue",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public,null,new[]{typeof(string)},null)?.CreateDelegate<Action<LocalizedText,string>>();
    static readonly MethodInfo Rebind=typeof(LanguageManager).GetMethod("RecalculateBoundTextValues",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);


    readonly Dictionary<LocalizedText,(string Before,string After)> owned=new();
    readonly ConcurrentQueue<(Entry Item,string Value)> ready=new();
    readonly record struct Entry(LocalizedText Ref,string Key,string Text);
    sealed record Job(Entry Item,string Id,string ModName,bool New);
    static readonly FieldInfo Loading=typeof(ModLoader).GetField("isLoading",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public);
    static bool LoadingNow=>Loading?.GetValue(null) is true;
    static readonly Regex Foreign=new(@"[가-힣ㄱ-ㅎㅏ-ㅣ\u3040-\u30ff\u3400-\u9fff\u0400-\u052f]",RegexOptions.Compiled);
    static readonly Regex Latin=new(@"[a-zA-Z]{2}",RegexOptions.Compiled);
    volatile bool recipesReady,launched,stopped,refresh;
    volatile int applied,left;
    volatile bool inWorld;
    PlaySpeed speed;
    int concurrency;
    volatile string note="Initializing";
    string lang,folder;
    Thread worker;
    CancellationTokenSource cancel;
    long lastRefresh,lastInput;
    bool dirty,tooltipDirty;
    long lastTooltip;
    bool coreKorean;
    static readonly MethodInfo Invalidate=typeof(Terraria.UI.ItemTooltip).GetMethod("InvalidateTooltips",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic);
    void RefreshTooltips(){
        if(!tooltipDirty)return;
        tooltipDirty=false;lastTooltip=Stopwatch.GetTimestamp();
        try{ Invalidate?.Invoke(null,null); }catch{ }
    }
    public string Status=>lang=="ko"?$"하늘 · 적용 {applied:N0} · 대기 {left:N0} · {note}":$"Haneul [{lang}] · {applied:N0} applied · {left:N0} pending · {note}";
    internal static string Id(string k,string v)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(k+"\n"+v)));
    // In tML {^0:Mod;Mods}, the two strings are display text. Only the signed-off
    // Korean catalogue can localize them. The index, two branches and order are fixed.
    static readonly Regex PluralForm=new(@"^\{\^(?<index>[0-9]{1,2}):(?:[a-zA-Z]{1,24};[a-zA-Z]{1,24}|[가-힣]{1,8};[가-힣]{1,8})\}$",RegexOptions.Compiled);
    static string FormatSignature(string part){
        if(part.StartsWith("{^",StringComparison.Ordinal)){
            var m=PluralForm.Match(part);
            if(m.Success)return "{^"+m.Groups["index"].Value+":;}";
        }
        return part;
    }
    static readonly string[] FixedLinks={
        "(https://github.com/ScalarVector1/StructureHelper/wiki/Saving-Custom-Data)",
        "https://github.com/ScalarVector1/DragonLens/wiki",
        "[c/3989FF:https://fargosmods.wiki.gg]!"
    };
    static readonly Regex Chance=new(@"(?<![a-zA-Z0-9.])(\d+) in (\d+)(?= chance\b)",RegexOptions.Compiled|RegexOptions.IgnoreCase);
    static bool OperatorsMatch(string a,string b){
        bool before=Operations.IsMatch(a),after=Operations.IsMatch(b);
        if(!before&&!after)return true;
        if(before && !after)return false;
        // English can spell a probability as "1 in 3 chance". Allow 1/3 only
        // when that same ordered numerator and denominator occurs in this source.
        if(after && b.Contains('/') && a.Contains(" in ",StringComparison.OrdinalIgnoreCase))
            a=Chance.Replace(a,m=>b.Contains(m.Groups[1].Value+"/"+m.Groups[2].Value,StringComparison.Ordinal)
                ? m.Groups[1].Value+"/"+m.Groups[2].Value:m.Value);
        return Operations.Matches(a).Select(m=>m.Value.Trim()).SequenceEqual(Operations.Matches(b).Select(m=>m.Value.Trim()));
    }
    bool Valid(string a,string b,bool personal=false,bool catalogue=false) {
        if(string.IsNullOrWhiteSpace(b)||b==a||b.Length>Math.Max(180,a.Length*3))return false;
        if(b.Contains("{$") && !(catalogue && a.EndsWith("\n{$}",StringComparison.Ordinal) && b.EndsWith("\n{$}",StringComparison.Ordinal)))return false;
        string check=b;
        if(catalogue){
            // Angle-delimited UI prompts are not XML tags. Only these exact pairs are display text.
            if((a,b) is ("<Unbound>","<미지정>") or ("<Empty>","<비어 있음>") or ("<Leave Blank For Random>","<비워 두면 무작위 생성>"))check="표시";
            // The catalogue has already matched the exact key AND text. A reviewed link
            // must match an existing suffix byte-for-byte. It is never followed by this mod.
            if(a.StartsWith("<Seth> ",StringComparison.Ordinal) && b.StartsWith("<Seth> ",StringComparison.Ordinal))check=b[7..];
            if(a.StartsWith("<Spirit> ",StringComparison.Ordinal) && b.StartsWith("<Spirit> ",StringComparison.Ordinal))check=b[9..];
            if(a.StartsWith("<Menace> ",StringComparison.Ordinal) && b.StartsWith("<Menace> ",StringComparison.Ordinal))check=b[9..];
            if((a,b) is ("<Message was deleted by staff>","<운영진이 메시지를 삭제했습니다>")
                or ("<User {0} was banned>","<사용자 {0} 님이 차단되었습니다>")
                or ("<User {0} was muted>","<사용자 {0} 님의 채팅이 금지되었습니다>"))check=b[1..^1];
            if(check.Contains("//",StringComparison.Ordinal)){
                foreach(var suffix in FixedLinks)
                    if(a.EndsWith(suffix,StringComparison.Ordinal)&&check.EndsWith(suffix,StringComparison.Ordinal)){check=check[..^suffix.Length];break;}
                // Console-style UI headings use a standing // separator. Never exempt a URL or path.
                if(check.StartsWith("// ",StringComparison.Ordinal)&&a.StartsWith("// ",StringComparison.Ordinal))check=check[3..];
                else if(check.Contains(" // ",StringComparison.Ordinal)&&a.Contains(" // ",StringComparison.Ordinal))
                    check=check.Replace(" // "," ");
            }
            // The two literal argument names belong to an exact, reviewed usage hint.
            if(a=="Usage: /dummy <attribute> <value> (case-insensitive)" &&
               b=="사용법: /dummy <attribute> <value> (대소문자 구분 없음)")
                check=b.Replace("<attribute> <value>","",StringComparison.Ordinal);
            if(a=="Previously Upgraded World: <{0}> | Recorded Level: <{1}>" && b.Contains("<{0}>") && b.Contains("<{1}>"))
                check=b.Replace("<{0}>","{0}").Replace("<{1}>","{1}");
        }
        if(Unsafe.IsMatch(TextTokens.ClearFormatting(check)))return false;
        if((a.Contains('\r')||b.Contains('\r')) && !Patterns.Matches(a,@"\r\n|\n|\r").Select(m=>m.Value).SequenceEqual(Patterns.Matches(b,@"\r\n|\n|\r").Select(m=>m.Value)))return false;
        if(!NpcText.PreservesScript(a,b)||!OperatorsMatch(a,b))return false;
        if(lang=="ko"&&!personal&&!catalogue&&b.Contains("회사 소개",StringComparison.Ordinal)&&
            !a.Contains("About Us",StringComparison.OrdinalIgnoreCase)&&!a.Contains("company",StringComparison.OrdinalIgnoreCase))return false;
        if((a.Contains('\t')||b.Contains('\t')) && a.Count(c=>c=='\t')!=b.Count(c=>c=='\t'))return false;
        if(lang=="ko" && !personal && Patterns.IsMatch(a,@"\b(?:press|hold|tap|release|click|holding|pressing|held|key|mouse|down)\b",RegexOptions.IgnoreCase)){
            foreach(var k in new[]{"Shift","Ctrl","Alt","LMB","RMB","Tab","Esc","Spacebar"}){
                if(a.Contains(k,StringComparison.Ordinal)&&Patterns.IsMatch(a,@"\b"+k+@"\b")&&!b.Contains(k,StringComparison.Ordinal) && !b.Contains(k.ToUpperInvariant(),StringComparison.Ordinal) && !(k=="RMB"&&b.Contains("우클릭")) && !(k=="LMB"&&b.Contains("좌클릭")))return false;
            }
        }
        bool script=lang switch{
            "ko"=>Korean.IsMatch(b),"ja"=>Patterns.IsMatch(b,@"[\u3040-\u30ff\u3400-\u9fff]"),"zh"=>Patterns.IsMatch(b,@"[\u3400-\u9fff]"),
            "ru"=>Patterns.IsMatch(b,@"[\u0400-\u052f]"),_=>Patterns.IsMatch(b,@"[a-zA-Z\u00c0-\u024f]")
        };
        if(!script && !(catalogue && lang=="ko" && a=="{0} the {1}" && b=="{0} ({1})"))return false;
        IEnumerable<string> Numbers(string s)=>Number.Matches(Format.Replace(s," ")).Select(m=>m.Value);
        if(a.Contains("legend_Text",StringComparison.Ordinal)&&
            !a.Split('\n').Select(x=>x.Contains("legend_Text",StringComparison.Ordinal)).SequenceEqual(b.Split('\n').Select(x=>x.Contains("legend_Text",StringComparison.Ordinal))))return false;
        IEnumerable<string> Tags(string s)=>Format.Matches(s).Select(m=>catalogue?FormatSignature(m.Value):m.Value).Where(v=>!personal||v!="\n");
        return Numbers(a).SequenceEqual(Numbers(b))&&Tags(a).SequenceEqual(Tags(b));
    }
    // 창이 비활성화된 동안 입력 훅이 생략되더라도 첫 메뉴에서 시작한다.
    public override void PostSetupRecipes(){
        recipesReady=true;
        if(!Main.dedServ) Main.OnPostDraw+=OnFrame;
    }
    void OnFrame(Microsoft.Xna.Framework.GameTime time){
        // Unfocused single-player can skip input updates during world entry.
        inWorld=!Main.gameMenu;
        if(inWorld || stopped || (Main.instance.IsActive && Stopwatch.GetElapsedTime(lastInput).TotalMilliseconds<34))return;
        if(!launched || refresh || !ready.IsEmpty || dirty || tooltipDirty) PostUpdateInput();
    }
    public override void OnLocalizationsLoaded(){ if(launched&&!stopped)refresh=true; }
    public override void PostUpdateInput(){
        if(stopped||!recipesReady||Main.dedServ||LoadingNow)return;
        lastInput=Stopwatch.GetTimestamp();
        inWorld=!Main.gameMenu;
        try {
            if(!launched||refresh) {
                if(launched){cancel?.Cancel();if(worker?.IsAlive==true)return;cancel?.Dispose();cancel=null;Restore();}
                refresh=false;launched=true;
                if(Set==null||Language.ActiveCulture.Name!="en-US"){note="Set game language to English";return;}
                Start();
            }
            // Writes are only attempted on the main thread while the original still matches.
            long begin=Stopwatch.GetTimestamp();
            for(int i=0;i<320 && ready.TryDequeue(out var item);i++) {
                var t=item.Item;
                if(t.Ref.BoundArgs!=null||t.Ref.Value!=t.Text||Language.ActiveCulture.Name!="en-US")continue;
                try { Set(t.Ref,item.Value);owned[t.Ref]=(t.Text,item.Value);applied++;dirty=true;
                    if(t.Key.Contains("Tooltip",StringComparison.Ordinal)||t.Key.StartsWith("ItemName.",StringComparison.Ordinal))
                        tooltipDirty=true; }
                catch { continue; }
                if((i&15)==15 && Stopwatch.GetElapsedTime(begin).TotalMilliseconds>=0.65)break;
            }
            // ItemTooltip은 이전 문자열의 줄 배열을 별도로 저장한다. 프레임마다 비우지 않는다.
            if(tooltipDirty && (ready.IsEmpty && worker?.IsAlive!=true || Stopwatch.GetElapsedTime(lastTooltip).TotalMilliseconds>=750))
                RefreshTooltips();
            if(dirty && (Stopwatch.GetElapsedTime(lastRefresh).TotalSeconds>=3 || (ready.IsEmpty && worker?.IsAlive!=true))) {
                lastRefresh=Stopwatch.GetTimestamp();dirty=false;
                try { Rebind?.Invoke(LanguageManager.Instance,null); PatchCombinations(); } catch(Exception ex) { Mod.Logger.Warn("Item display refresh skipped: "+ex.GetBaseException().GetType().Name); }
                tooltipDirty=true; RefreshTooltips();
            }
        } catch(Exception ex) {
            stopped=true; cancel?.Cancel();note="Fallback";
            Mod.Logger.Warn("Translation stopped safely: "+ex.GetType().Name);
        }
    }
    void Start() {
        lastRefresh=Stopwatch.GetTimestamp();
        lang=Target;
        var options=ModContent.GetInstance<Options>();
        speed=options.DuringPlay;
        int cores=Environment.ProcessorCount;
        int requested=options.MenuWorkers==0?Math.Clamp(cores/2,1,8):options.MenuWorkers;
        concurrency=Math.Clamp(requested,1,Math.Min(8,Math.Max(1,cores-1)));
        if(lang!="ko") concurrency=Math.Min(concurrency,2);
        folder=Path.Combine(Main.SavePath,"HaneulOffline",lang);
        bool local=ModContent.GetInstance<Options>().LocalMemory;
        bool auto=ModContent.GetInstance<Options>().AutoTranslate;
        bool hasPersonal=local&&File.Exists(Path.Combine(folder,"personal.json"));
        var available=ModLoader.Mods.Select(m=>m.Name).ToHashSet(StringComparer.Ordinal);
        coreKorean=lang=="ko" && options.BaseGameKorean;
        var texts=Language.FindAll((k,v)=>hasPersonal||k.StartsWith("Mods.",StringComparison.Ordinal)||coreKorean&&KoreanCatalog.Core(k));
        var entries=new Entry[texts.Length];
        for(int i=0;i<texts.Length;i++)entries[i]=new(texts[i],texts[i].Key,texts[i].Value);
        // Only read game-owned localization objects on the main thread.
        List<string> moddedItems=null;
        if(lang=="ko"){
            moddedItems=new();
            var labels=new List<LocalizedText>();
            for(int i=Terraria.ID.ItemID.Count;i<ItemLoader.ItemCount;i++){
                try{
                    var display=Lang.GetItemName(i);
                    if(display?.BoundArgs is {Length:1})labels.Add(display);
                    string name=display?.Key;
                    if(name!=null&&!KoreanCatalog.ItemKey(name))moddedItems.Add(name);
                }catch{ }
            }
            PrepareCombinations(entries,labels);
        }
        cancel=new CancellationTokenSource();
        var ct=cancel.Token;
        var unsupported=lang=="ko"?KoreanCatalog.UnsupportedEffects():null;
        worker=new Thread(()=>Process(entries,available,auto,hasPersonal,moddedItems,unsupported,ct)) {
            IsBackground=true,Name="Haneul offline",Priority=ThreadPriority.BelowNormal
        };
        worker.Start();
    }
    void Restore() {
        ready.Clear();
        ReleaseCombinations();
        foreach(var (t,pair) in owned)try{if(t.Value==pair.After)Set(t,pair.Before);}catch{}
        if(owned.Count>0) {
            try{Rebind?.Invoke(LanguageManager.Instance,null);}catch{}
            tooltipDirty=true; RefreshTooltips();
        }
        owned.Clear();applied=left=0;lastRefresh=0;dirty=false;
    }
    public override void Unload() {
        Main.OnPostDraw-=OnFrame;
        stopped=true;cancel?.Cancel();worker?.Join(1500);Restore();
    }
    Dictionary<string,string> Read(string name) {
        try {
            string path=Path.Combine(folder,name);
            if(File.Exists(path))return JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(path))??new();
        }catch{Mod.Logger.Warn("Invalid local file skipped: "+name);}
        return new();
    }
    void Write(string name,object data) {
        try {
            string file=Path.Combine(folder,name);
            File.WriteAllText(file+".tmp",JsonSerializer.Serialize(data));
            File.Move(file+".tmp",file,true);
        }catch{}
    }
    void Process(Entry[] entries,HashSet<string> mods,bool auto,bool personal,List<string> moddedItems,HashSet<string> unsupported,CancellationToken ct) {
        try {
            var elapsed=Stopwatch.StartNew();
            Patterns.SetInputSize(entries.Count(e=>e.Key.StartsWith("Mods.",StringComparison.Ordinal)));
            Directory.CreateDirectory(folder);
            note=lang=="ko"?"사전 및 저장된 번역 적용 중":"Loading translations";
            string file=Path.Combine(folder,lang=="ko"?"translations-v4.jsonl":"translations-v2.jsonl");
            var cache=new Dictionary<string,string>();
            if(File.Exists(file))foreach(string line in File.ReadLines(file)){
                ct.ThrowIfCancellationRequested();
                if(line.Length==0||line.Length>32768)continue;
                try {
                    var v=JsonSerializer.Deserialize<string[]>(line);
                    if(v?.Length==2&&v[0]?.Length==64) cache[v[0]]=v[1];
                }catch(JsonException){}
            }
            var overrides=personal?Read("personal.json"):new();
            var seen=Read("seen.json");
            var priority=Read("priority.json");
            var current=new Dictionary<string,string>();
            var pending=new Dictionary<string,List<Job>>(StringComparer.Ordinal);
            int dictionary=0,kept=0,reused=0,custom=0,produced=0,declined=0,computed=0,retained=0;
            // Check the full phrase/markup rules once with a sentinel model. A cache
            // entry is never needed if the rules alone resolve the phrase.
            int shortcut=0;
            var catalog=lang=="ko"?new KoreanCatalog(Mod):null;
            int coreApplied=0,coreSkipped=0;
            if(coreKorean && catalog!=null){
                // 메인 메뉴를 먼저 전달하고, 영어 원문이 바뀐 항목은 원래 게임에 맡긴다.
                for(int pass=0;pass<2;pass++)foreach(var e in entries) {
                    string k=e.Key;
                    if(!KoreanCatalog.Core(k) ||
                        (pass==0)!=KoreanCatalog.Menu(k) || string.IsNullOrWhiteSpace(e.Text))continue;
                    ct.ThrowIfCancellationRequested();
                    string id=Id(k,e.Text);
                    if(overrides.Count>0 && overrides.TryGetValue(id,out var user) && Valid(e.Text,user,true)){
                        ready.Enqueue((e,user));custom++;continue;
                    }
                    var translated=catalog.Match(id);
                    if(translated==null)continue;
                    if(Valid(e.Text,translated,catalogue:true)){ready.Enqueue((e,translated));coreApplied++;}
                    else coreSkipped++;
                }
                Mod.Logger.Info($"Korean base UI and items: {coreApplied} accepted, {coreSkipped} failed validation.");
                if(entries.All(e=>!e.Key.StartsWith("Mods.",StringComparison.Ordinal)||e.Key.StartsWith("Mods.ModLoader.",StringComparison.Ordinal)||e.Key.StartsWith("Mods.HaneulKR.",StringComparison.Ordinal))&&!personal){
                    note="메뉴 및 본편 번역 적용";
                    Write("progress.json",new{language=lang,queued=0,seconds=elapsed.Elapsed.TotalSeconds,accepted=coreApplied+custom,left=0,coreApplied,coreSkipped,personal=custom,computed=0,note});
                    return;
                }
            }
            var bank=lang=="ko" ? new ModelHints(Mod) : null;
            var glossary=lang=="ko"?new TooltipContext():null;
            var items=catalog==null?null:new ItemLanguage(catalog,moddedItems);
            int patternCount=0, repaired=0;
            if(glossary!=null)foreach(var name in entries){
                ct.ThrowIfCancellationRequested();
                if(!name.Key.EndsWith(".DisplayName",StringComparison.Ordinal))continue;
                glossary.Add(name.Key,name.Text,k=> {
                    var hash=Id(k,name.Text);
                    return catalog?.Match(hash)??Corrections.Map.GetValueOrDefault(hash)??Revisions.Map.GetValueOrDefault(hash)??overrides.GetValueOrDefault(hash);
                });
            }
            string Resolve(string key,string raw,string result){
                if(glossary==null || result==null)return result;
                string hint=NpcText.FinishHint(key,raw,result);
                if(hint!=null && Valid(raw,hint)){repaired++;return hint;}
                if(items.IsTip(key)){
                    string improved=items.Tooltip(raw,result);
                    if(improved!=null && improved!=result && Valid(raw,improved)){result=improved;repaired++;}
                }
                string named=glossary.Resolve(key,raw,result);
                return named!=result && Valid(raw,named)?named:result;
            }
            bool needsModel=false;
            var rules=new TranslateText(lang,s=>{if(bank!=null && bank.Find(s,out string fast)){shortcut++;return fast;}needsModel=true;return null;});
            foreach(var e in entries) {
                ct.ThrowIfCancellationRequested();
                var k=e.Key;var v=e.Text;
                if(coreKorean && KoreanCatalog.Core(k))continue;
                if(string.IsNullOrWhiteSpace(v)||v.Length>4096||k==v||k.Length>240||Ignore.Contains(k)||k.StartsWith("Mods.HaneulKR."))continue;
                bool mod=k.StartsWith("Mods.",StringComparison.Ordinal)&&!k.StartsWith("Mods.ModLoader.",StringComparison.Ordinal);
                if(!mod&&overrides.Count==0)continue;
                bool standard=!mod||SafeKey.IsMatch(k)||NpcText.Relationship(k);
                if(!standard && !(catalog!=null&&k.Contains(".Keybinds.",StringComparison.Ordinal)&&k.EndsWith(".DisplayName",StringComparison.Ordinal)))continue;
                string id=Id(k,v);
                if(mod && ResidentNames.NameSource(id)){kept++;continue;}
                if(catalog!=null && mod && !Korean.IsMatch(v) && catalog.Match(id) is string curated) {
                    if(curated.Length==0 || unsupported?.Contains(k)==true){retained++;continue;}
                    if(Valid(v,curated,catalogue:true)||NpcText.VisibleStatus(k,v,curated)){ready.Enqueue((e,curated));dictionary++;continue;}
                    // Do not let a rejected reviewed script fall through to the model.
                    if(NpcText.HasScript(v)){retained++;continue;}
                }
                if(!standard)continue;
                if(HexValue.IsMatch(v) && (HexKey.IsMatch(k)||v.TrimStart().StartsWith('#')||v.Length>=6&&v.Any(char.IsAsciiDigit)) || StandaloneId.IsMatch(v)){kept++;continue;}
                // Only allow an exact key and source hash for curated mixed-language
                // labels. Native translations by the mod or another pack are preserved.
                if(lang=="ko" && (k.StartsWith("Mods.ImproveGame.Configs.",StringComparison.Ordinal) ||
                    k.StartsWith("Mods.AlchemistNPCLite.Items.",StringComparison.Ordinal)) && Foreign.IsMatch(v)
                    && !Korean.IsMatch(v) && SafeKey.IsMatch(k) && !Unsafe.IsMatch(TextTokens.ClearFormatting(v))
                    && Corrections.Map.TryGetValue(id,out var fixedLabel) && Valid(v,fixedLabel)){
                    ready.Enqueue((e,fixedLabel)); dictionary++;continue;
                }
                if(Foreign.IsMatch(v)){kept++;continue;}
                if((items?.IsName(k)??KoreanCatalog.ItemKey(k)) && ItemLanguage.IsModelNumber(v)){retained++;continue;}
                if(Unsafe.IsMatch(TextTokens.ClearFormatting(v))||v.Contains("{$")||v.TrimStart().StartsWith('/')||!Latin.IsMatch(Format.Replace(v,"")))continue;
                // Only a reviewed, exact key+source match can bypass the log/error exclusion.
                string vetted=lang=="ko" ? Corrections.Map.GetValueOrDefault(id) : null;
                if(vetted!=null && Valid(v,vetted)){ready.Enqueue((e,vetted));dictionary++;continue;}
                if(Control.IsMatch(k))continue;
                string reviewed=lang=="ko" && Revisions.Map.TryGetValue(id,out var manual)?manual:Reviewed.Find(id,lang);
                if(reviewed!=null && Valid(v,reviewed)){ready.Enqueue((e,reviewed));dictionary++;continue;}
                if(k=="Mods.NoxusBoss.Configs.WoTGConfig.DisplayConfigMessage.WarningText")continue;
                if(overrides.TryGetValue(id,out string p)&&Valid(v,p,true)) {ready.Enqueue((e,p));custom++;continue;}
                if(!mod)continue;
                var owner=k.Split('.',3)[1];
                if(!mods.Contains(owner))continue;
                current[k]=id;
                if(lang=="ko"){
                    string sentence=NpcText.Common(catalog,items,glossary,owner,k,v);
                    if(sentence!=null && Valid(v,sentence,catalogue:true)){
                        ready.Enqueue((e,sentence));dictionary++;patternCount++;continue;
                    }
                    bool isName=items.IsName(k);
                    string known=isName?items.Name(v):items.IsTip(k)?items.Tooltip(v):
                        k.Contains(".NPCs.",StringComparison.Ordinal)&&k.EndsWith(".DisplayName",StringComparison.Ordinal)?catalog.NpcName(v):null;
                    if(known!=null && Valid(v,known)){ready.Enqueue((e,known));dictionary++;patternCount++;continue;}
                    // Handle non-standard display keys like a normal item for naming purposes only.
                    var alternate=isName && !KoreanCatalog.ItemKey(k)?GameTerms.Translate("Mods."+owner+".Items.Item.DisplayName",v):null;
                    var term=alternate ?? SettingsTerms.Translate(k,v) ?? InterfaceTerms.Translate(k,v) ?? GameTerms.Translate(k,v) ?? ContextKorean.Label(k,v) ?? Phrasebook.Whole(k,v);
                    if(Valid(v,term)){ready.Enqueue((e,term));dictionary++;continue;}
                    if(GameTerms.KeepName(k,v) && CommonLines.Find(v)==null){retained++;continue;}
                }
                needsModel=false;
                string direct=rules.Run(v);
                if(!needsModel) {
                    direct=Resolve(k,v,direct);
                    if(Valid(v,direct)){ready.Enqueue((e,direct));dictionary++;}
                    else retained++;
                    continue;
                }
                if(cache.TryGetValue(id,out var done)) {
                    if(done==""){retained++;continue;}
                    if(Valid(v,done)){ready.Enqueue((e,Resolve(k,v,done)));reused++;continue;}
                }
                if(!pending.TryGetValue(v,out var list))pending[v]=list=new();
                bool fresh=(priority.TryGetValue(k,out var urgent)&&urgent==id)||
                    (seen.Count!=0&&(!seen.TryGetValue(k,out var old)||old!=id));
                var job=new Job(e,id,owner,fresh);
                if(list.Count>0 && Priority(k)<Priority(list[0].Item.Key))list.Insert(0,job);
                else list.Add(job);
            }
            left=pending.Values.Sum(x=>x.Count);
            int queued=left;
            void Report()=>Write("progress.json",new{language=lang,queued,workers=concurrency,shortcut,seconds=elapsed.ElapsedMilliseconds/1000.0,appliedAtLastSample=applied,accepted=coreApplied+dictionary+custom+reused+produced,left,coreApplied,coreSkipped,dictionary,patternCount,repaired,personal=custom,reused,existing=kept,computed,produced,declined,retained,note});
            Mod.Logger.Info($"Offline {lang}: dictionary={dictionary}, custom={custom}, cached={reused}, existing={kept}, pending={left}, unique={pending.Count}");
            if(!auto||left==0){if(auto)Write("seen.json",current);note=lang=="ko"?(auto?"저장된 번역 적용":"자동 번역 꺼짐"):(auto?"Done":"Cache only");Report();return;}
            // Prioritize newly added content and UI; alternate mods so a large pack never monopolizes the queue.
            static int Priority(string k)=>k.Contains(".UI.")||k.Contains(".HelpUI.")||k.Contains(".RecipeCatalogue")?0:
                k.EndsWith(".SolynHandwrittenNoteFarewellText")?1:k.EndsWith(".Label")?2:k.EndsWith(".Tooltip")?3:k.EndsWith(".DisplayName")?5:4;
            var order=pending.Values.GroupBy(g=>g[0].ModName)
                .SelectMany(m=>m.OrderBy(g=>g.Any(j=>j.New)?0:1).ThenBy(g=>Priority(g[0].Item.Key)).ThenBy(g=>g[0].Item.Key,StringComparer.Ordinal)
                    .Select((g,i)=>(Group:g,Rank:i)))
                .OrderBy(x=>x.Group.Any(j=>j.New)?0:1).ThenBy(x=>Priority(x.Group[0].Item.Key)).ThenBy(x=>x.Rank)
                .ToList();
            note=lang=="ko"?"번역 모델 준비 중":"Loading model";Report();
            using var run=CancellationTokenSource.CreateLinkedTokenSource(ct);
            var token=run.Token;
            // 모델 계산 사이에만 대기한다. 메인 스레드에서는 기다리지 않는다.
            Action MakePace(){
                long epoch=Stopwatch.GetTimestamp();
                return ()=>{
                    if(!inWorld || speed==PlaySpeed.Full){epoch=Stopwatch.GetTimestamp();return;}
                    if(speed==PlaySpeed.MenuOnly) {
                        while(inWorld && !token.WaitHandle.WaitOne(125)) {}
                        token.ThrowIfCancellationRequested();
                        epoch=Stopwatch.GetTimestamp();
                        return;
                    }
                    var active=Stopwatch.GetElapsedTime(epoch).TotalMilliseconds;
                    if(active<2)return;
                    if(token.WaitHandle.WaitOne(Math.Min(100,(int)Math.Ceiling(active*9))))token.ThrowIfCancellationRequested();
                    epoch=Stopwatch.GetTimestamp();
                };
            }
            var pace=MakePace();
            pace();
            var primary=new OfflineModel(Mod,lang,token,pace,inWorld?1:concurrency);
            int slots=Math.Min(concurrency,Math.Max(1,(order.Count+7)/8));
            var models=new List<OfflineModel>{primary};
            for(int i=1;i<slots;i++){
                try {models.Add(primary.Fork(MakePace()));}
                catch(OutOfMemoryException){break;}
            }
            Mod.Logger.Info($"Local {lang} model ready. Workers: {models.Count}.");
            var phrases=new ConcurrentDictionary<string,Lazy<string>>(StringComparer.Ordinal);
            using var activeModel=new ThreadLocal<OfflineModel>();
            var writerGate=new object();
            var worldGate=new object();
            using var output=new StreamWriter(new FileStream(file,FileMode.Append,FileAccess.Write,FileShare.Read),new UTF8Encoding(false));
            output.WriteLine();
            Write("priority.json",pending.Values.SelectMany(v=>v).Where(j=>j.New).ToDictionary(j=>j.Item.Key,j=>j.Id));
            Write("seen.json",current);
            note=lang=="ko"?"오프라인 번역 중":"Translating";
            var time=Stopwatch.StartNew();
            int cursor=-1;
            Exception failure=null;
            void Work(int slot){
                try{
                    activeModel.Value=models[slot];
                    var engine=new TranslateText(lang,s=>{
                        token.ThrowIfCancellationRequested();
                        // 같은 문장이 여러 열에 등장해도 번역과 형태 검사 결과를 재활용한다.
                        var phrase=phrases.GetOrAdd(s,key=>new Lazy<string>(()=>{
                            if(bank!=null && bank.Find(key,out string fast))return fast;
                            Interlocked.Increment(ref computed);
                            return activeModel.Value.Translate(key);
                        },LazyThreadSafetyMode.ExecutionAndPublication));
                        // 이미 시작한 문장의 다음 구절부터 월드에서 직렬 처리한다.
                        // 잠금은 Lazy 계산 밖에 두므로 같은 구절을 기다려도 교착되지 않는다.
                        if(!inWorld || phrase.IsValueCreated)return phrase.Value;
                        lock(worldGate){
                            token.ThrowIfCancellationRequested();
                            return phrase.Value;
                        }
                    });
                    while(!token.IsCancellationRequested){
                        // 다른 작업자가 시작한 문장까지만 처리하고 월드에서는 한 작업자만 유지한다.
                        if(slot!=0 && inWorld){
                            if(Volatile.Read(ref cursor)>=order.Count-1)return;
                            if(token.WaitHandle.WaitOne(150))return;
                            continue;
                        }
                        int index=Interlocked.Increment(ref cursor);
                        if(index>=order.Count)break;
                        var list=order[index].Group;
                        string text=list[0].Item.Text;
                        var result=engine.Run(text);
                        bool accept=Valid(text,result);
                        lock(writerGate){
                            token.ThrowIfCancellationRequested();
                            foreach(var j in list) {
                                output.WriteLine(JsonSerializer.Serialize(new[]{j.Id,accept?result:""}));
                                if(accept){ready.Enqueue((j.Item,Resolve(j.Item.Key,text,result)));produced++;}
                                else declined++;
                            }
                            left-=list.Count;
                            if(time.ElapsedMilliseconds>1500){output.Flush();Report();time.Restart();}
                        }
                    }
                }catch(OperationCanceledException) when(token.IsCancellationRequested) {}
                catch(Exception e){Interlocked.CompareExchange(ref failure,e,null);run.Cancel();}
            }
            var threads=new List<Thread>();
            try {
                for(int i=1;i<models.Count;i++){
                    int slot=i;
                    var thread=new Thread(()=>Work(slot)){Name="Haneul menu "+slot,IsBackground=true,Priority=ThreadPriority.BelowNormal};
                    thread.Start();threads.Add(thread);
                }
                Work(0);
            } finally {
                if(Volatile.Read(ref cursor)<order.Count-1)run.Cancel();
                foreach(var thread in threads)thread.Join();
            }
            ct.ThrowIfCancellationRequested();
            if(failure!=null)throw failure;
            output.Flush();
            note=lang=="ko"?$"완료 · 번역 대상 중 원문 유지 {declined+retained:N0}":"Done";Report();
        } catch(OperationCanceledException){} catch(Exception e) {
            note="Original text retained";
            if(!ct.IsCancellationRequested){ Mod.Logger.Warn("Offline fallback: "+e);Write("last-error.json",new{error=e.GetType().Name}); }
        }
    }
}



