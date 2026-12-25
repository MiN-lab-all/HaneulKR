using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Terraria.Localization;
using Terraria.ModLoader;

namespace WordBridge;

// Fables builds its animated sentences before WordBridge starts. The buttons
// read LocalizedText.Value on demand, but the body keeps a separate layout.
// Bind only the tested build, without a dependency or a global language reload.
internal sealed class FablesDialogue
{
    internal const string Prefix = "Mods.CalamityFables.NautilusDialogue.";
    const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    readonly Dictionary<LocalizedText, List<Action>> targets = new(ReferenceEqualityComparer.Instance);
    readonly FieldInfo snippets, width, duration;
    readonly Action<string> warn;
    bool warned;

    FablesDialogue(Type type, Action<string> warn)
    {
        this.warn = warn;
        snippets = type.GetField("snippets", Instance);
        width = type.GetField("totalWidth", Instance);
        duration = type.GetField("maxProgress", Instance);
        var text = type.GetField("plainText", Instance);
        var update = type.GetMethod("UpdateLocalization", Instance, null, Type.EmptyTypes, null);
        // "localizedSetences" is the spelling in Calamity Fables 0.1.25.
        var source = type.GetField("localizedSetences", BindingFlags.Public | BindingFlags.Static);
        if (snippets == null || width == null || duration == null || text?.FieldType != typeof(LocalizedText)
            || update?.ReturnType != typeof(void) || source?.GetValue(null) is not IList list) return;
        foreach (var sentence in list) {
            if (sentence == null || text.GetValue(sentence) is not LocalizedText label
                || !label.Key.StartsWith(Prefix,StringComparison.Ordinal)) continue;
            if (!targets.TryGetValue(label, out var actions)) targets[label] = actions = new();
            actions.Add(update.CreateDelegate<Action>(sentence));
        }
    }

    internal static FablesDialogue Bind(Action<string> warn)
    {
        try {
            if (!ModLoader.TryGetMod("CalamityFables", out var mod)
                || mod.Code?.ManifestModule.ModuleVersionId != new Guid("44a613c0-80c6-4022-8a28-dc2e4ea64f74"))
                return null;
            var type = mod.Code.GetType("CalamityFables.Core.AwesomeSentence");
            if (type == null) return null;
            var link = new FablesDialogue(type, warn);
            return link.targets.Count == 0 ? null : link;
        } catch (Exception e) {
            warn("Fables dialogue unavailable: " + e.GetBaseException().GetType().Name);
            return null;
        }
    }

    // Only on a successful main-thread write. Fables replaces the snippet
    // list before parsing, so preserve the last working layout on failure.
    internal void Refresh(LocalizedText label)
    {
        if (!targets.TryGetValue(label, out var actions)) return;
        foreach (var update in actions) {
            try {
                var s = update.Target;
                var old = snippets.GetValue(s);
                var w = width.GetValue(s);
                var d = duration.GetValue(s);
                try { update(); }
                catch {
                    snippets.SetValue(s, old);
                    width.SetValue(s, w);
                    duration.SetValue(s, d);
                    throw;
                }
            } catch (Exception e) {
                if (!warned) {
                    warned = true;
                    warn("Fables dialogue refresh skipped: " + e.GetBaseException().GetType().Name);
                }
            }
        }
    }
}
