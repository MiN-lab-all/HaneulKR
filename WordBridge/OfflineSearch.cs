using System;
using System.Collections.Generic;

namespace WordBridge;

// Bounded second-pass decoding for Korean failures, never part of the usual
// greedy path. The caller supplies the acceptance test on decoded, masked text.
// Each model clone owns its prefix/KV storage; the token tables remain shared.
internal sealed partial class OfflineModel
{
    const int Width=3;
    readonly record struct Hypothesis(string Text,double LogProbability,int Previous,int Repeat,byte[] Route);
    readonly record struct Extension(int Parent,int Token,double LogProbability,int Repeat);

    internal string Recover(string text,int role,string previous,Func<string,bool> valid)
    {
        if(multi || string.IsNullOrEmpty(text) || text.Length>190 || valid==null)return null;
        int count=Prepare(text,role,previous);
        if(count==0)return null;
        int limit=Math.Min(96,count*3+10);
        var parents=new Hypothesis[Width];
        var next=new Hypothesis[Width];
        parents[0]=new("",0,32000,0,new byte[Limit]);
        var pool=new List<Extension>(Width*Width);
        int paths=1;
        string winner=null;
        double best=double.NegativeInfinity;
        Span<int> top=stackalloc int[Width];
        for(int t=0;t<limit;t++){
            pool.Clear();
            for(int p=0;p<paths;p++){
                var live=parents[p];
                Embed(live.Previous,t,dest[0]);
                foreach(var layer in decoder){
                    ct.ThrowIfCancellationRequested();pace?.Invoke();
                    layer.SelectPrefix(live.Route,t,p,Width);
                    layer.Run(dest,1,t,count,false);
                }
                pace?.Invoke();
                logits.Project(dest[0],scores);
                top.Fill(-1);
                float threshold=float.NegativeInfinity;
                for(int k=2;k<32000;k++){
                    float v=scores[k];
                    if(v<=threshold || !float.IsFinite(v) || k==live.Previous && live.Repeat>=2)continue;
                    int slot=Width-1;
                    while(slot>0 && (top[slot-1]<0 || v>scores[top[slot-1]])){
                        top[slot]=top[slot-1];slot--;
                    }
                    top[slot]=k;
                    if(top[Width-1]>=0)threshold=scores[top[Width-1]];
                }
                if(top[0]<0)continue;
                float peak=scores[top[0]];
                double norm=0;
                for(int k=2;k<32000;k++)norm+=MathF.Exp(scores[k]-peak);
                double bias=live.LogProbability-peak-Math.Log(norm);
                foreach(int k in top){
                    if(k<2 || k>=pieces.Output.Length)continue;
                    double value=bias+scores[k];
                    if(k==2){
                        if(t==0)continue;
                        string candidate=live.Text.Replace('▁',' ').Trim();
                        var rank=value/(5+t+1);
                        if(rank>best && candidate.Length>0 && valid(candidate)){
                            best=rank;winner=candidate;
                        }
                    }else pool.Add(new Extension(p,k,value,k==live.Previous?live.Repeat+1:0));
                }
            }
            if(pool.Count==0)break;
            pool.Sort(static(a,b)=>{
                int cmp=b.LogProbability.CompareTo(a.LogProbability);
                if(cmp!=0)return cmp;
                int n=a.Parent.CompareTo(b.Parent);
                return n!=0?n:a.Token.CompareTo(b.Token);
            });
            if(winner!=null && best>=pool[0].LogProbability/(5+t+3))break;
            paths=Math.Min(Width,pool.Count);
            for(int i=0;i<paths;i++){
                var extension=pool[i];
                var old=parents[extension.Parent];
                var route=next[i].Route??new byte[Limit];
                Array.Copy(old.Route,route,t);
                route[t]=(byte)extension.Parent;
                next[i]=new(old.Text+pieces.Output[extension.Token],extension.LogProbability,
                    extension.Token,extension.Repeat,route);
            }
            (parents,next)=(next,parents);
        }
        return winner;
    }
}
