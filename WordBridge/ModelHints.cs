using System;
using System.Buffers.Binary;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Terraria.ModLoader;

namespace WordBridge;

// Sorted, authenticated responses from this exact decoder. No partial matches.
// A lookup decodes just its own UTF-8 value. A small add-on no longer constructs
// thousands of strings or a secondary dictionary for entries that it never uses.
internal sealed class ModelHints : IPhraseIndex
{
    const string Asset="Models/ko-shortcuts.hko";
    const int Bytes=3278723, Header=40, Stride=38;
    const string Digest="828E976C84C71539B93372AE739B8FF57A5EB59E399E74A08A6213F7C3C14415";
    readonly byte[] packed;
    readonly int count;
    internal ModelHints(Mod mod)
    {
        try {
            if(!mod.FileExists(Asset))return;
            using var file=mod.GetFileStream(Asset);
            var bytes=GC.AllocateUninitializedArray<byte>(Bytes);
            file.ReadExactly(bytes);
            if(file.ReadByte()!=-1 || !bytes.AsSpan(0,4).SequenceEqual("KHI8"u8) ||
                Convert.ToHexString(bytes.AsSpan(4,32))!=Manifest.Files["opus-layers"].Digest ||
                Convert.ToHexString(SHA256.HashData(bytes))!=Digest)return;
            int entries=BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(36));
            if(entries<=0 || entries>60000 || Header+Stride*entries>=bytes.Length)return;
            packed=bytes;
            count=entries;
        } catch(Exception) {
            // No index is required. The local model still handles these inputs.
        }
    }
    public bool Find(ModelInput input,out string answer)
    {
        answer=null;
        if(count==0 || !string.IsNullOrEmpty(input.Previous) || string.IsNullOrEmpty(input.Text) ||
            (uint)input.Role>9 || input.Text.Length>4096)return false;
        int size=Encoding.UTF8.GetByteCount(input.Text)+1;
        Span<byte> buffer=size<=512?stackalloc byte[size]:new byte[size];
        buffer[0]=(byte)('0'+input.Role);
        Encoding.UTF8.GetBytes(input.Text,buffer[1..]);
        Span<byte> key=stackalloc byte[32];
        SHA256.HashData(buffer,key);
        int lo=0,hi=count-1;
        while(lo<=hi){
            int index=(lo+hi)>>1;
            var entry=packed.AsSpan(Header+Stride*index,Stride);
            int order=key.SequenceCompareTo(entry[..32]);
            if(order<0){hi=index-1;continue;}
            if(order>0){lo=index+1;continue;}
            int offset=BinaryPrimitives.ReadInt32LittleEndian(entry[32..]);
            int length=BinaryPrimitives.ReadUInt16LittleEndian(entry[36..]);
            if(length<1 || length>1500 || offset<Header+count*Stride || offset>packed.Length-length)return false;
            string decoded=Encoding.UTF8.GetString(packed,offset,length);
            if(RetryPolicy.Request(input,decoded))return false;
            answer=decoded;
            return true;
        }
        return false;
    }
}
