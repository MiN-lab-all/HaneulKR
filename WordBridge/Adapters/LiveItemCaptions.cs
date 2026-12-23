using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;

namespace WordBridge;

// Some mods build labels after localization (including inside a set bonus).
// Touch only transient tooltip rows and only from the active Korean snapshot.
// The hot path is a substring test and a bounded cache. No inference, file
// access, language writes or item mutation is permitted in a tooltip callback.
public sealed class LiveItemCaptions : GlobalItem
{
    internal static ItemKeys Session;
    public override bool IsLoadingEnabled(Mod mod)=>!PreviousInstall.Active && !Main.dedServ;
    public override void ModifyTooltips(Item item,List<TooltipLine> tooltips)
    {
        var overlay=Session?.Overlay;
        if(overlay==null||Main.dedServ||Language.ActiveCulture.Name!="en-US")return;
        foreach(var line in tooltips){
            if(line.Name is "ItemName" or "Favorite" or "Price" or "ShopPrice" || line.Text is not {Length:>=4 and <=1200} raw)continue;
            bool tagged=raw.Contains("[i",StringComparison.Ordinal) && raw.Contains("[c/",StringComparison.Ordinal);
            if(!tagged && (raw.Length>300 || !RuntimeItemText.Command(raw)))continue;
            string owner=line.Mod=="Terraria"?(item.ModItem?.Mod.Name??"Terraria"):line.Mod;
            if(!string.IsNullOrEmpty(owner))line.Text=overlay.Resolve(owner,raw,tagged);
        }
    }
    public override void Unload()=>Session=null;
}

internal sealed class RuntimeItemText
{
    readonly ItemNameIndex names;
    readonly ItemReferenceScanner scanner;
    readonly ITranslationCheck check;
    // One approved snapshot per load. Do not retain references to actors or chat.
    readonly Dictionary<(string Mod,string Raw),(string Text,ItemLabel[] Bound)> memo=new();
    static readonly Regex Caption=new(@"\[(?:i(?:/[\w,]+)?|item|centeritem):(?<id>[\w./]+)\][ \t]*\[c/[a-fA-F0-9]{6,8}:(?<name>[A-Za-z0-9()!'’., -]{2,96})\]",RegexOptions.CultureInvariant);
    internal RuntimeItemText(ItemNameIndex names,ItemReferenceScanner scanner,ITranslationCheck check){
        this.names=names;this.scanner=scanner;this.check=check;
    }
    const string KoreanSet="세트 효과: ";
    internal static bool Command(string row)=>row.StartsWith(KoreanSet,StringComparison.Ordinal) ||
        char.IsAsciiLetter(row[0]) && (row.StartsWith("Consume",StringComparison.OrdinalIgnoreCase) ||
        row.StartsWith("Uses ",StringComparison.OrdinalIgnoreCase)||row.StartsWith("Requires ",StringComparison.OrdinalIgnoreCase)||
        row.StartsWith("Set Bonus:",StringComparison.OrdinalIgnoreCase)||row.StartsWith("Grants the effects of ",StringComparison.OrdinalIgnoreCase)||
        row.StartsWith("Does not consume ",StringComparison.OrdinalIgnoreCase)||row.StartsWith("Cannot fire without ",StringComparison.OrdinalIgnoreCase) ||
        row.StartsWith("When ",StringComparison.OrdinalIgnoreCase)||row.StartsWith("On ",StringComparison.OrdinalIgnoreCase)||
        row.StartsWith("While ",StringComparison.OrdinalIgnoreCase)||row.StartsWith("Crafted ",StringComparison.OrdinalIgnoreCase)||
        row.StartsWith("Converts ",StringComparison.OrdinalIgnoreCase)||row.StartsWith("Press ",StringComparison.OrdinalIgnoreCase));
    static bool Current(ItemLabel item)
    {
        // The main thread may have skipped a write if a different language
        // pack edited this entry. Never import the rejected spelling here.
        return item.Visible!=null && Language.GetTextValue(item.Key)==item.Accepted;
    }
    internal string Resolve(string owner,string raw,bool tagged)
    {
        if(memo.TryGetValue((owner,raw),out var prior)){
            foreach(var bound in prior.Bound)if(!Current(bound))return raw;
            return prior.Text;
        }
        List<ItemLabel> used=null;
        string result=raw;
        if(raw.StartsWith('/')||raw.Contains("://",StringComparison.Ordinal)||raw.Contains("{$",StringComparison.Ordinal))return raw;
        if(raw.Length<=300 && Command(raw)){
            string prefix=raw.StartsWith(KoreanSet,StringComparison.Ordinal)?KoreanSet:"";
            string source=raw[prefix.Length..];
            var words=scanner.Find(new Entry(-1,"Mods."+owner+".Items.Caption.Tooltip",source));
            if(words!=null && words.Count<=3 && words.TrueForAll(x=>x.Candidates.Length==1 && Current(x.Candidates[0]))){
                var plan=new ItemPhrases(words,null);
                if(plan.Document(source) is string template){
                    string translated=prefix+plan.Render(template);
                    if(check.Accept(raw,translated)){
                        result=translated;used=words.ConvertAll(x=>x.Candidates[0]);
                    }
                }
            }
        }
        if(tagged && result==raw){
            var matches=Caption.Matches(raw);
            for(int i=matches.Count-1;i>=0;i--){
                var label=matches[i].Groups["name"];
                string key=names.Icon(matches[i].Groups["id"].Value);
                if(key==null||!names.ByKey.TryGetValue(key,out var item) ||
                    !label.Value.Equals(item.English,StringComparison.OrdinalIgnoreCase)||!Current(item))continue;
                result=ItemWording.Change(result,label.Index,label.Length,item.Visible);
                (used??=new()).Add(item);
            }
            if(result!=raw && !check.Accept(raw,result))result=raw;
        }
        if(result!=raw){
            if(memo.Count>=192)memo.Clear();
            memo[(owner,raw)]=(result,used.ToArray());
        }
        return result;
    }
}
