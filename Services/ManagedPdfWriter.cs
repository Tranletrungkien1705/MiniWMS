using PdfSharpCore;
using PdfSharpCore.Drawing;
using PdfSharpCore.Fonts;
using PdfSharpCore.Pdf;

namespace MiniWMS.Services;

/// <summary>
/// Bộ dựng PDF thuần managed C# (PdfSharpCore 1.3.65 — 0 MB native SkiaSharp) hỗ trợ đầy đủ Unicode tiếng Việt
/// qua font TrueType hệ thống (DejaVu Sans trên Linux Docker, Arial/Segoe/Tahoma trên Windows).
/// </summary>
public sealed class ManagedPdfWriter : IDisposable
{
    public const int MaxPdfRows = 2000;
    private const string TruncatedFooterNote = "Hiển thị 2.000 dòng đầu; xuất Excel để lấy toàn bộ dữ liệu";

    private static readonly object FontLock = new();
    private static bool _fontResolverInitialized;
    public const string FontFamilyName = "MiniWmsViSans";

    private static readonly XColor Teal = XColor.FromArgb(0x0F, 0x76, 0x6E);
    private static readonly XColor TealSoft = XColor.FromArgb(0xF0, 0xFD, 0xFA);
    private static readonly XColor TealBorder = XColor.FromArgb(0x99, 0xF6, 0xE4);
    private static readonly XColor Slate = XColor.FromArgb(0x47, 0x55, 0x69);
    private static readonly XColor Ink = XColor.FromArgb(0x0F, 0x17, 0x2A);
    private static readonly XColor Zebra = XColor.FromArgb(0xF8, 0xFA, 0xFC);
    private static readonly XColor SumBg = XColor.FromArgb(0xF1, 0xF5, 0xF9);
    private static readonly XColor WarnBg = XColor.FromArgb(0xFE, 0xF2, 0xF2);
    private static readonly XColor WarnInk = XColor.FromArgb(0xB9, 0x1C, 0x1C);
    private static readonly XColor Border = XColor.FromArgb(0xCB, 0xD5, 0xE1);

    private static readonly XBrush StaticTeal = new XSolidBrush(Teal);
    private static readonly XBrush StaticTealSoft = new XSolidBrush(TealSoft);
    private static readonly XBrush StaticSlate = new XSolidBrush(Slate);
    private static readonly XBrush StaticInk = new XSolidBrush(Ink);
    private static readonly XBrush StaticZebra = new XSolidBrush(Zebra);
    private static readonly XBrush StaticSumBg = new XSolidBrush(SumBg);
    private static readonly XBrush StaticWarnBg = new XSolidBrush(WarnBg);
    private static readonly XBrush StaticWarnInk = new XSolidBrush(WarnInk);
    private static readonly XBrush StaticWatermark = new XSolidBrush(XColor.FromArgb(0x18, 0x0F, 0x76, 0x6E));
    private static readonly XPen StaticPenTeal = new XPen(Teal, 1.4);
    private static readonly XPen StaticPenTealSoft = new XPen(TealBorder, 0.75);
    private static readonly XPen StaticPenBorder = new XPen(Border, 0.5);

    private sealed class FontSet
    {
        public XFont Top { get; }
        public XFont Title { get; }
        public XFont TitleLg { get; }
        public XFont Sub { get; }
        public XFont Meta { get; }
        public XFont Section { get; }
        public XFont Th { get; }
        public XFont Td { get; }
        public XFont TdBold { get; }
        public XFont Label { get; }
        public XFont Footer { get; }
        public XFont Watermark { get; }

        public FontSet()
        {
            var opts = new XPdfFontOptions(PdfFontEncoding.Unicode);
            Top = new XFont(FontFamilyName, 8.0, XFontStyle.Bold, opts);
            Title = new XFont(FontFamilyName, 13.0, XFontStyle.Bold, opts);
            TitleLg = new XFont(FontFamilyName, 15.5, XFontStyle.Bold, opts);
            Sub = new XFont(FontFamilyName, 8.2, XFontStyle.Regular, opts);
            Meta = new XFont(FontFamilyName, 7.8, XFontStyle.Regular, opts);
            Section = new XFont(FontFamilyName, 9.5, XFontStyle.Bold, opts);
            Th = new XFont(FontFamilyName, 7.6, XFontStyle.Bold, opts);
            Td = new XFont(FontFamilyName, 7.6, XFontStyle.Regular, opts);
            TdBold = new XFont(FontFamilyName, 7.6, XFontStyle.Bold, opts);
            Label = new XFont(FontFamilyName, 7.2, XFontStyle.Regular, opts);
            Footer = new XFont(FontFamilyName, 7.4, XFontStyle.Regular, opts);
            Watermark = new XFont(FontFamilyName, 36.0, XFontStyle.Bold, opts);
        }
    }

