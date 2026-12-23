using System;

namespace WordBridge;

// Cheap dispatch before semantic rules. Candidate() never translates text.
internal static class RuleLine
{
    internal const string Amount=@"(?<n>(?:[0-9]{1,7}(?:\.[0-9]{1,4})?|\{(?:[0-9]{1,3}|[A-Z_][A-Z_0-9]{0,39})(?::[A-Z0-9.]{1,16})?\}))";
    const StringComparison ci=StringComparison.OrdinalIgnoreCase;
    static bool IsHealth(string body)=>body.Contains("fatal",ci)||body.Contains("lethal",ci)||
        body.Contains("killing",ci)||body.Contains("critical",ci)||body.Contains("before death",ci)||
        body.Contains("before imminent death",ci);
    internal static bool Candidate(string text)=>text.Length is >=9 and <=320 &&
        !text.Contains('\n')&&!text.Contains('\r') &&
        (text.Contains("yield",ci)||text.Contains("deviation",ci)||text.Contains("not consumed",ci)||
         text.Contains("graz",ci)||ItemMechanics.UpdatedImmunity(text)||IsHealth(text)||AbilityLimit.Candidate(text)||DamageFactors.Candidate(text)||CombatClause.WorthTrying(text)||ResourceFlow.Candidate(text)||ContactEffect.Candidate(text)||BonusScope.Candidate(text)||EffectSyntax.Candidate(text));
    internal static string Line(int role,string raw)
    {
        if(role is not (KoreanRole.Effect or KoreanRole.Menu) || raw==null || raw.Length is <9 or >320)return null;
        string body=raw.Trim();
        string result=SupplyText.Line(role,body);
        if(result==null && role==KoreanRole.Effect && ItemMechanics.UpdatedImmunity(body))result=ItemMechanics.Translate(body);
        if(result==null && role==KoreanRole.Effect && BonusScope.Candidate(body))result=BonusScope.Render(body);
        if(result==null && role==KoreanRole.Effect && IsHealth(body))result=SurvivalText.Render(body);
        if(result==null && role==KoreanRole.Effect && body.Contains("graz",ci))result=GrazeText.Render(body);
        if(result==null && role==KoreanRole.Effect && AbilityLimit.Candidate(body))result=AbilityLimit.Render(body);
        if(result==null && role==KoreanRole.Effect && DamageFactors.Candidate(body))result=DamageFactors.Render(body);
        if(result==null && role==KoreanRole.Effect && CombatClause.WorthTrying(body))result=CombatClause.Render(body);
        if(result==null && role==KoreanRole.Effect && ResourceFlow.Candidate(body))result=ResourceFlow.Render(body);
        if(result==null && role==KoreanRole.Effect && ContactEffect.Candidate(body))result=ContactEffect.Render(body);
        if(result==null && role==KoreanRole.Effect && EffectSyntax.Candidate(body))result=EffectSyntax.Render(body);
        if(result==null||body.Length==raw.Length)return result;
        int start=raw.Length-raw.TrimStart().Length;
        return raw[..start]+result+raw[(start+body.Length)..];
    }
}
