using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Graphics;
using Glyph = ReLogic.Graphics.DynamicSpriteFont.SpriteCharacterData;

namespace WordBridge;

// Remember the game's Korean entries when a stock face first becomes available.
// This lets a mod change its own glyphs before, during or after selection. Pages
// with only isolated substitutions do not qualify as a native Hangul source.
internal sealed class KoreanOriginals
{
    private const int Syllables = '힣' - '가' + 1;
    private readonly Glyph[] letters = new Glyph[MalgunRasterizer.Count];
    private readonly HashSet<Texture2D> pages = new();

    private static int Index(char c) => c switch
    {
        >= '가' and <= '힣' => c - '가',
        >= 'ㄱ' and <= 'ㅣ' => Syllables + c - 'ㄱ',
        _ => -1
    };

    internal KoreanOriginals(DynamicSpriteFont source)
    {
        var counts = new Dictionary<Texture2D, int>();
        foreach (var (c, glyph) in source.SpriteCharacters)
        {
            int i = Index(c);
            if (i < 0 || !KoreanFontBinding.Valid(glyph)) continue;
            letters[i] = glyph;
            var texture = glyph.Texture;
            counts.TryGetValue(texture, out int count);
            counts[texture] = count + 1;
        }
        foreach (var (texture, count) in counts)
            if (count >= 32) pages.Add(texture);
    }

    internal bool Matches(char c, Glyph current)
    {
        int i = Index(c);
        return i >= 0 && pages.Contains(current.Texture) && KoreanFontBinding.Same(letters[i], current);
    }
}
