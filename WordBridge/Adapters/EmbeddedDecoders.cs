using System;
using System.Collections.Generic;
using System.Threading;
using Terraria.ModLoader;

namespace WordBridge;

// Only this adapter knows how the bundled network shares immutable weights.
// No mutable state (KV caches, scratch buffers) is shared across workers.
internal sealed class EmbeddedDecoders : IDecoderFactory,IRetryMetrics,ISpeechMetrics
{
    readonly Mod mod;
    readonly string language;
    internal EmbeddedDecoders(Mod mod,string language){this.mod=mod;this.language=language;}
    int attempts,recovered,voiced,selected;
    public int Voiced=>Volatile.Read(ref voiced);
    public int Selected=>Volatile.Read(ref selected);
    public int Attempts=>Volatile.Read(ref attempts);
    public int Recovered=>Volatile.Read(ref recovered);
    sealed class Worker : ITextDecoder
    {
        readonly OfflineModel model;
        readonly EmbeddedDecoders session;
        internal Worker(OfflineModel model,EmbeddedDecoders session){this.model=model;this.session=session;}
        public string Decode(ModelInput input)
        {
            int speech=session.language=="ko"?DialoguePolicy.Select(input):0;
            if(speech!=0){
                Interlocked.Increment(ref session.voiced);
                var line=model.TranslateInVoice(input.Text,input.Role,input.Previous,speech);
                if(DialoguePolicy.Accept(input,line)){
                    Interlocked.Increment(ref session.selected);
                    return line;
                }
            }
            string value=model.TranslateAs(input.Text,input.Role,input.Previous);
            if(session.language!="ko")return value;
            if(!RetryPolicy.Request(input,value)){
                if(SpeechRegister.Need(input.Role,input.Text,value)){
                    Interlocked.Increment(ref session.voiced);
                    var other=model.TranslateInVoice(input.Text,input.Role,input.Previous);
                    if(SpeechRegister.Accept(input.Role,input.Text,value,other) && !RetryPolicy.Request(input,other)){
                        Interlocked.Increment(ref session.selected);
                        return other;
                    }
                }
                return value;
            }
            Interlocked.Increment(ref session.attempts);
            var candidate=model.Recover(input.Text,input.Role,input.Previous,
                choice=>RetryPolicy.Alternative(input,choice));
            if(candidate==null)return value;
            Interlocked.Increment(ref session.recovered);
            return candidate;
        }
    }
    public IReadOnlyList<ITextDecoder> Open(int slots,int loaders,Func<Action> newPace,CancellationToken token)
    {
        var pace=newPace();
        pace();
        var primary=new OfflineModel(mod,language,token,pace,loaders);
        var models=new List<ITextDecoder>(slots){new Worker(primary,this)};
        for(int i=1;i<slots;i++){
            token.ThrowIfCancellationRequested();
            try {models.Add(new Worker(primary.Fork(newPace()),this));}
            catch(OutOfMemoryException){break;}
        }
        return models;
    }
}
