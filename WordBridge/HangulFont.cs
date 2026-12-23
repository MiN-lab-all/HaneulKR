using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using ReLogic.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.Localization;
using Glyph = ReLogic.Graphics.DynamicSpriteFont.SpriteCharacterData;

namespace WordBridge;

// 기본 설정에서는 표시할 수 없는 문자만 보충한다. 한글 글꼴 선택과 복원은 Fonts 폴더에서 처리한다.
[Autoload(Side = ModSide.Client)]
public sealed partial class HangulFont : ModSystem
{
    public override bool IsLoadingEnabled(Mod mod) => !PreviousInstall.Active;
    private const int Syllables = 11172;
    private readonly Dictionary<DynamicSpriteFont, Dictionary<char, Glyph>> inserted = new();
    private readonly Dictionary<AssetRepository, int> scanned = new();
    private readonly HashSet<DynamicSpriteFont> checkedFonts = new();
    private DynamicSpriteFont[] sources = Array.Empty<DynamicSpriteFont>();
    private DynamicSpriteFont[] previous = Array.Empty<DynamicSpriteFont>();
    private char[] alphabet;
    private volatile bool stopped;
    private volatile bool ready;
    private int ticks;

    public override void PostSetupContent()
    {
        if (Main.dedServ) return;
        ready = true;
        Main.OnPostDraw += OnFontDraw;
        Main.QueueMainThreadAction(Refresh);
    }

    public override void OnLocalizationsLoaded()
    {
        if (ready && !stopped) Main.QueueMainThreadAction(Refresh);
    }

    public override void OnWorldLoad()
    {
        if (!ready || stopped) return;
        Main.QueueMainThreadAction(() =>
        {
            if (!ready || stopped) return;
            if (sources.Length == 0) Refresh();
            else ScanLoadedFonts();
        });
    }

    // 일부 모드는 대화창에 진입할 때에야 글꼴을 불러온다.
    public override void UpdateUI(GameTime gameTime)
    {
        if (!ready || stopped || ++ticks < 30) return;
        ticks = 0;
        if (sources.Length == 0) return;
        ScanLoadedFonts();
    }

    public override void Unload()
    {
        ready = false;
        stopped = true;
        if (Main.dedServ) return;
        Main.OnPostDraw -= OnFontDraw;
        if (Terraria.Program.IsMainThread) Restore();
        else Main.QueueMainThreadAction(Restore);
    }

    private void Restore()
    {
        EndSelection();
        foreach (var entry in inserted)
        {
            var chars = entry.Key.SpriteCharacters;
            foreach (var (key, original) in entry.Value)
                if (chars.TryGetValue(key, out var current) && KoreanFontBinding.Same(current, original))
                    chars.Remove(key);
        }
        inserted.Clear();
        alphabet = null;
        nativeFaces.Clear();
        checkedFonts.Clear();
        scanned.Clear();
        sources = previous = Array.Empty<DynamicSpriteFont>();
    }

    private static IEnumerable<char> KoreanChars()
    {
        for (char c = '가'; c <= '힣'; c++) yield return c;
        for (char c = 'ㄱ'; c <= 'ㅣ'; c++) yield return c;
    }

    private static char Probe => Hangul.Target switch
    {
        "ko" => '한', "ja" => 'あ', "zh" => '中', "ru" => 'Я', "pl" => 'Ł',
        "fr" => 'é', "de" => 'ß', "it" => 'è', "pt" => 'ã', _ => 'ñ'
    };

    private static IEnumerable<char> TargetChars()
    {
        string language = Hangul.Target;
        if (language == "ko")
        {
            foreach (char c in KoreanChars()) yield return c;
        }
        else if (language is "ja" or "zh")
        {
            for (char c = '一'; c <= '\u9FFF'; c++) yield return c;
            char end = language == "ja" ? '\u30FF' : '\u303F';
            for (char c = '\u3000'; c <= end; c++) yield return c;
            for (char c = '\uFF01'; c <= '\uFF5E'; c++) yield return c;
        }
        else if (language == "ru")
        {
            for (char c = '\u0400'; c <= '\u04FF'; c++) yield return c;
        }
        else
        {
            for (char c = '\u00A0'; c <= '\u017F'; c++) yield return c;
        }
        foreach (char c in "…‘’“”–—™") yield return c;
    }

    private static int CountSyllables(DynamicSpriteFont font)
    {
        int count = 0;
        for (char c = '가'; c <= '힣'; c++)
            if (font.SpriteCharacters.ContainsKey(c)) count++;
        return count;
    }

