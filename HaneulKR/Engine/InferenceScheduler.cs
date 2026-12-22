using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

namespace HaneulKR;

// Pacing is independent of inference. MenuOnly parks in-world, Eco yields about
// nine milliseconds per millisecond of work. Nothing on the game thread waits.
internal sealed class PlayPacing
{
    readonly Func<bool> playing;
    readonly Func<bool> pause;
    readonly bool throttle;
    internal bool InWorld=>playing();
    internal PlayPacing(Func<bool> playing,Func<bool> pause,bool throttle)
    {
        this.playing=playing;this.pause=pause;this.throttle=throttle;
    }
    internal Action NewClock(CancellationToken token)
    {
        long epoch=Stopwatch.GetTimestamp();
        return ()=>{
            token.ThrowIfCancellationRequested();
            if(!InWorld){epoch=Stopwatch.GetTimestamp();return;}
            if(pause()){
                while(InWorld && !token.WaitHandle.WaitOne(125)){}
                token.ThrowIfCancellationRequested();
                epoch=Stopwatch.GetTimestamp();
                return;
            }
            if(!throttle)return;
            double active=Stopwatch.GetElapsedTime(epoch).TotalMilliseconds;
            if(active<2)return;
            if(token.WaitHandle.WaitOne(Math.Min(100,(int)Math.Ceiling(active*9))))token.ThrowIfCancellationRequested();
            epoch=Stopwatch.GetTimestamp();
        };
    }
}

internal sealed class InferenceScheduler
{
    readonly IDecoderFactory factory;
    readonly IPhraseIndex index;
    readonly PlayPacing pace;
    readonly ILanguageProfile profile;
    int computed;
    internal int Computed=>Volatile.Read(ref computed);
    internal int Voiced=>(factory as ISpeechMetrics)?.Voiced??0;
    internal int Selected=>(factory as ISpeechMetrics)?.Selected??0;
    internal int Attempts=>(factory as IRetryMetrics)?.Attempts??0;
    internal int Recovered=>(factory as IRetryMetrics)?.Recovered??0;
    internal InferenceScheduler(IDecoderFactory factory,IPhraseIndex index,PlayPacing pace,ILanguageProfile profile)
    {
        this.factory=factory; this.index=index; this.pace=pace; this.profile=profile;
    }

    internal void Run(IReadOnlyList<List<Job>> order,int concurrency,Action<int> started,
        Action<List<Job>,string,bool> completed,CancellationToken ct)
    {
        if(order.Count==0)return;
        ct.ThrowIfCancellationRequested();
        using var run=CancellationTokenSource.CreateLinkedTokenSource(ct);
        var token=run.Token;
        int slots=Math.Min(concurrency,Math.Max(1,(order.Count+7)/8));
        var workers=factory.Open(slots,pace.InWorld?1:concurrency,()=>pace.NewClock(token),token);
        token.ThrowIfCancellationRequested();
        if(workers.Count==0 || workers.Count>slots)throw new InvalidOperationException("Invalid decoder pool size.");
        started(workers.Count);
        var phrases=new ConcurrentDictionary<ModelInput,Lazy<string>>();
        using var active=new ThreadLocal<ITextDecoder>();
        var writerGate=new object();
        var worldGate=new object();
        int cursor=-1;
        Exception failure=null;
        string Decode(ModelInput input)
        {
            token.ThrowIfCancellationRequested();
            // Lazy may be evaluated by a different worker than the thread that inserted
            // it. Always use the evaluating thread's private scratch buffers.
            var phrase=phrases.GetOrAdd(input,key=>new Lazy<string>(()=>{
                if(index!=null && index.Find(key,out string accelerated))return accelerated;
                Interlocked.Increment(ref computed);
                return active.Value.Decode(key);
            },LazyThreadSafetyMode.ExecutionAndPublication));
            if(!pace.InWorld || phrase.IsValueCreated)return phrase.Value;
            lock(worldGate){
                token.ThrowIfCancellationRequested();
                return phrase.Value;
            }
        }
        void Work(int slot)
        {
            try {
                active.Value=workers[slot];
                bool unresolved=false;
                var translator=profile.CreateTranslator(input=>{
                    var result=Decode(input);
                    if(string.IsNullOrWhiteSpace(result))unresolved=true;
                    return result;
                });
                while(!token.IsCancellationRequested){
                    if(slot!=0 && pace.InWorld){
                        if(Volatile.Read(ref cursor)>=order.Count-1 || token.WaitHandle.WaitOne(150))return;
                        continue;
                    }
                    int n=Interlocked.Increment(ref cursor);
                    if(n>=order.Count)return;
                    var list=order[n];
                    var first=list[0];
                    unresolved=false;
                    var result=translator.Translate(first.Item.Text,first.Role,first.ModName);
                    lock(writerGate){
                        token.ThrowIfCancellationRequested();
                        completed(list,result,!unresolved);
                    }
                }
            }catch(OperationCanceledException) when(token.IsCancellationRequested){}
            catch(Exception error){Interlocked.CompareExchange(ref failure,error,null);run.Cancel();}
        }
        var threads=new List<Thread>();
        try {
            for(int i=1;i<workers.Count;i++){
                int slot=i;
                var worker=new Thread(()=>Work(slot)){
                    Name="MiN Auto Translator menu "+slot,IsBackground=true,Priority=ThreadPriority.BelowNormal
                };
                worker.Start();
                threads.Add(worker);
            }
            Work(0);
        } finally {
            if(Volatile.Read(ref cursor)<order.Count-1)run.Cancel();
            foreach(var t in threads)t.Join();
        }
        ct.ThrowIfCancellationRequested();
        if(failure!=null)throw new InvalidOperationException("Local inference failed.",failure);
    }
}
