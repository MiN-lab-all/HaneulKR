using System;
using System.Collections.Generic;
using System.Linq;

namespace WordBridge;

// De-duplicate only within a compatible role and vocabulary. Newly added mods go
// first, and the rank within each mod prevents starvation behind one very large mod.
internal sealed class TranslationQueue
{
    readonly Dictionary<(int Role,string Owner,string Text,string Context),List<Job>> groups=new();
    readonly Dictionary<string,string> prior,priority;
    readonly bool scoped;
    internal int Count {get;private set;}
    internal int Unique=>groups.Count;
    internal TranslationQueue(Dictionary<string,string> prior,Dictionary<string,string> priority,bool scoped)
    {
        this.prior=prior;this.priority=priority;this.scoped=scoped;
    }
    static int Priority(string k)=>k.Contains(".UI.")||k.Contains(".HelpUI.")||k.Contains(".RecipeCatalogue")?0:
        k.EndsWith(".SolynHandwrittenNoteFarewellText")?1:k.EndsWith(".Label")?2:k.EndsWith(".Tooltip")?3:k.EndsWith(".DisplayName")?5:4;
    internal void Add(Entry item,string id,string mod,int role,string memoryId,string context="")
    {
        var key=(role,scoped?mod:string.Empty,item.Text,context);
        if(!groups.TryGetValue(key,out var list))groups[key]=list=new();
        var k=item.Key;
        bool fresh=(priority.TryGetValue(k,out var urgent)&&urgent==id)||
            (prior.Count>0&&(!prior.TryGetValue(k,out var old)||id!=old));
        var job=new Job(item,id,mod,fresh,role,memoryId);
        if(list.Count>0 && Priority(k)<Priority(list[0].Item.Key))list.Insert(0,job);
        else list.Add(job);
        Count++;
    }
    internal Dictionary<string,string> Urgent()=>groups.Values.SelectMany(g=>g)
        .Where(j=>j.New).ToDictionary(j=>j.Item.Key,j=>j.Id);
    internal List<List<Job>> Ordered()=>groups.Values.GroupBy(g=>g[0].ModName)
        .SelectMany(m=>m.OrderBy(g=>g.Any(j=>j.New)?0:1).ThenBy(g=>Priority(g[0].Item.Key))
            .ThenBy(g=>g[0].Item.Key,StringComparer.Ordinal).Select((g,i)=>(Group:g,Rank:i)))
        .OrderBy(x=>x.Group.Any(j=>j.New)?0:1).ThenBy(x=>Priority(x.Group[0].Item.Key))
        .ThenBy(x=>x.Rank).Select(x=>x.Group).ToList();
}
