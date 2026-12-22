using System;
using System.Text.RegularExpressions;

namespace WordBridge;

// User-entered world codes and machine-readable list delimiters are data.
// Do not treat an ordinary reference to seeds or plant items as world codes.
internal static class ControlLiterals
{
    static readonly Regex Rows=new(@"\r\n|[\n\r]|\\n",RegexOptions.CultureInvariant);
    internal static string SeedRow(string raw)
    {
        if(raw==null||raw.Length is <7 or >512||!raw.Contains(':')||raw.AsSpan().IndexOfAny('\r','\n')>=0||
           raw.Contains("\\n",StringComparison.Ordinal))return null;
        var line=raw.AsSpan().TrimStart();
        int offset=raw.Length-line.Length;
        bool explicitWorld=line.StartsWith("World seed:",StringComparison.OrdinalIgnoreCase)||
                           line.StartsWith("World seeds:",StringComparison.OrdinalIgnoreCase);
        if(!explicitWorld&&!(line.StartsWith("Seeds:",StringComparison.OrdinalIgnoreCase)&&line.Contains('|')))return null;
        int colon=line.IndexOf(':');
        var payload=line[(colon+1)..];
        if(payload.Trim().IsEmpty||payload.IndexOfAny('[',']','<')>=0||payload.Contains("://",StringComparison.Ordinal))return null;
        return raw[..offset]+(explicitWorld?"월드 시드":"시드")+line[colon..].ToString();
    }
    const RegexOptions R=RegexOptions.IgnoreCase|RegexOptions.CultureInvariant|RegexOptions.ExplicitCapture;
    static readonly Regex FormatRule=new(@"\A(?<op>keep|preserve|include|retain|do not remove|don't remove|do not omit|don't omit) (?:all )?(?:the )?(?<type>leading zeros?|leading zeroes|trailing zeros?|trailing zeroes|leading spaces?|trailing spaces?|capital letters|uppercase letters|lowercase letters|letter case|capitalization|hyphens|spaces|punctuation)(?: when (?<input>entering|copying|pasting|typing|using) (?:this|the|a) (?<key>seed|world seed|key|name|code|value|command|password))?\.?\z",R);
    static readonly Regex Paste=new(@"\A(?<op>copy|paste|enter|type) (?:the |this |your )?(?<kind>value|code|seed|world seed|text|name|command) (?:in|into|to) (?:the |this )?(?<field>seed|world seed|name|world name|search|command|password|text|chat|code) (?:box|field|input|input field)\.?\z",R);
    static string Field(string key)=>key.ToLowerInvariant()switch{
        "seed"=>"시드","world seed"=>"월드 시드","value"=>"값","name"=>"이름","command"=>"명령어",
        "key"=>"키","code"=>"코드","password"=>"비밀번호","world name"=>"월드 이름","search"=>"검색",
        "text"=>"텍스트","chat"=>"채팅",_=>null};
    internal static string Instruction(string line)
    {
        if(line.Length is <12 or >136||line.AsSpan().IndexOfAny('\r','\n','[')>=0)return null;
        if(!line.Contains(' ')||"kpridcet".IndexOf(char.ToLowerInvariant(line[0]))<0)return null;
        var g=FormatRule.Match(line).Groups;
        if(g["type"].Success){
            var part=g["type"].Value.ToLowerInvariant() switch{
                "leading zero" or "leading zeros" or "leading zeroes"=>"맨 앞자리의 영을",
                "trailing zero" or "trailing zeros" or "trailing zeroes"=>"맨 뒷자리의 영을",
                "leading space" or "leading spaces"=>"앞쪽 공백을","trailing space" or "trailing spaces"=>"뒤쪽 공백을",
                "capital letters" or "uppercase letters"=>"대문자를","lowercase letters"=>"소문자를",
                "letter case" or "capitalization"=>"대소문자 구분을","hyphens"=>"하이픈을","spaces"=>"공백을",
                "punctuation"=>"문장 부호를",_=>null};
            if(part==null)return null;
            var prefix="";
            if(g["input"].Success){
                var name=Field(g["key"].Value);
                if(name==null)return null;
                prefix=name+((name[^1]-'가')%28==0?"를 ":"을 ")+(g["input"].Value.ToLowerInvariant()switch{
                    "copying"=>"복사할 때 ","pasting"=>"붙여넣을 때 ","using"=>"사용할 때 ",_=>"입력할 때 "});
            }
            return prefix+part+" 그대로 유지하세요.";
        }
        if(!line.Contains("seed",StringComparison.OrdinalIgnoreCase)&&!line.EndsWith("field.",StringComparison.OrdinalIgnoreCase))return null;
        g=Paste.Match(line).Groups;
        if(!g["field"].Success)return null;
        var dest=Field(g["field"].Value);var what=Field(g["kind"].Value);
        var op=g["op"].Value.ToLowerInvariant()switch{
            "copy"=>"복사하세요.","paste"=>"붙여넣으세요.",_=>"입력하세요."};
        return dest==null||what==null?null:(line.Contains(" this "+g["kind"].Value+" ",StringComparison.OrdinalIgnoreCase)?"이 ":"")+
            what+((what[^1]-'가')%28==0?"를 ":"을 ")+dest+" 입력란에 "+op;
    }
    internal delegate string RenderOption(string text, ref int budget);
    // Separate top-level options before inference. Preserve whitespace and empty
    // columns exactly. Tags, template alternatives, commands and code never
    // participate in a split. The caller supplies one shared inference budget.
    internal static string Options(string line,RenderOption render,ref int budget)
    {
        if(line==null||line.Length is <3 or >2048||!line.Contains('|')||
           line.AsSpan().IndexOfAny('\n','\r','\\')>=0||line.Contains("{$",StringComparison.Ordinal)||
           line.Contains("://",StringComparison.Ordinal)||SeedRow(line)!=null)return null;
        int squares=0,braces=0,cells=1;
        foreach(char c in line){
            switch(c){
                case '[':squares++;break;
                case ']':if(--squares<0)return null;break;
                case '{':braces++;break;
                case '}':if(--braces<0)return null;break;
                case '|':if(squares!=0||braces!=0||++cells>32)return null;break;
            }
        }
        if(squares!=0||braces!=0)return null;
        string[] parts=line.Split('|',StringSplitOptions.None);
        // A slash in the first column may denote a whole command expression.
        foreach(string part in parts){
            var body=part.AsSpan().TrimStart();
            if(body.IsEmpty)continue;
            if(body[0]=='/'||body.StartsWith("! ",StringComparison.Ordinal))return null;
        }
        for(int n=0;n<parts.Length;n++){
            string part=parts[n],token=part.Trim();
            if(token.Length<2||SourceRules.StandaloneId.IsMatch(token)||!HasLetters(token))continue;
            if((token.StartsWith("[i:",StringComparison.Ordinal)||token.StartsWith("[i/",StringComparison.Ordinal))&&
               token.IndexOf(']')==token.Length-1)continue;
            if(token.StartsWith('{')&&token.IndexOf('}')==token.Length-1)continue;
            string value=OptionLabels.Cell(token,line)??render(token,ref budget);
            if(string.IsNullOrWhiteSpace(value)||value==token||value.AsSpan().IndexOfAny('|','\n','\r')>=0||
               value.Contains("\\n",StringComparison.Ordinal)||value.Contains("{$",StringComparison.Ordinal))continue;
            int begin=part.Length-part.TrimStart().Length;
            parts[n]=part[..begin]+value.Trim()+part[(begin+token.Length)..];
        }
        return string.Join('|',parts);
    }
    static bool HasLetters(string word)
    {
        foreach(char c in word)if(char.IsAsciiLetter(c))return true;
        return false;
    }
    static bool Counts(string original,string translated)
    {
        int i=0,j=0;
        while(true){
            int a=original.IndexOf('|',i),b=translated.IndexOf('|',j);
            if(a<0||b<0)return a==b&&(original.AsSpan(i).Trim().IsEmpty==translated.AsSpan(j).Trim().IsEmpty);
            if(original.AsSpan(i,a-i).Trim().IsEmpty!=translated.AsSpan(j,b-j).Trim().IsEmpty)return false;
            i=a+1;j=b+1;
        }
    }
    internal static bool Intact(string original,string translated)
    {
        if(!original.Contains('|')&&!translated.Contains('|')&&!original.Contains("world seed",StringComparison.OrdinalIgnoreCase))return true;
        var from=Rows.Split(original);var to=Rows.Split(translated);
        if(from.Length!=to.Length)return false;
        for(int i=0;i<from.Length;i++){
            if((from[i].Contains('|')||to[i].Contains('|'))&&!Counts(from[i],to[i]))return false;
            if(SeedRow(from[i]) is string code){
                int end=to[i].IndexOf(':');
                if(end<=0||!to[i].AsSpan(end).SequenceEqual(code.AsSpan(code.IndexOf(':'))))return false;
            }
        }
        return true;
    }
}
