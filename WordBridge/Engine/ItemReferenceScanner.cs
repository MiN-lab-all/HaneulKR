using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace WordBridge;

internal sealed record ItemMention(int Offset,string Text,int Line,int Color,ItemLabel[] Candidates)
{
    internal string HeadingId {get; init;}
    internal string Display(){
        string name=Candidates[0].Visible;
        if(name==null)return null;
        for(int i=1;i<Candidates.Length;i++)if(Candidates[i].Visible!=name)return null;
        return name;
    }
}

// Recognize visible words only. The scanner never descends into commands,
// arbitrary chat tags, keys, item IDs, texture paths or formatting arguments.
internal sealed class ItemReferenceScanner
{
    const RegexOptions O=RegexOptions.CultureInvariant|RegexOptions.IgnoreCase;
    internal static readonly Regex Lines=new(@"\r\n|[\r\n]|\\n");
    internal static readonly Regex Colors=new(@"\[c/(?:[0-9a-z]+|\{[^{}\r\n]+\}):(?<body>[^\[\]\r\n]+)\]|<color=#[0-9a-f]{3,8}>(?<body>[^<>\r\n]+)</color>",O);
    internal static readonly Regex Protected=new(TextTokens.Special+@"|\{[^{}\r\n]*\}|\[(?!c/)[^\]\r\n]*\]|\[c/[^:\r\n\]]+:|<[^>\r\n]+>|\\[ntr]|%[sd]|https?://\S+",O);
    static readonly Regex IconBefore=new(@"\[(?:i(?:/[\w,]+)?|item|centeritem):(?<id>[\w./]+)\][ \t]*$",O);
    static readonly Regex Word=new(@"(?<![\w'’/-])[a-z0-9][a-z0-9_]*",O);
    static readonly Regex Context=new(@"\b(?:consum(?:e[sd]?|ing)|uses?|using|requi(?:re[ds]?|ring)|needs?|costs?|spends?|crafted (?:using|from|with)|made (?:of|with|from)|used (?:by|with|for)|combine[ds]?(?: with)?|upgrad(?:es?|ing)(?: to| from)?|converts?|instead of|turns? into|into|without|alongside|equivalent to|compatible with|effects? of|bonus of|bonuses of|equip(?:s|ped|ping)?|wearing|holding|accepts?|replaces?|opens? with|stored in|placed in|works? (?:with|like)|same as|pick(?:s|ing)? up|drops?|contains?|grants?|gives?|provides?|material for|(?:can be )?found in|(?:obtained|crafted) (?:with|using|from)|requires? at least|(?:use|uses) up to|damage (?:of|with)|ammo for|inventory has|requires? either)\b[ \t]+(?:(?:a|an|the|one|two|three|each|any|your|another|piece|of|at least|up to|some|additional|also|an? additional|[0-9]+|x[0-9]+|\{[\w:.-]+\})[ \t]+){0,5}$",O);
    // Only extend item context across an actual list separator and optional count.
    // An unrelated clause later in the tooltip must not inherit the item cue.
    static readonly Regex MaterialList=new(@"^[ \t]*(?:set bonus: +)?(?:consumes?|requires?|needs?|uses?|craft(?:ed)? (?:with|from)|made (?:from|with)|grants? (?:the )?effects? of|combines? the effects of) +",O);
    static readonly Regex ListLink=new(@"^(?:, +(?:(?:and|or) +)?| +(?:and|or) +)(?:(?:an?|the|one|\d+|\{[\w:.-]+\}) +)?$",O);
    static readonly Regex After=new(@"^(?:s)?(?:['’]s)?[ \t]+(?:as (?:ammo|ammunition|fuel|bait|a material)|in (?:your |the )?(?:inventory|piggy bank|safe)|(?:is |are )?(?:required|needed|consumed|equipped)|to (?:craft|use|open|activate|upgrade)|can be (?:used|equipped)|or more (?:in|are))\b",O);
    static readonly Regex NonItem=new(@"\b(?:summons?|spawns?|inflicts?|applies|causes?|fires?|shoots?|during|defeat(?:ed|ing)?|immunity to|immune to|while in|when in|in|during the|at|from)\s+(?:(?:a|an|the|your|nearby|miniature|friendly|[0-9]+)\s+){0,3}$",O);
    static readonly Regex NotCaption=new(@"^(?:fires?|no|light|life|mana|health|blood|wood|land|waters?|safe|the axe|the underworld|the crimson|the corruption|blood moon|thank you|travelling merchant|astral infection|brimstone flames?|calamity|wrath of the gods|calamity's vanities|enchanted sword|the wall of flesh|the profaned guardians|the scourge|the plaguebringers?)$",O);
    static readonly Regex InScope=new(@"tooltip|(?:armor)?setbonus|\.set(?:effect|text)?$|\.armorsets?\.|\.seteffects?\.|\.itemdescription|\.itemhints?\.|\.weapon(?:text|description)s?\.|\.equipment(?:bonus|effect)s?\.|\.armorbonus|\.itemeffects?\.|\.(?:armors?|weapons?|accessor(?:y|ies))(?:effects?|descriptions?|tooltips?|sets?)\.|\.(?:descriptions?|effecttext|details?)\.(?:accessor(?:y|ies)|equipment|armors?|weapons?|items?)\.|\.(?:consumables|itemtext|itemdetails|setbonuses|setdescriptions?)\.|\.machinemoduletext\.name|\.set\.|\.seteffects?$",O);
    static readonly Regex OtherLabel=new(@"\.(?:Buffs?|NPCs|Projectiles|Debuffs|Enemies|Biomes|Bosses)\.|^(?:BuffName|NPCName|ProjectileName)\.",O);
    readonly ItemNameIndex names;
    readonly HashSet<string> collisions=new(StringComparer.OrdinalIgnoreCase);
    internal ItemReferenceScanner(ItemNameIndex names,Entry[] entries){
        this.names=names;
        foreach(var e in entries){
            if(e.Text is {Length:>=2 and <100} && (e.Key.EndsWith(".DisplayName",StringComparison.Ordinal)||
               !e.Key.StartsWith("Mods.",StringComparison.Ordinal)) && OtherLabel.IsMatch(e.Key))collisions.Add(e.Text);
        }
    }
    internal static bool Caption(string key){
        if(key.Length>240||key.EndsWith(".DisplayName",StringComparison.Ordinal)||key.EndsWith(".Name",StringComparison.Ordinal) ||
            key.StartsWith("Mods.WordBridge.",StringComparison.Ordinal))return false;
        if(key.StartsWith("ItemTooltip.",StringComparison.Ordinal))return true;
        if(!key.StartsWith("Mods.",StringComparison.Ordinal))return false;
        if(key.Contains(".Items.",StringComparison.Ordinal) && !key.EndsWith(".Lore",StringComparison.Ordinal) &&
            !key.EndsWith(".PlainName",StringComparison.Ordinal) && !key.EndsWith(".Title",StringComparison.Ordinal))return true;
        return InScope.IsMatch(key);
    }
    static bool Title(string s){
        foreach(string word in s.Split(' ',StringSplitOptions.RemoveEmptyEntries)){
            if(char.IsAsciiLetterLower(word[0]) && word is not ("of" or "and" or "in" or "to" or "a" or "the" or "on" or "for" or "with"))return false;
        }
        return true;
    }
    bool Likely(string line,int start,int end,string spelling,string icon,ItemLabel[] items,bool color,bool standalone)
    {
        if(names.Icon(icon)!=null)return true;
        if(icon!=null && !icon.Contains('/') && !icon.Contains('.') && !char.IsDigit(icon[0]) &&
            Array.Exists(items,x=>x.Key=="ItemName."+icon))return true;
        string left=line[Math.Max(0,start-100)..start];
        string right=line[end..Math.Min(line.Length,end+70)];
        bool context=Context.IsMatch(left)||After.IsMatch(right);
        if(right.StartsWith("'s",StringComparison.OrdinalIgnoreCase)||right.StartsWith("’s",StringComparison.OrdinalIgnoreCase)){
            if(!right.Contains("effect",StringComparison.OrdinalIgnoreCase)||!spelling.Contains(' '))return false;
        }
        if(!color && (spelling.Equals("healing potion",StringComparison.OrdinalIgnoreCase)||
            spelling.Equals("mana potion",StringComparison.OrdinalIgnoreCase)||
            spelling.Equals("grappling hook",StringComparison.OrdinalIgnoreCase))&&!char.IsUpper(spelling[0]))return false;
        if(!color && right.TrimStart().StartsWith("mod",StringComparison.OrdinalIgnoreCase))return false;
        bool multi=spelling.Contains(' ');
        if(standalone && multi && left.Length==0 && right.Length==0 && !NotCaption.IsMatch(spelling))return true;
        bool title=Title(spelling);
        if(!context&&(NonItem.IsMatch(left)||NotCaption.IsMatch(spelling)||collisions.Contains(items[0].English)))return false;
        if(!context && icon==null && string.IsNullOrWhiteSpace(left) && color && (!standalone || !multi))return false;
        if(!multi && !title && !color && (!context || spelling.Length<4))return false;
        if(!multi && spelling.Length>=3 && spelling.ToUpperInvariant()==spelling && !color)return false;
        if(!multi && NotCaption.IsMatch(spelling) && !color && !title)return false;
        if(context || color && (multi||title))return true;
        string rest=right.TrimStart(' ');
        return multi && title && (rest.Length==0 || !char.IsUpper(rest[0]));
    }

