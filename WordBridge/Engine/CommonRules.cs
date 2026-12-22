using System;
using System.Collections.Generic;
using System.Linq;
using static WordBridge.SourceRules;

namespace WordBridge;

internal sealed class CommonRules
{
    readonly string lang;
    readonly ITranslationCheck check;
    readonly Dictionary<string,string> preferences;
    readonly HashSet<string> installed;
    readonly Func<string,bool> nameSource;
    readonly Func<string,bool> itemName;

    internal CommonRules(string language,ITranslationCheck check,Dictionary<string,string> user,
        HashSet<string> installed,Func<string,bool> nameSource,Func<string,bool> itemName)
    {
        lang=language;this.check=check;preferences=user;this.installed=installed;
        this.nameSource=nameSource;this.itemName=itemName;
    }

    internal static bool Standard(string k)=>SafeKey.IsMatch(k)||NpcText.Relationship(k);
    internal Decision Initial(Entry entry,string id,string owner)
    {
        if(owner==null && preferences.Count==0)return new(Resolution.Ignore);
        string k=entry.Key;
        if(ProceduralTerms.IsInstruction(k))return new(Resolution.Keep);
        if(owner!=null && !Standard(k) &&
           !(lang=="ko" && k.Contains(".Keybinds.",StringComparison.Ordinal) &&
             k.EndsWith(".DisplayName",StringComparison.Ordinal)))return new(Resolution.Ignore);
        return owner!=null && nameSource(id)?new(Resolution.Keep):default;
    }
    internal Decision Filter(Entry entry,string id,string owner)
    {
        string k=entry.Key,v=entry.Text;
        if(owner!=null && !Standard(k))return new(Resolution.Ignore);
        if((HexValue.IsMatch(v)&&(HexKey.IsMatch(k)||v.TrimStart().StartsWith('#')||
            v.Length>=6&&v.Any(char.IsAsciiDigit)))||StandaloneId.IsMatch(v)||Foreign.IsMatch(v))return new(Resolution.Keep);
        if(itemName(k) && ItemLanguage.IsModelNumber(v))return new(Resolution.Skip);
        if(Unsafe.IsMatch(TextTokens.ClearFormatting(v)) || v.Contains("{$") ||
           v.TrimStart().StartsWith('/') || !Latin.IsMatch(Format.Replace(v,"")) &&
           !(lang=="ko" && (v is "a" or "A") && ProceduralTerms.IsVocabulary(k)))return new(Resolution.Ignore);
        return default;
    }
    internal Decision ProtectedKeys(Entry entry,string id,string owner)=>
        Control.IsMatch(entry.Key)?new(Resolution.Ignore):default;

    internal Decision Preferences(Entry entry,string id,string owner)
    {
        var reviewed=Reviewed.Find(id,lang);
        if(reviewed!=null && check.Accept(entry.Text,reviewed))return new(Resolution.Reviewed,reviewed);
        if(entry.Key=="Mods.NoxusBoss.Configs.WoTGConfig.DisplayConfigMessage.WarningText")return new(Resolution.Ignore);
        if(preferences.TryGetValue(id,out var user) && check.Accept(entry.Text,user,Origin.Personal))
            return new(Resolution.User,user);
        return owner!=null && installed.Contains(owner)?default:new(Resolution.Ignore);
    }
}
