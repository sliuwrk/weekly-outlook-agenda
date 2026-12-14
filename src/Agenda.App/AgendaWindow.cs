using System.ComponentModel;
using Agenda.Core;

namespace Agenda.App;

public sealed class AgendaWindow : Form
{
    private readonly Label _week = new() { Dock = DockStyle.Fill, AutoSize = true };
    private readonly Label _status = new() { Name = "Status", Dock = DockStyle.Fill, Padding = new Padding(4, 10, 4, 0) };
    private readonly DataGridView _grid = new()
    {
        Name = "Appointments", Dock = DockStyle.Fill, ReadOnly = true, AutoGenerateColumns = false,
        AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
        RowHeadersVisible = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false, BackgroundColor = Color.White, BorderStyle = BorderStyle.None,
        AccessibleName = "This week's appointments"
    };
    public event EventHandler? RefreshRequested;
    public event EventHandler? SignInRequested;
    public event EventHandler? SetupRequested;
    public event EventHandler? DismissRequested;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsExiting { get; set; }

    public AgendaWindow()
    {
        Text = "Weekly Outlook Agenda";
        Font = new Font("Segoe UI", 10);
        BackColor = Color.FromArgb(246, 248, 252);
        ClientSize = new Size(1060, 620);
        MinimumSize = new Size(820, 440);
        StartPosition = FormStartPosition.CenterScreen;
        Icon = SystemIcons.Application;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, Padding = new Padding(24), ColumnCount = 1, RowCount = 5
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        layout.Controls.Add(new Label
        {
            Text = "Your week at a glance", Font = new Font("Segoe UI", 22, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 58, 96), Dock = DockStyle.Fill
        }, 0, 0);
        layout.Controls.Add(_week, 0, 1);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill };
        AddButton(buttons, "&Refresh", () => RefreshRequested?.Invoke(this, EventArgs.Empty));
        AddButton(buttons, "&Sign in / switch account", () => SignInRequested?.Invoke(this, EventArgs.Empty));
        AddButton(buttons, "Se&tup", () => SetupRequested?.Invoke(this, EventArgs.Empty));
        AddButton(buttons, "&Dismiss for today", () => DismissRequested?.Invoke(this, EventArgs.Empty));
        layout.Controls.Add(buttons, 0, 2);
        AddColumn("Date", 130);
        AddColumn("Time", 180);
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Appointment", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 200
        });
        AddColumn("Location", 165);
        AddColumn("Calendar", 125);
        _grid.RowTemplate.Height = 36;
        _grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(242, 246, 252);
        layout.Controls.Add(_grid, 0, 3);
        layout.Controls.Add(_status, 0, 4);
        Controls.Add(layout);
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

    private static void AddButton(Control panel, string text, Action action)
    {
        var button = new Button { Text = text, AutoSize = true, Height = 34, Padding = new Padding(6, 0, 6, 0) };
        button.Click += (_, _) => action();
        panel.Controls.Add(button);
    }

    private void AddColumn(string name, int width) =>
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = name, Width = width });

    public void BeginRefresh(WeekRange week, bool demo)
    {
        _week.Text = $"{week.Start:MMM d} - {week.End.AddDays(-1):MMM d, yyyy}  |  " +
            $"{TimeZoneInfo.Local.DisplayName}" + (demo ? "  |  DEMO DATA" : "");
        _grid.Rows.Clear();
        _status.ForeColor = SystemColors.ControlText;
        _status.Text = "Refreshing Outlook appointments...";
    }

    public void ShowAppointments(IReadOnlyList<Appointment> appointments, DateTime refreshedAt)
    {
        _grid.Rows.Clear();
        foreach (var item in appointments)
        {
            var start = item.Start.ToLocalTime();
            var end = item.End.ToLocalTime();
            var date = start.ToString("ddd, MMM d");
            string time;
            if (item.IsAllDay)
            {
                time = "All day";
                var lastDay = end.AddTicks(-1).Date;
                if (lastDay > start.Date)
                    date += $" - {lastDay:MMM d}";
            }
            else
            {
                time = start.Date == end.Date ? $"{start:t} - {end:t}" : $"{start:t} - {end:MMM d}, {end:t}";
            }
            _grid.Rows.Add(date, time, item.Subject, item.Location, item.Calendar);
        }
        _status.ForeColor = SystemColors.ControlText;
        _status.Text = (appointments.Count == 0 ? "No appointments this week." : $"{appointments.Count} appointments.") +
            $" Refreshed at {refreshedAt:T}.\nDaily display: 8:00-8:30 AM. Closing or Escape dismisses for today.";
    }

    public void ShowError(string message)
    {
        _grid.Rows.Clear();
        _status.ForeColor = Color.Firebrick;
        _status.Text = message;
    }

    public void ClearAppointments() => _grid.Rows.Clear();
}
