using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using Agenda.Core;

namespace Agenda.App;

public sealed class AgendaWindow : Form
{
    private const int WmNcLButtonDown = 0xA1;
    private const int HtCaption = 2;
    private const int CsDropShadow = 0x20000;
    private static readonly Color[] DayColors =
    [
        Color.FromArgb(124, 77, 255),  // Sunday
        Color.FromArgb(244, 81, 108),  // Monday
        Color.FromArgb(255, 145, 0),   // Tuesday
        Color.FromArgb(0, 168, 120),   // Wednesday
        Color.FromArgb(0, 145, 234),   // Thursday
        Color.FromArgb(214, 51, 160),  // Friday
        Color.FromArgb(70, 90, 220)    // Saturday
    ];

    private readonly Label _week = new()
    {
        AutoSize = false, Location = new Point(14, 32), Size = new Size(260, 18),
        ForeColor = Color.White, BackColor = Color.Transparent,
        Font = new Font("Segoe UI", 8.5f)
    };
    private readonly Label _status = new()
    {
        Name = "Status", Dock = DockStyle.Bottom, Height = 26, Padding = new Padding(12, 0, 8, 0),
        TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 8.5f),
        BackColor = Color.FromArgb(244, 245, 250), ForeColor = Color.FromArgb(70, 72, 90),
        AutoEllipsis = true
    };
    private readonly AgendaList _list = new()
    {
        Name = "Appointments", Dock = DockStyle.Fill, AccessibleName = "This week's appointments"
    };
    public event EventHandler? RefreshRequested;
    public event EventHandler? OptionsRequested;
    public event EventHandler? DismissRequested;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsExiting { get; set; }

    public AgendaWindow()
    {
        Text = "Weekly Outlook Agenda";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        Font = new Font("Segoe UI", 9.5f);
        BackColor = Color.White;
        ClientSize = new Size(380, 520);
        StartPosition = FormStartPosition.Manual;
        Icon = AppIcon.Load(SystemInformation.IconSize);

        var header = new GradientPanel { Dock = DockStyle.Top, Height = 58 };
        header.MouseDown += (_, e) => BeginDrag(e);
        var title = new Label
        {
            Text = "This week", AutoSize = true, Location = new Point(12, 6), BackColor = Color.Transparent,
            ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 13f)
        };
        title.MouseDown += (_, e) => BeginDrag(e);
        _week.MouseDown += (_, e) => BeginDrag(e);
        header.Controls.Add(title);
        header.Controls.Add(_week);
        AddHeaderButton(header, "\u2715", "Dismiss for today (Esc)", 34, () => DismissRequested?.Invoke(this, EventArgs.Empty));
        AddHeaderButton(header, "\u2699", "Options", 68, () => OptionsRequested?.Invoke(this, EventArgs.Empty));
        AddHeaderButton(header, "\u21BB", "Refresh", 102, () => RefreshRequested?.Invoke(this, EventArgs.Empty));

        Controls.Add(_list);
        Controls.Add(_status);
        Controls.Add(header);
        Paint += (_, e) =>
        {
            using var pen = new Pen(Color.FromArgb(200, 202, 220));
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        };
        FormClosing += (_, e) =>
        {
            if (!IsExiting && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                DismissRequested?.Invoke(this, EventArgs.Empty);
            }
        };
        KeyPreview = true;
        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape)
            {
                e.Handled = true;
                DismissRequested?.Invoke(this, EventArgs.Empty);
            }
        };
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ClassStyle |= CsDropShadow;
            return cp;
        }
    }

    protected override bool ShowWithoutActivation => false;

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        var rounded = 2; // DWMWCP_ROUND; ignored on systems without Windows 11 corner support.
        _ = DwmSetWindowAttribute(Handle, 33, ref rounded, sizeof(int));
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible)
        {
            var area = Screen.FromPoint(Cursor.Position).WorkingArea;
            Location = new Point(area.Right - Width - 16, area.Bottom - Height - 16);
        }
    }

    public void Reveal()
    {
        if (WindowState == FormWindowState.Minimized)
            WindowState = FormWindowState.Normal;
        Show();
        TopMost = true;
        BringToFront();
        Activate();
    }

    private void BeginDrag(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
            return;
        ReleaseCapture();
        SendMessage(Handle, WmNcLButtonDown, HtCaption, 0);
    }

    private static void AddHeaderButton(Control header, string glyph, string tip, int rightOffset, Action action)
    {
        var label = new Label
        {
            Text = glyph, Size = new Size(30, 30), TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.White, BackColor = Color.Transparent, Cursor = Cursors.Hand,
            Font = new Font("Segoe UI Symbol", 12f), AccessibleName = tip, AccessibleRole = AccessibleRole.PushButton,
            Location = new Point(380 - rightOffset - 8, 6)
        };
        label.MouseEnter += (_, _) => label.BackColor = Color.FromArgb(70, 255, 255, 255);
        label.MouseLeave += (_, _) => label.BackColor = Color.Transparent;
        label.Click += (_, _) => action();
        new ToolTip().SetToolTip(label, tip);
        header.Controls.Add(label);
    }

    public void BeginRefresh(WeekRange week, bool demo)
    {
        _week.Text = $"{week.Start:MMM d} - {week.End.AddDays(-1):MMM d, yyyy}" + (demo ? "  \u2022  DEMO" : "");
        _list.SetEntries([]);
        _status.ForeColor = Color.FromArgb(70, 72, 90);
        _status.Text = "Refreshing Outlook appointments...";
    }

    public void ShowAppointments(IReadOnlyList<Appointment> appointments, DateTime refreshedAt)
    {
        var entries = new List<AgendaEntry>();
        var today = DateTime.Today;
        foreach (var day in appointments.GroupBy(a => a.Start.ToLocalTime().Date).OrderBy(g => g.Key))
        {
            var accent = DayColors[(int)day.Key.DayOfWeek];
            var label = day.Key == today ? "Today" : day.Key == today.AddDays(1) ? "Tomorrow" : $"{day.Key:dddd}";
            entries.Add(new AgendaEntry(true, $"{label}  \u00B7  {day.Key:MMM d}", day.Count().ToString(), "", accent));
            foreach (var item in day)
            {
                var start = item.Start.ToLocalTime();
                var end = item.End.ToLocalTime();
                string time;
                if (item.IsAllDay)
                {
                    time = "All day";
                    var lastDay = end.AddTicks(-1).Date;
                    if (lastDay > start.Date)
                        time += $" until {lastDay:MMM d}";
                }
                else
                {
                    time = start.Date == end.Date ? $"{start:t} - {end:t}" : $"{start:t} - {end:MMM d}, {end:t}";
                }
                entries.Add(new AgendaEntry(false, item.Subject, time, item.Location, accent));
            }
        }
        _list.SetEntries(entries);
        FitHeight();
        _status.ForeColor = Color.FromArgb(70, 72, 90);
        var updated = refreshedAt.Date == DateTime.Today ? refreshedAt.ToString("t") : refreshedAt.ToString("ddd t");
        _status.Text = (appointments.Count == 0 ? "No upcoming appointments this week." : $"{appointments.Count} upcoming.") +
            $" Updated {updated}";
    }

    private void FitHeight()
    {
        const int chrome = 58 + 26;
        var target = Math.Clamp(chrome + _list.ContentHeight, 170, 520);
        if (target == Height)
            return;
        var bottom = Bottom;
        Height = target;
        if (Visible)
            Top = bottom - Height;
    }

    public void ShowError(string message)
    {
        _list.SetEntries([]);
        FitHeight();
        _status.ForeColor = Color.Firebrick;
        _status.Text = message;
    }

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    private sealed class GradientPanel : Panel
    {
        public GradientPanel() => DoubleBuffered = true;

        protected override void OnPaint(PaintEventArgs e)
        {
            using var brush = new LinearGradientBrush(ClientRectangle, Color.FromArgb(94, 53, 230),
                Color.FromArgb(236, 64, 140), LinearGradientMode.Horizontal);
            var blend = new ColorBlend
            {
                Colors = [Color.FromArgb(94, 53, 230), Color.FromArgb(214, 51, 160), Color.FromArgb(255, 126, 60)],
                Positions = [0f, 0.55f, 1f]
            };
            brush.InterpolationColors = blend;
            e.Graphics.FillRectangle(brush, ClientRectangle);
        }
    }
}
