using System;
using System.Text.RegularExpressions;
namespace WordBridge;
internal static class WeaponText {
    static readonly RegexOptions O=RegexOptions.None|RegexOptions.IgnoreCase|RegexOptions.CultureInvariant;
    static readonly Regex Pierce=new(@"^(?:(?:a |an |the |this |its |your )?(?<obj>main bolt|arrow|bolt|bullet|laser|beam|shot|projectile|spear|javelin|attack|weapon|blade|lightning bolt|fireball|ray|magic missile)s? )?(?:can )?pierces? (?:through )?(?<up>up to |at most |at least )?(?<n>[0-9]+|\{[a-zA-Z0-9_]+(?::[a-zA-Z0-9.]+)?\}) (?:different |additional )?(?:enem(?:y|ies)|targets?)(?<extra> per shot| at once| before disappearing| before exploding)?$",O);
    static readonly Regex Charging=new(@"^(?:(?:the |this |your )?(?<obj>bow|weapon|gun|launcher|cannon|staff|wand|sword|rifle|crossbow|blaster|attack|ray|beam|spell|laser) )?charges? (?:as (?:it|you) fires?|while firing|as you shoot|while shooting)(?:,? (?:(?:and |but )?(?:becomes? |becoming )?(?:unable to|cannot|can't|can no longer) (?:fire|shoot) (?:at full charge|when fully charged|once fully charged)))?$",O);
    static readonly Regex Unable=new(@"^(?:(?:you|it|the weapon|this weapon|the bow|this bow) )?(?:is |are |becomes? )?(?:unable to|cannot|can't|can no longer) (?<v>fire|shoot|attack|move|charge|dash|jump|be fired|be used|use items|change weapons|switch weapons|release the attack) (?<when>at full charge|once fully charged|when fully charged|until fully charged|while charging|before fully charged|while firing|unless fully charged|while fully charged)$",O);
    static readonly Regex Stop=new(@"^(?<when>when you stop firing before fully charged|when you start firing|when you stop shooting|when the attack button is released|when you begin firing|when you stop firing at full charge|when you stop shooting at full charge|when you stop firing while fully charged|if you stop firing at full charge|when fully charged|once fully charged|at full charge|while charging|when you stop firing|upon reaching full charge|when firing stops at full charge|when released at full charge|when released|on release|upon release|while firing|while fully charged|when you release the attack button|before reaching full charge)(?:,? (?:(?:you|it|this weapon|the weapon) )?(?:will )?(?<v>release|releases|fire|fires|shoot|shoots|launch|launches|emit|emits|create|creates|unleash|unleashes) (?:(?:a|an|the) )?(?<what>.+?))?$",O);
    static readonly Regex Missile=new(@"^(?:a |the |an )?(?<adj>fiery|powerful|large|explosive|homing|piercing|charged|concentrated|giant|massive|small|magic|holy|burning|frozen|lightning|heat|heat-seeking|rapid|bright|energy|flaming|blazing|water|crystal|poisoned|cursed|golden|shadow|spectral|electric)? ?(?<noun>beam of concentrated heat|beam of light|blast of energy|laser beam|heat ray|heat beam|laser|arrow|bullet|bolt|beam|fireball|energy blast|explosion|wave|shockwave|projectile|missile|rocket|ray|javelin|shard|spear|sword|orb|ball of fire|burst of flames|stream of fire|wave of fire|blast|lightning bolt|lightning strike|ice shard|magic missile|star|energy beam|light beam|plasma beam|bolt of lightning|bolt of energy)$",O);
    static readonly Regex Shot=new(@"^(?:(?:it|this weapon|the weapon|you) )?(?<verb>fires?|shoots?|throws?|launches?|releases?|emits?|creates?|unleash(?:es)?) (?<x>.+?)(?: that (?<suffix>pierces? .+|explodes? on impact|homes? in on (?:nearby )?enemies|bounces? off walls|ignores? gravity))?$",O);
    static string Obj(string s)=>s.ToLowerInvariant() switch{
        "main bolt"=>"주 투사체","attack"=>"공격","beam"=>"광선","bolt"=>"화살","arrow"=>"화살","bullet"=>"탄환","laser" or "laser beam"=>"레이저",
        "bow"=>"활","crossbow"=>"쇠뇌","gun"=>"총","cannon"=>"대포","blaster"=>"블래스터","staff"=>"지팡이","wand"=>"마법봉","launcher"=>"발사기","sword"=>"검","rifle"=>"소총","spell"=>"주문",
        "projectile"=>"투사체","shot"=>"탄환","spear"=>"창","javelin"=>"투창","weapon"=>"무기","blade"=>"칼날","lightning bolt" or "lightning strike" or "bolt of lightning"=>"번개",
        "fireball" or "ball of fire"=>"화염구","ray" or "beam of light" or "light beam"=>"광선","magic missile"=>"마법 미사일","beam of concentrated heat" or "heat ray" or "heat beam"=>"고열 광선",
        "bolt of energy"=>"에너지 탄환","blast of energy" or "energy blast"=>"에너지 폭발","explosion"=>"폭발","wave"=>"파동","shockwave"=>"충격파","missile"=>"미사일","rocket"=>"로켓","shard"=>"파편",
        "orb"=>"구체","burst of flames"=>"화염 폭발","stream of fire"=>"불길","wave of fire"=>"화염 파동","blast"=>"폭발","ice shard"=>"얼음 파편","star"=>"별","energy beam"=>"에너지 광선","plasma beam"=>"플라스마 광선",_=>""};
    internal static string Part(string s,string with,string no)=>(s.Length>0&&s[^1]>='가'&&s[^1]<='힣'&&(s[^1]-'가')%28!=0)?with:no;
    static string PierceText(string s,bool subject=true){
        var m=Pierce.Match(s);
        if(!m.Success)return null;
        string what=Obj(m.Groups["obj"].Value);
        string extra=m.Groups["extra"].Value.ToLowerInvariant() switch{" per shot"=>"한 발당 "," at once"=>"한 번에 "," before disappearing"=>"사라지기 전에 "," before exploding"=>"폭발하기 전에 ",_=>""};
        string n=m.Groups["n"].Value;
        bool target=s.Contains(" target",StringComparison.OrdinalIgnoreCase);
        return (subject&&what!=""?what+Part(what,"은 ","는 "):"")+extra+(m.Groups["up"].Value.ToLowerInvariant() switch {"at least "=>"최소 ",""=>"",_=>"최대 "})+n+
               (s.Contains(" additional ",StringComparison.OrdinalIgnoreCase)?(target?"개의 대상을 추가로 ":"명의 적을 추가로 "):s.Contains(" different ",StringComparison.OrdinalIgnoreCase)?"명의 서로 다른 적을 ":s.Contains(" target",StringComparison.OrdinalIgnoreCase)?"개의 대상을 ":"명의 적을 ")+"관통합니다";
    }
    static string Shoot(string obj,string verb) {
        var m=Missile.Match(obj); if(!m.Success)return null;
        string adj=m.Groups["adj"].Value.ToLowerInvariant() switch {"fiery" or "flaming"=>"화염 ","powerful"=>"강력한 ","large"=>"커다란 ","explosive"=>"폭발성 ","homing" or "heat-seeking"=>"유도 ","piercing"=>"관통 ","charged"=>"충전된 ","concentrated"=>"응축된 ","giant" or "massive"=>"거대한 ","small"=>"작은 ","magic"=>"마법 ","holy"=>"신성한 ","burning" or "blazing"=>"불타는 ","frozen"=>"얼어붙은 ","lightning"=>"번개 ","heat"=>"고열 ","rapid"=>"고속 ","bright"=>"눈부신 ","energy"=>"에너지 ","water"=>"물 ","crystal"=>"수정 ","poisoned"=>"독 ","cursed"=>"저주받은 ","golden"=>"황금 ","shadow"=>"그림자 ","spectral"=>"유령 ","electric"=>"전기 ",_=>""};
        var noun=Obj(m.Groups["noun"].Value);
        var thing=noun=="고열 광선" && adj=="응축된 "?noun:adj+noun;
        string end=thing.EndsWith("폭발")?"일으킵니다":verb.StartsWith("throw",StringComparison.OrdinalIgnoreCase)?"던집니다":verb.StartsWith("creat",StringComparison.OrdinalIgnoreCase)?"생성합니다":thing.EndsWith("번개")?"떨어뜨립니다":"발사합니다";
        return thing+Part(thing,"을 ","를 ")+end;
    }
    internal static string Line(string raw){
        if(raw.Length is <7 or >250||raw.Contains('\n'))return null;
        string s=raw.Trim().TrimEnd('.');
        if(s.Length==0)return null;
        string ko=Parse(s);
        if(ko==null)return null;
        int start=raw.Length-raw.TrimStart().Length;
        string suffix=raw[(start+s.Length)..];
        if(ko.EndsWith("다")&&!suffix.StartsWith('.'))ko+=".";
        return raw[..start]+ko+suffix;
    }
    static readonly Regex Status=new(@"^(?<who>attacks|melee attacks|magic attacks|ranged attacks|rogue attacks|summon attacks|hits|critical strikes|your attacks|this weapon|your projectiles|projectiles)? ?(?:(?:have|has) (?:a )?(?<chance>(?:[0-9.]+|\{[0-9]+\})%) chance to )?inflicts? (?<eff>.+?)(?: for (?<a>[0-9.]+|\{\d+\}) seconds?)?(?: (?<cond>on hit|on critical hit|when used|on enemies|upon hitting enemies|on critical strikes?))?(?: for (?<b>[0-9.]+|\{\d+\}) seconds?)?(?: (?<charge>when fully charged|at full charge|while charging))?$",O);
    static string Parse(string s){
        var precondition=Patterns.Match(s,@"^(?<when>while charging|while firing|while fully charged|at full charge|when fully charged|once fully charged|until fully charged|before fully charged|unless fully charged),? (?<body>(?:(?:it|you|this weapon|the weapon) )?(?:is |are |becomes? )?(?:cannot|can't|can no longer|unable to) [A-Za-z ]+)$",O);
        if(precondition.Success){
            string reordered=precondition.Groups["body"].Value+" "+precondition.Groups["when"].Value;
            if(Unable.IsMatch(reordered))s=reordered;
        }
        if(s.Contains("inflict",StringComparison.OrdinalIgnoreCase)){
            var f=Status.Match(s);
            if(f.Success && StatTemplates.Terms(f.Groups["eff"].Value.Trim('\'','"'),true) is string effect && !(f.Groups["a"].Success&&f.Groups["b"].Success)){
                string actor=f.Groups["who"].Value.ToLowerInvariant() switch{
                    "magic attacks"=>"마법 공격","melee attacks"=>"근접 공격","ranged attacks"=>"원거리 공격","summon attacks"=>"소환 공격","rogue attacks"=>"로그 공격",
                    "critical strikes"=>"치명타","hits"=>"공격","projectiles" or "your projectiles"=>"투사체","this weapon"=>"이 무기",_=>""};
                string cond=f.Groups["cond"].Value.ToLowerInvariant() switch{
                    "on critical hit" or "on critical strike" or "on critical strikes"=>"치명타 적중 시 ","when used"=>"사용 시 ","on hit" or "upon hitting enemies"=>"적중 시 ",_=>""};
                if(actor=="치명타" && cond.StartsWith(actor))actor="";
                string when=f.Groups["charge"].Value.ToLowerInvariant() switch{""=>"","while charging"=>"충전 중에는 ",_=>"완전히 충전되면 "};
                string chance=f.Groups["chance"].Value;
                string time=f.Groups["a"].Value+f.Groups["b"].Value;
                if(actor!=""&&cond!="")cond=actor+" "+cond;
                else if(cond=="")cond=actor switch{"이 무기"=>"이 무기는 ","투사체"=>"투사체는 ",""=>f.Groups["who"].Success?"공격 시 ":"",_=>actor+" 적중 시 "};
                return when+cond+(chance!=""?chance+" 확률로 ":"")+(time!=""&&!effect.Contains('[')?time+"초 동안 ":"")+"적에게 "+effect+" 효과를 "+(time!=""&&effect.Contains('[')?time+"초 동안 ":"")+"부여합니다";
            }
        }
        var first=Patterns.Match(s,@"^(?:when fully charged|at full charge|once fully charged),? (?:it |you |this weapon )?(?:can no longer|cannot|can't) (?:fire|shoot)$",O);
        if(first.Success)return "완전히 충전되면 발사할 수 없습니다";
        if(s.StartsWith("becoming unable to ",StringComparison.OrdinalIgnoreCase))s=s[9..];
        if(Patterns.IsMatch(s,@"^only while charging, (?:you )?cannot move$",O))return "충전 중에만 이동할 수 없습니다";
        Match m;
        if(s.Contains("charg",StringComparison.OrdinalIgnoreCase)||s.Contains("fir",StringComparison.OrdinalIgnoreCase)){
            m=Charging.Match(s);
            if(m.Success) {
                var obj=Obj(m.Groups["obj"].Value);
                return (obj!=""?obj+Part(obj,"은 ","는 "):"")+"발사하는 동안 충전"+(s.Contains("full",StringComparison.OrdinalIgnoreCase)?"되며, 완전히 충전되면 발사할 수 없습니다":"됩니다");
            }
            m=Unable.Match(s);
            if(m.Success){
                var act=m.Groups["v"].Value.ToLowerInvariant() switch{"attack"=>"공격","move"=>"이동","dash"=>"돌진","jump"=>"점프","charge"=>"충전","be used"=>"사용","use items"=>"아이템을 사용","switch weapons" or "change weapons"=>"무기를 교체","release the attack"=>"공격을 개시",_=>"발사"};
                string cond=m.Groups["when"].Value.ToLowerInvariant() switch{"until fully charged" or "before fully charged"=>"완전히 충전될 때까지 ","unless fully charged"=>"완전히 충전되지 않으면 ","while charging"=>"충전 중에는 ","while firing"=>"발사 중에는 ",_=>"완전히 충전되면 "};
                return cond+act+"할 수 없습니다";
            }
        }
        m=Stop.Match(s);
        if(m.Success){
            var when=m.Groups["when"].Value.ToLowerInvariant() switch{
                "when you start firing" or "when you begin firing"=>"발사를 시작하면","when you stop firing before fully charged"=>"완전히 충전되기 전에 발사를 멈추면","when you stop firing" or "when you stop shooting"=>"발사를 멈추면","when fully charged" or "once fully charged" or "at full charge" or "upon reaching full charge"=>"완전히 충전되면",
                "while charging"=>"충전하는 동안","while firing"=>"발사하는 동안","when released at full charge"=>"완전히 충전된 상태에서 버튼을 놓으면",
                "when released" or "on release" or "upon release"=>"버튼을 놓으면","when the attack button is released" or "when you release the attack button"=>"공격 버튼을 놓으면",
                "before reaching full charge"=>"완전히 충전되기 전에","while fully charged"=>"완전히 충전된 상태에서는",_=>"완전히 충전된 상태에서 발사를 멈추면"};
            if(!m.Groups["what"].Success)return when;
            var act=Shoot(m.Groups["what"].Value,m.Groups["v"].Value);
            if(act!=null){
                if(when=="발사하는 동안" && act.EndsWith("발사합니다"))act=act[..^5]+"쏩니다";
                return when+" "+act;
            }
        }
        var pierce=PierceText(s); if(pierce!=null)return pierce;
        m=Shot.Match(s);
        if(m.Success){
            string v=Shoot(m.Groups["x"].Value,m.Groups["verb"].Value);
            if(v==null)return null;
            var tail=m.Groups["suffix"].Value.ToLowerInvariant();
            if(tail=="")return v;
            if(tail.StartsWith("pierce")){
                if(PierceText(m.Groups["suffix"].Value,false) is string dst)return dst[..^3]+"하는 "+v;
                string through=Patterns.Replace(tail,@"^pierces? (?:through )?","");
                var obj=through switch{
                    "all enemies"=>"모든 적을","an unlimited number of enemies"=>"적의 수에 관계없이 계속","multiple enemies"=>"여러 적을","enemies"=>"적을","walls"=>"벽을",
                    "tiles"=>"타일을","blocks"=>"블록을","armor"=>"방어구를","targets"=>"대상을","enemies and walls"=>"적과 벽을",_=>null};
                return obj==null?null:obj+" 관통하는 "+v;
            }
            return (tail switch {"explodes on impact" or "explode on impact"=>"충돌 시 폭발하는 ","homes in on nearby enemies" or "home in on nearby enemies"=>"주변 적을 추적하는 ","homes in on enemies" or "home in on enemies"=>"적을 추적하는 ","ignores gravity" or "ignore gravity"=>"중력의 영향을 받지 않는 ",_=>"벽에 튕기는 "})+v;
        }
        return null;
    }
}