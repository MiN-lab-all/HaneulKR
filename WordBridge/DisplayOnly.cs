using System.Collections.Generic;
using System.Text.RegularExpressions;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;

namespace WordBridge;

// Some mods use English text to identify their items or to compare a tooltip at runtime.
// For those few items, only modify the transient Terraria tooltip lines the player sees.
public sealed class DisplayOnly : GlobalItem {
    public override bool IsLoadingEnabled(Mod mod) => !PreviousInstall.Active;
    // Fargo concatenates amount, scaling and class separately. Only the two exact
    // fragments produced by our catalog are eligible. Keep the number format,
    // order and optional damage preview in parentheses exactly as supplied.
    static readonly Regex DamageLine=new(@"\A(?<n>[0-9]{1,10}(?:[.,][0-9]{1,5})?)(?<sc>% 비례 ·)? 최고 피해 계열 기준(?<tail> \(-?[0-9]{1,10}\))?\z",RegexOptions.CultureInvariant);
    public override bool AppliesToEntity(Item entity,bool lateInstantiation) {
        if(!lateInstantiation || entity.ModItem is not ModItem source)return false;
        if(source.Mod.Name=="FargowiltasSouls")return true;
        if(source.Mod.Name=="CalamityEntropy")return EntropyPrefixTitle.Original(source.Name)!=null;
        return source.FullName is "Fargowiltas/SkeletonMerchant" or "CalamityMod/OverloadedSludge" or "CalamityHunt/OverloadedSludge";
    }
    public override void ModifyTooltips(Item item,List<TooltipLine> tooltips){
        if(Main.dedServ||Hangul.Target!="ko"||Language.ActiveCulture.Name!="en-US")return;
        if(item.ModItem?.Mod.Name=="CalamityEntropy"){
            EntropyPrefixTitle.Apply(item,tooltips);
            return;
        }
        string name=item.ModItem?.FullName;
        foreach(var line in tooltips){
            if(line.Mod=="FargowiltasSouls" && line.Name=="FargowiltasSouls:DamageTooltip" && line.Text is {Length:>0 and <96}){
                var m=DamageLine.Match(line.Text);
                if(m.Success){
                    bool ratio=m.Groups["sc"].Success;
                    line.Text="가장 강한 공격 계열 기준 "+(ratio?"피해 계수 ":"피해량 ")+m.Groups["n"].Value+(ratio?"%":"")+m.Groups["tail"].Value;
                    continue;
                }
            }
            if(line.Mod=="FargowiltasSouls" && line.Name=="FargowiltasSouls:ActiveSkillBind"
                && line.Text=="미지정 [미지정] 키를 눌러 스킬 단축키 지정"){
                line.Text="스킬 단축키 미지정";
                continue;
            }
            if(line.Mod!="Terraria")continue;
            if(name=="Fargowiltas/SkeletonMerchant"){
                if(line.Name=="ItemName"&&line.Text=="Skeleton Merchant")line.Text="해골 상인";
                continue;
            }
            if(name is not ("CalamityMod/OverloadedSludge" or "CalamityHunt/OverloadedSludge"))continue;
            if(line.Name=="Tooltip0"&&line.Text=="Summons the Slime God")line.Text="슬라임 신을 소환합니다.";
            else if(line.Name=="Tooltip1"&&line.Text=="Not consumable")line.Text="사용해도 소모되지 않습니다.";
            else if(line.Name=="Tooltip2"&&line.Text=="'Writhing and bloated with the pus of Gods long dead.'")
                line.Text="'오래전에 죽은 신들의 고름으로 부풀어 꿈틀거린다.'";
        }
    }
}
