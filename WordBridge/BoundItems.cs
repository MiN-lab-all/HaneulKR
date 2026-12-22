using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Terraria.Localization;
using Terraria.UI;

namespace WordBridge;

// WithFormatArgs can capture a *string* before the first menu. Refreshing the
// translation keys alone then produces a translated template with an English name.
// Never replace BoundArgs: the same array may also serve as another mod's cache key.
public sealed partial class Hangul {
    readonly record struct Combined(LocalizedText Target,LocalizedText Template,string Owner,
        string Original,string Name,bool Banner,List<LocalizedText> Sources);
    readonly List<Combined> combinations=new();
    readonly List<(string Id,string Raw,LocalizedText Field)> elements=new();
    readonly Dictionary<string,string> combinedTips=new(StringComparer.Ordinal);
    readonly Dictionary<string,(string Raw,string Value)> elementLabels=new(StringComparer.Ordinal);
    // LocalizedText.SetValue clears BoundArgs. Only touch the already formatted
    // display string of simple, non-plural labels. If tML changes this layout,
    // leave it alone. Never disturb its cache key or a later localization.
    static readonly FieldInfo BoundValue=typeof(LocalizedText).GetField("_value",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);
    readonly Dictionary<LocalizedText,(string Before,string After)> boundChanges=new(ReferenceEqualityComparer.Instance);
    bool processingItems;
    static readonly Regex OpaqueLabel=new(@"\[i:Redemption/(?<id>[a-zA-Z0-9_]{1,32})\]\[c/[a-fA-F0-9]{6}:(?<text>[a-zA-Z ]{1,32})\]",RegexOptions.CultureInvariant);

