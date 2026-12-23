using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Glyph = ReLogic.Graphics.DynamicSpriteFont.SpriteCharacterData;
using Page = WordBridge.MalgunRasterizer.Page;

namespace WordBridge;

// CPU glyphs are prepared in isolation. Only the owner on the game thread can
// upload or release GPU pages. A cancelled batch can never publish a texture.
internal sealed class KoreanAtlas : IDisposable
{
    private static readonly int[] Sizes = {19, 16, 25, 46};
    private readonly int width, height;
    private readonly CancellationTokenSource stop = new();
    private readonly List<Texture2D> textures = new();
    private readonly Dictionary<int, Dictionary<char, Glyph>> tables = new();
    private Task<Page[][]> job;
    private Color[] transfer;
    private int group, next;
    internal int Uploaded => textures.Count;
    internal bool Complete { get; private set; }
    internal int Count(int pixels) => tables.TryGetValue(pixels, out var map) ? map.Count : 0;
    internal bool TryGet(int pixels, char c, out Glyph value) => tables[pixels].TryGetValue(c, out value);

    internal KoreanAtlas(int width, int height)
    {
        // Keep the game's page geometry. Some shaders rely on native texel size.
        if (width < 128 || height < 128 || width > 2048 || height > 2048 ||
            width * height > 1024 * 1024)
            throw new NotSupportedException("Unsupported font page size");
        this.width = width;
        this.height = height;
        var token = stop.Token;
        job = Task.Run(() => Rasterize(width, height, token), token);
    }

    private static string CommonLetters()
    {
        // Standard Wansung syllables for the smaller and larger display sizes.
        // No global code-page registration. Other glyphs retain their originals.
        var encoding = CodePagesEncodingProvider.Instance.GetEncoding(949)
            ?? throw new NotSupportedException("Korean code page unavailable");
        var bytes = new byte[2350 * 2];
        int pos = 0;
        for (int first = 0xB0; first <= 0xC8; ++first)
            for (int second = 0xA1; second <= 0xFE; ++second)
            {
                bytes[pos++] = (byte)first;
                bytes[pos++] = (byte)second;
            }
        var letters = new StringBuilder(encoding.GetString(bytes));
        if (letters.Length != 2350) throw new InvalidOperationException("Incomplete Korean repertoire");
        for (char c = 'ㄱ'; c <= 'ㅣ'; c++) letters.Append(c);
        return letters.Append("렜힣").ToString();
    }

    private static Page[][] Rasterize(int width, int height, CancellationToken token)
    {
        string common = CommonLetters();
        int pageCount = 0;
        foreach (int size in Sizes)
        {
            int slots = width / (size + 5) * (height / (size + 5));
            int letters = size == 19 ? MalgunRasterizer.Count : common.Length;
            pageCount += (letters + slots - 1) / slots;
        }
        if ((long)pageCount * width * height * 4 > 96L * 1024 * 1024 || pageCount > 600)
            throw new NotSupportedException("Font page allocation limit exceeded");
        var result = new Page[Sizes.Length][];
        for (int i = 0; i < result.Length; ++i)
        {
            token.ThrowIfCancellationRequested();
            result[i] = i == 0 ? MalgunRasterizer.Build(width, height, token)
                : MalgunRasterizer.BuildSubset(width, height, Sizes[i], common, token);
        }
        return result;
    }

    // One page per rendered frame. Avoid per-frame Task continuations, busy
    // waiting and a separate allocation of a Color[] for every page.
    internal bool Advance(GraphicsDevice device)
    {
        if (Complete) return true;
        if (!job.IsCompleted) return false;
        var sets = job.GetAwaiter().GetResult();
        var pages = sets[group];
        var page = pages[next];
        int pixels = Sizes[group];
        if (next == 0) tables.Add(pixels, new(pixels == 19 ? MalgunRasterizer.Count : 2403));
        var table = tables[pixels];
        transfer ??= new Color[width * height];
        if (page.Ink.Length != transfer.Length) throw new InvalidOperationException("Malformed font page");
        for (int i = 0; i < transfer.Length; i++)
        {
            byte value = page.Ink[i];
            transfer[i] = new Color(value, value, value, value);
        }
        var texture = new Texture2D(device, width, height, false, SurfaceFormat.Color);
        textures.Add(texture);
        texture.SetData(transfer);
        foreach (var cell in page.Cells)
        {
            var rect = new Rectangle(cell.X, cell.Y, cell.Width, cell.Height);
            var pad = new Rectangle(cell.OffsetX, cell.OffsetY, cell.Width, cell.Height);
            var kerning = new Vector3(cell.OffsetX, cell.Width, cell.Advance - cell.OffsetX - cell.Width);
            table.Add(cell.Letter, new Glyph(texture, rect, pad, kerning));
        }
        pages[next++] = null;
        if (next < pages.Length) return false;
        if (table.Count != (pixels == 19 ? MalgunRasterizer.Count : 2403))
            throw new InvalidOperationException("Incomplete Korean font");
        next = 0;
        if (++group < sets.Length) return false;
        transfer = null;
        Complete = true;
        return true;
    }

    internal bool IsValid(GraphicsDevice device)
    {
        foreach (var t in textures)
            if (t.IsDisposed || !ReferenceEquals(device, t.GraphicsDevice)) return false;
        return true;
    }

    internal void KeepShared(IEnumerable<ReLogic.Graphics.DynamicSpriteFont> faces, HashSet<Texture2D> inUse)
    {
        var owned = new HashSet<Texture2D>(textures);
        foreach (var face in faces)
        {
            if (face?.SpriteCharacters == null) continue;
            Texture2D last = null;
            foreach (var glyph in face.SpriteCharacters.Values)
            {
                // A run of built-in glyphs usually shares one sprite page.
                if (ReferenceEquals(last, glyph.Texture)) continue;
                last = glyph.Texture;
                if (last != null && owned.Contains(last)) inUse.Add(last);
            }
            var fallback = face.DefaultCharacterData.Texture;
            if (fallback != null && owned.Contains(fallback)) inUse.Add(fallback);
        }
    }

    internal void PreserveAll(HashSet<Texture2D> inUse) => inUse.UnionWith(textures);

    internal void Release(HashSet<Texture2D> inUse)
    {
        if (job == null) return;
        stop.Cancel();
        if (job.IsCompleted)
        {
            if (job.IsFaulted) _ = job.Exception;
            stop.Dispose();
        }
        else
        {
            _ = job.ContinueWith(static (t, state) =>
            {
                if (t.IsFaulted) _ = t.Exception;
                ((CancellationTokenSource)state).Dispose();
            }, stop, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        }
        job = null;
        transfer = null;
        Complete = false;
        tables.Clear();
        foreach (var t in textures)
            if (!t.IsDisposed && inUse?.Contains(t) != true) t.Dispose();
        textures.Clear();
    }

    public void Dispose() => Release(null);
}

