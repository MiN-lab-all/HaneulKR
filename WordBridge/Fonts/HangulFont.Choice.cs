using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.Localization;
using Terraria.ModLoader;
using Glyph = ReLogic.Graphics.DynamicSpriteFont.SpriteCharacterData;

namespace WordBridge;

// All game-facing state belongs to a client ModSystem, including the pending
// batch. In particular, a cancelled task never queues a callback into a reload.
public sealed partial class HangulFont
{
    private KoreanAtlas atlas;
    private readonly Dictionary<DynamicSpriteFont, KoreanFontBinding> bindings = new();
    private readonly Dictionary<DynamicSpriteFont, KoreanOriginals> nativeFaces = new();
    private DynamicSpriteFont primary;
    private int sourceWait;
    private bool publishing;
    private KoreanAtlas retiring;
    private HashSet<Texture2D> retained;
    private int frameCheck;
    private bool fallback;
    private long began;
    private long uploadPeak;
    private bool painted;
    private IEnumerator<DynamicSpriteFont> staging;
    private readonly Queue<DynamicSpriteFont> lateFaces = new();

    internal string FontStatus => painted ? "맑은 고딕" : fallback ? "게임 내장 (맑은 고딕 사용 불가)" :
        atlas != null || sourceWait > 0 ? "게임 내장 (맑은 고딕 준비 중)" : "게임 내장";

    private Glyph FallbackFor(DynamicSpriteFont source, char key, Glyph visible) =>
        bindings.TryGetValue(source, out var binding) ? binding.Original(key, visible) : visible;

    private void OnFontDraw(GameTime time)
    {
        if (!ready || stopped || Main.dedServ || !Terraria.Program.IsMainThread) return;
        try
        {
            if (retiring != null) ReleaseRetired();
            var options = ModContent.GetInstance<Options>();
            bool useMalgun = options is { KoreanFont: KoreanFontChoice.MalgunGothic, TargetLanguage: Destination.Korean }
                             && Language.ActiveCulture.Name == "en-US";
            if (!useMalgun)
            {
                sourceWait = 0;
                if (atlas != null || fallback) EndSelection(defer: true);
                return;
            }
            if (fallback) return;
            var mouse = FontAssets.MouseText;
            if (mouse is not { IsLoaded: true, IsDisposed: false } || mouse.Value?.SpriteCharacters == null ||
                (atlas == null && !nativeFaces.ContainsKey(mouse.Value)))
            {
                if (atlas != null) EndSelection();
                if (++sourceWait >= 360) UseBuiltIn("Korean source font not ready");
                else if (sourceWait % 60 == 0) Refresh();
                return;
            }
            sourceWait = 0;
            if (atlas == null)
            {
                if (!OperatingSystem.IsWindows())
                {
                    UseBuiltIn("Windows is required");
                    return;
                }
                if (!mouse.Value.SpriteCharacters.TryGetValue('최', out var sample) || !KoreanFontBinding.Valid(sample))
                {
                    UseBuiltIn("Native Korean font unavailable");
                    return;
                }
                primary = mouse.Value;
                began = Stopwatch.GetTimestamp();
                uploadPeak = 0;
                atlas = new KoreanAtlas(sample.Texture.Width, sample.Texture.Height);
                return;
            }
            if (!ReferenceEquals(primary, mouse.Value))
            {
                EndSelection();
                Refresh();
                return;
            }

            var device = Main.instance.GraphicsDevice;
            if (painted)
            {
                if (++frameCheck % 60 == 0 && (!atlas.IsValid(device) ||
                    !bindings.TryGetValue(primary, out var applied) || !applied.Owns('최')))
                {
                    UseBuiltIn("Game fonts or graphics device changed");
                    return;
                }
                if (lateFaces.TryDequeue(out var loaded)) Bind(loaded, true);
                return;
            }
            if (!atlas.Complete)
            {
                long begin = Stopwatch.GetTimestamp();
                if (!atlas.Advance(device))
                {
                    uploadPeak = Math.Max(uploadPeak, Stopwatch.GetTimestamp() - begin);
                    return;
                }
                uploadPeak = Math.Max(uploadPeak, Stopwatch.GetTimestamp() - begin);
                staging = new List<DynamicSpriteFont>(checkedFonts).GetEnumerator();
                return;
            }
            if (staging != null && staging.MoveNext())
            {
                Bind(staging.Current, false);
                return;
            }
            staging?.Dispose();
            staging = null;
            if (!bindings.TryGetValue(primary, out var mouseBinding) || !atlas.IsValid(device))
                throw new InvalidOperationException("Font set changed before activation");
            // Stage slowly, then swap the dictionaries' existing values between
            // frames. A failure rolls the entire batch back to the original state.
            long commit = Stopwatch.GetTimestamp();
            int glyphs = 0, tooltip = 0;
            publishing = true;
            foreach (var binding in bindings.Values)
            {
                int count = binding.Apply();
                glyphs += count;
                if (ReferenceEquals(binding, mouseBinding)) tooltip = count;
            }
            if (!mouseBinding.Owns('최')) throw new InvalidOperationException("Tooltip font changed");
            painted = true;
            double swapMs = Stopwatch.GetElapsedTime(commit).TotalMilliseconds;
            ResizeSettings();
            Mod.Logger.Info(FormattableString.Invariant(
                $"Korean font: Malgun Gothic, pages={atlas.Uploaded}, faces={bindings.Count}, glyphs={glyphs}, tooltip={tooltip}, preparedMS={Stopwatch.GetElapsedTime(began).TotalMilliseconds:F1}, swapMS={swapMs:F2}, uploadPeakMS={uploadPeak * 1000.0 / Stopwatch.Frequency:F2}"));
        }
        catch (Exception ex)
        {
            UseBuiltIn(ex.GetBaseException().GetType().Name);
        }
    }

