using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using static WordBridge.SourceRules;

namespace WordBridge;

// Coordinates one immutable language snapshot. The same validator, context and
// publication path are used for cached, accelerated and newly generated text.
internal sealed class TranslationSession
{
    internal ItemReferences References {get;init;}
    readonly RunOptions options;
    readonly SessionOutput output;
    readonly ISessionFiles files;
    readonly ITranslationMemory memory;
    readonly ITranslationCheck check;
    readonly ILanguageProfile profile;
    readonly TranslationPlan plan;
    readonly InferenceScheduler scheduler;
    readonly Stopwatch elapsed;
    readonly CancellationToken ct;
    readonly Dictionary<string,string> current=new(StringComparer.Ordinal);
    readonly TranslationQueue queue;
    readonly Dictionary<string,string> cache;
    readonly int coreApplied,coreSkipped;
    int dictionary,kept,reused,custom,produced,declined,retained,shortcut,patternCount,repaired,queued,left;
    int partialEnglish,incomplete;
    string note;
    void Submit(Entry item,string value)
    {
        if(KoreanTarget){
            if(item.Key.StartsWith("Mods.",StringComparison.Ordinal))value=LineLayout.Restore(item.Text,value);
            if(LanguageResidue.Candidate(item.Key,value))partialEnglish++;
        }
        output.Submit(item,value);
    }
    string Summary()=> $"처리 종료 · 원문 유지 {declined+retained:N0} · 영문 확인 후보 {partialEnglish:N0}";
    bool KoreanTarget=>options.Language=="ko";

    internal TranslationSession(RunOptions options,SessionOutput output,ISessionFiles files,
        ITranslationMemory memory,ITranslationCheck check,ILanguageProfile profile,IPhraseIndex index,
        InferenceScheduler scheduler,Stopwatch elapsed,CancellationToken ct,int coreApplied,int coreSkipped,int custom,Func<int> capacity=null)
    {
        this.options=options; this.output=output; this.files=files; this.memory=memory;
        this.check=check; this.profile=profile; plan=new TranslationPlan(profile,index,capacity); this.scheduler=scheduler;
        this.elapsed=elapsed; this.ct=ct; this.coreApplied=coreApplied; this.coreSkipped=coreSkipped; this.custom=custom;
        queue=new TranslationQueue(files.Read("seen.json"),files.Read("priority.json"),KoreanTarget);
        cache=memory.Load(ct);
    }

    void Status(string value){note=value;output.Status(value);}
    void Report()
    {
        ct.ThrowIfCancellationRequested();
        files.Write("progress.json",new{
            language=options.Language,queued,workers=options.Workers,shortcut,
            seconds=elapsed.ElapsedMilliseconds/1000.0,appliedAtLastSample=output.Applied(),
            accepted=coreApplied+dictionary+custom+reused+produced,left,coreApplied,coreSkipped,
            dictionary,patternCount,repaired,personal=custom,reused,existing=kept,
            itemPassages=References?.Matched??0,itemAligned=References?.Changed??0,itemRejected=References?.Rejected??0,itemUnresolved=References?.AmbiguousOrUnavailable??0,
            computed=scheduler.Computed,secondPass=scheduler.Attempts,recovered=scheduler.Recovered,voiceTried=scheduler.Voiced,voiceChosen=scheduler.Selected,produced,declined,retained,partialEnglish,incomplete,note
        });
    }
    string Finish(Entry item,string value)
    {
        var answer=profile.Finish(item,value,out var improved);
        if(answer!=value && !check.Accept(item.Text,answer))return value;
        if(improved)repaired++;
        return answer;
    }
    void Commit(PlannedEntry plan)
    {
        var item=plan.Item;
        var result=plan.Result;
        switch(result.Kind){
            case Resolution.Skip:retained++;return;
            case Resolution.Keep:kept++;return;
            case Resolution.BindItem:
                // No decoder or cache needed for a literal item label. Submit
                // only after the referenced item has a valid localized name.
                References.Submit(item,item.Text);
                dictionary++;return;
            case Resolution.Reviewed:
            case Resolution.Pattern:
                if(result.Kind==Resolution.Pattern)patternCount++;
                Submit(item,result.Value);dictionary++;return;
            case Resolution.User:
                // Leave the player's exact spelling, punctuation and spacing untouched.
                if(KoreanTarget && LanguageResidue.Candidate(item.Key,result.Value))partialEnglish++;
                output.Submit(item,result.Value);custom++;return;
            case Resolution.Translate:break;
            default:return;
        }
        var id=plan.Id;var owner=plan.Owner;
        int role=plan.Role;
        var v=item.Text;
        current[item.Key]=id;
        shortcut+=plan.Hints;
        if(!plan.NeedsModel){
            var direct=Finish(item,result.Value);
            if(check.Accept(v,direct)){Submit(item,direct);dictionary++;}
            else retained++;
            return;
        }
        string memoryId=profile.MemoryId(id,role,owner,v);
        string context=References?.Scope(item.Key)??"";
        if(context.Length>0)memoryId=SourceRules.Id(memoryId,context);
        if(cache.TryGetValue(memoryId,out string done)){
            if(done==""){retained++;return;}
            if(check.Accept(v,done)){Submit(item,Finish(item,done));reused++;return;}
        }
        queue.Add(item,id,owner,role,memoryId,context);
    }
    internal void Run(IEnumerable<Entry> entries)
    {
        plan.Visit(entries,Commit,ct);
        ct.ThrowIfCancellationRequested();
        queued=left=queue.Count;
        References?.Flush(!options.AutoTranslate||left==0);
        output.SetPending(left);
        output.Info($"Offline {options.Language}: dictionary={dictionary}, custom={custom}, cached={reused}, existing={kept}, pending={left}, unique={queue.Unique}");
        if(!options.AutoTranslate || left==0){
            if(options.AutoTranslate)files.Write("seen.json",current);
            Status(KoreanTarget?(options.AutoTranslate?Summary():"자동 번역 꺼짐"):(options.AutoTranslate?"Done":"Cache only"));
            Report();
            return;
        }
        Status(KoreanTarget?"번역 모델 준비 중":"Loading model");
        Report();
        var order=queue.Ordered();
        using var writer=memory.Append();
        var time=Stopwatch.StartNew();
        void Started(int count)
        {
            ct.ThrowIfCancellationRequested();
            output.Info($"Local {options.Language} model ready. Workers: {count}.");
            files.Write("priority.json",queue.Urgent());
            files.Write("seen.json",current);
            Status(KoreanTarget?"오프라인 번역 중":"Translating");
            time.Restart();
        }
        void Completed(List<Job> group,string answer,bool resolved)
        {
            bool accept=check.Accept(group[0].Item.Text,answer);
            foreach(var job in group){
                ct.ThrowIfCancellationRequested();
                // Cache a deterministic safety rejection, never a missing model response.
                if(resolved)writer.Record(job.MemoryId,accept?answer:"");
                else incomplete++;
                if(accept){Submit(job.Item,Finish(job.Item,answer));produced++;}
                else declined++;
            }
            left-=group.Count;
            if(left==0)References?.Flush(true);
            output.SetPending(left);
            if(time.ElapsedMilliseconds>1500){writer.Flush();Report();time.Restart();}
        }
        scheduler.Run(order,options.Workers,Started,Completed,ct);
        writer.Flush();
        Status(KoreanTarget?Summary():"Done");
        Report();
    }
}