    private static readonly Lazy<FontSet> CachedFonts = new(() =>
    {
        EnsureFontResolver();
        return new FontSet();
    });

    private readonly PdfDocument _doc;
    private readonly PageOrientation _orientation;
    private readonly PageSize _pageSize;
    private readonly double _margin;
    private readonly string _topLabel;
    private readonly string _title;
    private readonly string _subtitle;
    private readonly string _metaRight;
    private readonly string _footerLeft;
    private readonly string? _watermark;
    private readonly bool _drawStandardHeader;
    private bool _rowsTruncated;

    private const double FooterHeight = 20;
    private readonly List<PdfPage> _pages = new();
    private XGraphics? _gfx;
    private double _y;
    private double _pageWidth;
    private double _pageHeight;
    private double _contentWidth;
    private double _bottomLimit;

    private readonly XFont _fTop;
    private readonly XFont _fTitle;
    private readonly XFont _fTitleLg;
    private readonly XFont _fSub;
    private readonly XFont _fMeta;
    private readonly XFont _fSection;
    private readonly XFont _fTh;
    private readonly XFont _fTd;
    private readonly XFont _fTdBold;
    private readonly XFont _fLabel;
    private readonly XFont _fFooter;
    private readonly XFont _fWatermark;

    private readonly XBrush _bTeal = StaticTeal;
    private readonly XBrush _bTealSoft = StaticTealSoft;
    private readonly XBrush _bSlate = StaticSlate;
    private readonly XBrush _bInk = StaticInk;
    private readonly XBrush _bWhite = XBrushes.White;
    private readonly XBrush _bZebra = StaticZebra;
    private readonly XBrush _bSumBg = StaticSumBg;
    private readonly XBrush _bWarnBg = StaticWarnBg;
    private readonly XBrush _bWarnInk = StaticWarnInk;
    private readonly XBrush _bWatermark = StaticWatermark;
    private readonly XPen _pTeal = StaticPenTeal;
    private readonly XPen _pTealSoft = StaticPenTealSoft;
    private readonly XPen _pBorder = StaticPenBorder;

    public ManagedPdfWriter(
        string topLabel,
        string title,
        string subtitle,
        string metaRight,
        string footerLeft,
        bool landscape = true,
        PageSize pageSize = PageSize.A4,
        double margin = 24,
        bool drawStandardHeader = true,
        string? watermark = null)
    {
        EnsureFontResolver();
        _doc = new PdfDocument();
        _doc.Info.Title = title;
        _doc.Info.Author = "MiniWMS Enterprise";
        _orientation = landscape ? PageOrientation.Landscape : PageOrientation.Portrait;
        _pageSize = pageSize;
        _margin = margin;
        _topLabel = topLabel;
        _title = title;
        _subtitle = subtitle;
        _metaRight = metaRight;
        _footerLeft = footerLeft;
        _drawStandardHeader = drawStandardHeader;
        _watermark = string.IsNullOrWhiteSpace(watermark) ? null : watermark.Trim();

        var fonts = CachedFonts.Value;
        _fTop = fonts.Top;
        _fTitle = fonts.Title;
        _fTitleLg = fonts.TitleLg;
        _fSub = fonts.Sub;
        _fMeta = fonts.Meta;
        _fSection = fonts.Section;
        _fTh = fonts.Th;
        _fTd = fonts.Td;
        _fTdBold = fonts.TdBold;
        _fLabel = fonts.Label;
        _fFooter = fonts.Footer;
        _fWatermark = fonts.Watermark;

        StartNewPage();
    }

    public static void EnsureFontResolver()
    {
        if (_fontResolverInitialized) return;
        lock (FontLock)
        {
            if (_fontResolverInitialized) return;
            try
            {
                GlobalFontSettings.FontResolver = new SystemTrueTypeFontResolver();
            }
            catch (InvalidOperationException ex)
            {
                // Keep existing locked font resolver.
                Console.Error.WriteLine($"[ManagedPdfWriter] Font resolver already initialized: {ex.Message}");
            }
            _fontResolverInitialized = true;
        }
    }

