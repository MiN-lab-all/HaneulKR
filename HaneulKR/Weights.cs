using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Terraria.ModLoader;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace HaneulKR;

// Numeric weights only. No executable files, model downloads, external process or script interpreter.
internal sealed class Weights : Stream
{
    readonly Mod mod;
    readonly string code;
    readonly CancellationToken ct;
    readonly EmbeddedAsset info;
    readonly IncrementalHash hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    int index;
    long length;
    Stream chunk;
    // 패키지 파일은 항상 기존 백그라운드 작업자 한 명만 읽는다.
    // 별도 작업자는 자신의 메모리 블록만 압축 해제한다. 읽기와 해시 순서는 그대로다.
    const int ChunkSize=8*1024*1024;
    sealed class Slot {
        internal readonly byte[] input=GC.AllocateUninitializedArray<byte>(ChunkSize+32768);
        internal readonly byte[] output=GC.AllocateUninitializedArray<byte>(ChunkSize);
        internal Task decode;
        internal int used;
        internal void Begin(Stream file,int expected,CancellationToken token) {
            int size=file.ReadAtLeast(input,input.Length,false);
            if(size==input.Length)throw new InvalidDataException();
            used=expected;
            decode=Task.Run(()=>{
                token.ThrowIfCancellationRequested();
                using var src=new MemoryStream(input,0,size,false);
                using var z=new ZLibStream(src,CompressionMode.Decompress);
                z.ReadExactly(output.AsSpan(0,expected));
                if(z.ReadByte()!=-1)throw new InvalidDataException();
            },token);
        }
    }
    readonly Slot[] slots;
    int next;
    internal Weights(Mod source,string name,CancellationToken cancel,int loaders=1) {
        mod=source;code=name;ct=cancel;info=Manifest.Files[name];
        if(loaders>=2 && info.Chunks>1 && GC.GetGCMemoryInfo().TotalAvailableMemoryBytes>=6L*1024*1024*1024){
            try{
                slots=new Slot[Math.Min(loaders,4)];
                for(int i=0;i<slots.Length;i++)slots[i]=new Slot();
            } catch(OutOfMemoryException){slots=null;}
        }
    }
    Stream OpenChunk(){
        if(slots==null)return new ZLibStream(mod.GetFileStream($"Models/{code}.{index++:000}.hko"),CompressionMode.Decompress);
        while(next<Math.Min(index+slots.Length,info.Chunks)){
            ct.ThrowIfCancellationRequested();
            using var f=mod.GetFileStream($"Models/{code}.{next:000}.hko");
            slots[next%slots.Length].Begin(f,(int)Math.Min(ChunkSize,Length-(long)next*ChunkSize),ct);
            next++;
        }
        var current=slots[index++%slots.Length];
        current.decode.GetAwaiter().GetResult();
        current.decode=null;
        return new MemoryStream(current.output,0,current.used,false);
    }
    public override int Read(byte[] b,int start,int size)=>Read(b.AsSpan(start,size));
    public override int Read(Span<byte> dest) {
        while(!dest.IsEmpty) {
            ct.ThrowIfCancellationRequested();
            if(chunk==null) {
                if(index==info.Chunks)return 0;
                chunk=OpenChunk();
            }
            int n=chunk.Read(dest);
            if(n!=0){
                length+=n;hash.AppendData(dest[..n]);
                if(length==Length && Convert.ToHexString(hash.GetHashAndReset())!=info.Digest || length>Length)
                    throw new InvalidDataException(code);
                return n;
            }
            chunk.Dispose();chunk=null;
        }
        return 0;
    }
    protected override void Dispose(bool disposing){
        if(disposing){
            chunk?.Dispose();
            hash.Dispose();
            // If parsing or cancellation aborted the pipeline, finish the at most
            // four in-flight blocks. No worker owns a game file or touches tML.
            if(slots!=null)foreach(var slot in slots) {
                try{slot.decode?.GetAwaiter().GetResult();}catch(Exception){}
                slot.decode=null;
            }
        }
        base.Dispose(disposing);
    }
    public override bool CanRead=>true;
    public override bool CanWrite=>false;
    public override bool CanSeek=>false;
    public override long Length=>info.Bytes;
    public override long Position {get=>length;set=>throw new NotSupportedException();}
    public override void Flush(){}
    public override long Seek(long p,SeekOrigin o)=>throw new NotSupportedException();
    public override void Write(byte[] b,int o,int n)=>throw new NotSupportedException();
    public override void SetLength(long n)=>throw new NotSupportedException();
}

