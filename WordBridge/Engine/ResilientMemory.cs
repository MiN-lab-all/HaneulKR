using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace WordBridge;

// Disk persistence is optional. An existing game, a read-only location or a
// temporarily locked cache must not turn a successful translation into a failure.
internal sealed class ResilientMemory : ITranslationMemory
{
    readonly ITranslationMemory backing;
    readonly Action<string> warn;
    bool unavailable;
    internal ResilientMemory(ITranslationMemory backing,Action<string> warn)
    {
        this.backing=backing;this.warn=warn;
    }
    static bool IsStorageFailure(Exception error)=>error is IOException or UnauthorizedAccessException or System.Security.SecurityException;
    void Report(Exception error)
    {
        if(unavailable)return;
        unavailable=true;
        warn("Translation cache unavailable, using this session only: "+error.GetType().Name);
    }
    public Dictionary<string,string> Load(CancellationToken token)
    {
        try{return backing.Load(token);}
        catch(Exception e) when(IsStorageFailure(e)){Report(e);return new();}
    }
    public ITranslationJournal Append()=>new LazyWriter(this);

    sealed class LazyWriter : ITranslationJournal
    {
        readonly ResilientMemory owner;
        ITranslationJournal journal;
        internal LazyWriter(ResilientMemory owner)=>this.owner=owner;
        public void Record(string id,string value)
        {
            if(owner.unavailable)return;
            try{
                journal??=owner.backing.Append();
                journal.Record(id,value);
            }catch(Exception e) when(IsStorageFailure(e)){owner.Report(e);}
        }
        public void Flush()
        {
            if(owner.unavailable)return;
            try{journal?.Flush();}
            catch(Exception e) when(IsStorageFailure(e)){owner.Report(e);}
        }
        public void Dispose()
        {
            try{journal?.Dispose();}
            catch(Exception e) when(IsStorageFailure(e)){owner.Report(e);}
        }
    }
}
