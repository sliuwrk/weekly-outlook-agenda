namespace Agenda.App;

internal sealed class SetupWindow : Form
{
    private readonly CheckBox _startup = new()
    {
        Text = "Start automatically when I sign in to Windows", AutoSize = true
    };
    public bool StartWithWindows => _startup.Checked;
    private readonly DateTimePicker _start = new()
    {
        Format = DateTimePickerFormat.Custom, CustomFormat = "h:mm tt", ShowUpDown = true, Width = 120,
        AccessibleName = "Daily start time"
    };
    public TimeOnly StartTime => TimeOnly.FromDateTime(_start.Value);

    public SetupWindow(bool startWithWindows, TimeOnly startTime)
    {
        Text = "Weekly Outlook Agenda Options";
        Font = new Font("Segoe UI", 10);
        ClientSize = new Size(650, 350);
        MinimumSize = new Size(630, 330);
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = false;
        _startup.Checked = startWithWindows;
        _start.Value = DateTime.Today.Add(startTime.ToTimeSpan());

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, Padding = new Padding(24), ColumnCount = 1, RowCount = 4
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        var intro = new Label
        {
            Dock = DockStyle.Fill,
            Text = "This app reads calendar items from your classic Outlook profile. " +
                "Open classic Outlook once and finish setting up your work mailbox. " +
                "No Microsoft app registration or Graph permission is needed.\n\n" +
                "The app refreshes the upcoming appointments of the current week whenever the agenda appears. " +
                "The agenda stays on top until you dismiss it. " +
                "See the README for details about which calendars are included."
        };
        layout.Controls.Add(intro, 0, 0);
        var startRow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        startRow.Controls.Add(new Label { Text = "Show the agenda each day at:", AutoSize = true, Margin = new Padding(0, 6, 8, 0) });
        startRow.Controls.Add(_start);
        layout.Controls.Add(startRow, 0, 1);
        layout.Controls.Add(_startup, 0, 2);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var save = new Button { Text = "&Save", DialogResult = DialogResult.OK, AutoSize = true };
        var cancel = new Button { Text = "&Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };
        buttons.Controls.AddRange([save, cancel]);
        layout.Controls.Add(buttons, 0, 3);
        AcceptButton = save;
        CancelButton = cancel;
        Controls.Add(layout);
    }
}
