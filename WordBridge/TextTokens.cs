using System.Text.RegularExpressions;
namespace WordBridge;
internal static class TextTokens {
    const string Angles=@"<(?:/?color(?:=#[0-9a-fA-F]{3,8})?|/?[bisu]|/?size(?:=[0-9]{1,3})?|left|right|ModPackName|item name|[A-Z][A-Z_0-9]{1,25}|/(?:[cdsam]|delay|color|size|appear|movement)|(?:[cdsam]|delay|color|size|appear|movement):[a-zA-Z0-9.]{1,25})>";
    internal const string Special=Angles+@"|(?<![A-Za-z0-9_.])@[A-Za-z_][A-Za-z0-9_]{0,31}(?![A-Za-z0-9_])|(?<![0-9])%(?:[1-9]\d*\$)?[-+0]?\d*(?:\.\d+)?[sdifuxXc](?![A-Za-z0-9_])|%%|\\(?:r|t|n|\\|""|u[a-fA-F0-9]{4})|(?<=:)/[a-zA-Z][a-zA-Z0-9_]{1,28}(?=\])|\[(?:@[A-Za-z0-9]{1,16}|\d+(?:\.\d+)*|Space/ESC|[A-Z][A-Z_0-9]{0,44}|[a-zA-Z]+_[a-zA-Z_0-9]{1,40}|Line|Name|Content|Click|Shift|Space|down|Release|legend|Lang4)\]|\[(?:cebuff|cbuffplr|cbuff|qotglyph|h|s|rg(?:/[^:\]\r\n]+)?):[^\]\r\n]+\]";
    static readonly Regex Angle=new(Angles,Patterns.Compile|RegexOptions.CultureInvariant);
    internal static string ClearFormatting(string s)=>s.Contains('<')?Angle.Replace(s," "):s;
}
