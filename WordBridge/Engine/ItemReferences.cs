using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;

namespace WordBridge;

// Session-local join of translations and the actual item table. Reading the
// plans from parallel translators is safe: only the serialized commit path
// touches Visible, pending and counters. No per-frame scans or file access.
internal sealed class ItemReferences
{
    readonly ItemNameIndex index;
    readonly ItemReferenceScanner scanner;
    readonly ItemKeys live;
    readonly Dictionary<string,ItemPhrases> plans=new(StringComparer.Ordinal);
    readonly Dictionary<string,string> personal;
    readonly List<(Entry Entry,string Text,ItemPhrases Plan)> pending=new();
    readonly SessionOutput output;
    readonly ITranslationCheck check;
    int changed,skipped,unresolved;
    internal int Changed=>changed;
    internal int Rejected=>skipped;
    internal int AmbiguousOrUnavailable=>unresolved;
    internal int Matched=>plans.Count;
    internal ItemReferences(Entry[] entries,ItemKeys keys,ItemLanguage items,Stream review,
        Dictionary<string,string> personal,SessionOutput output,ITranslationCheck check,CancellationToken token,int slots=1)
    {
        this.personal=personal;this.output=output;this.check=check;
        var clock=Stopwatch.StartNew();
        index=new(entries,keys,items);
        live=keys;
        scanner=new ItemReferenceScanner(index,entries);
        var edits=new ItemReferenceReview(review,index);
        long labelsMs=clock.ElapsedMilliseconds;
        ItemPhrases Match(Entry e){
            if(e.Text is not { Length:>=2 and <=4096 } || string.IsNullOrEmpty(e.Key) || index.ByKey.ContainsKey(e.Key))return null;
            var mentions=scanner.Find(e);
            var fixes=edits.Find(e);
            var direct=index.PlacedItem(e);
            if(direct==null && mentions is {Count:1} && mentions[0].Text==e.Text && mentions[0].Candidates.Length==1)
                direct=mentions[0].Candidates[0];
            return mentions!=null||fixes!=null||direct!=null?new ItemPhrases(mentions,fixes){Direct=direct}:null;
        }
        if(slots>1 && entries.Length>=26000){
            // Only immutable strings, label IDs and regular expressions are
            // read in parallel. Publish the completed plans in stable order.
            var found=new ItemPhrases[entries.Length];
            Parallel.For(0,entries.Length,new ParallelOptions{CancellationToken=token,MaxDegreeOfParallelism=Math.Min(4,slots)},
                i=>found[i]=Match(entries[i]));
            for(int i=0;i<entries.Length;i++)if(found[i]!=null)plans[entries[i].Key]=found[i];
        }else{
            foreach(var e in entries){
                token.ThrowIfCancellationRequested();
                if(Match(e) is ItemPhrases p)plans[e.Key]=p;
            }
        }
        output.Info($"Item reference time: index={labelsMs} ms, scan={clock.ElapsedMilliseconds-labelsMs} ms.");
    }
    internal ItemPhrases Plan(string key)=>plans.GetValueOrDefault(key);
    internal string Scope(string key)
    {
        var plan=Plan(key);
        if(plan?.Binds!=true)return "";
        return "item.2/"+string.Join(",",plan.Words.Select(w=>w.Offset+"."+w.Text.Length+"."+w.Candidates.Length));
    }
    internal void Submit(Entry item,string value)
    {
        if(index.ByKey.TryGetValue(item.Key,out var name))name.Learn(value);
        if(plans.TryGetValue(item.Key,out var plan) &&
            !(personal.Count!=0 && personal.TryGetValue(SourceRules.Id(item.Key,item.Text),out string user) && value==user)){
            if(!plan.Ready()){pending.Add((item,value,plan));return;}
            value=Finish(item,value,plan);
        }
        if(item.Text!=value)output.Submit(item,value);
    }
    string Finish(Entry item,string value,ItemPhrases plan)
    {
        if(!plan.Ready())unresolved++;
        try{
            // A cross-mod homonym can be safe after both labels arrive.
            // Re-render only if every candidate agrees on the visible name.
            if(plan.Words!=null && plan.Words.Any(w=>w.Candidates.Length>1) &&
               plan.Words.TrueForAll(w=>w.Display()!=null) && plan.Document(item.Text,true) is string unified){
                string localized=plan.Render(unified);
                if(localized!=value&&check.Accept(item.Text,localized)){changed++;return localized;}
            }
            string next=plan.Direct?.Visible??plan.Render(value);
            if(value==next)return value;
            if(check.Accept(item.Text,next,Origin.Reviewed)){
                changed++;
                return next;
            }
        }catch(ArgumentException){ /* Unusual third-party markup: retain the validated string. */ }
        skipped++;
        return value;
    }
    internal void Flush(bool final)
    {
        int keep=0;
        for(int i=0;i<pending.Count;i++){
            var p=pending[i];
            if(!final&&!p.Plan.Ready()){pending[keep++]=p;continue;}
            string value=Finish(p.Entry,p.Text,p.Plan);
            if(value!=p.Entry.Text)output.Submit(p.Entry,value);
        }
        if(pending.Count>keep)pending.RemoveRange(keep,pending.Count-keep);
        if(final && live?.ShowDynamic==true)live.Overlay=new RuntimeItemText(index,scanner,check);
        if(final)output.Info($"Item references: names={index.ByKey.Count}, passages={Matched}, aligned={changed}, ambiguousOrUnavailable={unresolved}, invalid={skipped}.");
    }
}
