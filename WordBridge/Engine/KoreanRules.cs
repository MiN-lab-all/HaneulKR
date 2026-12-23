using System;
using System.Collections.Generic;
using System.Threading;
using static WordBridge.SourceRules;

namespace WordBridge;

// Dictionary and contextual Korean grammar. A reviewed match is tied to both
// the original string and its key. A different source must take the normal path.
internal sealed class KoreanRules
{
    readonly ITranslationCheck check;
    readonly KoreanCatalog catalog;
    readonly ItemLanguage items;
    readonly HashSet<string> unsupported;
    internal ItemReferences References {get;init;}
    internal TooltipContext Glossary {get;}=new();
    internal KoreanRules(ITranslationCheck check,KoreanCatalog catalog,ItemLanguage items,
        HashSet<string> unsupported,IEnumerable<Entry> entries,Dictionary<string,string> preferences,CancellationToken token)
    {
        this.check=check;this.catalog=catalog;this.items=items;this.unsupported=unsupported;
        foreach(var entry in entries){
            token.ThrowIfCancellationRequested();
            if(!entry.Key.EndsWith(".DisplayName",StringComparison.Ordinal))continue;
            Glossary.Add(entry.Key,entry.Text,k=>{
                var hash=Id(k,entry.Text);
                return catalog.Match(hash)??Corrections.Map.GetValueOrDefault(hash)??
                    Revisions.Map.GetValueOrDefault(hash)??preferences.GetValueOrDefault(hash)??CommunityReview.Find(hash);
            });
        }
    }
    internal Decision ReviewedText(Entry entry,string id,string owner)
    {
        var k=entry.Key;var v=entry.Text;
        if(owner==null || Korean.IsMatch(v))return default;
        if(catalog.Match(id) is string curated){
            if(curated.Length==0 || unsupported?.Contains(k)==true)return new(Resolution.Skip);
            if(check.Accept(v,curated,Origin.Reviewed)||NpcText.VisibleStatus(k,v,curated))
                return new(Resolution.Reviewed,curated);
            if(NpcText.HasScript(v))return new(Resolution.Skip);
        }
        if((k.StartsWith("Mods.ImproveGame.Configs.",StringComparison.Ordinal) ||
            k.StartsWith("Mods.AlchemistNPCLite.Items.",StringComparison.Ordinal)) &&
            Foreign.IsMatch(v) && SafeKey.IsMatch(k) && !Unsafe.IsMatch(TextTokens.ClearFormatting(v)) &&
            Corrections.Map.TryGetValue(id,out var fixedLabel) && check.Accept(v,fixedLabel))
            return new(Resolution.Reviewed,fixedLabel);
        return default;
    }
    internal Decision CorrectionsForLogs(Entry entry,string id,string owner)=>
        Corrections.Map.TryGetValue(id,out var phrase) && check.Accept(entry.Text,phrase)?
            new(Resolution.Reviewed,phrase):default;
    internal Decision RevisedText(Entry entry,string id,string owner)=>
        Revisions.Map.TryGetValue(id,out var phrase) && check.Accept(entry.Text,phrase)?
            new(Resolution.Reviewed,phrase):default;
    internal Decision Terminology(Entry entry,string id,string owner)
    {
        var k=entry.Key;var v=entry.Text;
        if(References?.Plan(k)?.Direct!=null)return new(Resolution.BindItem);
        if(References?.Plan(k)?.Document(v) is string effect && check.Accept(v,effect))
            return new(Resolution.Pattern,effect);
        if((CommunityReview.Find(id)??CommunityTerms.Label(k,v)) is string labelText && check.Accept(v,labelText))
            return new(Resolution.Pattern,labelText);
        if(ProceduralTerms.IsVocabulary(k)){
            var word=ProceduralTerms.Translate(k,v);
            return word!=null && check.Accept(v,word)?new(Resolution.Pattern,word):new(Resolution.Keep);
        }
        // Only fast-path complete clauses. Multi-line descriptions keep the
        // same entry context and visit the line renderer in TranslateText.
        if(RuleLine.Candidate(v) &&
            RuleLine.Line(KoreanRole.Classify(k,v),v) is string mechanism && check.Accept(v,mechanism))
            return new(Resolution.Pattern,mechanism);
        if(PanelAction.Render(k,v) is string allowed && check.Accept(v,allowed))
            return new(Resolution.Pattern,allowed);
        if(SelectorLanguage.Render(k,v) is string option && check.Accept(v,option))
            return new(Resolution.Pattern,option);
        if(DurationLabels.Render(k,v) is string duration && check.Accept(v,duration))
            return new(Resolution.Pattern,duration);
        if(PanelGrammar.Render(k,v) is string instruction && check.Accept(v,instruction))
            return new(Resolution.Pattern,instruction);
        if(StatLabels.Render(k,v) is string stat && check.Accept(v,stat))
            return new(Resolution.Pattern,stat);
        if(EquipmentLines.Match(k,v) is string equipment && check.Accept(v,equipment))
            return new(Resolution.Pattern,equipment);
        // A menu or map entry can consist entirely of the same name that a
        // neighbouring item defines. A masked name alone needs no inference.
        if(owner!=null && v.Length<=64 && v.Contains(' ') && !k.EndsWith(".DisplayName",StringComparison.Ordinal) &&
           Glossary.QuestName(owner,v) is string exact && check.Accept(v,exact))
            return new(Resolution.Pattern,exact);
        if(v.Contains(" of ",StringComparison.OrdinalIgnoreCase) &&
            KoreanRole.Classify(k,v) is KoreanRole.Menu or KoreanRole.Event or KoreanRole.Quest or KoreanRole.Generic &&
            ProgressCount.Render(v) is string counter && check.Accept(v,counter))
            return new(Resolution.Pattern,counter);
        string sentence=NpcText.Common(catalog,items,Glossary,owner,k,v);
        if(sentence!=null && check.Accept(v,sentence,Origin.Reviewed))
            return new(Resolution.Pattern,sentence);
        string label=NamedActions.TitleText(k,v,Glossary,owner);
        if(label!=null && check.Accept(v,label))return new(Resolution.Pattern,label);
        bool isName=items.IsName(k);
        string known=isName?items.Name(v):items.IsTip(k)?items.Tooltip(v):
            k.Contains(".NPCs.",StringComparison.Ordinal) && k.EndsWith(".DisplayName",StringComparison.Ordinal)?catalog.NpcName(v):null;
        if(known!=null && check.Accept(v,known))return new(Resolution.Pattern,known);
        var alternate=isName && !KoreanCatalog.ItemKey(k)?GameTerms.Translate("Mods."+owner+".Items.Item.DisplayName",v):null;
        var term=alternate ?? SettingsTerms.Translate(k,v) ?? InterfaceTerms.Translate(k,v) ??
            GameTerms.Translate(k,v) ?? ContextKorean.Label(k,v) ?? Phrasebook.Whole(k,v);
        if(isName && (string.IsNullOrWhiteSpace(term)||Latin.IsMatch(term)))term=items.MaterialTitle(v)??term;
        if(check.Accept(v,term))return new(Resolution.Reviewed,term);
        if(ShortLabels.Render(k,v) is string shortLabel && check.Accept(v,shortLabel))
            return new(Resolution.Pattern,shortLabel);
        if(GameTerms.KeepName(k,v) && CommonLines.Find(v)==null)return new(Resolution.Skip);
        return default;
    }
    internal string Finish(Entry entry,string value,out bool repaired)
    {
        repaired=false;
        var key=entry.Key;var raw=entry.Text;
        string hint=NpcText.FinishHint(key,raw,value);
        if(hint!=null && check.Accept(raw,hint)){repaired=true;return hint;}
        if(items.IsTip(key)){
            string improved=items.Tooltip(raw,value);
            if(improved!=null && improved!=value && check.Accept(raw,improved)){value=improved;repaired=true;}
        }
        if(References?.Plan(key)?.Binds==true)return value;
        string named=Glossary.Resolve(key,raw,value);
        return named!=value && check.Accept(raw,named)?named:value;
    }
}
