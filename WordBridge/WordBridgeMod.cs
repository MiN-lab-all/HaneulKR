using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace WordBridge;
public sealed class WordBridgeMod : Mod
{
    public override void Load()
    {
        if (!Main.dedServ && PreviousInstall.Active) Logger.Warn(PreviousInstall.Conflict);
    }
}
public enum PlaySpeed { Eco, MenuOnly, Full }
public enum Destination { Korean, Japanese, Chinese, Spanish, French, German, Italian, Portuguese, Russian, Polish }
public enum KoreanFontChoice { BuiltIn, MalgunGothic }
public sealed class Options : ModConfig
{
    public override ConfigScope Mode=>ConfigScope.ClientSide;
    public override bool Autoload(ref string name)
    {
        if (!base.Autoload(ref name)) return false;
        PreviousInstall.Settings(message => Mod.Logger.Warn(message));
        return true;
    }
    [DefaultValue(Destination.Korean),ReloadRequired] public Destination TargetLanguage=Destination.Korean;
    [DefaultValue(KoreanFontChoice.BuiltIn)] public KoreanFontChoice KoreanFont = KoreanFontChoice.BuiltIn;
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
    public override string Command => "wordbridge";
    public override CommandType Type => CommandType.Chat;
    public override string Description => "말다리 번역 진행 상황 / WordBridge translation status";
    public override void Action(CommandCaller caller, string input, string[] args)
    {
        if (PreviousInstall.Active) { caller.Reply(PreviousInstall.Conflict); return; }
        caller.Reply(ModContent.GetInstance<Hangul>().Status);
    }
}

[Autoload(Side=ModSide.Client)]
public sealed partial class Hangul : ModSystem
{
    public override bool IsLoadingEnabled(Mod mod) => !PreviousInstall.Active;
    internal static string Target=>ModContent.GetInstance<Options>()?.TargetLanguage switch {
        Destination.Japanese=>"ja",Destination.Chinese=>"zh",Destination.Spanish=>"es",Destination.French=>"fr",
        Destination.German=>"de",Destination.Italian=>"it",Destination.Portuguese=>"pt",Destination.Russian=>"ru",
        Destination.Polish=>"pl",_=>"ko"
    };
    static readonly Action<LocalizedText,string> Set=typeof(LocalizedText).GetMethod("SetValue",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public,null,new[]{typeof(string)},null)?.CreateDelegate<Action<LocalizedText,string>>();
    static readonly MethodInfo Rebind=typeof(LanguageManager).GetMethod("RecalculateBoundTextValues",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);


