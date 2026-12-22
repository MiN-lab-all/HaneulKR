using System;
using System.IO;
using System.Numerics;
using System.Text;
using System.Threading;
using Terraria.ModLoader;

namespace WordBridge;

// Fixed 1024-wide Marian and M2M100 transformers with 16 attention heads.
// One worker owns all buffers. Encoder states and autoregressive keys are reused.
internal sealed partial class OfflineModel
{
    const int D=1024, Limit=100;
    readonly CancellationToken ct;
    readonly Action pace;
    readonly bool multi;
    readonly long language;
    readonly Pieces pieces;
    readonly Linear logits;
    readonly float[] positions,scores;
    // OPUS 0.8 uses the shared, row-quantized input/output matrix once.
    // One learned vector identifies the role of a Korean localization string.
    readonly float[] context,history;
    const int Contexts=10,Header=0x08004b4f,HistoryHeader=0x08024b4f;
    readonly Layer[] encoder,decoder;
    readonly Norm encNorm,decNorm;
    readonly float[][] source=Buffer(Limit),dest=Buffer(1);
    static float[][] Buffer(int n,int width=D) {
        var rows=new float[n][];
        for(int i=0;i<n;i++)rows[i]=new float[width];
        return rows;
    }
    static void Add(float[] row,float[] delta) {
        for(int i=0;i<D;i+=Vector<float>.Count)
            (new Vector<float>(row,i)+new Vector<float>(delta,i)).CopyTo(row,i);
    }
    // Trained additive offsets on Korean dialogue only. They are read once, as
    // part of the same checksummed payload as the base model. Forks share the
    // immutable tables, never the role currently selected by another worker.
    sealed class Actor
    {
        internal readonly float[] Source,Start,Reply;
        internal readonly float[][] After;
        internal Actor(BinaryReader b)
        {
            Source=Linear.Read<float>(b,D);
            Start=Linear.Read<float>(b,D);
            Reply=Linear.Read<float>(b,D);
            After=new float[6][];
            for(int i=0;i<After.Length;i++)After[i]=Linear.Read<float>(b,D);
        }
    }
    readonly Actor[] actors;
    readonly Actor[][] speechProfiles;
    readonly DialogueAdapter[] speechAdapters;
    // Worker-private selectors. The trained tables are shared and never modified.
    DialogueAdapter activeAdapter;
    Actor actor;
    static Actor[] ReadActors(BinaryReader b)
    {
        if(b.ReadInt32()!=0x08034B4F)throw new InvalidDataException("Unknown dialogue layout.");
        var profiles=new Actor[Contexts];
        foreach(int role in new[]{4,5,9})profiles[role]=new Actor(b);
        return profiles;
    }
    void BeginReply(int id,int pos)
    {
        var row=dest[0];
        Embed(id,pos,row);
        if(actor==null)return;
        if(pos==0)Add(row,actor.Start);
        Add(row,actor.Reply);
    }
    sealed class Norm
    {
        readonly float[] mul,bias;
        internal Norm(BinaryReader b) {
            mul=Linear.Read<float>(b,D);
            bias=Linear.Read<float>(b,D);
        }
        internal void Run(float[] x,float[] y) {
            float sum=0;
            for(int j=0;j<D;j++)sum+=x[j];
            float avg=sum/D;
            float varsum=0;
            for(int j=0;j<D;j++) {float delta=x[j]-avg;varsum+=delta*delta;}
            float scale=1/MathF.Sqrt(varsum/D+1e-5f);
            var a=new Vector<float>(avg);
            var s=new Vector<float>(scale);
            for(int j=0;j<D;j+=Vector<float>.Count)
                ((new Vector<float>(x,j)-a)*s*new Vector<float>(mul,j)+new Vector<float>(bias,j)).CopyTo(y,j);
        }
    }
    sealed class Attention
    {
        readonly Linear query,key,value,output;
        readonly Norm norm;
        // An inference worker grows its own cache once, only to its longest sequence.
        readonly float[][] keys=new float[Limit][],values=new float[Limit][];
        readonly float[] tmp=new float[D],q=new float[D],mix=new float[D];
        internal Attention(Attention original) {
            query=original.query;key=original.key;value=original.value;output=original.output;
            norm=original.norm;
        }
        internal Attention(BinaryReader b) {
            query=new(b);key=new(b);value=new(b);output=new(b);
            norm=new(b);
        }
        internal void Cache(float[][] x,int count,int offset,bool normalize,bool block=false) {
            int i=0;
            if(block && !normalize && System.Runtime.Intrinsics.X86.Avx2.IsSupported)for(;i+3<count;i+=4){
                for(int k=i+offset;k<i+offset+4;k++){
                    keys[k]??=new float[D];
                    values[k]??=new float[D];
                }
                key.ProjectFour(x,i,keys,i+offset,value,values);
            }
            if(!normalize)for(;i+1<count;i+=2){
                int at=i+offset;
                key.ProjectPair(x[i],x[i+1],keys[at]??=new float[D],keys[at+1]??=new float[D],
                    value,values[at]??=new float[D],values[at+1]??=new float[D]);
            }
            for(;i<count;i++) {
                if(normalize)norm.Run(x[i],tmp);
                int at=i+offset;
                key.ProjectShared(normalize?tmp:x[i],keys[at]??=new float[D],value,values[at]??=new float[D]);
            }
        }
        // Rare repair pass only. For each position keep one immutable KV row
        // per parent. A child can share its prefix without copying dense tensors.
        // Each subsequent position writes a distinct row owned by this worker.
        float[][] branchK,branchV;
        internal void SelectPrefix(byte[] path,int step,int branch,int width){
            branchK??=new float[Limit*width][];
            branchV??=new float[Limit*width][];
            for(int j=0;j<step;j++){
                int at=j*width+path[j];
                keys[j]=branchK[at];values[j]=branchV[at];
            }
            int slot=step*width+branch;
            keys[step]=branchK[slot]??=new float[D];
            values[step]=branchV[slot]??=new float[D];
        }
        float[][] queries,contexts,outputs;
        internal void Four(float[][] x,int start,int length){
            queries??=Buffer(4);contexts??=Buffer(4);outputs??=Buffer(4);
            query.ProjectFour(x,start,queries);
            for(int k=0;k<4;k++)Weighted(queries[k],contexts[k],length);
            output.ProjectFour(contexts,0,outputs);
            for(int k=0;k<4;k++){
                float[] a=x[start+k];
                Add(a,outputs[k]);
                norm.Run(a,a);
            }
        }
        float[] queryB,mixB,outB;
        internal void Pair(float[] a,float[] b,int length){
            query.ProjectPair(a,b,q,queryB??=new float[D]);
            Weighted(q,mix,length);
            Weighted(queryB,mixB??=new float[D],length);
            output.ProjectPair(mix,mixB,tmp,outB??=new float[D]);
            Add(a,tmp);Add(b,outB);
            norm.Run(a,a);norm.Run(b,b);
        }
        void Weighted(float[] q,float[] mix,int length){
            Span<float> w=stackalloc float[Limit];
            Array.Clear(mix);
            for(int h=0;h<D;h+=64) {
                float max=float.NegativeInfinity;
                for(int k=0;k<length;k++){
                    float dot=0;
                    var keyrow=keys[k];
                    for(int j=h;j<h+64;j++)dot+=q[j]*keyrow[j];
                    w[k]=dot*0.125f;
                    max=Math.Max(max,w[k]);
                }
                float sum=0;
                for(int k=0;k<length;k++)sum+=w[k]=MathF.Exp(w[k]-max);
                for(int k=0;k<length;k++){
                    float f=w[k]/sum;
                    var v=values[k];
                    // Keep the reduction order over tokens, vectorize independent head lanes.
                    var factor=new Vector<float>(f);
                    for(int j=h;j<h+64;j+=Vector<float>.Count)
                        (new Vector<float>(mix,j)+new Vector<float>(v,j)*factor).CopyTo(mix,j);
                }
            }
        }
        internal void Apply(float[] x,int length,bool pre,bool normalized=false) {
            if(pre&&!normalized)norm.Run(x,tmp);
            query.Project(pre?tmp:x,q);
            Weighted(q,mix,length);
            output.Project(mix,tmp);
            Add(x,tmp);
            if(!pre)norm.Run(x,x);
        }
    }