    private void StartNewPage()
    {
        _gfx?.Dispose();
        var page = _doc.AddPage();
        page.Size = _pageSize;
        page.Orientation = _orientation;
        _pages.Add(page);

        _pageWidth = page.Width.Point;
        _pageHeight = page.Height.Point;
        _contentWidth = _pageWidth - 2 * _margin;
        _bottomLimit = _pageHeight - _margin - FooterHeight;

        _gfx = XGraphics.FromPdfPage(page);
        if (!string.IsNullOrWhiteSpace(_watermark))
        {
            var st = _gfx.Save();
            _gfx.TranslateTransform(_pageWidth / 2, _pageHeight / 2);
            _gfx.RotateTransform(-28);
            _gfx.DrawString(_watermark, _fWatermark, _bWatermark, new XRect(-220, -24, 440, 48), XStringFormats.Center);
            _gfx.Restore(st);
        }

        if (_drawStandardHeader)
            DrawStandardHeader();
        else
            _y = _margin;
    }

    private void DrawStandardHeader()
    {
        var g = _gfx!;
        double y = _margin;
        double rightW = 210;
        double leftW = Math.Max(140, _contentWidth - rightW - 10);

        g.DrawString(_topLabel, _fTop, _bTeal, new XRect(_margin, y, leftW, 12), XStringFormats.TopLeft);
        y += 12;
        g.DrawString(Truncate(g, _title, _fTitle, leftW), _fTitle, _bInk, new XRect(_margin, y, leftW, 17), XStringFormats.TopLeft);
        y += 17;
        g.DrawString(Truncate(g, _subtitle, _fSub, leftW), _fSub, _bSlate, new XRect(_margin, y, leftW, 13), XStringFormats.TopLeft);

        var metaLines = _metaRight.Split('\n');
        double my = _margin + 2;
        foreach (var ml in metaLines)
        {
            g.DrawString(Truncate(g, ml.Trim(), _fMeta, rightW), _fMeta, _bSlate, new XRect(_margin + leftW + 10, my, rightW, 12), XStringFormats.TopRight);
            my += 12;
        }

        y = Math.Max(y + 15, _margin + 46);
        g.DrawLine(_pTeal, _margin, y, _margin + _contentWidth, y);
        _y = y + 9;
    }

    public void EnsureSpace(double needed)
    {
        if (_y + needed > _bottomLimit) StartNewPage();
    }

    public void DrawVoucherBanner(
        string companyHeader,
        string warehouseLine,
        string? addressLine,
        string formCode,
        string formTitle,
        string dateText,
        string docLine)
    {
        var g = _gfx!;
        double leftW = _contentWidth * 0.6;
        double rightW = _contentWidth * 0.4;

        g.DrawString(Truncate(g, companyHeader, _fTop, leftW), _fTop, _bTeal, new XRect(_margin, _y, leftW, 13), XStringFormats.TopLeft);
        g.DrawString(formCode, _fSection, _bInk, new XRect(_margin + leftW, _y, rightW, 13), XStringFormats.TopCenter);
        _y += 13;

        g.DrawString(Truncate(g, warehouseLine, _fSub, leftW), _fSub, _bInk, new XRect(_margin, _y, leftW, 12), XStringFormats.TopLeft);
        g.DrawString("(Ban hành theo Thông tư 133/2016/TT-BTC", _fLabel, _bSlate, new XRect(_margin + leftW, _y, rightW, 11), XStringFormats.TopCenter);
        _y += 11;

        if (!string.IsNullOrWhiteSpace(addressLine))
            g.DrawString(Truncate(g, addressLine, _fLabel, leftW), _fLabel, _bSlate, new XRect(_margin, _y, leftW, 11), XStringFormats.TopLeft);
        g.DrawString("và Thông tư 200/2014/TT-BTC)", _fLabel, _bSlate, new XRect(_margin + leftW, _y, rightW, 11), XStringFormats.TopCenter);
        _y += 18;

        g.DrawString(formTitle, _fTitleLg, _bTeal, new XRect(_margin, _y, _contentWidth, 20), XStringFormats.TopCenter);
        _y += 20;
        g.DrawString(dateText, _fSub, _bSlate, new XRect(_margin, _y, _contentWidth, 12), XStringFormats.TopCenter);
        _y += 13;
        g.DrawString(docLine, _fSection, _bInk, new XRect(_margin, _y, _contentWidth, 14), XStringFormats.TopCenter);
        _y += 18;
    }

