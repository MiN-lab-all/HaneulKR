using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Terraria.ModLoader;

namespace HaneulKR;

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
        if(!Same("Redemption","0.8.0.5010",new Guid("f53b2ac1-a549-4152-b67b-f8be0fe8c09c"))){
            blocked.Add("Mods.Redemption.Items.BoundlessAstrolabe.Tooltip");
            blocked.Add("Mods.Redemption.Items.BoundlessAstrolabe.SpiritLevel5");
            blocked.Add("Mods.Redemption.Items.HauntedSkull.SpiritLevel4");
        }
        if(!Same("CalamityEntropy","4.3",new Guid("a93258f4-0820-4712-8273-563a066427a2"))){
            blocked.Add("Mods.CalamityEntropy.Items.AzureRapier.Tooltip");
        }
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
        if(k.StartsWith("Mods.ModLoader.",StringComparison.Ordinal))return true;
        int i=k.IndexOf('.');
        if(i<1)return false;
        return k.StartsWith("Net.CannotTeleportToPylonBecause",StringComparison.Ordinal) || NpcText.Native(k,i) || k.AsSpan(0,i) is "Config" or "ItemName" or "ItemTooltip" or "Prefix" or "LegacyTooltip" or "CommonItemTooltip"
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
    internal string ItemName(string raw)=>raw.Length is >=3 and <=60 ? Match(Hangul.Id("@ItemName",raw)) : null;
    internal string NpcName(string raw)=>raw.Length is >=3 and <=80 ? Match(Hangul.Id("@NpcName",raw)) : null;
    internal string Line(string raw)=>raw.Length is >=8 and <=172 ? Match(Hangul.Id("@Line",raw)) : null;
}