    readonly Dictionary<LocalizedText,(string Before,string After)> owned=new();
    readonly ConcurrentQueue<(Entry Item,string Value)> ready=new();
    static readonly FieldInfo Loading=typeof(ModLoader).GetField("isLoading",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public);
    static bool LoadingNow=>Loading?.GetValue(null) is true;
    volatile bool recipesReady,launched,stopped,refresh;
    volatile int applied,left;
    volatile bool inWorld;
    PlaySpeed speed;
    int concurrency;
    volatile string note="Initializing";
    string lang,folder;
    LocalizedText[] snapshot=Array.Empty<LocalizedText>();
    Thread worker;
    CancellationTokenSource cancel;
    long lastRefresh,lastInput;
    bool dirty,tooltipDirty;
    long lastTooltip;
    bool coreKorean;
    FablesDialogue fables;
    static readonly MethodInfo Invalidate=typeof(Terraria.UI.ItemTooltip).GetMethod("InvalidateTooltips",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic);
    void RefreshTooltips(){
        if(!tooltipDirty)return;
        tooltipDirty=false;lastTooltip=Stopwatch.GetTimestamp();
        try{ Invalidate?.Invoke(null,null); }catch{ }
    }
    public string Status=>lang=="ko"?$"말다리 · 적용 {applied:N0} · 대기 {left:N0} · {note} · 글꼴 {ModContent.GetInstance<HangulFont>()?.FontStatus ?? "게임 내장"}":$"WordBridge [{lang}] · {applied:N0} applied · {left:N0} pending · {note}";
    // 창이 비활성화된 동안 입력 훅이 생략되더라도 첫 메뉴에서 시작한다.
    public override void PostSetupRecipes(){
        if (!Main.dedServ) PreviousInstall.Language(Target, message => Mod.Logger.Warn(message));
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
            int limit=inWorld?320:640;
            for(int i=0;i<limit && ready.TryDequeue(out var item);i++) {
                var t=item.Item;
                if((uint)t.Index>=(uint)snapshot.Length)continue;
                var original=snapshot[t.Index];
                if(original.BoundArgs!=null||original.Value!=t.Text||Language.ActiveCulture.Name!="en-US")continue;
                try { Set(original,item.Value);owned[original]=(t.Text,item.Value);applied++;dirty=true;
                    if(t.Key.Contains("Tooltip",StringComparison.Ordinal)||t.Key.StartsWith("ItemName.",StringComparison.Ordinal))
                        tooltipDirty=true; }
                catch { continue; }
                bool dialogue=fables!=null && t.Key.StartsWith(FablesDialogue.Prefix,StringComparison.Ordinal);
                if(dialogue)fables.Refresh(original);
                if((dialogue || (i&15)==15) && Stopwatch.GetElapsedTime(begin).TotalMilliseconds>=0.65)break;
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
        fables=lang=="ko"?FablesDialogue.Bind(s=>Mod.Logger.Warn(s)):null;
        var options=ModContent.GetInstance<Options>();
        speed=options.DuringPlay;
        int cores=Environment.ProcessorCount;
        int requested=options.MenuWorkers==0?Math.Clamp(cores/2,1,8):options.MenuWorkers;
        concurrency=Math.Clamp(requested,1,Math.Min(8,Math.Max(1,cores-1)));
        if(lang!="ko") concurrency=Math.Min(concurrency,2);
        folder=Path.Combine(Main.SavePath,PreviousInstall.DataFolder,lang);
        bool local=ModContent.GetInstance<Options>().LocalMemory;
        bool auto=ModContent.GetInstance<Options>().AutoTranslate;
        bool hasPersonal=local&&File.Exists(Path.Combine(folder,"personal.json"));
        var available=ModLoader.Mods.Select(m=>m.Name).ToHashSet(StringComparer.Ordinal);
        coreKorean=lang=="ko" && options.BaseGameKorean;
        var texts=snapshot=Language.FindAll((k,v)=>hasPersonal||k.StartsWith("Mods.",StringComparison.Ordinal)||coreKorean&&KoreanCatalog.Core(k));
        var entries=new Entry[texts.Length];
        for(int i=0;i<texts.Length;i++)entries[i]=new(i,texts[i].Key,texts[i].Value);
        // Only read game-owned localization objects on the main thread.
        List<string> moddedItems=null;
        ItemKeys registered=null;
        if(lang=="ko"){
            moddedItems=new();
            registered=new(){ShowDynamic=options.LiteralUI};
            LiveItemCaptions.Session=registered;
            var labels=new List<LocalizedText>();
            for(int i=coreKorean?1:Terraria.ID.ItemID.Count;i<ItemLoader.ItemCount;i++){
                try{
                    var display=Lang.GetItemName(i);
                    if(display==null)continue;
                    if(display.BoundArgs==null){
                        string full=i<Terraria.ID.ItemID.Count?null:ItemLoader.GetItem(i)?.FullName;
                        registered.Add(i,display.Key,full);
                    }
                    if(i<Terraria.ID.ItemID.Count)continue;
                    if(display.BoundArgs is {Length:1})labels.Add(display);
                    string name=display?.Key;
                    if(name!=null&&!KoreanCatalog.ItemKey(name))moddedItems.Add(name);
                }catch{ }
            }
            PrepareCombinations(entries,labels);
        }
        cancel=new CancellationTokenSource();
        var ct=cancel.Token;
        var unsupported=lang=="ko"?KoreanCatalog.UnsupportedEffects():null;
        var settings=new RunOptions(lang,concurrency,auto,hasPersonal,coreKorean);
        var progress=new SessionOutput((item,value)=>ready.Enqueue((item,value)),s=>note=s,
            n=>left=n,()=>applied,s=>Mod.Logger.Info(s),s=>Mod.Logger.Warn(s));
        var pacing=new PlayPacing(()=>inWorld,()=>speed==PlaySpeed.MenuOnly,speed==PlaySpeed.Eco);
        var runner=new TranslationFactory(Mod,folder,settings,progress,pacing){Registered=registered};
        worker=new Thread(()=>runner.Run(entries,available,moddedItems,unsupported,ct)) {
            IsBackground=true,Name="WordBridge offline",Priority=ThreadPriority.BelowNormal
        };
        worker.Start();
    }
    void Restore() {
        LiveItemCaptions.Session=null;
        ready.Clear();
        ReleaseCombinations();
        foreach(var (t,pair) in owned)try{
            if(t.Value!=pair.After)continue;
            Set(t,pair.Before);
            if(!stopped && fables!=null && t.Key.StartsWith(FablesDialogue.Prefix,StringComparison.Ordinal))fables.Refresh(t);
        }catch{}
        fables=null;
        if(owned.Count>0) {
            try{Rebind?.Invoke(LanguageManager.Instance,null);}catch{}
            tooltipDirty=true; RefreshTooltips();
        }
        owned.Clear();snapshot=Array.Empty<LocalizedText>();applied=left=0;lastRefresh=0;dirty=false;
    }
    public override void Unload() {
        Main.OnPostDraw-=OnFrame;
        stopped=true;cancel?.Cancel();worker?.Join(1500);Restore();
    }
}