    public void AddInfoBox(IReadOnlyList<string> lines)
    {
        if (lines.Count == 0) return;
        EnsureSpace(lines.Count * 14 + 14);
        var g = _gfx!;
        double h = lines.Count * 14 + 10;
        g.DrawRectangle(_pTealSoft, _bTealSoft, _margin, _y, _contentWidth, h);
        double ly = _y + 6;
        foreach (var line in lines)
        {
            g.DrawString(Truncate(g, line, _fSub, _contentWidth - 16), _fSub, _bInk, new XRect(_margin + 8, ly, _contentWidth - 16, 12), XStringFormats.TopLeft);
            ly += 14;
        }
        _y += h + 10;
    }

    public void AddParagraphBlock(string heading, string body)
    {
        EnsureSpace(42);
        var g = _gfx!;
        if (!string.IsNullOrWhiteSpace(heading))
        {
            g.DrawString(heading, _fSection, _bTeal, new XRect(_margin, _y, _contentWidth, 14), XStringFormats.TopLeft);
            _y += 16;
        }
        var rawLines = (body ?? "").Replace("\r\n", "\n").Split('\n');
        foreach (var raw in rawLines)
        {
            var wrapped = WrapText(g, raw, _fSub, _contentWidth - 12, 6);
            foreach (var wl in wrapped)
            {
                EnsureSpace(14);
                g = _gfx!;
                g.DrawString(wl, _fSub, _bInk, new XRect(_margin + 6, _y, _contentWidth - 12, 12), XStringFormats.TopLeft);
                _y += 12.5;
            }
        }
        _y += 6;
    }

    public void AddCenteredSummaryLine(string text, bool bold = false, bool accent = false)
    {
        EnsureSpace(16);
        var g = _gfx!;
        g.DrawString(Truncate(g, text, bold ? _fSection : _fSub, _contentWidth), bold ? _fSection : _fSub, accent ? _bTeal : _bSlate,
            new XRect(_margin, _y, _contentWidth, 14), XStringFormats.TopRight);
        _y += 15;
    }

    public void AddFourSignatures(string c1, string c2, string c3, string c4)
    {
        EnsureSpace(72);
        var g = _gfx!;
        double colW = _contentWidth / 4;
        string[] cols = [c1, c2, c3, c4];
        for (int i = 0; i < 4; i++)
        {
            double x = _margin + i * colW;
            g.DrawString(cols[i], _fTdBold, _bInk, new XRect(x, _y + 4, colW, 12), XStringFormats.TopCenter);
            g.DrawString("(Ký, họ tên)", _fLabel, _bSlate, new XRect(x, _y + 17, colW, 11), XStringFormats.TopCenter);
            g.DrawString(".............................", _fLabel, _bSlate, new XRect(x, _y + 52, colW, 11), XStringFormats.TopCenter);
        }
        _y += 68;
    }