// 8 output lanes per block, 4 input columns per lane. AVX2 fallback avoids
// pairwise saturation by limiting activations to 7 bits. No unsafe pointers.
internal sealed class Linear
{
    readonly int cols,rows;
    readonly sbyte[] weights;
    readonly float[] scales,bias;
    readonly int[] sums;

    internal static T[] Read<T>(BinaryReader b,int n) where T:unmanaged {
        var a=GC.AllocateUninitializedArray<T>(n);
        b.BaseStream.ReadExactly(MemoryMarshal.AsBytes(a.AsSpan()));
        return a;
    }
    internal Linear(BinaryReader b){
        cols=b.ReadInt32();rows=b.ReadInt32();
        if(cols is not (1024 or 4096) || rows is not (1024 or 4096 or 32001 or 128112))throw new InvalidDataException();
        scales=Read<float>(b,rows);bias=Read<float>(b,rows);
        sums=Read<int>(b,(rows+7)&~7);
        weights=Read<sbyte>(b,sums.Length*cols);
        if(Sparse)TileDownWeights();
    }
    // ReLU makes four-byte activation groups frequently all zero. Store the
    // corresponding 64 output weights together, skipping whole blocks at run time.
    bool Sparse=>Avx2.IsSupported && cols==4096 && rows==1024;
    void TileDownWeights() {
        var block=GC.AllocateUninitializedArray<sbyte>(64*cols);
        for(int row=0;row<rows;row+=64){
            for(int j=0;j<cols;j+=4)
                for(int lane=0;lane<64;lane+=8)
                    weights.AsSpan((row+lane)*cols+j*8,32).CopyTo(block.AsSpan(j*64+lane*4));
            block.CopyTo(weights,row*cols);
        }
    }
    internal void Embed(int id,float[] dest) {
        float scale=scales[id]*32;
        int start=(id&~7)*cols+(id%8)*4;
        for(int j=0;j<cols;j++)dest[j]=scale*weights[start+(j>>2)*32+j%4];
    }
#pragma warning disable SYSLIB5003
    internal void Project(float[] x,float[] y)=>ProjectShared(x,y,null,null);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static Vector256<int> Dot(Vector256<int> sum,Vector256<byte> a, Vector256<sbyte> b) {
        if(AvxVnni.IsSupported)return AvxVnni.MultiplyWideningAndAdd(sum,a,b);
        return sum+Avx2.MultiplyAddAdjacent(Avx2.MultiplyAddAdjacent(a,b),Vector256.Create((short)1));
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static Vector256<int> Quantize(Vector256<float> source,Vector256<float> inv,Vector256<int> zero,Vector256<int> limit){
        var q=Avx.ConvertToVector256Int32WithTruncation(Avx.RoundToNearestInteger(source*inv))+zero;
        return Avx2.Max(Vector256<int>.Zero,Avx2.Min(limit,q));
    }
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    internal void ProjectShared(float[] x,float[] y,Linear second,float[] target) {
        if(!Avx2.IsSupported){Scalar(x,y);second?.Scalar(x,target);return;}
        if(x.Length<cols || y.Length<rows)throw new ArgumentException();
        ref var source=ref MemoryMarshal.GetArrayDataReference(x);
        var min=Vector256<float>.Zero;
        var max=Vector256<float>.Zero;
        for(int i=0;i<cols;i+=8){
            var f=Vector256.LoadUnsafe(ref source,(nuint)i);
            min=Avx.Min(min,f);max=Avx.Max(max,f);
        }
        float lo=0,hi=0;
        for(int i=0;i<8;i++){lo=Math.Min(lo,min[i]);hi=Math.Max(hi,max[i]);}
        int range=AvxVnni.IsSupported?255:127;
        float inv=range/Math.Max(1e-12f,hi-lo);
        int zero=(int)MathF.Round(-lo*inv);
        Span<byte> q=stackalloc byte[cols];
        var inv8=Vector256.Create(inv);
        var zero8=Vector256.Create(zero);
        var lim8=Vector256.Create(range);
        ref var dst=ref MemoryMarshal.GetReference(q);
        for(int i=0;i<cols;i+=32){
            var f0=Quantize(Vector256.LoadUnsafe(ref source,(nuint)i),inv8,zero8,lim8);
            var f1=Quantize(Vector256.LoadUnsafe(ref source,(nuint)(i+8)),inv8,zero8,lim8);
            var f2=Quantize(Vector256.LoadUnsafe(ref source,(nuint)(i+16)),inv8,zero8,lim8);
            var f3=Quantize(Vector256.LoadUnsafe(ref source,(nuint)(i+24)),inv8,zero8,lim8);
            Vector256.Narrow(Vector256.Narrow(f0,f1),Vector256.Narrow(f2,f3)).AsByte().StoreUnsafe(ref dst,(nuint)i);
        }
        // One input feeds the key and value matrices. Reuse its quantized bytes.
        ProjectPacked(q,y,inv,zero);
        second?.ProjectPacked(q,target,inv,zero);
    }
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    void ProjectPacked(ReadOnlySpan<byte> q,float[] y,float inv,int zero) {
        if(q.Length!=cols || y.Length<rows)throw new ArgumentException();
        if(Sparse){ProjectSparse(q,y,inv,zero);return;}
        var inv8=Vector256.Create(inv);
        var zero8=Vector256.Create(zero);
        // Matrix columns are 1024/4096, so all input and weight blocks are complete.
        // The final 32001-logit group has padded weights and an unpadded output.
        ref int packed=ref MemoryMarshal.GetReference(MemoryMarshal.Cast<byte,int>(q));
        ref sbyte data=ref MemoryMarshal.GetArrayDataReference(weights);
        ref int correction=ref MemoryMarshal.GetArrayDataReference(sums);
        ref float scale=ref MemoryMarshal.GetArrayDataReference(scales);
        ref float intercept=ref MemoryMarshal.GetArrayDataReference(bias);
        ref float result=ref MemoryMarshal.GetArrayDataReference(y);
        int count=cols/4;
        for(int r=0;r<rows;r+=8){
            var a=Vector256<int>.Zero;
            var b=Vector256<int>.Zero;
            var c=Vector256<int>.Zero;
            var d=Vector256<int>.Zero;
            for(int j=0;j<count;j+=4) {
                a=Dot(a,Vector256.Create(Unsafe.Add(ref packed,j)).AsByte(),Vector256.LoadUnsafe(ref data));
                b=Dot(b,Vector256.Create(Unsafe.Add(ref packed,j+1)).AsByte(),Vector256.LoadUnsafe(ref data,32));
                c=Dot(c,Vector256.Create(Unsafe.Add(ref packed,j+2)).AsByte(),Vector256.LoadUnsafe(ref data,64));
                d=Dot(d,Vector256.Create(Unsafe.Add(ref packed,j+3)).AsByte(),Vector256.LoadUnsafe(ref data,96));
                data=ref Unsafe.Add(ref data,128);
            }
            var v=(a+b)+(c+d);
            if(r+8<=rows){
                var dot=v-zero8*Vector256.LoadUnsafe(ref correction,(nuint)r);
                var coef=Vector256.LoadUnsafe(ref scale,(nuint)r)/inv8;
                (Avx.ConvertToVector256Single(dot)*coef+Vector256.LoadUnsafe(ref intercept,(nuint)r)).StoreUnsafe(ref result,(nuint)r);
            } else {
                for(int k=0;r+k<rows;k++)y[r+k]=(v[k]-zero*sums[r+k])*(scales[r+k]/inv)+bias[r+k];
            }
        }
    }
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    void ProjectSparse(ReadOnlySpan<byte> q,float[] y,float inv,int zero) {
        // Only skip raw zeroes. The normal per-output zero-point correction
        // still applies to every input column, so the integer sums are exact.
        var groups=MemoryMarshal.Cast<byte,int>(q);
        Span<(int Offset,int Value)> active=stackalloc (int,int)[groups.Length];
        int count=0;
        for(int j=0;j<groups.Length;j++)
            if(groups[j]!=0)active[count++]=(j*256,groups[j]);
        var inv8=Vector256.Create(inv);
        var zero8=Vector256.Create(zero);
        ref sbyte data=ref MemoryMarshal.GetArrayDataReference(weights);
        ref int correction=ref MemoryMarshal.GetArrayDataReference(sums);
        ref float scale=ref MemoryMarshal.GetArrayDataReference(scales);
        ref float intercept=ref MemoryMarshal.GetArrayDataReference(bias);
        ref float result=ref MemoryMarshal.GetArrayDataReference(y);
        for(int r=0;r<rows;r+=64) {
            var a0=Vector256<int>.Zero;
            var a1=Vector256<int>.Zero;
            var a2=Vector256<int>.Zero;
            var a3=Vector256<int>.Zero;
            var a4=Vector256<int>.Zero;
            var a5=Vector256<int>.Zero;
            var a6=Vector256<int>.Zero;
            var a7=Vector256<int>.Zero;
            for(int i=0;i<count;i++){
                var entry=active[i];
                var x=Vector256.Create(entry.Value).AsByte();
                ref sbyte w=ref Unsafe.Add(ref data,entry.Offset);
                a0=Dot(a0,x,Vector256.LoadUnsafe(ref w));
                a1=Dot(a1,x,Vector256.LoadUnsafe(ref w,32));
                a2=Dot(a2,x,Vector256.LoadUnsafe(ref w,64));
                a3=Dot(a3,x,Vector256.LoadUnsafe(ref w,96));
                a4=Dot(a4,x,Vector256.LoadUnsafe(ref w,128));
                a5=Dot(a5,x,Vector256.LoadUnsafe(ref w,160));
                a6=Dot(a6,x,Vector256.LoadUnsafe(ref w,192));
                a7=Dot(a7,x,Vector256.LoadUnsafe(ref w,224));
            }
            for(int j=0;j<8;j++){
                var v=j switch {0=>a0,1=>a1,2=>a2,3=>a3,4=>a4,5=>a5,6=>a6,_=>a7};
                nuint index=(nuint)(r+j*8);
                var dot=v-zero8*Vector256.LoadUnsafe(ref correction,index);
                var coef=Vector256.LoadUnsafe(ref scale,index)/inv8;
                (Avx.ConvertToVector256Single(dot)*coef+Vector256.LoadUnsafe(ref intercept,index)).StoreUnsafe(ref result,index);
            }
            data=ref Unsafe.Add(ref data,64*cols);
        }
    }
    void Scalar(float[] x,float[] y){
        float min=0,max=0;
        for(int j=0;j<cols;j++){min=Math.Min(min,x[j]);max=Math.Max(max,x[j]);}
        const int range=127;
        float inv=range/Math.Max(1e-12f,max-min);
        int zero=(int)MathF.Round(-min*inv);
        Span<byte> q=stackalloc byte[cols];
        for(int j=0;j<cols;j++) q[j]=(byte)Math.Clamp((int)MathF.Round(x[j]*inv)+zero,0,range);
        int offset=0;
        for(int r=0;r<rows;r+=8){
            for(int k=0;k<8 && r+k<rows;k++){
                int dot=0;
                for(int j=0;j<cols;j++)dot+=q[j]*weights[offset+(j>>2)*32+k*4+j%4];
                y[r+k]=(dot-zero*sums[r+k])*(scales[r+k]/inv)+bias[r+k];
            }
            offset+=cols*8;
        }
    }
#pragma warning restore SYSLIB5003
}
