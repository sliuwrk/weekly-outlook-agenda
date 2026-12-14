namespace Agenda.App;

public sealed record AgendaEntry(bool IsHeader, string Title, string Detail, string Location, Color Accent);

public sealed class AgendaList : ScrollableControl
{
    private const int HeaderHeight = 28;
    private const int RowHeight = 48;
    private readonly List<AgendaEntry> _entries = [];

    public AgendaList()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        AutoScroll = true;
        BackColor = Color.White;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
    }

    public IReadOnlyList<AgendaEntry> Entries => _entries;

    public int ContentHeight => _entries.Sum(HeightOf);

    public void SetEntries(IEnumerable<AgendaEntry> entries)
    {
        _entries.Clear();
        _entries.AddRange(entries);
        AutoScrollPosition = Point.Empty;
        AutoScrollMinSize = new Size(0, _entries.Sum(HeightOf));
        Invalidate();
    }

    private static int HeightOf(AgendaEntry entry) => entry.IsHeader ? HeaderHeight : RowHeight;

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        var y = AutoScrollPosition.Y;
        using var bold = new Font("Segoe UI Semibold", 9.5f);
        using var small = new Font("Segoe UI", 8.5f);
        using var smallBold = new Font("Segoe UI Semibold", 8.5f);
        foreach (var entry in _entries)
        {
            var height = HeightOf(entry);
            var bounds = new Rectangle(0, y, ClientSize.Width, height);
            y += height;
            if (bounds.Bottom < 0 || bounds.Top > ClientSize.Height)
                continue;
            if (entry.IsHeader)
                DrawHeader(g, bounds, entry, bold, smallBold);
            else
                DrawRow(g, bounds, entry, bold, small, smallBold);
        }
    }

    private static void DrawHeader(Graphics g, Rectangle bounds, AgendaEntry entry, Font bold, Font small)
    {
        using var brush = new SolidBrush(entry.Accent);
        g.FillRectangle(brush, bounds);
        var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
        var inner = Rectangle.Inflate(bounds, -12, 0);
        TextRenderer.DrawText(g, entry.Title, bold, inner, Color.White, flags);
        TextRenderer.DrawText(g, entry.Detail, small, inner, Color.White, flags | TextFormatFlags.Right);
    }

    private static void DrawRow(Graphics g, Rectangle bounds, AgendaEntry entry, Font bold, Font small, Font smallBold)
    {
        using var tint = new SolidBrush(Blend(entry.Accent, Color.White, 0.90));
        g.FillRectangle(tint, bounds);
        using var bar = new SolidBrush(entry.Accent);
        g.FillRectangle(bar, bounds.X, bounds.Y, 5, bounds.Height - 1);
        using var divider = new Pen(Blend(entry.Accent, Color.White, 0.75));
        g.DrawLine(divider, bounds.X, bounds.Bottom - 1, bounds.Right, bounds.Bottom - 1);

        var flags = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.Left | TextFormatFlags.NoPadding;
        var width = bounds.Width - 24;
        TextRenderer.DrawText(g, entry.Title, bold, new Rectangle(16, bounds.Y + 6, width, 20),
            Color.FromArgb(32, 33, 36), flags);
        var timeSize = TextRenderer.MeasureText(g, entry.Detail, smallBold, new Size(width, 18), flags);
        TextRenderer.DrawText(g, entry.Detail, smallBold, new Rectangle(16, bounds.Y + 27, timeSize.Width, 18),
            Darken(entry.Accent), flags);
        if (entry.Location.Length > 0 && timeSize.Width + 8 < width)
        {
            TextRenderer.DrawText(g, "\u00B7 " + entry.Location, small,
                new Rectangle(16 + timeSize.Width + 6, bounds.Y + 27, width - timeSize.Width - 6, 18),
                Color.FromArgb(96, 99, 104), flags);
        }
    }

    internal static Color Blend(Color color, Color with, double amount) => Color.FromArgb(
        (int)(color.R + (with.R - color.R) * amount),
        (int)(color.G + (with.G - color.G) * amount),
        (int)(color.B + (with.B - color.B) * amount));

    private static Color Darken(Color color) => Blend(color, Color.Black, 0.2);
}
