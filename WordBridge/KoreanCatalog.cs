using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Terraria.ModLoader;

namespace WordBridge;

// 번역을 작성할 당시의 키와 원문이 모두 같은 항목만 바꾼다.
// 플레이어 이름·월드 이름·채팅·다른 언어 팩의 실제 표시값에는 관여하지 않는다.
internal sealed class KoreanCatalog {
    private readonly Dictionary<string,string> rows=new(StringComparer.Ordinal);
    // Contradictory flavor text: use the verified effect only on the exact reviewed assembly.
    // Snapshot on the game thread. The worker must not touch loaded mod objects.
    internal static HashSet<string> UnsupportedEffects(){
        var blocked=new HashSet<string>(StringComparer.Ordinal);
        static bool Same(string name,string version,Guid build){
            try{return ModLoader.TryGetMod(name,out var mod)&&mod.Version.ToString()==version&&mod.Code?.ManifestModule.ModuleVersionId==build;}
            catch{return false;}
        }
        if(!Same("Redemption","0.8.0.5010",new Guid("f53b2ac1-a549-4152-b67b-f8be0fe8c09c")) &&
           !Same("Redemption","0.8.0.5020",new Guid("316e2469-cbf2-4b69-8e3e-79e25e026d4e")) &&
           !Same("Redemption","0.8.0.5030",new Guid("19f4dff0-d6f3-43df-ac8a-2345ef6f1c52"))){
            blocked.Add("Mods.Redemption.Items.BoundlessAstrolabe.Tooltip");
            blocked.Add("Mods.Redemption.Items.BoundlessAstrolabe.SpiritLevel5");
            blocked.Add("Mods.Redemption.Items.HauntedSkull.SpiritLevel4");
        }
        if(!Same("CalamityEntropy","4.3",new Guid("a93258f4-0820-4712-8273-563a066427a2"))){
            blocked.Add("Mods.CalamityEntropy.Items.AzureRapier.Tooltip");
        }
        // This release checks the local player's Midas flag in OnHurt and
        // calls Player.DropCoins. "On hit" is otherwise ambiguous here.
        if(!Same("FargowiltasSouls","2.0.0.5",new Guid("060d5ccf-8791-4a07-92d3-4294d3a036d3")) &&
           !Same("FargowiltasSouls","2.0.0.6",new Guid("d2228293-17c7-4182-b80c-dc47836f9fff")))
            blocked.Add("Mods.FargowiltasSouls.Buffs.MidasBuff.Description");
        return blocked;
    }
    internal KoreanCatalog(Mod mod) {
        try {
            if(!mod.FileExists("Korean/Game.hkt"))return;
            using var stream=mod.GetFileStream("Korean/Game.hkt");
            var content=JsonSerializer.Deserialize<Dictionary<string,string>>(stream);
            if(content!=null && content.Count<100000)rows=content;
        } catch(Exception ex) {
            mod.Logger.Warn("Korean catalog unavailable: "+ex.GetType().Name);
        }
    }
    internal static bool Menu(string k)=>k.StartsWith("LegacyMenu.",StringComparison.Ordinal)
        || k.StartsWith("UI.",StringComparison.Ordinal)|| k.StartsWith("GameUI.",StringComparison.Ordinal)
        || k.StartsWith("Workshop.",StringComparison.Ordinal)|| k.StartsWith("tModLoader.",StringComparison.Ordinal)
        || k.StartsWith("LegacyInterface.",StringComparison.Ordinal)|| k.StartsWith("LegacyMultiplayer.",StringComparison.Ordinal)
        || k.StartsWith("Key.",StringComparison.Ordinal)|| k.StartsWith("Controls.",StringComparison.Ordinal);
    internal static bool Core(string k) {
        if(k.StartsWith("Mods.ModLoader.",StringComparison.Ordinal)||k=="CreditsRollCategory_EndingNotes.1")return true;
        int i=k.IndexOf('.');
        // Some mods register a visible vendor condition as the key itself.
        // As for other base strings, only a reviewed key + exact source can match.
        if(i<1 || k.AsSpan(0,i).Contains(' '))return k.Length is >=8 and <=160 &&
            (k.StartsWith("After ",StringComparison.Ordinal) || k.StartsWith("During ",StringComparison.Ordinal)
             || k.StartsWith("While ",StringComparison.Ordinal) || k.StartsWith("If ",StringComparison.Ordinal)
             || k.StartsWith("In ",StringComparison.Ordinal) || k is "Lots of angler quests" or "Deus Killed" or "DoG Killed");
        return NpcText.Native(k,i) || k.AsSpan(0,i) is "Net" or "Error" or "ChatCommandDescription" or "CaptureBiomeChoice"
            or "Announcement" or "WorldGeneration" or "Social" or "ItemVariant" or "ItemVariantCondition" or "Enemies" or "TitleLinks" or "AssetRejections"
            or "DeathText" or "DeathSource" or "DeathTextGeneric" or "LucyTheAxe_ChoppedTree" or "LucyTheAxe_Idle" or "LucyTheAxe_Storage"
            or "LucyTheAxe_ThrownAway" or "LucyTheAxe_PickedUp" or "LucyTheAxe_GemTree" or "LucyTheAxe_ChoppedCactus" || k.AsSpan(0,i) is "Config" or "ItemName" or "ItemTooltip" or "Prefix" or "LegacyTooltip" or "CommonItemTooltip"
            or "NPCName" or "ArmorSetBonus" or "BuffName" or "BuffDescription" or "ProjectileName" or "LegacyMisc"
            or "Game" or "Misc" or "MapObject" or "LegacyChestType" or "LegacyChestType2" or "LegacyDresserType" or "Conditions" or "Bestiary_BiomeText"
            or "Bestiary_Biomes" or "Bestiary_ItemDropConditions" or "WorkshopTags" or "Achievements" or "CreativePowers"
            or "LegacyWorldGen" or "LegacyDialog" or "Bestiary_FlavorText" || Menu(k)
            || k.AsSpan(0,i) is "Bestiary_Events" or "Bestiary_Times" or "Bestiary_Invasions" or "DungeonDefenders2"
            or "LoadingTips_Default" or "LoadingTips_GamePad" or "LoadingTips_Keyboard";
    }
    internal string Match(string hash)=>rows.GetValueOrDefault(hash);
    internal static bool ItemKey(string k)=>k.Contains(".Items.",StringComparison.Ordinal) && k.EndsWith(".DisplayName",StringComparison.Ordinal);
    internal static bool TipKey(string k)=>k.Contains(".Items.",StringComparison.Ordinal) && k.EndsWith(".Tooltip",StringComparison.Ordinal);
    internal string ItemName(string raw)=>raw.Length is >=3 and <=60 ? Match(SourceRules.Id("@ItemName",raw)) : null;
    internal string NpcName(string raw)=>raw.Length is >=3 and <=80 ? Match(SourceRules.Id("@NpcName",raw)) : null;
    internal string Line(string raw)=>raw.Length is >=8 and <=172 ? Match(SourceRules.Id("@Line",raw)) : null;
}
