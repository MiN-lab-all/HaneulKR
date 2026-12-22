using System;
using System.IO;
using System.Numerics;

namespace WordBridge;

// Optional Korean speech adapter. Immutable, shared between workers. A 12-block
// post-FFN residual is trained separately so it cannot change combat and UI logits.
// The base asset digest covers the adapter as well as the underlying network.
internal sealed class DialogueAdapter
{
    const int Width=1024,Blocks=12,Header=0x08034b4f,Speech=(1<<4)|(1<<5)|(1<<9);
    readonly Layer[] layers=new Layer[Blocks];
    internal DialogueAdapter(BinaryReader b)
    {
        if(b.ReadInt32()!=Header)throw new InvalidDataException("Unexpected Korean adapter.");
        int rank=b.ReadInt32();
        if(rank is <16 or >128 || rank%16!=0 || b.ReadInt32()!=Blocks || b.ReadInt32()!=Speech)
            throw new InvalidDataException("Incompatible Korean dialogue adapter.");
        for(int i=0;i<Blocks;i++)layers[i]=new Layer(b,rank);
    }
    internal static bool Supports(int role)=>role is 4 or 5 or 9;
    internal void Apply(int layer,float[][] rows,int count)
    {
        var block=layers[layer];
        for(int i=0;i<count;i++)block.Add(rows[i]);
    }

    sealed class Layer
    {
        readonly float[] down,bias,up,offset;
        static float[] Read(BinaryReader b,int size)
        {
            var compressed=Linear.Read<Half>(b,size);
            var weights=GC.AllocateUninitializedArray<float>(size);
            for(int i=0;i<size;i++){
                float f=(float)compressed[i];
                if(!float.IsFinite(f))throw new InvalidDataException("Invalid speech parameters.");
                weights[i]=f;
            }
            return weights;
        }
        internal Layer(BinaryReader b,int rank)
        {
            down=Read(b,Width*rank);
            bias=Read(b,rank);
            up=Read(b,Width*rank); // Transposed for contiguous SIMD updates.
            offset=Read(b,Width);
        }
        internal void Add(float[] row)
        {
            Span<float> hidden=stackalloc float[bias.Length];
            int step=Vector<float>.Count;
            for(int r=0;r<hidden.Length;r++){
                var sum=Vector<float>.Zero;
                int start=r*Width;
                for(int j=0;j<Width;j+=step)
                    sum+=new Vector<float>(row,j)*new Vector<float>(down,start+j);
                hidden[r]=MathF.Max(0,Vector.Sum(sum)+bias[r]);
            }
            for(int j=0;j<Width;j+=step)
                (new Vector<float>(row,j)+new Vector<float>(offset,j)).CopyTo(row,j);
            for(int r=0;r<hidden.Length;r++){
                if(hidden[r]==0)continue;
                var gate=new Vector<float>(hidden[r]);
                int start=r*Width;
                for(int j=0;j<Width;j+=step)
                    (new Vector<float>(row,j)+gate*new Vector<float>(up,start+j)).CopyTo(row,j);
            }
        }
    }
}
