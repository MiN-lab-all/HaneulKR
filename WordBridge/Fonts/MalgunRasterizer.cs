using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace WordBridge;

// 이 작업은 맑은 고딕을 선택한 클라이언트의 작업 스레드에서만 실행한다.
// 서체와 비트맵은 저장하지 않는다. 완성된 페이지만 호출부가 렌더 스레드로 넘긴다.
internal static class MalgunRasterizer
{
    private const int Syllables = '힣' - '가' + 1;
    internal const int Count = Syllables + ('ㅣ' - 'ㄱ' + 1);
    private const string Family = "Malgun Gothic";

    private readonly struct Layout
    {
        internal readonly int Pixels, Baseline, LineHeight;
        internal int Slot => Pixels + 5;

        internal Layout(int pixels, int baseline, int lineHeight)
        {
            Pixels = pixels;
            Baseline = baseline;
            LineHeight = lineHeight;
        }
    }

    internal readonly struct Cell
    {
        internal readonly char Letter;
        internal readonly int X, Y, Width, Height, OffsetX, OffsetY, Advance;

        internal Cell(char letter, int x, int y, int width, int height, int offsetX, int offsetY, int advance)
        {
            Letter = letter;
            X = x;
            Y = y;
            Width = width;
            Height = height;
            OffsetX = offsetX;
            OffsetY = offsetY;
            Advance = advance;
        }
    }

    internal sealed class Page
    {
        internal readonly byte[] Ink;
        internal readonly Cell[] Cells;

        internal Page(int pixels, int count)
        {
            Ink = new byte[pixels];
            Cells = new Cell[count];
        }
    }

    internal static Page[] Build(int width, int height, CancellationToken cancellationToken)
    {
        ValidatePage(width, height, cancellationToken);
        var letters = string.Create(Count, 0, static (span, _) =>
        {
            for (int i = 0; i < span.Length; i++)
                span[i] = (char)(i < Syllables ? '가' + i : 'ㄱ' + (i - Syllables));
        });
        return Rasterize(width, height, new Layout(19, 18, 29), letters, cancellationToken);
    }

    internal static Page[] BuildSubset(int width, int height, int pixels, string letters, CancellationToken cancellationToken)
    {
        ValidatePage(width, height, cancellationToken);
        var layout = pixels switch
        {
            16 => new Layout(16, 15, 24),
            25 => new Layout(25, 24, 38),
            46 => new Layout(46, 44, 72),
            _ => throw new ArgumentOutOfRangeException(nameof(pixels))
        };
        ArgumentNullException.ThrowIfNull(letters);
        if (letters.Length is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(letters));
        var seen = new HashSet<char>(letters.Length);
        foreach (char c in letters)
            if (!(c is >= '가' and <= '힣' or >= 'ㄱ' and <= 'ㅣ') || !seen.Add(c))
                throw new ArgumentException("Expected unique Korean glyphs.", nameof(letters));
        return Rasterize(width, height, layout, letters, cancellationToken);
    }

    private static void ValidatePage(int width, int height, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
        if (width is < 128 or > 4096) throw new ArgumentOutOfRangeException(nameof(width));
        if (height is < 128 or > 4096) throw new ArgumentOutOfRangeException(nameof(height));
    }

    private static Page[] Rasterize(int width, int height, Layout layout, string letters, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IntPtr dc = IntPtr.Zero, font = IntPtr.Zero, previous = IntPtr.Zero;
        try
        {
            dc = CreateCompatibleDC(IntPtr.Zero);
            if (dc == IntPtr.Zero) throw new InvalidOperationException("Cannot create a font DC.");
            // 굵기 600, HANGUL_CHARSET, OUT_TT_PRECIS, ANTIALIASED_QUALITY.
            font = CreateFontW(-layout.Pixels, 0, 0, 0, 600, 0, 0, 0, 129, 4, 0, 4, 0, Family);
            if (font == IntPtr.Zero) throw new InvalidOperationException("Cannot create Malgun Gothic.");
            previous = SelectObject(dc, font);
            var name = new StringBuilder(128);
            if (previous == IntPtr.Zero || previous == new IntPtr(-1) || GetTextFaceW(dc, name.Capacity, name) <= 0)
                throw new InvalidOperationException("Cannot select Malgun Gothic.");
            // GDI는 요청한 글꼴이 없을 때 다른 글꼴을 정상 반환할 수 있다.
            string selected = name.ToString();
            if (!Family.Equals(selected, StringComparison.OrdinalIgnoreCase) && selected != "맑은 고딕")
                throw new InvalidOperationException("Malgun Gothic is unavailable.");

            cancellationToken.ThrowIfCancellationRequested();
            var indices = new ushort[letters.Length];
            const uint markMissing = 1;
            if (GetGlyphIndicesW(dc, letters, letters.Length, indices, markMissing) != letters.Length ||
                Array.Exists(indices, static id => id == 0 || id == ushort.MaxValue))
                throw new InvalidOperationException("Malgun Gothic is missing Korean glyphs.");

            int slot = layout.Slot;
            int columns = width / slot;
            int perPage = columns * (height / slot);
            var pages = new Page[(letters.Length + perPage - 1) / perPage];
            var bitmap = new byte[((slot + 3) & ~3) * slot];
            var identity = new Mat2 { M11 = 1 << 16, M22 = 1 << 16 };
            for (int p = 0, i = 0; p < pages.Length; p++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var page = new Page(width * height, Math.Min(letters.Length - i, perPage));
                pages[p] = page;
                for (int j = 0; j < page.Cells.Length; j++, i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    int x = j % columns * slot + 1;
                    int y = j / columns * slot + 1;
                    page.Cells[j] = Draw(dc, layout, letters[i], indices[i], page.Ink, width, x, y, bitmap, ref identity);
                }
            }
            cancellationToken.ThrowIfCancellationRequested();
            return pages;
        }
        finally
        {
            // 원래 글꼴 선택이 실패해도 이 DC가 먼저 해제되어야 글꼴을 삭제할 수 있다.
            if (previous != IntPtr.Zero && previous != new IntPtr(-1)) SelectObject(dc, previous);
            if (dc != IntPtr.Zero) DeleteDC(dc);
            if (font != IntPtr.Zero) DeleteObject(font);
        }
    }

