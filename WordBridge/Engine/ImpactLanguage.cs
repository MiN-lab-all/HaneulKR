using System;
using System.Text.RegularExpressions;

namespace WordBridge;

// Only use this grammar after a projectile has been identified. An NPC can hit
// a wall deliberately, so the collision interpretation is not global.
internal static class ImpactLanguage
{
    static readonly RegexOptions O=RegexOptions.None|RegexOptions.IgnoreCase|RegexOptions.CultureInvariant;
    const string Surface=@"(?<target>(?:a |an |the )?(?:wall|walls|block|blocks|solid block|solid blocks|ground|floor|ceiling|surface|enemy|enemies|target|targets|terrain))";
    const string Consequence=@"(?<result>disappears|vanishes|explodes|shatters|splits in two|returns to you|stops moving|falls to the ground|bounces|changes direction)";
    static readonly Regex EndFirst=new(@"^721 "+Consequence+@" (?:when it (?:hits|strikes|touches|collides with)|(?:upon|on|after|when) (?:hitting|striking|touching|colliding with)|on contact with) "+Surface+@"\.?$",O);
    static readonly Regex Travel=new(@"^721 (?:can )?(?:hit|hits|strike|strikes) up to (?<n>[1-9][0-9]{0,4}) (?<unique>different |distinct |unique )?(?<object>enemies|targets)(?<once> at once)?\.?$",O);
    internal static string Resolve(BoundReference binding)
    {
        if(binding==null)return null;
        var text=binding.Current;
        var m=EndFirst.Match(text);
        if(m.Success){
            string target=Patterns.Replace(m.Groups["target"].Value.ToLowerInvariant(),@"^(?:a|an|the) ","") switch {
                "wall" or "walls"=>"벽에 부딪히면", "block" or "blocks"=>"블록에 부딪히면",
                "solid block" or "solid blocks"=>"단단한 블록에 부딪히면",
                "ground" or "floor"=>"바닥에 닿으면","ceiling"=>"천장에 닿으면",
                "terrain"=>"지형에 부딪히면", "surface"=>"표면에 닿으면",
                "enemies" or "enemy"=>"적에게 적중하면", "target" or "targets"=>"대상에게 적중하면",_=>null
            };
            string action=m.Groups["result"].Value.ToLowerInvariant() switch {
                "disappears" or "vanishes"=>"사라집니다.","explodes"=>"폭발합니다.","shatters"=>"산산이 부서집니다.",
                "splits in two"=>"둘로 갈라집니다.","returns to you"=>"사용자에게 돌아옵니다.","stops moving"=>"멈춥니다.",
                "falls to the ground"=>"바닥으로 떨어집니다.","bounces"=>"튕깁니다.","changes direction"=>"방향을 바꿉니다.",_=>null
            };
            if(target!=null && action!=null)return BoundReference.Restore("721은 "+target+" "+action,0,"721",binding.Label);
        }
        m=Travel.Match(text);
        if(!m.Success)return null;
        bool objects=m.Groups["object"].Value.Equals("targets",StringComparison.OrdinalIgnoreCase);
        string n=m.Groups["n"].Value;
        string who=m.Groups["unique"].Success?
            (objects?$"서로 다른 대상 최대 {n}개에":$"서로 다른 적 최대 {n}명에게"):
            (objects?$"최대 {n}개의 대상에":$"최대 {n}명의 적에게");
        var once=m.Groups["once"].Success?"한 번에 ":"";
        return BoundReference.Restore("721은 "+once+who+" 적중할 수 있습니다.",0,"721",binding.Label);
    }
}
