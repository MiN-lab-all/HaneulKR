using System;
using System.Collections.Generic;
using System.Threading;

namespace WordBridge;

// No references to Terraria, the filesystem, tensors or mutable UI objects.
// Index refers to the game-thread snapshot for this run only.
internal readonly record struct Entry(int Index,string Key,string Text);
internal sealed record Job(Entry Item,string Id,string ModName,bool New,int Role,string MemoryId);
internal readonly record struct ModelInput(int Role,string Text,string Previous=null);
internal sealed record RunOptions(string Language,int Workers,bool AutoTranslate,bool Personal,bool BaseGame);
internal enum Origin { Automatic, Personal, Reviewed }

internal interface ITranslationCheck
{
    bool Accept(string original,string proposed,Origin source=Origin.Automatic);
}

// One worker at a time owns a decoder. A null result always means "leave unresolved".
internal interface ITextDecoder
{
    string Decode(ModelInput input);
}

internal interface ISpeechMetrics
{
    int Voiced {get;}
    int Selected {get;}
}

internal interface IRetryMetrics
{
    int Attempts {get;}
    int Recovered {get;}
}

internal interface IDecoderFactory
{
    IReadOnlyList<ITextDecoder> Open(int slots,int loaders,Func<Action> newPace,CancellationToken token);
}

// A shortcut miss must not trigger inference. It is legal to supply no shortcuts.
internal interface IPhraseIndex
{
    bool Find(ModelInput input,out string answer);
}

internal interface ITextTranslator
{
    string Translate(string text,int role,string owner);
    bool HasBindings(Entry item)=>false;
    string Translate(Entry item,int role,string owner)=>Translate(item.Text,role,owner);
}

// Split the journal (sequential writes by one owner) from small metadata snapshots.
internal interface ITranslationMemory
{
    Dictionary<string,string> Load(CancellationToken token);
    ITranslationJournal Append();
}

internal interface ITranslationJournal : IDisposable
{
    void Record(string id,string acceptedOrEmpty);
    void Flush();
}

internal interface ISessionFiles
{
    Dictionary<string,string> Read(string name);
    void Write(string name,object value);
}

// Adapters may be replaced with in-memory sinks in tests. Queueing never writes into the game.
internal sealed record SessionOutput(
    Action<Entry,string> Submit,Action<string> Status,Action<int> SetPending,
    Func<int> Applied,Action<string> Info,Action<string> Warn);

internal enum Resolution { Continue, Translate, Reviewed, Pattern, BindItem, User, Keep, Skip, Ignore }
internal readonly record struct Decision(Resolution Kind,string Value=null);

// Rules may resolve a complete item, defer to the next rule or ask for neural translation.
// All reads must refer only to this run's immutable snapshot.
internal delegate Decision EntryRule(Entry entry,string id,string owner);

internal interface ILanguageProfile
{
    IReadOnlyList<EntryRule> Rules {get;}
    int Classify(Entry entry);
    string MemoryId(string id,int role,string owner,string source);
    ITextTranslator CreateTranslator(Func<ModelInput,string> decode);
    string Finish(Entry entry,string value,out bool repaired);
}
