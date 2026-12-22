using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace WordBridge;

internal static class BaseLocalization
{
    readonly record struct Checked(Entry Item,string Value,bool Custom,bool Rejected);

    // Only the immutable catalogue and validation rules may run on readers.
    // The calling thread commits in order, publishing menu labels first.
    internal static (int Applied,int Skipped,int Personal) Apply(Entry[] entries,KoreanCatalog catalog,
        Dictionary<string,string> preferences,SessionOutput output,ITranslationCheck check,CancellationToken ct,
        Func<int> capacity=null)
    {
        int applied=0,skipped=0,custom=0;
        Checked Read(Entry item)
        {
            ct.ThrowIfCancellationRequested();
            string id=SourceRules.Id(item.Key,item.Text);
            if(preferences.Count!=0 && preferences.TryGetValue(id,out var user) &&
                check.Accept(item.Text,user,Origin.Personal))return new(item,user,true,false);
            string translated=catalog.Match(id);
            if(translated==null)return default;
            return check.Accept(item.Text,translated,Origin.Reviewed)
                ?new(item,translated,false,false):new(item,null,false,true);
        }
        void Commit(Checked row)
        {
            if(row.Rejected){skipped++;return;}
            if(row.Value==null)return;
            output.Submit(row.Item,row.Value);
            if(row.Custom)custom++;else applied++;
        }

        const int Batch=1536;
        Checked[] buffer=null;
        int n=0;
        void Flush()
        {
            if(n==0)return;
            int slots=Math.Clamp(capacity?.Invoke()??1,1,4);
            if(slots==1 || n<128){
                for(int i=0;i<n;i++)Commit(Read(buffer[i].Item));
            }else{
                Parallel.For(0,n,new ParallelOptions{CancellationToken=ct,MaxDegreeOfParallelism=slots},
                    i=>buffer[i]=Read(buffer[i].Item));
                for(int i=0;i<n;i++){ct.ThrowIfCancellationRequested();Commit(buffer[i]);}
            }
            n=0;
        }

        for(int pass=0;pass<2;pass++){
            foreach(var item in entries){
                var key=item.Key;
                if(!KoreanCatalog.Core(key) || (pass==0)!=KoreanCatalog.Menu(key) || string.IsNullOrWhiteSpace(item.Text))continue;
                if(pass==0 || capacity==null){Commit(Read(item));continue;}
                if(n==0)ct.ThrowIfCancellationRequested();
                buffer??=new Checked[Batch];
                buffer[n++]=new(item,null,false,false);
                if(n==Batch)Flush();
            }
        }
        Flush();
        output.Info($"Korean base UI and items: {applied} accepted, {skipped} failed validation.");
        return (applied,skipped,custom);
    }
}
