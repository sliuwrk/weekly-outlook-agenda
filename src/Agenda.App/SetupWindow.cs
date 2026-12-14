namespace Agenda.App;

internal sealed class SetupWindow : Form
{
    private readonly CheckBox _startup = new()
    {
        Text = "Start automatically when I sign in to Windows", AutoSize = true
    };
    public bool StartWithWindows => _startup.Checked;

    public SetupWindow(bool startWithWindows)
    {
        Text = "Weekly Outlook Agenda Options";
        Font = new Font("Segoe UI", 10);
        ClientSize = new Size(650, 310);
        MinimumSize = new Size(630, 290);
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = false;
        _startup.Checked = startWithWindows;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, Padding = new Padding(24), ColumnCount = 1, RowCount = 3
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        var intro = new Label
        {
            Dock = DockStyle.Fill,
            Text = "This app reads calendar items from your classic Outlook profile. " +
                "Open classic Outlook once and finish setting up your work mailbox. " +
                "No Microsoft app registration or Graph permission is needed.\n\n" +
                "The app refreshes the current week whenever the agenda appears. " +
                "See the README for details about which calendars are included."
        };
        layout.Controls.Add(intro, 0, 0);
        layout.Controls.Add(_startup, 0, 1);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var save = new Button { Text = "&Save", DialogResult = DialogResult.OK, AutoSize = true };
        var cancel = new Button { Text = "&Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };
        buttons.Controls.AddRange([save, cancel]);
        layout.Controls.Add(buttons, 0, 2);
        AcceptButton = save;
        CancelButton = cancel;
        Controls.Add(layout);
    }
}
