using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace WordBridge;

// Call of Void 4.3 copies Item.Name into a private override during SetDefaults.
// Match just the known English originals. Never mutate the item, saves or Lang.
internal static class EntropyPrefixTitle
{
    internal static string Original(string item) => item switch {
        "BlessingEnd" => "Blessing - Ending",
        "BlessingHeatDeath" => "Blessing - Heat Death",
        "BlessingLastStand" => "Blessing - Determination",
        "BlessingVoid" => "Blessing - Reckoning",
        "BlessingVoidTouched" => "Blessing - Void",
        "EnchantedScrollEvoker" => "Enchanted Scroll - Evocation",
        "EnchantedScrollMagical" => "Enchanted Scroll - Wonder",
        "EnchantedScrollMassive" => "Enchanted Scroll - Bulk",
        "EnchantedScrollMiracle" => "Enchanted Scroll - Miracle",
        "EnchantedScrollReckless" => "Enchanted Scroll - Risk",
        "OriginGemDestinedGreatness" => "Origin Gem - Prophecy",
        "OriginGemGodForged" => "Origin Gem - Divine Hand",
        "OriginGemGreat" => "Origin Gem - Reverence",
        "OriginGemSacrifical" => "Origin Gem - Sacrifice",
        "OriginGemWizard" => "Origin Gem - Respect",
        "RuneStoneBiochemistry" => "Rune Stone - Bioengineering",
        "RuneStoneGuarded" => "Rune Stone - Fortification",
        "RuneStoneHard" => "Rune Stone - Density",
        "RuneStoneLight" => "Rune Stone - Agility",
        "RuneStoneRegen" => "Rune Stone - Regeneration",
        "RuneStoneShining" => "Rune Stone - Reflective",
        "RuneStoneSilence" => "Rune Stone - Camouflage",
        "RuneStoneThorny" => "Rune Stone - Karma",
        _ => null
    };

    internal static void Apply(Item item,List<TooltipLine> lines)
    {
        string name=item.ModItem.Name;
        string original=Original(name);
        if(original==null)return;
        foreach(var line in lines){
            if(line.Mod!="Terraria" || line.Name!="ItemName")continue;
            // Preserve custom colours, fading, transparent text and special effects.
            if(name=="RuneStoneSilence" && line.OverrideColor==Color.Black)
                line.OverrideColor=new Color(210,222,236);
            if(line.Text!=original)continue;
            string current=Lang.GetItemNameValue(item.type);
            if(current is {Length:>0 and <=96} && current!=original &&
                SourceRules.Korean.IsMatch(current) && ItemLabel.Plain(current)==current)
                line.Text=current;
        }
    }
}