    private void Refresh()
    {
        if (!ready || stopped) return;
        try
        {
            if (Language.ActiveCulture.Name != "en-US") { Restore(); return; }
            var standard = new[] { FontAssets.MouseText, FontAssets.ItemStack, FontAssets.DeathText }
                .Concat(FontAssets.CombatText ?? Array.Empty<Asset<DynamicSpriteFont>>())
                .Where(a => a is { IsLoaded: true, IsDisposed: false })
                .Select(a => a.Value).Where(f => f?.SpriteCharacters != null).Distinct().ToArray();
            // A second localization callback often uses exactly the same fonts.
            if (sources.Length > 0 && standard.SequenceEqual(previous) &&
                (sourceWait == 0 || nativeFaces.ContainsKey(standard[0])) &&
                sources.All(font => font.SpriteCharacters.ContainsKey(Probe)))
            {
                ScanLoadedFonts();
                return;
            }
            Restore();
            previous = standard;
            if (standard.Length == 0)
            {
                Mod.Logger.Warn("Hangul fonts: default fonts are not loaded yet.");
                return;
            }
            foreach (var font in standard) checkedFonts.Add(font);
            bool korean = Hangul.Target == "ko";
            sources = standard.Where(font => korean ? CountSyllables(font) == Syllables :
                font.SpriteCharacters.ContainsKey(Probe) && (Hangul.Target != "ja" || font.SpriteCharacters.ContainsKey('中'))).ToArray();
            if (sources.Length == 0)
            {
                Mod.Logger.Warn($"Hangul fonts: no glyph provider found for {Hangul.Target}.");
                return;
            }
            if (korean)
                foreach (var font in sources) nativeFaces.Add(font, new KoreanOriginals(font));
            foreach (var font in standard)
                if (!sources.Contains(font)) FillMissing(font);
            string coverage = korean ? $"{CountSyllables(standard[0])}/{Syllables}" : Hangul.Target;
            Mod.Logger.Info($"Hangul fonts: {standard.Length} standard, {sources.Length} sources, " +
                $"MouseText {coverage}.");
            ScanLoadedFonts();
        }
        catch (Exception error)
        {
            Mod.Logger.Warn($"Hangul font setup skipped ({error.GetType().Name}).");
        }
    }

    private void ScanLoadedFonts()
    {
        foreach (var other in ModLoader.Mods)
        {
            var repo = other.Assets;
            if (repo == null || repo.IsDisposed) continue;
            int loaded = repo.LoadedAssets;
            if (scanned.TryGetValue(repo, out var last) && loaded == last) continue;
            scanned[repo] = loaded;
            try
            {
                foreach (var item in repo.GetLoadedAssets())
                {
                    if (item is not Asset<DynamicSpriteFont> asset || !asset.IsLoaded || asset.IsDisposed) continue;
                    var target = asset.Value;
                    if (target?.SpriteCharacters == null || !checkedFonts.Add(target)) continue;
                    int added = FillMissing(target);
                    if (added > 0)
                        Mod.Logger.Info($"Hangul fonts: {other.Name}/{asset.Name} +{added}.");
                }
            }
            catch (Exception error)
            {
                Mod.Logger.Warn($"Hangul font check skipped for {other.Name} ({error.GetType().Name}).");
            }
        }
    }

    private Dictionary<char, Glyph> Changes(DynamicSpriteFont target)
    {
        if (!inserted.TryGetValue(target, out var changes))
            inserted[target] = changes = new();
        return changes;
    }

    private int FillMissing(DynamicSpriteFont target)
    {
        var table = target.SpriteCharacters;
        int line = target.LineSpacing;
        if (line <= 0 || table.Count == 0) return 0;
        bool hasCap = table.TryGetValue('H', out var cap) || table.TryGetValue('A', out cap);
        int center = hasCap ? cap.Padding.Y + cap.Glyph.Height / 2 : line / 2;
        int ideal = hasCap ? cap.Glyph.Height * 11 / 10 : line * 2 / 3;
        var source = sources.OrderBy(f =>
        {
            int h = FallbackFor(f, Probe, f.SpriteCharacters[Probe]).Glyph.Height;
            return Math.Abs(h - ideal) + Math.Max(0, h - line) * 3;
        }).First();
        var patches = Changes(target);
        // Most custom fonts are Latin-only. Reserve once for CJK instead of
        // repeatedly moving large glyph dictionaries on the render thread.
        alphabet ??= TargetChars().ToArray();
        if (alphabet.Length > 1024 && table.Count < alphabet.Length / 2)
        {
            table.EnsureCapacity(table.Count + alphabet.Length);
            patches.EnsureCapacity(alphabet.Length);
        }
        foreach (var c in alphabet)
        {
            if (table.ContainsKey(c) || !source.SpriteCharacters.TryGetValue(c, out var g) ||
                g.Texture == null || g.Texture.IsDisposed) continue;
            g = FallbackFor(source, c, g);
            if (!KoreanFontBinding.Valid(g)) continue;
            int y = Math.Clamp(center - g.Glyph.Height / 2, 0, Math.Max(0, line - g.Glyph.Height));
            var pad = new Rectangle(g.Padding.X, y, g.Padding.Width, line);
            var added = new Glyph(g.Texture, g.Glyph, pad, g.Kerning);
            if (table.TryAdd(c, added)) patches.Add(c, added);
        }
        if (patches.Count != 0 && atlas is { Complete: true }) lateFaces.Enqueue(target);
        return patches.Count;
    }

}

