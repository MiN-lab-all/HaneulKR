using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static WordBridge.SourceRules;

namespace WordBridge;

// Only immutable localization snapshots and read-only rules may enter this stage.
// Classification and text lookup are parallel. Disk, output, priority, name hashes
// and counters are committed in the original order on the session thread.
internal readonly record struct PlannedEntry(
    Entry Item,Decision Result,string Id,string Owner,int Role,bool NeedsModel,int Hints);

internal sealed class TranslationPlan
{
    const int Batch=1536;
    readonly ILanguageProfile profile;
    readonly IPhraseIndex index;
    readonly Func<int> capacity;

    internal TranslationPlan(ILanguageProfile profile,IPhraseIndex index,Func<int> capacity)
    {
        this.profile=profile;this.index=index;this.capacity=capacity;
    }

    sealed class Reader
    {
        readonly ILanguageProfile profile;
        readonly IPhraseIndex index;
        readonly ITextTranslator scan;
        bool needs;
        int hits;
        public Reader(ILanguageProfile profile,IPhraseIndex index)
        {
            this.profile=profile;this.index=index;
            scan=profile.CreateTranslator(Probe);
        }
        string Probe(ModelInput input)
        {
            if(index!=null && index.Find(input,out string answer)){hits++;return answer;}
            needs=true;
            return null;
        }
        internal PlannedEntry Prepare(Entry item)
        {
            var k=item.Key;var v=item.Text;
            if(string.IsNullOrWhiteSpace(v)||v.Length>4096||k==v||string.IsNullOrEmpty(k)||k.Length>240||
                Ignore.Contains(k)||k.StartsWith("Mods.WordBridge.",StringComparison.Ordinal))return default;
            string owner=null;
            if(k.StartsWith("Mods.",StringComparison.Ordinal)&&!k.StartsWith("Mods.ModLoader.",StringComparison.Ordinal)){
                int end=k.IndexOf('.',5);
                if(end<=5)return default;
                owner=k[5..end];
            }
            string id=Id(k,v);
            var rules=profile.Rules;
            for(int i=0;i<rules.Count;i++){
                var result=rules[i](item,id,owner);
                if(result.Kind==Resolution.Continue)continue;
                if(result.Kind==Resolution.Translate)break;
                return new(item,result,id,owner,0,false,0);
            }
            if(owner==null)return default;
            int role=profile.Classify(item);
            needs=false;hits=0;
            // A complete vetted phrase hit should keep its original sentence.
            // Only request a newly protected prompt on a miss.
            if(index!=null && scan.HasBindings(item)){
                string saved=scan.Translate(v,role,owner);
                if(!needs && !string.IsNullOrWhiteSpace(saved))
                    return new(item,new(Resolution.Translate,saved),id,owner,role,false,hits);
                needs=false;hits=0;
            }
            var draft=scan.Translate(item,role,owner);
            return new(item,new(Resolution.Translate,draft),id,owner,role,needs,hits);
        }
    }
    internal void Visit(IEnumerable<Entry> items,Action<PlannedEntry> commit,CancellationToken ct)
    {
        var single=new Reader(profile,index);
        // Decoders and third-party profiles are single-threaded by default. Only
        // the game composition root opts in after freezing all mod-specific data.
        if(capacity==null || capacity()<=1){
            foreach(var item in items){ct.ThrowIfCancellationRequested();commit(single.Prepare(item));}
            return;
        }
        using var workers=new ThreadLocal<Reader>(()=>new Reader(profile,index));
        var results=new PlannedEntry[Batch];
        var options=new ParallelOptions{CancellationToken=ct};
        foreach(var pack in items.Chunk(Batch)){
            ct.ThrowIfCancellationRequested();
            int slots=Math.Clamp(capacity(),1,4);
            if(slots==1 || pack.Length<128){
                foreach(var item in pack){ct.ThrowIfCancellationRequested();commit(single.Prepare(item));}
                continue;
            }
            options.MaxDegreeOfParallelism=slots;
            Parallel.For(0,pack.Length,options,i=>{
                ct.ThrowIfCancellationRequested();
                results[i]=workers.Value.Prepare(pack[i]);
            });
            for(int i=0;i<pack.Length;i++){
                ct.ThrowIfCancellationRequested();
                commit(results[i]);
            }
        }
    }
}
