using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using static WordBridge.SourceRules;

namespace WordBridge;

// The player-visible text is validated after tag restoration and again after any correction.
// Unsafe predictions never overwrite the original text.
internal sealed class TranslationCheck : ITranslationCheck
{
    readonly string lang;
    internal TranslationCheck(string lang)=>this.lang=lang;
    // In tML {^0:Mod;Mods}, the two strings are display text. Only the signed-off
    // Korean catalogue can localize them. The index, two branches and order are fixed.
    static readonly Regex PluralForm=new(@"^\{\^(?<index>[0-9]{1,2}):(?:[a-zA-Z]{1,24};[a-zA-Z]{1,24}|[가-힣]{1,8};[가-힣]{1,8})\}$",RegexOptions.None);
    static string FormatSignature(string part){
        if(part.StartsWith("{^",StringComparison.Ordinal)){
            var m=PluralForm.Match(part);
            if(m.Success)return "{^"+m.Groups["index"].Value+":;}";
        }
        return part;
    }
    static readonly string[] FixedLinks={
        "https://github.com/JavidPack/BossChecklist/wiki/[1.4.4]-Boss-Log-Entry-Mod-Call",
        "https://github.com/JavidPack/BossChecklist/wiki/[1.4.4]-Other-Mod-Calls",
        "(https://github.com/ScalarVector1/StructureHelper/wiki/Saving-Custom-Data)",
        "https://github.com/ScalarVector1/DragonLens/wiki",
        "[c/3989FF:https://fargosmods.wiki.gg]!"
    };
    static readonly Regex Chance=new(@"(?<![a-zA-Z0-9.])(\d+) in (\d+)(?= chance\b)",RegexOptions.None|RegexOptions.IgnoreCase);
    // Preserve comparisons against a quantity, including a formatted slot.
    // A colour tag, a control or an angle-delimited name is never a comparison.
    static readonly Regex QuantitySign=new(@"[<>](?!=)(?= *(?:[+-]?(?:\d|\{[a-zA-Z0-9_]+(?::[^{}\r\n]+)?\})))|(?<=[\d%}]) *(?:[<>]=?|[+\-*/]) *(?=[{])",RegexOptions.CultureInvariant);
    static bool OperatorsMatch(string a,string b){
        if((a.Contains('<')||a.Contains('>')||b.Contains('<')||b.Contains('>')||a.Contains('}')||b.Contains('}')) &&
           !QuantitySign.Matches(TextTokens.ClearFormatting(a)).Select(m=>m.Value.Trim()).SequenceEqual(QuantitySign.Matches(TextTokens.ClearFormatting(b)).Select(m=>m.Value.Trim())))return false;
        bool before=Operations.IsMatch(a),after=Operations.IsMatch(b);
        if(!before&&!after)return true;
        if(before && !after)return false;
        // English can spell a probability as "1 in 3 chance". Allow 1/3 only
        // when that same ordered numerator and denominator occurs in this source.
        if(after && b.Contains('/') && a.Contains(" in ",StringComparison.OrdinalIgnoreCase))
            a=Chance.Replace(a,m=>b.Contains(m.Groups[1].Value+"/"+m.Groups[2].Value,StringComparison.Ordinal)
                ? m.Groups[1].Value+"/"+m.Groups[2].Value:m.Value);
        return Operations.Matches(a).Select(m=>m.Value.Trim()).SequenceEqual(Operations.Matches(b).Select(m=>m.Value.Trim()));
    }
    public bool Accept(string a,string b,Origin source=Origin.Automatic) {
        bool personal=source==Origin.Personal,catalogue=source==Origin.Reviewed;
        if(string.IsNullOrEmpty(a))return false;
        if(string.IsNullOrWhiteSpace(b)||b==a||b.Length>Math.Max(180,a.Length*3))return false;
        if(b.Contains("{$") && !(catalogue && a.EndsWith("\n{$}",StringComparison.Ordinal) && b.EndsWith("\n{$}",StringComparison.Ordinal)))return false;
        if(lang=="ko" && !personal && !catalogue && (ProgressCount.Reversed(a,b)||!DurationLabels.Preserved(a,b)||!SelectorLanguage.Intact(a,b)))return false;
        if(lang=="ko" && !personal && !ControlLiterals.Intact(a,b))return false;
        string check=b;
        if(catalogue){
            // Three signed-off host-only help panels use the loopback example
            // or a literal angle-bracket argument. Bind the complete pair first.
            // No dynamic IP, user data or arbitrary tag is exempted.
            if(a.Contains("127.0.0.1",StringComparison.Ordinal) || a.Contains("/qotpassword <password>",StringComparison.Ordinal)){
                switch(SourceRules.Id(a,b)){
                    case "F25C1DDF1919B1A159C7C3A321423EBDAA894043E483BEA38AFB78C434B41F5D":
                    case "9CF084E35722FCB10957B6F0BDFED7CA0B735E27DD7EFB2E873D32AD5717CF9E":
                        check=b.Replace("127.0.0.1","",StringComparison.Ordinal);break;
                    case "B4544B72ED446B0E185128E6983D174BF63AC9E43C7DA959ED310BB9D186C696":
                        check=b.Replace("<password>","",StringComparison.Ordinal);break;
                }
            }
            // The complete, reviewed host messages below contain a public
            // support address and a literal C# generic type. The same tokens
            // in generated or edited messages still fail normal validation.
            if(a.Contains("support@terraria.org",StringComparison.Ordinal) &&
               SourceRules.Id(a,b)=="2DC37C5AA51E51D15FC47C6611544D2624A3B8EFC795107C5DE383FEF6D5EF52")
                check=b.Replace("support@terraria.org","",StringComparison.Ordinal);
            if(a.Contains("Mod.Find<ModItem>().Type",StringComparison.Ordinal) &&
               SourceRules.Id(a,b)=="99302AFA5A0232DAE6283B73C40CBC536FF7551E52E3528CD1FA18313E7E9E9E")
                check=b.Replace("Mod.Find<ModItem>().Type","",StringComparison.Ordinal);
            // Only the exact, already reviewed display label can keep this internal link.
            // No general exception for URLs. A one-character edit fails the check.
            if(a.StartsWith("GitHub: https://github.com/487666123/ImproveGame ",StringComparison.Ordinal) &&
               SourceRules.Id(a,b)=="13B3133AB9ABFB8CC08F65956207C74572655AAA06D9DCE34321615811894D25")
                check="클릭해서 열기";
            if(a.StartsWith("Discord: https://discord.gg/",StringComparison.Ordinal) &&
               SourceRules.Id(a,b)=="24A794757CA10DF1C8B50AB1F1A42A57EC9673FF181424D3D56F2528E0B85790")
                check="클릭해서 열기";
            // Literal command argument and Windows filename character list.
            // Pin both the complete source and the complete reviewed result.
            if(a.Contains("<number>",StringComparison.Ordinal) || a.Contains("<, >",StringComparison.Ordinal)){
                switch(SourceRules.Id(a,b)){
                    case "1B74720A2E9CF5B80360B9BC0C3AF50B6B1459C35643C1DDA5BE88FF9758EEE4":
                    case "9C02ED9136ABDDBA3BA016469DBAF125B3D900513902DE16650B85CF81D589B5":
                    case "B2D353CC842D0571262D4946E31C7C97309484947EE57EDF7ADBA0945C0ACEBE":
                        check=check.Replace("<number>","",StringComparison.Ordinal)
                                   .Replace("<, >","",StringComparison.Ordinal);
                        break;
                }
            }
            // Angle-delimited UI prompts are not XML tags. Only these exact pairs are display text.
            if((a,b) is ("<Unbound>","<미지정>") or ("<Empty>","<비어 있음>") or ("<Leave Blank For Random>","<비워 두면 무작위 생성>"))check="표시";
            // The catalogue has already matched the exact key AND text. A reviewed link
            // must match an existing suffix byte-for-byte. It is never followed by this mod.
            if(a.StartsWith("<Seth> ",StringComparison.Ordinal) && b.StartsWith("<Seth> ",StringComparison.Ordinal))check=b[7..];
            if(a.StartsWith("<Spirit> ",StringComparison.Ordinal) && b.StartsWith("<Spirit> ",StringComparison.Ordinal))check=b[9..];
            if(a.StartsWith("<Menace> ",StringComparison.Ordinal) && b.StartsWith("<Menace> ",StringComparison.Ordinal))check=b[9..];
            if((a,b) is ("<Message was deleted by staff>","<운영진이 메시지를 삭제했습니다>")
                or ("<User {0} was banned>","<사용자 {0} 님이 차단되었습니다>")
                or ("<User {0} was muted>","<사용자 {0} 님의 채팅이 금지되었습니다>"))check=b[1..^1];
            if(check.Contains("//",StringComparison.Ordinal)){
                foreach(var suffix in FixedLinks)
                    if(a.EndsWith(suffix,StringComparison.Ordinal)&&check.EndsWith(suffix,StringComparison.Ordinal)){check=check[..^suffix.Length];break;}
                // Console-style UI headings use a standing // separator. Never exempt a URL or path.
                if(check.StartsWith("// ",StringComparison.Ordinal)&&a.StartsWith("// ",StringComparison.Ordinal))check=check[3..];
                else if(check.Contains(" // ",StringComparison.Ordinal)&&a.Contains(" // ",StringComparison.Ordinal))
                    check=check.Replace(" // "," ");
            }
            // The two literal argument names belong to an exact, reviewed usage hint.
            if(a=="Usage: /dummy <attribute> <value> (case-insensitive)" &&
               b=="사용법: /dummy <attribute> <value> (대소문자 구분 없음)")
                check=b.Replace("<attribute> <value>","",StringComparison.Ordinal);
            if(a=="Previously Upgraded World: <{0}> | Recorded Level: <{1}>" && b.Contains("<{0}>") && b.Contains("<{1}>"))
                check=b.Replace("<{0}>","{0}").Replace("<{1}>","{1}");
        }
        if(Unsafe.IsMatch(TextTokens.ClearFormatting(check)))return false;
        if((a.Contains('\r')||b.Contains('\r')) && !Patterns.Matches(a,@"\r\n|\n|\r").Select(m=>m.Value).SequenceEqual(Patterns.Matches(b,@"\r\n|\n|\r").Select(m=>m.Value)))return false;
        if(!NpcText.PreservesScript(a,b)||!OperatorsMatch(a,b))return false;
        if(lang=="ko"&&!personal&&!catalogue&&b.Contains("회사 소개",StringComparison.Ordinal)&&
            !a.Contains("About Us",StringComparison.OrdinalIgnoreCase)&&!a.Contains("company",StringComparison.OrdinalIgnoreCase))return false;
        if((a.Contains('\t')||b.Contains('\t')) && a.Count(c=>c=='\t')!=b.Count(c=>c=='\t'))return false;
        if(lang=="ko" && !personal && Patterns.IsMatch(a,@"\b(?:press|hold|tap|release|click|holding|pressing|held|key|mouse|down)\b",RegexOptions.IgnoreCase)){
            foreach(var k in new[]{"Shift","Ctrl","Alt","LMB","RMB","Tab","Esc","Spacebar"}){
                if(a.Contains(k,StringComparison.Ordinal)&&Patterns.IsMatch(a,@"\b"+k+@"\b")&&!b.Contains(k,StringComparison.Ordinal) && !b.Contains(k.ToUpperInvariant(),StringComparison.Ordinal) && !(k=="RMB"&&b.Contains("우클릭")) && !(k=="LMB"&&b.Contains("좌클릭")))return false;
            }
        }
        bool script=lang switch{
            "ko"=>Korean.IsMatch(b),"ja"=>Patterns.IsMatch(b,@"[\u3040-\u30ff\u3400-\u9fff]"),"zh"=>Patterns.IsMatch(b,@"[\u3400-\u9fff]"),
            "ru"=>Patterns.IsMatch(b,@"[\u0400-\u052f]"),_=>Patterns.IsMatch(b,@"[a-zA-Z\u00c0-\u024f]")
        };
        if(!script && !(catalogue && lang=="ko" && a=="{0} the {1}" && b=="{0} ({1})"))return false;
        IEnumerable<string> Numbers(string s)=>Number.Matches(Format.Replace(s," ")).Select(m=>m.Value);
        if(a.Contains("legend_Text",StringComparison.Ordinal)&&
            !a.Split('\n').Select(x=>x.Contains("legend_Text",StringComparison.Ordinal)).SequenceEqual(b.Split('\n').Select(x=>x.Contains("legend_Text",StringComparison.Ordinal))))return false;
        IEnumerable<string> Tags(string s)=>Format.Matches(s).Select(m=>catalogue?FormatSignature(m.Value):m.Value);
        if(!Numbers(a).SequenceEqual(Numbers(b))||!Tags(a).SequenceEqual(Tags(b)))return false;
        if(a.Contains('\n')||a.Contains('\r')||a.Contains("\\n",StringComparison.Ordinal)){
            string[] x=Rows.Split(a),y=Rows.Split(b);
            if(x.Length!=y.Length)return false;
            for(int i=0;i<x.Length;i++){
                if(string.IsNullOrWhiteSpace(x[i])!=string.IsNullOrWhiteSpace(y[i]))return false;
                if(!Numbers(x[i]).SequenceEqual(Numbers(y[i])))return false;
                // Bare CR is not captured by Format, but it still separates rows.
                if(a.Contains('\r') && !Tags(x[i]).SequenceEqual(Tags(y[i])))return false;
            }
        }
        return true;
    }
    static readonly Regex Rows=new(@"\r\n|[\n\r]|\\n",RegexOptions.None);
}