    // Some menus list just the subtitle after an item icon. Accept a whole
    // single caption, never a stat, instruction, or arbitrary coloured text.
    // A name must be lexically tied to the concrete ID in the same row.
    internal static readonly Regex Heading=new(
        @"^[ \t]*\[(?:i(?:/[\w,]+)?|item|centeritem):(?<id>[\w./]+)\][ \t]*(?:\[c/(?:[0-9a-f]{6,8}|\{[\w:.-]+\}):[ \t]*(?<body>[^\[\]\r\n]{1,104}?)\]|(?<body>[^\[\]\r\n]{1,104}?))[ \t]*$",O);
    static bool ShortTitle(string caption,string full)
    {
        if(caption.Equals(full,StringComparison.OrdinalIgnoreCase))return true;
        if(caption.Length<3 || caption.Contains('[') || caption.Contains('{') || caption.Contains('%'))return false;
        int at=full.LastIndexOf(" - ",StringComparison.Ordinal);
        string title=null;
        if(at>2)title=full[(at+3)..];
        int quote=full.LastIndexOf('『');
        if(quote>2 && full.EndsWith('』')){at=quote;title=full[(quote+1)..^1];}
        if(string.IsNullOrEmpty(title)||title.Length<3)return false;
        if(title.Equals(caption,StringComparison.OrdinalIgnoreCase))return true;
        string group=full[..at].Trim();
        return group.Length>0 && caption.Equals(title+" "+group[(group.LastIndexOf(' ')+1)..],StringComparison.OrdinalIgnoreCase);
    }
    bool ItemHeading(string line,int position,int n,out ItemMention mention)
    {
        mention=null;
        if(line.Length>250)return false;
        var lead=line.AsSpan().TrimStart();
        if(!lead.StartsWith("[i",StringComparison.OrdinalIgnoreCase) &&
           !lead.StartsWith("[centeritem:",StringComparison.OrdinalIgnoreCase))return false;
        var match=Heading.Match(line);
        if(!match.Success || names.Icon(match.Groups["id"].Value) is not string itemKey ||
           !names.ByKey.TryGetValue(itemKey,out var label))return false;
        var body=match.Groups["body"];
        string compact=body.Value.Trim();
        if(!ShortTitle(compact,label.English))return false;
        mention=new ItemMention(position+body.Index,compact,n,line.Contains("[c/",StringComparison.OrdinalIgnoreCase)?0:-1,new[]{label}){
            HeadingId=match.Groups["id"].Value
        };
        return true;
    }
    internal List<ItemMention> Find(Entry e)
    {
        var source=e.Text;
        if(source is not {Length:>=2 and <=4096})return null;
        if(!Caption(e.Key)){
            // A config icon can be decorative. Only bind a complete, single
            // label whose English text matches the registered item by ID.
            if(e.Key.Length>240 || !e.Key.EndsWith(".Label",StringComparison.Ordinal) ||
                !e.Key.StartsWith("Mods.",StringComparison.Ordinal) ||
                e.Key.StartsWith("Mods.WordBridge.",StringComparison.Ordinal) ||
                !e.Key.Contains(".Configs.",StringComparison.Ordinal) ||
                SourceRules.Control.IsMatch(e.Key) || SourceRules.Korean.IsMatch(source) ||
                !ItemHeading(source,0,0,out var caption) ||
                !caption.Text.Equals(caption.Candidates[0].English,StringComparison.OrdinalIgnoreCase))return null;
            return new(){caption};
        }
        if(SourceRules.Control.IsMatch(e.Key) ||
            source.TrimStart().StartsWith('/') || source.Contains("://",StringComparison.Ordinal) ||
            SourceRules.Korean.IsMatch(source) || names.ByKey.ContainsKey(e.Key))return null;
        string owner=ItemLabel.Mod(e.Key);
        List<ItemMention> found=null;
        int number=0,at=0;
        foreach(Match row in Lines.Matches(source)){
            Scan(source[at..row.Index],number++,at);
            at=row.Index+row.Length;
        }
        Scan(source[at..],number,at);
        return found;
        void Scan(string line,int n,int absolute)
        {
            if(line.Length<2)return;
            if(ItemHeading(line,absolute,n,out var title)){
                (found??=new()).Add(title);
                return;
            }
            var colors=line.AsSpan().IndexOfAny('[','<')<0?null:Colors.Matches(line);
            int colorCount=colors?.Count??0;
            var hidden=line.AsSpan().IndexOfAny("[<{\\%")<0 ? null:Protected.Matches(line);
            int total=hidden?.Count??0;
            int cursor=0,p=0,lastEnd=-1;
            foreach(Match word in Word.Matches(line)){
                int i=word.Index;
                if(i<cursor)continue;
                while(p<total && hidden[p].Index+hidden[p].Length<=i)p++;
                if(p<total && i>=hidden[p].Index)continue;
                int card=-1,prior=i;
                for(int c=0;c<colorCount;c++){
                    var body=colors[c].Groups["body"];
                    if(body.Index>i)break;
                    if(body.Index==i){card=c;prior=colors[c].Index;break;}
                }
                string code=null;
                if(prior>2){
                    int j=prior;
                    while(j>0&&line[j-1] is ' ' or '\t')j--;
                    if(j>0&&line[j-1]==']'){
                        var match=IconBefore.Match(line[Math.Max(0,j-150)..j]);
                        if(match.Success)code=match.Groups["id"].Value;
                    }
                }
                var choices=names.Lookup(line,i,i+word.Length,owner,code,out int count);
                if(count>0)cursor=i+count;
                if(choices==null || choices.Length>1 && Array.Exists(choices,c=>!c.English.Equals(choices[0].English,StringComparison.OrdinalIgnoreCase)) || p<total && hidden[p].Index<cursor)continue;
                if(card>=0 && colors[card].Groups["body"].Length!=count)card=-1;
                string spelling=line[i..cursor];
                if((spelling.Equals("Calamity",StringComparison.OrdinalIgnoreCase) ||
                   spelling.Equals("Daybreak",StringComparison.OrdinalIgnoreCase)) && code==null && card<0)continue;
                int end=card>=0?colors[card].Index+colors[card].Length:cursor;
                bool nextMaterial=code==null && (lastEnd>=0 || prior is >=18 and <150) &&
                    (card>=0 || Title(spelling) && !NotCaption.IsMatch(spelling) && !collisions.Contains(choices[0].English)) &&
                    (lastEnd>=0
                        ?prior>lastEnd && prior-lastEnd<=80 && ListLink.IsMatch(line[lastEnd..prior]) && MaterialList.IsMatch(line)
                        :ItemActionPhrases.FollowsResource(line.AsSpan(0,prior)));
                if(!nextMaterial && !Likely(line,prior,end,spelling,code,choices,card>=0,source.Length==line.Length && (e.Key.Contains(".Items.",StringComparison.Ordinal)||e.Key.StartsWith("ItemTooltip.",StringComparison.Ordinal)) && choices.Length==1 && choices[0].Owner==owner))continue;
                (found??=new()).Add(new(absolute+i,spelling,n,card,choices));
                lastEnd=end;
            }
        }
    }
}