    void PrepareCombinations(Entry[] entries,List<LocalizedText> labels) {
        var subjects=new Dictionary<(string,bool,string),List<LocalizedText>>();
        foreach(var e in entries){
            var key=e.Key;
            if(!key.StartsWith("Mods.",StringComparison.Ordinal)||string.IsNullOrEmpty(e.Text))continue;
            int dot=key.IndexOf('.',5);
            if(dot<=5)continue;
            if(key.StartsWith("Mods.Redemption.Items.",StringComparison.Ordinal) && key.EndsWith(".PlainName",StringComparison.Ordinal)){
                string id=key["Mods.Redemption.Items.".Length..^".PlainName".Length];
                if(!id.Contains('.') && !SourceRules.Korean.IsMatch(e.Text))elements.Add((id,e.Text,snapshot[e.Index]));
            }
            bool npc=key.Contains(".NPCs.",StringComparison.Ordinal)&&key.EndsWith(".DisplayName",StringComparison.Ordinal);
            if(!npc&&!key.EndsWith(".BiomeName",StringComparison.Ordinal))continue;
            var idKey=(key[..dot],npc,e.Text);
            if(!subjects.TryGetValue(idKey,out var list))subjects[idKey]=list=new();
            list.Add(snapshot[e.Index]);
        }
        foreach(var label in labels){
            if(label.BoundArgs is not {Length:1} args || args[0] is not string name || name.Length is 0 or >100 || SourceRules.Korean.IsMatch(name))continue;
            var key=label.Key;
            if(!key.StartsWith("Mods.",StringComparison.Ordinal)||!KoreanCatalog.ItemKey(key))continue;
            int dot=key.IndexOf('.',5);
            if(dot<=5)continue;
            var template=Language.GetText(key);
            if(ReferenceEquals(template,label)||template.Value is not ("{0} Banner" or "{0} Locator"))continue;
            bool banner=template.Value=="{0} Banner";
            string owner=key[..dot];
            if(label.Value!=name+(banner?" Banner":" Locator") || !subjects.TryGetValue((owner,banner,name),out var sources))continue;
            combinations.Add(new(label,template,owner,label.Value,name,banner,sources));
        }
    }
    static string UniqueLabel(List<LocalizedText> all){
        string value=null;
        foreach(var e in all){
            var s=e.Value;
            if(string.IsNullOrEmpty(s)||s.Length>100||!SourceRules.Korean.IsMatch(s)||s.IndexOfAny(UnsafeLabel)>=0)return null;
            if(value!=null&&s!=value)return null;
            value=s;
        }
        return value;
    }
    static readonly char[] UnsafeLabel={'{','}','[',']','<','>','\r','\n','\\','/'};
    void PatchCombinations(){
        if(lang!="ko"||Language.ActiveCulture.Name!="en-US" || (combinations.Count==0&&elements.Count==0))return;
        combinedTips.Clear();elementLabels.Clear();
        foreach(var (id,raw,t) in elements){
            string translated=t.Value;
            if(!string.IsNullOrEmpty(translated)&&translated.Length<=24&&SourceRules.Korean.IsMatch(translated)&&translated.IndexOfAny(UnsafeLabel)<0)
                elementLabels[id]=(raw,translated);
        }
        foreach(var c in combinations){
            string term=UniqueLabel(c.Sources);
            if(term==null||c.Target.BoundArgs is not {Length:1} args||args[0] is not string input||input!=c.Name)continue;
            string format=c.Template.Value;
            if(c.Banner?format!="{0} 깃발":format!="{0} 탐지기")continue;
            string shown=format.Replace("{0}",input);
            string value=format.Replace("{0}",term);
            if(c.Target.Value!=shown&&c.Target.Value!=value)continue;
            if(c.Target.Value==shown){
                if(BoundValue?.FieldType!=typeof(string)||BoundValue.IsInitOnly||value.IndexOfAny(UnsafeLabel)>=0)continue;
                BoundValue.SetValue(c.Target,value);
                boundChanges[c.Target]=(c.Original,value);
            }
            // Do not run generic text replacements on arbitrary tooltips. Only
            // repair a full, published template for the same item and argument.
            if(c.Banner && c.Owner=="Mods.CalamityMod"){
                const string banner="주변 플레이어가 다음 적을 상대할 때 보너스를 받습니다: ";
                combinedTips[banner+input]=banner+term;
            }
            if(!c.Banner && c.Owner=="Mods.ImproveGame"){
                const string tail=" 위치를 표시합니다.\n[c/CC88AA:개인 설정]에서 표식을 숨길 수 있습니다.";
                combinedTips["지도에 "+input+tail]="지도에 "+term+tail;
                combinedTips["지도에 가장 가까운 "+input+tail]="지도에 가장 가까운 "+term+tail;
            }
        }
        if(!processingItems && (combinedTips.Count>0||elementLabels.Count>0)){
            ItemTooltip.AddGlobalProcessor(ResolveBoundTooltip);
            processingItems=true;
        }
    }
    string ResolveBoundTooltip(string text){
        if(string.IsNullOrEmpty(text)||text.Length>4096||stopped||lang!="ko"||Language.ActiveCulture.Name!="en-US")return text;
        if(combinedTips.TryGetValue(text,out var s))return s;
        if(elementLabels.Count==0||!text.Contains("[i:Redemption/",StringComparison.Ordinal))return text;
        return OpaqueLabel.Replace(text,m=>{
            var id=m.Groups["id"].Value;
            var body=m.Groups["text"];
            if(!elementLabels.TryGetValue(id,out var element)||element.Raw!=body.Value)return m.Value;
            return m.Value[..(body.Index-m.Index)]+element.Value+"]";
        });
    }
    void ReleaseCombinations(){
        if(processingItems){
            ItemTooltip.RemoveGlobalProcessor(ResolveBoundTooltip);
            processingItems=false;
        }
        foreach(var (target,pair) in boundChanges)
            if(target.Value==pair.After && target.BoundArgs is {Length:1})BoundValue?.SetValue(target,pair.Before);
        boundChanges.Clear();
        combinedTips.Clear();elementLabels.Clear();combinations.Clear();elements.Clear();
    }
}
