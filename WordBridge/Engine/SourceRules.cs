using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace WordBridge;

internal static class SourceRules
{
    internal static string Id(string k,string v)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(k+"\n"+v)));
    internal static readonly Regex Korean=new(@"[가-힣ㄱ-ㅎㅏ-ㅣ]", RegexOptions.Compiled);
    // 서식, 특수 아이콘, 대화 조건, 줄바꿈과 모든 색상 시작/종료를 보존한다.
    internal static readonly Regex Format=new(TextTokens.Special+@"|\\n|(?m:^[%$&^]+)|\{[^{}\r\n]*\}|[{}]|\[(?:i(?:/[^:\]]+)?|image|item|centeritem|g|a|glyph|achieve|p|npc):[^\]\r\n]+\]|\[[A-Za-z]+(?:/[^:\]\r\n]+)?:|[\[\]\n]", RegexOptions.Compiled);
    internal static readonly Regex Number=new(@"(?<!\w)[+-]?\d+(?:[.]\d+)?%?|\d+(?:[.]\d+)?%?|%",RegexOptions.Compiled);
    internal static readonly Regex Operations=new(@"(?:<=|>=|==|!=|×|÷|±|≤|≥|→|↑|↓)|(?<=\d) *(?:[*/+=]|-(?= *\d)) *(?=[\d{])|(?<![a-zA-Z0-9])(?:[+-])(?=\{\d+)",RegexOptions.Compiled);
    internal static readonly Regex HexValue=new(@"^\s*#?(?:[0-9a-fA-F]{3,4}|[0-9a-fA-F]{6}|[0-9a-fA-F]{8})\s*$",RegexOptions.None);
    internal static readonly Regex HexKey=new(@"(?:colou?r|palette|hex|tint|rgba?)",RegexOptions.None|RegexOptions.IgnoreCase);
    internal static readonly Regex StandaloneId=new(@"^(?::[A-Za-z0-9_]{2,48}:|':[A-Za-z0-9_]{2,48}:'|"":[A-Za-z0-9_]{2,48}:""|\w+(?::|/|\\)[a-zA-Z0-9_]+(?:[./\\][a-zA-Z0-9_-]+)+|[a-zA-Z][a-zA-Z0-9_]*_[a-zA-Z0-9_]+|[A-Za-z0-9_]+(?:\.[a-zA-Z_][a-zA-Z_0-9]*){2,})$",RegexOptions.None);
    internal static readonly Regex SafeKey=new(@"^Mods\.[A-Za-z0-9_]+\.[A-Za-z0-9_.-]+$",RegexOptions.Compiled);
    internal static readonly Regex Unsafe=new(@"(?<![vV])(?:\d{1,3}\.){3}\d{1,3}\b|\b\d{3}[- ]\d{3,4}[- ]\d{4}\b|\b(?:[A-Fa-f0-9]{32,}|[A-Za-z0-9+/]{48,})\b|https?://|[\\/]{2}|[A-Za-z]:\\|@\w+\.\w+|(?:sk-|Bearer )[A-Za-z0-9_-]{10,}|<[^>]+>|\p{Cs}|[\x00-\x08\x0b\x0c\x0e-\x1F]", RegexOptions.Compiled|RegexOptions.IgnoreCase);
    internal static readonly Regex Control=new(@"(?:^|\.)(?:Commands?|Regex|InternalName|Paths?|Texture|ImagePaths|FileNames?|URLs?|Links?|Discord|HotKey|Credits|Authors?|ModNameOverride|ModName|Passwords?|Tokens?|ServerIP|APIKeys?|Debug|Errors?|Logs?)(?:\.|$)",RegexOptions.IgnoreCase|RegexOptions.Compiled);
    internal static readonly HashSet<string> Ignore=new(StringComparer.Ordinal) {
        "Mods.Fargowiltas.Items.SkeletonMerchant.DisplayName","Mods.CalamityMod.Items.SummonItems.OverloadedSludge.Tooltip","Mods.CalamityHunt.Items.OverloadedSludge.Tooltip"
    };
    internal static readonly Regex Foreign=new(@"[가-힣ㄱ-ㅎㅏ-ㅣ\u3040-\u30ff\u3400-\u9fff\u0400-\u052f]",RegexOptions.Compiled);
    internal static readonly Regex Latin=new(@"[a-zA-Z]{2}",RegexOptions.Compiled);
}
