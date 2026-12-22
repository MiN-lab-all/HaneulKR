using System;
using System.Text;

namespace WordBridge;

// Restore layout after dictionary lookup or model decoding. Horizontal space before
// a break is part of the source row. The start of a Korean fragment may attach
// directly to a name or number, so never infer its leading space here.
internal static class LineLayout
{
    static bool Padded(string text)
    {
        if(text.Length==0)return false;
        if(text[^1] is ' ' or '\t')return true;
        int i=0;
        while(i<text.Length){
            int offset=text.AsSpan(i).IndexOfAny('\r','\n');
            if(offset<0)break;
            if(offset>0 && (text[i+offset-1] is ' ' or '\t'))return true;
            i+=offset+1;
        }
        return false;
    }
    static int Content(string s,int start,int end)
    {
        while(end>start && (s[end-1] is ' ' or '\t'))end--;
        return end;
    }
    static int End(string s,int start)
    {
        int length=s.AsSpan(start).IndexOfAny('\r','\n');
        return length<0?s.Length:start+length;
    }
    static int BreakLength(string s,int end)=>end==s.Length?0:s[end]=='\r'&&end+1<s.Length&&s[end+1]=='\n'?2:1;
    internal static string Restore(string source,string text)
    {
        if(string.IsNullOrEmpty(source)||string.IsNullOrEmpty(text)||(!Padded(source)&&!Padded(text)))return text;
        StringBuilder result=null;
        int a=0,b=0,copied=0;
        while(true){
            int x=End(source,a),y=End(text,b);
            int nl=BreakLength(source,x);
            if(nl!=BreakLength(text,y)||!source.AsSpan(x,nl).SequenceEqual(text.AsSpan(y,nl)))return text;
            int u=Content(source,a,x),v=Content(text,b,y);
            if((u==a)!=(v==b))return text;
            if(!source.AsSpan(u,x-u).SequenceEqual(text.AsSpan(v,y-v))){
                result??=new StringBuilder(text.Length);
                result.Append(text,copied,v-copied);
                result.Append(source,u,x-u);
                copied=y;
            }
            if(nl==0)break;
            a=x+nl;b=y+nl;
        }
        return result==null?text:result.Append(text,copied,text.Length-copied).ToString();
    }
}