    public void AddTable(
        IReadOnlyList<string> headers,
        IReadOnlyList<double> weightHints,
        IReadOnlyList<IReadOnlyList<string>> rows,
        IReadOnlyList<bool>? rightAlignCols = null,
        IReadOnlyList<bool>? warnRows = null,
        IReadOnlyList<string>? totalRow = null,
        string emptyText = "Không có dữ liệu để hiển thị.")
    {
        int colCount = headers.Count;
        if (colCount == 0) return;

        double totalWeight = weightHints.Count == colCount ? weightHints.Sum() : colCount;
        var colWidths = new double[colCount];
        for (int i = 0; i < colCount; i++)
        {
            double w = weightHints.Count == colCount ? weightHints[i] : 1.0;
            colWidths[i] = _contentWidth * (w / totalWeight);
        }

        void DrawHeaderRow()
        {
            EnsureSpace(22);
            var g = _gfx!;
            double x = _margin;
            g.DrawRectangle(_bTeal, _margin, _y, _contentWidth, 20);
            for (int c = 0; c < colCount; c++)
            {
                bool right = rightAlignCols != null && c < rightAlignCols.Count && rightAlignCols[c];
                var fmt = right ? XStringFormats.TopRight : XStringFormats.TopLeft;
                g.DrawString(Truncate(g, headers[c], _fTh, Math.Max(14, colWidths[c] - 6)), _fTh, _bWhite,
                    new XRect(x + 3, _y + 5, Math.Max(14, colWidths[c] - 6), 12), fmt);
                x += colWidths[c];
            }
            _y += 20;
        }

        DrawHeaderRow();

        if (rows.Count == 0)
        {
            EnsureSpace(24);
            var g = _gfx!;
            g.DrawRectangle(_pBorder, _bZebra, _margin, _y, _contentWidth, 22);
            g.DrawString(emptyText, _fTd, _bSlate, new XRect(_margin, _y + 6, _contentWidth, 12), XStringFormats.TopCenter);
            _y += 24;
            return;
        }

        var rowLimit = Math.Min(rows.Count, MaxPdfRows);
        if (rows.Count > MaxPdfRows) _rowsTruncated = true;

        for (int r = 0; r < rowLimit; r++)
        {
            var row = rows[r];
            var g = _gfx!;
            var wrappedCells = new List<List<string>>(colCount);
            int maxLines = 1;
            for (int c = 0; c < colCount; c++)
            {
                var val = c < row.Count ? row[c] : "";
                var lines = WrapText(g, val, _fTd, Math.Max(16, colWidths[c] - 6), 2);
                wrappedCells.Add(lines);
                if (lines.Count > maxLines) maxLines = lines.Count;
            }

            double rowH = Math.Max(18, maxLines * 10.5 + 6);
            if (_y + rowH > _bottomLimit)
            {
                StartNewPage();
                DrawHeaderRow();
                g = _gfx!;
            }

            bool isWarn = warnRows != null && r < warnRows.Count && warnRows[r];
            if (isWarn)
                g.DrawRectangle(_bWarnBg, _margin, _y, _contentWidth, rowH);
            else if (r % 2 == 1)
                g.DrawRectangle(_bZebra, _margin, _y, _contentWidth, rowH);

            double x = _margin;
            for (int c = 0; c < colCount; c++)
            {
                bool right = rightAlignCols != null && c < rightAlignCols.Count && rightAlignCols[c];
                var fmt = right ? XStringFormats.TopRight : XStringFormats.TopLeft;
                var brush = (isWarn && c == colCount - 1) ? _bWarnInk : _bInk;
                double cy = _y + 3.5;
                foreach (var line in wrappedCells[c])
                {
                    g.DrawString(line, _fTd, brush, new XRect(x + 3, cy, Math.Max(14, colWidths[c] - 6), 10.5), fmt);
                    cy += 10.5;
                }
                x += colWidths[c];
            }
            g.DrawLine(_pBorder, _margin, _y + rowH, _margin + _contentWidth, _y + rowH);
            _y += rowH;
        }

        if (totalRow != null && totalRow.Count == colCount)
        {
            EnsureSpace(22);
            var g = _gfx!;
            g.DrawRectangle(_pBorder, _bSumBg, _margin, _y, _contentWidth, 20);
            double x = _margin;
            for (int c = 0; c < colCount; c++)
            {
                bool right = rightAlignCols != null && c < rightAlignCols.Count && rightAlignCols[c];
                var fmt = right ? XStringFormats.TopRight : XStringFormats.TopLeft;
                g.DrawString(Truncate(g, totalRow[c], _fTdBold, Math.Max(14, colWidths[c] - 6)), _fTdBold, _bTeal,
                    new XRect(x + 3, _y + 5, Math.Max(14, colWidths[c] - 6), 12), fmt);
                x += colWidths[c];
            }
            _y += 20;
        }

        _y += 6;
    }

    public byte[] Finish()
    {
        _gfx?.Dispose();
        _gfx = null;

        var footerLeftText = _rowsTruncated ? $"{_footerLeft} · {TruncatedFooterNote}" : _footerLeft;
        int total = _pages.Count;
        for (int i = 0; i < total; i++)
        {
            var page = _pages[i];
            using var g = XGraphics.FromPdfPage(page, XGraphicsPdfPageOptions.Append);
            double pw = page.Width.Point;
            double ph = page.Height.Point;
            double fy = ph - _margin - 10;
            g.DrawLine(_pBorder, _margin, fy - 4, pw - _margin, fy - 4);
            g.DrawString(footerLeftText, _fFooter, _bSlate, new XRect(_margin, fy, pw - 2 * _margin - 90, 12), XStringFormats.TopLeft);
            g.DrawString($"Trang {i + 1} / {total}", _fFooter, _bSlate, new XRect(pw - _margin - 90, fy, 90, 12), XStringFormats.TopRight);
        }

        using var ms = new MemoryStream();
        _doc.Save(ms, false);
        return ms.ToArray();
    }