    sealed class Layer
    {
        readonly Attention self;
        internal readonly Attention cross;
        readonly Linear up,down;
        readonly Norm norm;
        readonly float[] relu=new float[4096],tmp=new float[D];
        internal Layer(Layer original){
            self=new(original.self);
            if(original.cross!=null)cross=new(original.cross);
            up=original.up;down=original.down;norm=original.norm;
        }
        internal Layer(BinaryReader b,bool dec){
            self=new(b);if(dec)cross=new(b);
            up=new(b);down=new(b);norm=new(b);
        }
        internal void SelectPrefix(byte[] path,int step,int branch,int width)=>self.SelectPrefix(path,step,branch,width);
        float[] hiddenB;
        float[][] group;
        void Finish(float[] row,float[] activation,bool pre) {
            for(int j=0;j<activation.Length;j+=Vector<float>.Count)
                Vector.Max(new Vector<float>(activation,j),Vector<float>.Zero).CopyTo(activation,j);
            down.Project(activation,tmp);
            Add(row,tmp);
            if(!pre)norm.Run(row,row);
        }
        internal void Run(float[][] x,int count,int offset,int src,bool pre) {
            self.Cache(x,count,offset,pre,!pre && cross==null);
            int i=0;
            if(!pre && cross==null && System.Runtime.Intrinsics.X86.Avx2.IsSupported)for(;i+3<count;i+=4){
                self.Four(x,i,count+offset);
                up.ProjectFour(x,i,group??=Buffer(4,4096));
                for(int k=0;k<4;k++)Finish(x[i+k],group[k],false);
            }
            if(!pre && cross==null)for(;i+1<count;i+=2){
                var a=x[i];var b=x[i+1];
                self.Pair(a,b,count+offset);
                up.ProjectPair(a,b,relu,hiddenB??=new float[4096]);
                Finish(a,relu,false);
                Finish(b,hiddenB,false);
            }
            for(;i<count;i++) {
                var row=x[i];
                // With a single token, Cache left its pre-normalized input in self.tmp.
                self.Apply(row,count+offset,pre,count==1);
                cross?.Apply(row,src,pre);
                if(pre)norm.Run(row,tmp);
                up.Project(pre?tmp:row,relu);
                Finish(row,relu,pre);
            }
        }
    }
    internal OfflineModel(Mod sourceMod,string lang,CancellationToken token,Action pace=null,int loaders=4) {
        this.pace=pace;
        ct=token;multi=lang!="ko";
        string family=multi?"m2m":"opus";
        // 어휘표는 1~4MB에 불과하다. 작은 조각마다 개별로 압축 해제하거나
        // 해시를 갱신하지 않고 한 번 검증한 뒤 메모리에서 읽는다.
        using(var vocab=new Weights(sourceMod,family+"-vocab",ct)){
            var packed=GC.AllocateUninitializedArray<byte>(checked((int)vocab.Length));
            vocab.ReadExactly(packed);
            pieces=new Pieces(new MemoryStream(packed,false),multi);
        }
        language=multi?pieces.Language(lang):0;
        using var raw=new Weights(sourceMod,family+"-layers",ct,loaders);
        using var b=new BinaryReader(raw);
        positions=Linear.Read<float>(b,128*D);
        if(!multi) {
            int header=b.ReadInt32();
            if(header is not (Header or HistoryHeader) || b.ReadInt32()!=Contexts)
                throw new InvalidDataException("Incompatible Korean translation model.");
            context=Linear.Read<float>(b,Contexts*D);
            if(header==HistoryHeader)history=Linear.Read<float>(b,D);
        }
        encoder=new Layer[multi?12:6];
        decoder=new Layer[encoder.Length];
        for(int i=0;i<encoder.Length;i++)encoder[i]=new(b,false);
        if(multi)encNorm=new(b);
        for(int i=0;i<decoder.Length;i++)decoder[i]=new(b,true);
        if(multi)decNorm=new(b);
        logits=new(b);
        if(!multi && raw.Position<raw.Length)actors=ReadActors(b);
        if(!multi && raw.Position<raw.Length){
            if(b.ReadInt32()!=0x08044b4f || b.ReadInt32()!=2)
                throw new InvalidDataException("Unknown speech parameters.");
            speechProfiles=new Actor[2][];
            speechAdapters=new DialogueAdapter[2];
            for(int i=0;i<2;i++){
                speechProfiles[i]=ReadActors(b);
                speechAdapters[i]=new DialogueAdapter(b);
            }
        }
        scores=new float[multi?128112:32001];
        if(raw.Position!=raw.Length)throw new InvalidDataException("Unexpected model length");
    }
    // A fork has its own source, token buffers, KV cache, activations and scores.
    // Dictionaries, constants and projection weights are read-only after loading.
    internal OfflineModel Fork(Action pace)=>new(this,pace);
    OfflineModel(OfflineModel original,Action pace) {
        this.pace=pace;ct=original.ct;ct.ThrowIfCancellationRequested();
        multi=original.multi;language=original.language;pieces=original.pieces;
        logits=original.logits;positions=original.positions;context=original.context;history=original.history;
        actors=original.actors;
        speechProfiles=original.speechProfiles;
        speechAdapters=original.speechAdapters;
        encNorm=original.encNorm;decNorm=original.decNorm;
        scores=new float[original.scores.Length];
        encoder=new Layer[original.encoder.Length];
        decoder=new Layer[original.decoder.Length];
        for(int i=0;i<encoder.Length;i++)encoder[i]=new(original.encoder[i]);
        for(int i=0;i<decoder.Length;i++)decoder[i]=new(original.decoder[i]);
    }
    void Embed(int id,int pos,float[] row) {
        logits.Embed(id,row);
        for(int j=0;j<D;j++)row[j]+=positions[pos*D+j];
    }
    internal string Translate(string text)=>TranslateAs(text,0);
    int Prepare(string text,int role,string previous,int voice=0) {
        ct.ThrowIfCancellationRequested();
        var ids=pieces.Encode(text);
        int n=ids.Length;
        if(n<2 || n>96)return 0;
        // Append optional context after the first EOS. Use exactly the same source
        // positions and segment embedding as training. No cross-entry history.
        int sourceLength=n;
        if(history!=null && !string.IsNullOrEmpty(previous) && previous.Length<=143){
            var extra=pieces.Encode(previous);
            if(extra.Length is >1 and <=41 && n+extra.Length<=96){
                Array.Resize(ref ids,n+extra.Length);
                extra.CopyTo(ids,n);
                n=ids.Length;
            }
        }
        int first=(uint)role<Contexts ? role*D : 0;
        actor=voice==1?actors?[first/D]:null;
        activeAdapter=null;
        if(voice is 2 or 3 && speechAdapters!=null && DialogueAdapter.Supports(role)){
            actor=speechProfiles[voice-2][role];
            activeAdapter=speechAdapters[voice-2];
        }
        for(int i=0;i<n;i++){
            Embed((int)ids[i],i,source[i]);
            if(!multi) {
                var row=source[i];
                for(int j=0;j<D;j+=Vector<float>.Count)
                    (new Vector<float>(row,j)+new Vector<float>(context,first+j)).CopyTo(row,j);
                if(i>=sourceLength)Add(row,history);
                if(actor!=null)Add(row,actor.Source);
            }
        }
        for(int i=0;i<encoder.Length;i++){
            ct.ThrowIfCancellationRequested();pace?.Invoke();encoder[i].Run(source,n,0,0,multi);
            activeAdapter?.Apply(i,source,n);
        }
        if(multi)for(int i=0;i<n;i++)encNorm.Run(source[i],source[i]);
        // The decoder sees only the current segment. Prior text is evidence, not output.
        foreach(var l in decoder){ct.ThrowIfCancellationRequested();pace?.Invoke();l.cross.Cache(source,sourceLength,0,false,!multi);}
        return sourceLength;
    }
    internal string TranslateAs(string text,int role,string previous=null)=>Decode(text,role,previous,0);
    internal string TranslateInVoice(string text,int role,string previous=null,int voice=1)=>
        actors!=null && DialogueAdapter.Supports(role) && (voice==1 || speechAdapters!=null && voice is 2 or 3)
            ?Decode(text,role,previous,voice):null;
    string Decode(string text,int role,string previous,int voice) {
        int sourceLength=Prepare(text,role,previous,voice);
        if(sourceLength==0)return null;
        int prev=multi?2:32000,repeat=0;
        var result=new StringBuilder();
        for(int t=0;t<Math.Min(96,sourceLength*3+10);t++) {
            BeginReply(prev,t);
            for(int i=0;i<decoder.Length;i++){
                ct.ThrowIfCancellationRequested();pace?.Invoke();
                decoder[i].Run(dest,1,t,sourceLength,multi);
                if(actor!=null){
                    activeAdapter?.Apply(6+i,dest,1);
                    Add(dest[0],actor.After[i]);
                }
            }
            if(multi && t==0){prev=(int)language;continue;}
            if(multi)decNorm.Run(dest[0],dest[0]);
            pace?.Invoke();
            logits.Project(dest[0],scores);
            int best=0;
            for(int i=1;i<scores.Length;i++)if(scores[i]>scores[best])best=i;
            if(best==2)return result.ToString().Replace('▁',' ').Trim();
            if(best<(multi?4:3) || best>=pieces.Output.Length || multi&&best>=128004)return null;
            repeat=best==prev?repeat+1:0;
            if(repeat>=3)return null;
            prev=best;
            result.Append(pieces.Output[best]);
        }
        return null;
    }
}
