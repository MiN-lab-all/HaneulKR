using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Collections.Generic;
using System.Security.Cryptography;
using Terraria.ModLoader;
namespace HaneulKR;
// Compact deterministic Korean decoder responses, indexed by the exact preprocessed input.
// Output still follows the live model's full validation, formatting and terminology path.
internal sealed class ModelHints {
    readonly Dictionary<string,string> hints=new(StringComparer.Ordinal);
    internal ModelHints(Mod mod) {
        if(!mod.FileExists("Models/ko-shortcuts.hko"))return;
        try {
            using var file=mod.GetFileStream("Models/ko-shortcuts.hko");
            using var packed=new BrotliStream(file,CompressionMode.Decompress);
            using var data=new BinaryReader(packed,Encoding.UTF8);
            int count=data.ReadInt32();
            if(count<0 || count>60000)return;
            for(int i=0;i<count;i++){
                byte[] key=data.ReadBytes(32);
                int size=data.ReadUInt16();
                if(size<1 || size>1500 || key.Length!=32)throw new InvalidDataException();
                byte[] text=data.ReadBytes(size);
                if(text.Length!=size)throw new InvalidDataException();
                hints.Add(Convert.ToHexString(key),Encoding.UTF8.GetString(text));
            }
        }catch(Exception){hints.Clear();}
    }
    internal bool Find(string prompt,out string answer){
        answer=null;
        return hints.Count>0 && hints.TryGetValue(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(prompt))),out answer);
    }
}
