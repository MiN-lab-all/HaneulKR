using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace WordBridge;

// Whole-clause grammar for material lists, timers, conditions and controls.
// ~ corresponds to exactly one resolved item span (including any icon or colour).
// There is no prefix-only match: unfamiliar text stays with the translator.
internal static class ItemActionPhrases
{
    const RegexOptions O=RegexOptions.IgnoreCase|RegexOptions.CultureInvariant;
    const string Number=@"(?:\d+|\{[\w:.-]+\})";
    const string Amount=@"(?:(?<qty>"+Number+@"|one|an?|the) +)?~";
    const string Key=@"(?:Shift|Ctrl|Alt|LMB|RMB|Up|Down|Left|Right|\{[\w:.-]+\})";
    static readonly Regex List=new(@"^(?<verb>consumes?|uses?|requires?|needs?|craft(?:ed)? (?:with|from)|made (?:with|from)|combines? the effects of|grants? (?:the )?effects? of) +"+Amount+
        @"(?:(?<join>, +(?:and +|or +)?| +and +| +or +)"+Amount+@"){1,2}(?<ammo> as (?:ammo|ammunition|bait|fuel))?$",O);
    static readonly Regex Materials=new(@"^(?:(?<qty>"+Number+@"|one|an?|the) +)?~$",O);
    // An item and a resource may have independent costs. Never apply an item
    // counter to life or mana, or reorder a variable across another variable.
    const string Resource=@"(?<cost>"+Number+@") +(?<resource>mana|life|health)";
    static readonly Regex AlsoResource=new(@"^consumes? +(?:"+Amount+@" +and +"+Resource+@"|(?<first>"+Resource+@") +and +"+Amount+@")$",O);
    static readonly Regex AfterResource=new(@"^[ \t]*(?:set bonus: +)?consumes? +"+Resource+@" +and +(?:(?:"+Number+@"|one|an?|the) +)?$",O);
    internal static bool FollowsResource(ReadOnlySpan<char> prefix)=>AfterResource.IsMatch(prefix);
    static readonly Regex Timed=new(@"^consumes? +"+Amount+@" every (?<time>"+Number+@"(?:\.\d+)?) (?<unit>seconds?|minutes?|shots?|hits?|attacks?|uses?)$",O);
    static readonly Regex Need=new(@"^(?:you need|requires?|needs?) +"+Amount+@"(?<track> +\((?:\d+|\{[\w:.-]+\})/(?:\d+|\{[\w:.-]+\})\))?$",O);
    static readonly Regex Inventory=new(@"^(?<act>requires?|needs?|you need|you cannot activate the armor without|cannot activate the armor without) at least (?<qty>"+Number+@"|one) ~ in your inventory$",O);
    static readonly Regex Keypress=new(@"^(?<act>press|double tap|hold|release) (?<key>"+Key+@")(?<twice> twice)? to (?<use>consume|spend) +"+Amount+@"(?: and restore (?<amount>"+Number+@") (?<stat>life|health|mana))?$",O);
    static readonly Regex Holding=new(@"^(?<act>press|hold|release) (?<key>"+Key+@") (?:when|while) holding (?:an? |the )?~$",O);
    static readonly Regex Activation=new(@"^(?:(?<when>when you stop firing at full charge|when you stop firing|while charging|when fully charged|on hit|when hit|on kill|on use|when used|when equipped|when the armor is activated|when the armor activates|when the shield is activated|when firing|when attacking),? +)?(?:you |this item |the item )?consumes? +"+Amount+
        @"(?:(?<then> when the armor is activated| when the shield is activated| when fully charged| while charging| when you stop firing at full charge)| to (?<out>activate this effect|activate the armor|activate the shield|summon the armor|summon the suit|repair it))?$",O);
    static readonly Regex Maximum=new(@"^consumes? up to (?<qty>"+Number+@") ~ per (?<unit>attack|use|shot|hit|second)$",O);
    static readonly Regex Anvil=new(@"^can be crafted (?:with|from) "+Amount+@" at an anvil$",O);
    static readonly Regex Equipped=new(@"^(?:as long as|while) (?:an? |the )?~ is equipped,? (?<stat>defense|damage|movement speed|attack speed) (?<direction>increases|decreases) by (?<rate>"+Number+@"%?)$",O);
    static readonly Regex Conditional=new(@"^(?<where>while charging|when charging|while firing|when fully charged),? each hit has a (?<chance>"+Number+@"%) chance to (?<not>not )?consume "+Amount+@"$",O);
    static string Units(string qty)=>qty.ToLowerInvariant() switch {
        "" or "a" or "an" or "the"=>"","one"=>" 한 개",_=>" "+qty+"개"
    };
    static string AmountOf(string item,Match m,string particle)
    {
        string count=Units(m.Groups["qty"].Value);
        if(count.Length==0)return item+particle;
        return item+count+(particle switch{"을"=>"를","이"=>"가","과"=>"와","으로"=>"로",_=>particle});
    }
    static string ListOf(string form,List<string> labels)
    {
        var m=List.Match(form);
        if(!m.Success || m.Groups["join"].Captures.Count!=labels.Count-1)return null;
        string verb=m.Groups["verb"].Value.ToLowerInvariant();
        string ammo=m.Groups["ammo"].Value.ToLowerInvariant() switch {
            ""=>""," as fuel"=>"연료로 "," as bait"=>"미끼로 ",_=>"탄약으로 "
        };
        bool use=verb.StartsWith("use",StringComparison.Ordinal);
        if(ammo.Length>0 && !use)return null;
        string final=verb switch {
            "consume" or "consumes"=>"을 소모합니다",
            "use" or "uses"=>"을 "+ammo+"사용합니다",
            "require" or "requires" or "need" or "needs"=>"이 필요합니다",
            "combine the effects of" or "combines the effects of"=>"의 효과를 결합합니다",
            _ when verb.StartsWith("grant",StringComparison.Ordinal)=>"의 효과를 받습니다",
            _=>"으로 제작할 수 있습니다"
        };
        int at=m.Groups["verb"].Index+m.Groups["verb"].Length;
        string clause="";
        bool either=false,both=false;
        for(int i=0;i<labels.Count;i++){
            bool last=i==labels.Count-1;
            var join=last?null:m.Groups["join"].Captures[i];
            int end=last?form.Length-m.Groups["ammo"].Length:join.Index;
            var part=Materials.Match(form[at..end].Trim());
            if(!part.Success)return null;
            string count=Units(part.Groups["qty"].Value);
            if(count.Length!=0 && final.StartsWith("의",StringComparison.Ordinal))return null;
            clause+=labels[i]+count;
            if(last){
                if(count.Length!=0){
                    if(final.StartsWith("으로",StringComparison.Ordinal))final="로"+final[2..];
                    else if(final.StartsWith("을",StringComparison.Ordinal))final="를"+final[1..];
                    else if(final.StartsWith("이",StringComparison.Ordinal))final="가"+final[1..];
                }
                return both && either?null:clause+final;
            }
            at=end+join.Length;
            string word=join.Value.Trim(',', ' ').ToLowerInvariant();
            if(word=="or"){either=true;clause+=" 또는 ";}
            else if(word=="and"){both=true;clause+=count.Length==0?"과 ":"와 ";}
            else clause+=", ";
        }
        return null;
    }
    internal static string Try(string form,List<string> labels)
    {
        if(form.Length>420||labels.Count<1||labels.Count>3)return null;
        int left=0,right=form.Length;
        while(left<right&&form[left] is ' ' or '\t')left++;
        while(right>left&&form[right-1] is ' ' or '\t')right--;
        string title="";
        var content=form[left..right];
        var wrapped=content.StartsWith("[c/",StringComparison.Ordinal)?ItemReferenceScanner.Colors.Match(content):null;
        if(wrapped is {Success:true} && wrapped.Length==content.Length){
            var body=wrapped.Groups["body"];
            content=body.Value;left+=body.Index;right=left+body.Length;
        }
        if(content.StartsWith("Set bonus: ",StringComparison.OrdinalIgnoreCase)){
            title="세트 효과: ";
            content=content[11..];
        }
        if(content.Length==0)return null;
        if(content[^1] is '.' or '!'){right--;content=content[..^1];}
        string translated=labels.Count>1?ListOf(content,labels):
            content=="~"&&title.Length>0?labels[0]:Single(content,labels[0]);
        return translated==null?null:form[..left]+title+translated+form[right..];
    }
    static string Control(string source)=>source.ToLowerInvariant() switch {
        "down"=>"아래 방향키를","up"=>"위 방향키를","left"=>"왼쪽 방향키를","right"=>"오른쪽 방향키를",
        "lmb"=>"LMB를","rmb"=>"RMB를",_=>source+" 키를"
    };
    static string Single(string form,string item)
    {
        var m=AlsoResource.Match(form);
        if(m.Success){
            bool mana=m.Groups["resource"].Value.Equals("mana",StringComparison.OrdinalIgnoreCase);
            string stat=mana?"마나":"체력", cost=m.Groups["cost"].Value;
            bool variable=cost[0]=='{';
            bool batchim=cost[^1] is '0' or '1' or '3' or '6' or '7' or '8';
            if(m.Groups["first"].Success)
                return stat+" "+cost+(variable?" 및 ":batchim?"과 ":"와 ")+AmountOf(item,m,"을")+" 소모합니다";
            string price=variable?" 함께 "+stat+(mana?"를 ":"을 ")+cost:" "+stat+" "+cost+(batchim?"을":"를");
            return AmountOf(item,m,"과")+price+" 소모합니다";
        }
        m=Timed.Match(form);
        if(m.Success){
            string timer=m.Groups["unit"].Value.ToLowerInvariant() switch {
                "second" or "seconds"=>"초마다","minute" or "minutes"=>"분마다",
                "hit" or "hits"=>"회 적중할 때마다","attack" or "attacks"=>"회 공격할 때마다",
                "use" or "uses"=>"회 사용할 때마다",_=>"발마다"
            };
            return AmountOf(item,m,"을")+" "+m.Groups["time"].Value+timer+" 소모합니다";
        }
        if((m=Need.Match(form)).Success)return AmountOf(item,m,"이")+" 필요합니다"+m.Groups["track"].Value;
        if((m=Maximum.Match(form)).Success){
            string when=m.Groups["unit"].Value.ToLowerInvariant() switch {
                "shot"=>"발사할 때마다 ","hit"=>"적중할 때마다 ","use"=>"사용할 때마다 ","second"=>"매초 ",_=>"공격할 때마다 "
            };
            return when+item+" 최대 "+m.Groups["qty"].Value+"개를 소모합니다";
        }
        if((m=Inventory.Match(form)).Success){
            var n=item+Units(m.Groups["qty"].Value);
            return m.Groups["act"].Value.EndsWith("without",StringComparison.OrdinalIgnoreCase)?
                "소지품에 "+n+" 이상이 있어야 방어구를 활성화할 수 있습니다":
                "소지품에 "+n+" 이상이 필요합니다";
        }
        if((m=Keypress.Match(form)).Success){
            var action=m.Groups["act"].Value.ToLowerInvariant();
            if(m.Groups["twice"].Success && action!="press")return null;
            var op=action switch {
                "hold"=>" 길게 누르면 ","release"=>" 놓으면 ","double tap"=>" 두 번 누르면 ",
                _=>m.Groups["twice"].Success?" 두 번 누르면 ":" 누르면 "
            };
            var intro=Control(m.Groups["key"].Value)+op;
            var rest=m.Groups["amount"].Success?" 소모해 "+
                (m.Groups["stat"].Value.Equals("mana",StringComparison.OrdinalIgnoreCase)?"마나를 ":"체력을 ")+
                m.Groups["amount"].Value+" 회복합니다":" 소모합니다";
            return intro+AmountOf(item,m,"을")+rest;
        }
        if((m=Holding.Match(form)).Success){
            string action=m.Groups["act"].Value.ToLowerInvariant() switch {"hold"=>"길게 누르세요","release"=>"놓으세요",_=>"누르세요"};
            return item+"을 든 상태에서 "+Control(m.Groups["key"].Value)+" "+action;
        }
        if((m=Activation.Match(form)).Success){
            string when=m.Groups["when"].Value,after=m.Groups["then"].Value.Trim();
            if(when.Length!=0&&after.Length!=0)return null;
            if(when.Length==0)when=after;
            if(when.Length==0&&!m.Groups["out"].Success)return null;
            string lead=when.ToLowerInvariant() switch {
                "when you stop firing at full charge"=>"완전히 충전된 상태에서 발사를 멈추면 ",
                "when you stop firing"=>"발사를 멈추면 ","while charging"=>"충전 중에는 ","when fully charged"=>"완전히 충전되면 ",
                "on hit"=>"적중 시 ","when hit"=>"피격 시 ","on kill"=>"처치 시 ","on use" or "when used"=>"사용 시 ",
                "when equipped"=>"장착 시 ","when firing"=>"발사 시 ","when attacking"=>"공격 시 ",
                "when the armor is activated" or "when the armor activates"=>"방어구가 활성화되면 ",
                "when the shield is activated"=>"보호막이 활성화되면 ",_=>""
            };
            string result=m.Groups["out"].Value.ToLowerInvariant() switch {
                "activate this effect"=>" 소모해 이 효과를 발동합니다","activate the armor"=>" 소모해 방어구를 활성화합니다",
                "activate the shield"=>" 소모해 보호막을 활성화합니다","summon the armor"=>" 소모해 방어구를 소환합니다",
                "summon the suit"=>" 소모해 슈트를 소환합니다","repair it"=>" 소모해 수리합니다",_=>" 소모합니다"
            };
            return lead+AmountOf(item,m,"을")+result;
        }
        if((m=Anvil.Match(form)).Success)return "모루에서 "+AmountOf(item,m,"으로")+" 제작할 수 있습니다";
        if((m=Equipped.Match(form)).Success){
            string stat=m.Groups["stat"].Value.ToLowerInvariant() switch {
                "defense"=>"방어력이 ","damage"=>"피해량이 ","movement speed"=>"이동 속도가 ",_=>"공격 속도가 "
            };
            return item+"을 장착한 동안 "+stat+m.Groups["rate"].Value+
                   (m.Groups["direction"].Value.Equals("increases",StringComparison.OrdinalIgnoreCase)?" 증가합니다":" 감소합니다");
        }
        if((m=Conditional.Match(form)).Success){
            string when=m.Groups["where"].Value.ToLowerInvariant() switch {"while firing"=>"사격 중에는 ","when fully charged"=>"완전히 충전된 상태에서는 ",_=>"충전 중에는 "};
            return when+"적중할 때마다 "+m.Groups["chance"].Value+" 확률로 "+AmountOf(item,m,"을")+
                (m.Groups["not"].Success?" 소모하지 않습니다":" 소모합니다");
        }
        return form.ToLowerInvariant() switch {
            "found in ~" or "can be found in ~"=>item+"에서 찾을 수 있습니다",
            "use ~ to repair it" or "use a ~ to repair it" or "use an ~ to repair it"=>item+"을 사용해 수리할 수 있습니다",
            "right-click with a ~ to open it" or "right-click with an ~ to open it" or "right-click with ~ to open it"=>item+"을 든 채 우클릭하면 열 수 있습니다",
            "made with ~" or "crafted from ~" or "can be obtained by crafting with ~"=>item+"으로 제작할 수 있습니다",
            "always consumes a ~ on the first shot" or "always consumes an ~ on the first shot"=>"첫 발을 쏠 때는 반드시 "+item+"을 소모합니다",
            "you can only equip one ~ at a time" or "can only equip one ~ at a time"=>item+"은 한 번에 한 개만 장착할 수 있습니다",
            "upgrades the ~" or "upgrades ~"=>item+"을 강화합니다",
            "cannot be used without a ~" or "cannot be used without an ~" or "cannot be used without ~"=>item+" 없이는 사용할 수 없습니다",
            "does not require a ~ to fire" or "does not require an ~ to fire" or "does not require ~ to fire"=>"발사할 때 "+item+"이 필요하지 않습니다",
            "can be used instead of a ~" or "can be used instead of an ~" or "can be used instead of ~"=>item+" 대신 사용할 수 있습니다",
            "this accessory grants the effect of the ~" or "grants the same effects as a ~" or "grants the same effects as an ~"=>item+"과 같은 효과를 받습니다",
            _=>null
        };
    }
}

