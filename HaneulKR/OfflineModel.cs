using System;
using System.IO;
using System.Numerics;
using System.Text;
using System.Threading;
using Terraria.ModLoader;

namespace HaneulKR;

// Fixed 1024-wide Marian and M2M100 transformers with 16 attention heads.
// One worker owns all buffers. Encoder states and autoregressive keys are reused.
internal sealed class OfflineModel
{
    const int D=1024, Limit=100;
    readonly CancellationToken ct;
    readonly Action pace;
    readonly bool multi;
    readonly long language;
    readonly Pieces pieces;
    readonly Linear logits;
    readonly float[] positions,scores;
    readonly byte[] embeddings;
    readonly float scale,zero;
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
        internal void Cache(float[][] x,int count,int offset,bool normalize) {
            for(int i=0;i<count;i++) {
                if(normalize)norm.Run(x[i],tmp);
                int at=i+offset;
                key.ProjectShared(normalize?tmp:x[i],keys[at]??=new float[D],value,values[at]??=new float[D]);
            }
        }
        internal void Apply(float[] x,int length,bool pre,bool normalized=false) {
            if(pre&&!normalized)norm.Run(x,tmp);
            query.Project(pre?tmp:x,q);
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
        internal void Run(float[][] x,int count,int offset,int src,bool pre) {
            self.Cache(x,count,offset,pre);
            for(int i=0;i<count;i++) {
                var row=x[i];
                // With a single token, Cache left its pre-normalized input in self.tmp.
                self.Apply(row,count+offset,pre,count==1);
                cross?.Apply(row,src,pre);
                if(pre)norm.Run(row,tmp);
                up.Project(pre?tmp:row,relu);
                for(int j=0;j<relu.Length;j+=Vector<float>.Count)
                    Vector.Max(new Vector<float>(relu,j),Vector<float>.Zero).CopyTo(relu,j);
                down.Project(relu,tmp);
                Add(row,tmp);
                if(!pre)norm.Run(row,row);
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
            scale=b.ReadSingle()*32;zero=b.ReadSingle();
            embeddings=Linear.Read<byte>(b,32001*D);
        }
        encoder=new Layer[multi?12:6];
        decoder=new Layer[encoder.Length];
        for(int i=0;i<encoder.Length;i++)encoder[i]=new(b,false);
        if(multi)encNorm=new(b);
        for(int i=0;i<decoder.Length;i++)decoder[i]=new(b,true);
        if(multi)decNorm=new(b);
        logits=new(b);
        scores=new float[multi?128112:32001];
        if(raw.Position!=raw.Length)throw new InvalidDataException("Unexpected model length");
    }
    // A fork has its own source, token buffers, KV cache, activations and scores.
    // Dictionaries, constants and projection weights are read-only after loading.
    internal OfflineModel Fork(Action pace)=>new(this,pace);
    OfflineModel(OfflineModel original,Action pace) {
        this.pace=pace;ct=original.ct;ct.ThrowIfCancellationRequested();
        multi=original.multi;language=original.language;pieces=original.pieces;
        logits=original.logits;positions=original.positions;embeddings=original.embeddings;
        scale=original.scale;zero=original.zero;
        encNorm=original.encNorm;decNorm=original.decNorm;
        scores=new float[original.scores.Length];
        encoder=new Layer[original.encoder.Length];
        decoder=new Layer[original.decoder.Length];
        for(int i=0;i<encoder.Length;i++)encoder[i]=new(original.encoder[i]);
        for(int i=0;i<decoder.Length;i++)decoder[i]=new(original.decoder[i]);
    }
    void Embed(int id,int pos,float[] row) {
        if(multi)logits.Embed(id,row);
        else for(int j=0;j<D;j++) row[j]=(embeddings[id*D+j]-zero)*scale;
        for(int j=0;j<D;j++)row[j]+=positions[pos*D+j];
    }
    internal string Translate(string text) {
        ct.ThrowIfCancellationRequested();
        var ids=pieces.Encode(text);
        int n=ids.Length;
        if(n<2 || n>96)return null;
        for(int i=0;i<n;i++)Embed((int)ids[i],i,source[i]);
        foreach(var l in encoder){ct.ThrowIfCancellationRequested();pace?.Invoke();l.Run(source,n,0,0,multi);}
        if(multi)for(int i=0;i<n;i++)encNorm.Run(source[i],source[i]);
        foreach(var l in decoder){ct.ThrowIfCancellationRequested();pace?.Invoke();l.cross.Cache(source,n,0,false);}
        int prev=multi?2:32000,repeat=0;
        var result=new StringBuilder();
        for(int t=0;t<Math.Min(96,n*3+10);t++) {
            Embed(prev,t,dest[0]);
            foreach(var l in decoder){ct.ThrowIfCancellationRequested();pace?.Invoke();l.Run(dest,1,t,n,multi);}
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
