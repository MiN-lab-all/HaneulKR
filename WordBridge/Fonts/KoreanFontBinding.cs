using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Graphics;
using Glyph = ReLogic.Graphics.DynamicSpriteFont.SpriteCharacterData;

namespace WordBridge;

// A binding only changes entries already owned by the game or supplied by our
// own fallback. Never replace the entire font: icon glyphs, markup and special
// item renderers must keep their original DynamicSpriteFont instance.
internal sealed class KoreanFontBinding
{
    private readonly record struct Change(Glyph Original, Glyph Replacement);
    private readonly DynamicSpriteFont target;
    private readonly Dictionary<char, Change> changes;
    internal int Count => changes.Count;

    internal static bool Same(Glyph a, Glyph b) =>
        ReferenceEquals(a.Texture, b.Texture) && a.Glyph == b.Glyph &&
        a.Padding == b.Padding && a.Kerning == b.Kerning;

    internal static bool Valid(Glyph glyph) =>
        glyph.Texture is { IsDisposed: false } && glyph.Glyph.Width > 0 && glyph.Glyph.Height > 0;

    internal KoreanFontBinding(DynamicSpriteFont font, KoreanAtlas atlas,
        Dictionary<char, Glyph> supplied, KoreanOriginals native, bool tooltip)
    {
        target = font;
        int line = font.LineSpacing;
        var original = supplied ?? font.SpriteCharacters;
        int height = original.TryGetValue('한', out var sample) ? sample.Glyph.Height : 0;
        int pixels = tooltip ? 19 : height switch
        {
            >= 40 when line >= 49 => 46,
            >= 24 when line >= 28 => 25,
            <= 18 => 16,
            _ => 19
        };
        changes = new(Math.Min(original.Count, atlas.Count(pixels)));
        var table = target.SpriteCharacters;
        foreach (var pair in original)
        {
            char c = pair.Key;
            if (!atlas.TryGet(pixels, c, out var donor)) continue;
            var before = pair.Value;
            if (native != null && !native.Matches(c, before)) continue;
            if (!table.TryGetValue(c, out var current) || !Same(current, before) ||
                !Valid(before) || !Valid(donor) || donor.Glyph.Height > line) continue;
            var pad = donor.Padding;
            // Keep game baselines. A custom face may have a different cap centre.
            if (supplied != null)
                pad.Y = before.Padding.Y + (before.Glyph.Height - donor.Glyph.Height) / 2;
            pad.Y = Math.Clamp(pad.Y, 0, line - donor.Glyph.Height);
            pad.Height = line;
            var replacement = new Glyph(donor.Texture, donor.Glyph, pad, donor.Kerning);
            changes.Add(c, new Change(before, replacement));
        }
        if (tooltip && !changes.ContainsKey('최'))
            throw new InvalidOperationException("The tooltip face cannot be replaced safely");
    }

    internal int Apply()
    {
        int changed = 0;
        var table = target.SpriteCharacters;
        foreach (var pair in changes)
        {
            if (!table.TryGetValue(pair.Key, out var current) || !Same(current, pair.Value.Original) ||
                !Valid(current) || !Valid(pair.Value.Replacement)) continue;
            table[pair.Key] = pair.Value.Replacement;
            changed++;
        }
        return changed;
    }

    internal bool Owns(char key) => changes.TryGetValue(key, out var change) &&
        target.SpriteCharacters.TryGetValue(key, out var current) && Same(current, change.Replacement);

    // A late-loading mod must be supplied with a permanent fallback, not a
    // reference to a transient Windows page that can be disposed next frame.
    internal Glyph Original(char key, Glyph current) =>
        changes.TryGetValue(key, out var change) && Same(change.Replacement, current)
            ? change.Original : current;

    internal void Restore(HashSet<Texture2D> borrowed)
    {
        var table = target.SpriteCharacters;
        foreach (var (key, change) in changes)
        {
            if (!table.TryGetValue(key, out var now)) continue;
            if (Same(now, change.Replacement))
            {
                if (Valid(change.Original)) table[key] = change.Original;
                else table.Remove(key);
            }
            else if (ReferenceEquals(now.Texture, change.Replacement.Texture))
            {
                // A different mod edited its copy of the metrics. Leave both
                // that entry and its texture alive for the remaining owner.
                borrowed.Add(now.Texture);
            }
        }
    }
}

