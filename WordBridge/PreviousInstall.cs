using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace WordBridge;

// These old names are read-only migration keys. Never change another mod's files,
// load state or subscription. Only the client owns settings and translations.
internal static class PreviousInstall
{
    const string PreviousId = "HaneulKR";
    const string PreviousFolder = "HaneulOffline";
    internal const string DataFolder = "WordBridgeOffline";
    internal static bool Active => ModLoader.HasMod(PreviousId);
    internal const string Conflict = "말다리 · 이전 번역 모드를 끄고 모드를 다시 불러오세요. / WordBridge: disable the previous translator and reload mods.";

    internal static string CacheFile(string language) =>
        language == "ko" ? "translations-v5-" + Manifest.Files["opus-layers"].Digest[..12] + ".jsonl" : "translations-v2.jsonl";

    // Autoload is called before tModLoader reads the client's ModConfig.
    internal static void Settings(Action<string> warn)
    {
        if (Main.dedServ || Active) return;
        string folder = ConfigManager.ModConfigPath;
        CopyIfMissing(Path.Combine(folder, PreviousId + "_Options.json"),
            Path.Combine(folder, "WordBridge_Options.json"), CopyOptions, warn);
    }

    // Only the selected language, current model cache and user preferences move
    // forward. Ignore backup directories, locks, diagnostics and obsolete models.
    internal static void Language(string language, Action<string> warn)
    {
        if (Main.dedServ || Active) return;
        string prior = Path.Combine(Main.SavePath, PreviousFolder);
        string next = Path.Combine(Main.SavePath, DataFolder);
        try {
            if (!Directory.Exists(prior) || Linked(prior) || Linked(next)) return;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            warn("WordBridge could not read the previous translation directory.");
            return;
        }
        foreach (string item in new[] { "personal.json", CacheFile(language), "priority.json", "seen.json" })
            CopyIfMissing(Path.Combine(prior, language, item), Path.Combine(next, language, item),
                (source, destination) => source.CopyTo(destination), warn);
    }

    static bool Linked(string folder) =>
        Directory.Exists(folder) && (File.GetAttributes(folder) & FileAttributes.ReparsePoint) != 0;

    static void CopyIfMissing(string source, string destination, Action<Stream, Stream> copy, Action<string> warn)
    {
        if (!File.Exists(source) || File.Exists(destination)) return;
        string temp = null;
        try {
            string dir = Path.GetDirectoryName(destination);
            if (Linked(Path.GetDirectoryName(source)) || Linked(dir) ||
                (File.GetAttributes(source) & FileAttributes.ReparsePoint) != 0) return;
            Directory.CreateDirectory(dir);
            temp = destination + ".import-" + Guid.NewGuid().ToString("N");
            using (var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None)) {
                copy(input, output);
                output.Flush(true);
            }
            File.Move(temp, destination, overwrite: false);
            temp = null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or InvalidDataException) {
            if (!File.Exists(destination))
                warn("WordBridge skipped importing " + Path.GetFileName(destination) + " (" + e.GetType().Name + "). Original preserved.");
        }
        finally {
            if (temp != null) {
                try { File.Delete(temp); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            }
        }
    }

    // Copy known, valid fields. Never deserialize an arbitrary type from an old file.
    static void CopyOptions(Stream source, Stream destination)
    {
        if (source.Length > 65536) throw new InvalidDataException();
        using var reader = new StreamReader(source, detectEncodingFromByteOrderMarks: true);
        using var doc = JsonDocument.Parse(reader.ReadToEnd(), new JsonDocumentOptions {
            AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip, MaxDepth = 8
        });
        if (doc.RootElement.ValueKind != JsonValueKind.Object) throw new InvalidDataException();
        var values = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var property in doc.RootElement.EnumerateObject()) {
            var value = property.Value;
            bool valid = property.Name switch {
                nameof(Options.TargetLanguage) => ValidEnum<Destination>(value),
                nameof(Options.DuringPlay) => ValidEnum<PlaySpeed>(value),
                nameof(Options.MenuWorkers) => value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int n) && n >= 0 && n <= 8,
                nameof(Options.AutoTranslate) or nameof(Options.BaseGameKorean) or nameof(Options.LocalMemory)
                    or nameof(Options.LiteralUI) or nameof(Options.Captions) => value.ValueKind is JsonValueKind.True or JsonValueKind.False,
                _ => false
            };
            if (valid) values[property.Name] = value;
        }
        if (values.Count == 0) throw new InvalidDataException();
        JsonSerializer.Serialize(destination, values);
    }

    static bool ValidEnum<T>(JsonElement element) where T : struct, Enum
    {
        if (element.ValueKind == JsonValueKind.String)
            return Enum.TryParse<T>(element.GetString(), true, out var named) && Enum.IsDefined(named);
        return element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out var n) && Enum.IsDefined(typeof(T), n);
    }
}