    private static Cell Draw(IntPtr dc, Layout layout, char letter, ushort index, byte[] ink, int stride, int x, int y,
        byte[] bitmap, ref Mat2 identity)
    {
        const uint glyphIndex = 0x80, gray8 = 6;
        uint bytes = GetGlyphOutlineW(dc, index, glyphIndex | gray8, out var gm,
            (uint)bitmap.Length, bitmap, ref identity);
        int slot = layout.Slot;
        if (bytes == 0 || bytes > bitmap.Length || gm.Width == 0 || gm.Width > slot - 2 ||
            gm.Height == 0 || gm.Height > slot - 2 ||
            gm.AdvanceX < 1 || gm.AdvanceX > slot - 2 || gm.AdvanceY != 0 ||
            gm.OriginX < -slot || gm.OriginX > slot ||
            gm.OriginY < layout.Baseline - layout.LineHeight || gm.OriginY > layout.Baseline)
            throw new InvalidOperationException($"Invalid Malgun Gothic metrics at U+{(int)letter:X4}.");

        int w = (int)gm.Width, h = (int)gm.Height;
        int offsetY = layout.Baseline - gm.OriginY;
        int pitch = (w + 3) & ~3; // GDI의 각 행은 4바이트 경계에 맞춘다.
        if (bytes < pitch * h || offsetY + h > layout.LineHeight)
            throw new InvalidOperationException($"Invalid Malgun Gothic bounds at U+{(int)letter:X4}.");

        bool visible = false;
        for (int row = 0; row < h; row++)
        {
            int src = row * pitch, dst = (y + row) * stride + x;
            for (int col = 0; col < w; col++)
            {
                int value = bitmap[src + col];
                if (value == 0) continue;
                if (value > 64) throw new InvalidOperationException("Invalid GDI grayscale value.");
                ink[dst + col] = (byte)((value * 255 + 32) / 64);
                visible = true;
            }
        }
        if (!visible) throw new InvalidOperationException($"Empty Malgun Gothic glyph at U+{(int)letter:X4}.");
        return new Cell(letter, x, y, w, h, gm.OriginX, offsetY, gm.AdvanceX);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct GlyphMetrics
    {
        internal uint Width, Height;
        internal int OriginX, OriginY;
        internal short AdvanceX, AdvanceY;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Mat2
    {
        internal int M11, M12, M21, M22;
    }

    private const string Gdi = "gdi32.dll";
    [DllImport(Gdi, ExactSpelling = true)]
    private static extern IntPtr CreateCompatibleDC(IntPtr source);
    [DllImport(Gdi, ExactSpelling = true)]
    private static extern bool DeleteDC(IntPtr dc);
    [DllImport(Gdi, ExactSpelling = true)]
    private static extern bool DeleteObject(IntPtr item);
    [DllImport(Gdi, ExactSpelling = true)]
    private static extern IntPtr SelectObject(IntPtr dc, IntPtr item);
    [DllImport(Gdi, ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateFontW(int height, int width, int angle, int orientation, int weight,
        uint italic, uint underline, uint strike, uint charset, uint output, uint clip, uint quality, uint pitch, string family);
    [DllImport(Gdi, ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern int GetTextFaceW(IntPtr dc, int length, StringBuilder text);
    [DllImport(Gdi, ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern uint GetGlyphIndicesW(IntPtr dc, string text, int length, [Out] ushort[] indices, uint flags);
    [DllImport(Gdi, ExactSpelling = true)]
    private static extern uint GetGlyphOutlineW(IntPtr dc, uint character, uint options, out GlyphMetrics metrics,
        uint size, [Out] byte[] pixels, ref Mat2 map);
}
