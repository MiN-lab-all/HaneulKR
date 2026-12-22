using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Terraria.ModLoader;

namespace HaneulKR;

// Composition root for the real client. A different runtime, store or rule
// profile only needs to satisfy the small contracts in Engine/Contracts.cs.
internal sealed class TranslationFactory
{
    readonly Mod mod;
    readonly string folder;
    readonly RunOptions options;
    readonly SessionOutput output;
    readonly PlayPacing pace;
    internal TranslationFactory(Mod mod,string folder,RunOptions options,SessionOutput output,PlayPacing pace)
    {
        this.mod=mod; this.folder=folder; this.options=options; this.output=output; this.pace=pace;
    }
    internal void Run(Entry[] entries,HashSet<string> mods,List<string> moddedItems,HashSet<string> unsupported,CancellationToken ct)
    {
        ISessionFiles files=null;
        try {
            var elapsed=Stopwatch.StartNew();
            string lang=options.Language;
            bool ko=lang=="ko";
            Patterns.SetInputSize(entries.Count(e=>e.Key.StartsWith("Mods.",StringComparison.Ordinal)));
            files=new SessionFiles(folder,output.Warn,ct);
            output.Status(ko?"사전 및 저장된 번역 적용 중":"Loading translations");
            var preferences=options.Personal?files.Read("personal.json"):new Dictionary<string,string>();
            var check=new TranslationCheck(lang);
            var catalog=ko?new KoreanCatalog(mod):null;
            int applied=0,skipped=0,custom=0;
            if(options.BaseGame && ko){
                (applied,skipped,custom)=BaseLocalization.Apply(entries,catalog,preferences,output,check,ct,
                    ()=>pace.InWorld?1:Math.Min(2,options.Workers));
                if(!options.Personal && entries.All(e=>!e.Key.StartsWith("Mods.",StringComparison.Ordinal)||
                    e.Key.StartsWith("Mods.ModLoader.",StringComparison.Ordinal)||e.Key.StartsWith("Mods.HaneulKR.",StringComparison.Ordinal))){
                    const string note="메뉴 및 본편 번역 적용";
                    output.Status(note);
                    files.Write("progress.json",new{language=lang,queued=0,seconds=elapsed.Elapsed.TotalSeconds,accepted=applied+custom,
                        left=0,coreApplied=applied,coreSkipped=skipped,personal=custom,computed=0,note});
                    return;
                }
            }
            // Identity of the quantized model is part of the cache name.
            // No 0.7.1 answers are read, overwritten or removed during the upgrade.
            string name=ko?"translations-v5-"+Manifest.Files["opus-layers"].Digest[..12]+".jsonl":"translations-v2.jsonl";
            var memory=new ResilientMemory(new FileTranslationMemory(folder,name),output.Warn);
            var bank=ko?new ModelHints(mod):null;
            var items=ko?new ItemLanguage(catalog,moddedItems):null;
            var common=new CommonRules(lang,check,preferences,mods,ResidentNames.NameSource,
                k=>items?.IsName(k)??KoreanCatalog.ItemKey(k));
            var korean=ko?new KoreanRules(check,catalog,items,unsupported,entries,preferences,ct):null;
            var profile=new LanguageProfile(lang,common,korean);
            var pool=new EmbeddedDecoders(mod,lang);
            var scheduler=new InferenceScheduler(pool,bank,pace,profile);
            // Restrict extra menu workers to large, read-only batches. Stop
            // scheduling parallel batches immediately on entering a world.
            int maxReaders=ko && entries.Length>=26000
                ? Math.Min(options.Workers,Math.Clamp(Environment.ProcessorCount/4,1,4)) : 1;
            var session=new TranslationSession(options,output,files,memory,check,profile,bank,
                scheduler,elapsed,ct,applied,skipped,custom,()=>pace.InWorld?1:maxReaders);
            session.Run(options.BaseGame && ko?entries.Where(e=>!KoreanCatalog.Core(e.Key)):entries);
        }catch(OperationCanceledException) when(ct.IsCancellationRequested){}
        catch(Exception error){
            output.Status("Original text retained");
            if(!ct.IsCancellationRequested){
                output.Warn("Offline fallback: "+error);
                files?.Write("last-error.json",new{error=error.GetType().Name});
            }
        }
    }
}
