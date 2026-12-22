using System;
using System.Collections.Generic;

namespace WordBridge;

// The priority of rules is explicit. Additional mod conventions can be inserted
// here without modifying validation, buffering, the scheduler or the client hooks.
internal sealed class LanguageProfile : ILanguageProfile
{
    readonly string lang;
    readonly KoreanRules korean;
    public IReadOnlyList<EntryRule> Rules {get;}
    internal LanguageProfile(string language,CommonRules common,KoreanRules korean=null)
    {
        lang=language; this.korean=korean;
        var chain=new List<EntryRule>{common.Initial};
        if(korean!=null)chain.Add(korean.ReviewedText);
        chain.Add(common.Filter);
        if(korean!=null)chain.Add(korean.CorrectionsForLogs);
        chain.Add(common.ProtectedKeys);
        if(korean!=null)chain.Add(korean.RevisedText);
        chain.Add(common.Preferences);
        if(korean!=null)chain.Add(korean.Terminology);
        Rules=chain.AsReadOnly();
    }
    public int Classify(Entry entry)=>korean!=null?KoreanRole.Classify(entry.Key,entry.Text):0;
    // id already binds the full source (including neighboring lines) and key.
    public string MemoryId(string id,int role,string owner)=>korean==null?id:
        SourceRules.Id(id,"ko.8.16/"+(char)('0'+role)+"/"+korean.Glossary.Signature(owner));
    public ITextTranslator CreateTranslator(Func<ModelInput,string> decode)=>new TranslateText(lang,decode,korean?.Glossary);
    public string Finish(Entry entry,string value,out bool repaired)
    {
        repaired=false;
        return korean==null || value==null?value:korean.Finish(entry,value,out repaired);
    }
}
