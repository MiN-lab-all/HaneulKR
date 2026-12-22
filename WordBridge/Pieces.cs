using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
namespace WordBridge;
// SentencePiece Unigram for the Marian source, BPE for M2M100.
// The Marian target vocabulary is different from its source vocabulary.
internal sealed class Pieces
{
    readonly Dictionary<string,(int id,float score)> input=new(StringComparer.Ordinal);
    readonly Dictionary<string,int> ids=new(StringComparer.Ordinal);
    internal readonly string[] Output;
    readonly bool multi;
    readonly int width;

    internal Pieces(Stream path,bool m)
    {
        multi=m;
        using var b = new BinaryReader(path);
        string ReadPiece() {
            int length=b.ReadInt32();
            if(length is <0 or >8192)throw new InvalidDataException();
            var raw=b.ReadBytes(length);
            if(raw.Length!=length)throw new EndOfStreamException();
            return Encoding.UTF8.GetString(raw);
        }
        int n=b.ReadInt32();
        if(n is <1 or >200000)throw new InvalidDataException();
        for(int i=0;i<n;i++) {
            string s=ReadPiece();
            input[s]=(i,b.ReadSingle());
            width=Math.Max(s.Length,width);
        }
        int count=b.ReadInt32();
        if(count is <1 or >200000)throw new InvalidDataException();
        Output=new string[count];
        for(int i=0;i<Output.Length;i++) {
            Output[i]=ReadPiece();
            if(multi) ids[Output[i]]=i;
        }
        if(path.Position!=path.Length)throw new InvalidDataException();
    }

    internal long Language(string code)=>ids["__"+code+"__"];
    internal long[] Encode(string s)
    {
        var result = new List<long>();
        if(multi) result.Add(Language("en"));
        foreach(string value in s.Normalize(NormalizationForm.FormKC).Split((char[])null,StringSplitOptions.RemoveEmptyEntries)) {
            var word="▁"+value;
            if(word.Length>100) return Array.Empty<long>();
            if(multi) Bpe(word,result); else Unigram(word,result);
        }
        result.Add(2);
        return result.ToArray();
    }

    void Bpe(string word,List<long> result)
    {
        var items=word.Select(c=>c.ToString()).ToList();
        for(;;) {
            int at=-1; float score=float.NegativeInfinity;
            for(int i=0;i+1<items.Count;i++) {
                if(input.TryGetValue(items[i]+items[i+1],out var piece) && piece.score>score) {
                    at=i;score=piece.score;
                }
            }
            if(at<0)break;
            items[at]+=items[at+1];
            items.RemoveAt(at+1);
        }
        foreach(var item in items)result.Add(ids.GetValueOrDefault(item,3));
    }
    void Unigram(string word,List<long> result)
    {
        int start=result.Count,n=word.Length;
        var best = new (float score,int index,int id)[n+1];
        for(int j=1;j<=n;j++) {
            best[j]=(best[j-1].score-50,j-1,0);
            for(int i=Math.Max(0,j-width);i<j;i++)
                if(input.TryGetValue(word[i..j],out var p) && best[i].score+p.score>best[j].score)
                    best[j]=(best[i].score+p.score,i,p.id);
        }
        for(int j=n;j>0;j=best[j].index)result.Add(best[j].id);
        result.Reverse(start,result.Count-start);
    }
}


