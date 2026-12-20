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
public sealed class Hangul : ModSystem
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
    bool dirty;
    public string Status=>lang=="ko"?$"하늘 · 적용 {applied:N0} · 대기 {left:N0} · {note}":$"Haneul [{lang}] · {applied:N0} applied · {left:N0} pending · {note}";
    static string Id(string k,string v)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(k+"\n"+v)));
    bool Valid(string a,string b,bool personal=false) {
        if(string.IsNullOrWhiteSpace(b)||b==a||b.Length>Math.Max(180,a.Length*3)||b.Contains("{$")||Unsafe.IsMatch(TextTokens.ClearFormatting(b)))return false;
        if((a.Contains('\r')||b.Contains('\r')) && !Patterns.Matches(a,@"\r\n|\n|\r").Select(m=>m.Value).SequenceEqual(Patterns.Matches(b,@"\r\n|\n|\r").Select(m=>m.Value)))return false;
        if(Operations.IsMatch(a)&&!Operations.Matches(a).Select(m=>m.Value.Trim()).SequenceEqual(Operations.Matches(b).Select(m=>m.Value.Trim())))return false;
        if(a.Contains('\t') && a.Count(c=>c=='\t')!=b.Count(c=>c=='\t'))return false;
        if(lang=="ko" && !personal && Patterns.IsMatch(a,@"\b(?:press|hold|tap|release|click|holding|pressing|held|key|mouse|down)\b",RegexOptions.IgnoreCase)){
            foreach(var k in new[]{"Shift","Ctrl","Alt","LMB","RMB","Tab","Esc","Spacebar"}){
                if(a.Contains(k,StringComparison.Ordinal)&&Patterns.IsMatch(a,@"\b"+k+@"\b")&&!b.Contains(k,StringComparison.Ordinal) && !b.Contains(k.ToUpperInvariant(),StringComparison.Ordinal) && !(k=="RMB"&&b.Contains("우클릭")) && !(k=="LMB"&&b.Contains("좌클릭")))return false;
            }
        }
        bool script=lang switch{
            "ko"=>Korean.IsMatch(b),"ja"=>Patterns.IsMatch(b,@"[\u3040-\u30ff\u3400-\u9fff]"),"zh"=>Patterns.IsMatch(b,@"[\u3400-\u9fff]"),
            "ru"=>Patterns.IsMatch(b,@"[\u0400-\u052f]"),_=>Patterns.IsMatch(b,@"[a-zA-Z\u00c0-\u024f]")
        };
        if(!script)return false;
        IEnumerable<string> Numbers(string s)=>Number.Matches(Format.Replace(s," ")).Select(m=>m.Value);
        IEnumerable<string> Tags(string s)=>Format.Matches(s).Select(m=>m.Value).Where(v=>!personal||v!="\n");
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
        if(!launched || refresh || !ready.IsEmpty || dirty) PostUpdateInput();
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
                if(t.Ref.Value!=t.Text||Language.ActiveCulture.Name!="en-US")continue;
                try { Set(t.Ref,item.Value);owned[t.Ref]=(t.Text,item.Value);applied++;dirty=true; }
                catch { continue; }
                if((i&15)==15 && Stopwatch.GetElapsedTime(begin).TotalMilliseconds>=0.65)break;
            }
            if(dirty && Stopwatch.GetElapsedTime(lastRefresh).TotalSeconds>=3) {
                lastRefresh=Stopwatch.GetTimestamp();dirty=false;
                try { Rebind?.Invoke(LanguageManager.Instance,null); } catch { }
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
        var texts=Language.FindAll((k,v)=>hasPersonal||k.StartsWith("Mods.",StringComparison.Ordinal));
        var entries=new Entry[texts.Length];
        for(int i=0;i<texts.Length;i++)entries[i]=new(texts[i],texts[i].Key,texts[i].Value);
        cancel=new CancellationTokenSource();
        var ct=cancel.Token;
        worker=new Thread(()=>Process(entries,available,auto,hasPersonal,ct)) {
            IsBackground=true,Name="Haneul offline",Priority=ThreadPriority.BelowNormal
        };
        worker.Start();
    }
    void Restore() {
        ready.Clear();
        foreach(var (t,pair) in owned)try{if(t.Value==pair.After)Set(t,pair.Before);}catch{}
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
    void Process(Entry[] entries,HashSet<string> mods,bool auto,bool personal,CancellationToken ct) {
        try {
            var elapsed=Stopwatch.StartNew();
            Patterns.SetInputSize(entries.Length);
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
            var bank=lang=="ko" ? new ModelHints(Mod) : null;
            var glossary=lang=="ko"?new TooltipContext():null;
            if(glossary!=null)foreach(var name in entries){
                ct.ThrowIfCancellationRequested();
                if(!name.Key.EndsWith(".DisplayName",StringComparison.Ordinal))continue;
                glossary.Add(name.Key,name.Text,k=> {
                    var hash=Id(k,name.Text);
                    return Corrections.Map.GetValueOrDefault(hash)??Revisions.Map.GetValueOrDefault(hash)??overrides.GetValueOrDefault(hash);
                });
            }
            string Resolve(string key,string raw,string result){
                if(glossary==null || result==null)return result;
                string named=glossary.Resolve(key,raw,result);
                return named!=result && Valid(raw,named)?named:result;
            }
            bool needsModel=false;
            var rules=new TranslateText(lang,s=>{if(bank!=null && bank.Find(s,out string fast)){shortcut++;return fast;}needsModel=true;return null;});
            foreach(var e in entries) {
                ct.ThrowIfCancellationRequested();
                var k=e.Key;var v=e.Text;
                if(string.IsNullOrWhiteSpace(v)||v.Length>4096||k==v||k.Length>240||Ignore.Contains(k)||k.StartsWith("Mods.HaneulKR."))continue;
                if(HexValue.IsMatch(v) && (HexKey.IsMatch(k)||v.TrimStart().StartsWith('#')||v.Length>=6&&v.Any(char.IsAsciiDigit)) || StandaloneId.IsMatch(v)){kept++;continue;}
                // Only allow an exact key and source hash for curated mixed-language
                // labels. Native translations by the mod or another pack are preserved.
                if(lang=="ko" && (k.StartsWith("Mods.ImproveGame.Configs.",StringComparison.Ordinal) ||
                    k.StartsWith("Mods.AlchemistNPCLite.Items.",StringComparison.Ordinal)) && Foreign.IsMatch(v)
                    && !Korean.IsMatch(v) && SafeKey.IsMatch(k) && !Unsafe.IsMatch(TextTokens.ClearFormatting(v))
                    && Corrections.Map.TryGetValue(Id(k,v),out var fixedLabel) && Valid(v,fixedLabel)){
                    ready.Enqueue((e,fixedLabel)); dictionary++;continue;
                }
                if(Foreign.IsMatch(v)){kept++;continue;}
                bool mod=k.StartsWith("Mods.",StringComparison.Ordinal)&&!k.StartsWith("Mods.ModLoader.");
                if(!mod&&overrides.Count==0)continue;
                if(mod&&!SafeKey.IsMatch(k))continue;
                if(Unsafe.IsMatch(TextTokens.ClearFormatting(v))||v.Contains("{$")||v.TrimStart().StartsWith('/')||!Latin.IsMatch(Format.Replace(v,"")))continue;
                string id=Id(k,v);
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
                    var term=SettingsTerms.Translate(k,v) ?? InterfaceTerms.Translate(k,v) ?? GameTerms.Translate(k,v) ?? ContextKorean.Label(k,v) ?? Phrasebook.Whole(k,v);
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
            void Report()=>Write("progress.json",new{language=lang,queued,workers=concurrency,shortcut,seconds=elapsed.ElapsedMilliseconds/1000.0,appliedAtLastSample=applied,accepted=dictionary+custom+reused+produced,left,dictionary,personal=custom,reused,existing=kept,computed,produced,declined,retained,note});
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