    public void Dispose()
    {
        _gfx?.Dispose();
        _doc.Dispose();
    }

    private static string Truncate(XGraphics g, string text, XFont font, double maxWidth)
    {
        if (string.IsNullOrEmpty(text)) return "";
        if (maxWidth <= 8) return "";
        if (text.Length * font.Size * 0.85 <= maxWidth) return text;
        if (g.MeasureString(text, font).Width <= maxWidth) return text;
        int lo = 1;
        int hi = text.Length - 1;
        int best = 0;
        while (lo <= hi)
        {
            int mid = (lo + hi) >> 1;
            if (g.MeasureString(string.Concat(text.AsSpan(0, mid), "…"), font).Width <= maxWidth)
            {
                best = mid;
                lo = mid + 1;
            }
            else
            {
                hi = mid - 1;
            }
        }
        return best <= 0 ? text[..1] : string.Concat(text.AsSpan(0, best), "…");
    }

    private static List<string> WrapText(XGraphics g, string text, XFont font, double maxWidth, int maxLines)
    {
        var result = new List<string>(maxLines);
        if (string.IsNullOrWhiteSpace(text)) { result.Add(""); return result; }
        var clean = text.Replace('\r', ' ').Replace('\n', ' ').Trim();
        if (clean.Length * font.Size * 0.85 <= maxWidth || g.MeasureString(clean, font).Width <= maxWidth)
        {
            result.Add(clean);
            return result;
        }

        var words = clean.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var cur = "";
        foreach (var w in words)
        {
            var candidate = cur.Length == 0 ? w : $"{cur} {w}";
            if (g.MeasureString(candidate, font).Width <= maxWidth) cur = candidate;
            else
            {
                if (cur.Length > 0)
                {
                    result.Add(cur);
                    if (result.Count >= maxLines)
                    {
                        result[^1] = Truncate(g, result[^1] + " " + w, font, maxWidth);
                        return result;
                    }
                    cur = g.MeasureString(w, font).Width <= maxWidth ? w : Truncate(g, w, font, maxWidth);
                }
                else
                {
                    result.Add(Truncate(g, w, font, maxWidth));
                    if (result.Count >= maxLines) return result;
                    cur = "";
                }
            }
        }
        if (cur.Length > 0 && result.Count < maxLines) result.Add(cur);
        return result.Count == 0 ? [""] : result;
    }

    private sealed class SystemTrueTypeFontResolver : IFontResolver
    {
        private readonly byte[] _regular;
        private readonly byte[] _bold;
        private readonly byte[] _italic;

        public string DefaultFontName => FontFamilyName;

        public SystemTrueTypeFontResolver()
        {
            _regular = LoadFirstFont(
                "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
                "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf",
                @"C:\Windows\Fonts\arial.ttf",
                @"C:\Windows\Fonts\segoeui.ttf",
                @"C:\Windows\Fonts\tahoma.ttf");

            _bold = LoadFirstFontOrNull(
                "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
                "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf",
                @"C:\Windows\Fonts\arialbd.ttf",
                @"C:\Windows\Fonts\segoeuib.ttf",
                @"C:\Windows\Fonts\tahomabd.ttf") ?? _regular;

            _italic = LoadFirstFontOrNull(
                "/usr/share/fonts/truetype/dejavu/DejaVuSans-Oblique.ttf",
                "/usr/share/fonts/truetype/liberation/LiberationSans-Italic.ttf",
                @"C:\Windows\Fonts\ariali.ttf",
                @"C:\Windows\Fonts\segoeuii.ttf") ?? _regular;
        }

        private static byte[] LoadFirstFont(params string[] paths) =>
            LoadFirstFontOrNull(paths) ?? throw new FileNotFoundException($"Không tìm thấy font TrueType Unicode tiếng Việt: {string.Join(", ", paths)}");

        private static byte[]? LoadFirstFontOrNull(params string[] paths)
        {
            foreach (var p in paths)
            {
                if (File.Exists(p)) return File.ReadAllBytes(p);
            }
            return null;
        }

        public byte[] GetFont(string faceName) => faceName switch
        {
            "mw-bold" => _bold,
            "mw-italic" => _italic,
            _ => _regular
        };

        public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic)
        {
            if (isBold) return new FontResolverInfo("mw-bold");
            if (isItalic) return new FontResolverInfo("mw-italic");
            return new FontResolverInfo("mw-regular");
        }
    }
}