    private void ResizeSettings()
    {
        if (stopped || !ready) return;
        try
        {
            // tML caches the measured title and dropdown widths. Recompute the
            // active config's layout without reopening it or discarding changes.
            var ui = Main.gameMenu ? Main.MenuUI : Main.InGameUI;
            if (ui?.CurrentState?.GetType().FullName == "Terraria.ModLoader.Config.UI.UIModConfig")
                ui.Recalculate();
        }
        catch (Exception error)
        {
            Mod.Logger.Warn($"Korean font: settings layout deferred ({error.GetType().Name}).");
        }
    }

    private void Bind(DynamicSpriteFont target, bool applyNow)
    {
        if (target?.SpriteCharacters == null || bindings.ContainsKey(target)) return;
        nativeFaces.TryGetValue(target, out var native);
        if (!inserted.TryGetValue(target, out var original) && native == null) return;
        var binding = new KoreanFontBinding(target, atlas, original, native, ReferenceEquals(primary, target));
        if (binding.Count == 0) return;
        bindings.Add(target, binding);
        if (applyNow) binding.Apply();
    }

    private void UseBuiltIn(string cause)
    {
        EndSelection();
        sourceWait = 0;
        fallback = true;
        Mod.Logger.Warn($"Korean font: using built-in glyphs ({cause}).");
    }

    // Recheck newly loaded assets as well as known fonts on restore. A mod can
    // copy a glyph into another font or even another codepoint without a signal.
    private void PreserveShared(KoreanAtlas previousAtlas, HashSet<Texture2D> kept)
    {
        try
        {
            var faces = new HashSet<DynamicSpriteFont>(checkedFonts);
            foreach (var other in ModLoader.Mods)
            {
                var repo = other.Assets;
                if (repo == null || repo.IsDisposed) continue;
                if (scanned.TryGetValue(repo, out int count) && count == repo.LoadedAssets) continue;
                foreach (var loaded in repo.GetLoadedAssets())
                    if (loaded is Asset<DynamicSpriteFont> { IsLoaded: true, IsDisposed: false } face)
                        faces.Add(face.Value);
            }
            previousAtlas.KeepShared(faces, kept);
        }
        catch (Exception error)
        {
            // An asset repository is going away. Do not free a page we could
            // not inspect. Normal FNA lifetime handling can reclaim it later.
            previousAtlas.PreserveAll(kept);
            if (!stopped) Mod.Logger.Warn($"Korean font: retained pages during reload ({error.GetType().Name}).");
        }
    }

    // Switching back only has to restore the live dictionaries this frame.
    // Give other renderers a full frame, then check for shared references before
    // retiring pages. Reload and shutdown always drain pending cleanup inline.
    private void ReleaseRetired()
    {
        var old = retiring;
        var kept = retained;
        retiring = null;
        retained = null;
        long begin = Stopwatch.GetTimestamp();
        PreserveShared(old, kept);
        old.Release(kept);
        if (!stopped)
            Mod.Logger.Info(FormattableString.Invariant(
                $"Korean font: cleanup, retainedPages={kept.Count}, releaseMS={Stopwatch.GetElapsedTime(begin).TotalMilliseconds:F2}"));
    }

    private void EndSelection(bool defer = false)
    {
        if (retiring != null) ReleaseRetired();
        bool hadPages = atlas != null;
        bool wasPainted = painted;
        painted = fallback = false;
        primary = null;
        frameCheck = 0;
        lateFaces.Clear();
        staging?.Dispose();
        staging = null;
        if (!hadPages) return;
        long begin = Stopwatch.GetTimestamp();
        var borrowed = new HashSet<Texture2D>();
        foreach (var item in bindings.Values) item.Restore(borrowed);
        bindings.Clear();
        var old = atlas;
        atlas = null;
        if (publishing)
        {
            publishing = false;
            retiring = old;
            retained = borrowed;
            if (!defer) ReleaseRetired();
        }
        else old.Release(borrowed);
        if (wasPainted && defer) ResizeSettings();
        if (!stopped)
            Mod.Logger.Info(FormattableString.Invariant(
                $"Korean font: built-in, restored={wasPainted}, restoreMS={Stopwatch.GetElapsedTime(begin).TotalMilliseconds:F2}"));
    }
}

