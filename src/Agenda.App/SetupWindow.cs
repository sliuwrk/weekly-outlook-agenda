using Agenda.Core;

namespace Agenda.App;

internal sealed class SetupWindow : Form
{
    private readonly TextBox _clientId = new() { Dock = DockStyle.Fill, AccessibleName = "Application client ID" };
    private readonly TextBox _tenant = new() { Dock = DockStyle.Fill, AccessibleName = "Directory tenant" };
    private readonly CheckBox _startup = new()
    {
        Text = "Start automatically when I sign in to Windows", AutoSize = true
    };
    public string ClientId => _clientId.Text.Trim();
    public string Tenant => _tenant.Text.Trim();
    public bool StartWithWindows => _startup.Checked;

    public SetupWindow(AppSettings settings, bool startWithWindows)
    {
        Text = "Connect new Outlook";
        Font = new Font("Segoe UI", 10);
        ClientSize = new Size(700, 460);
        MinimumSize = new Size(680, 500);
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = false;
        _clientId.Text = settings.ClientId;
        _tenant.Text = settings.Tenant;
        _startup.Checked = startWithWindows;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, Padding = new Padding(24), ColumnCount = 2, RowCount = 6
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        for (var i = 0; i < 5; i++)
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        var intro = new Label
        {
            Dock = DockStyle.Fill,
            Text = "New Outlook uses Microsoft Graph, not classic Outlook automation.\n" +
                "Register a public desktop app in Microsoft Entra with redirect URI http://localhost " +
                "and delegated Calendars.ReadBasic permission. No client secret is needed.\n" +
                "Save these IDs, then choose Sign in. See the README for step-by-step setup."
        };
        layout.Controls.Add(intro, 0, 0);
        layout.SetColumnSpan(intro, 2);
        layout.Controls.Add(new Label { Text = "Application (client) ID", AutoSize = true }, 0, 1);
        layout.Controls.Add(_clientId, 1, 1);
        layout.Controls.Add(new Label { Text = "Tenant ID or common", AutoSize = true }, 0, 2);
        layout.Controls.Add(_tenant, 1, 2);
        layout.Controls.Add(_startup, 0, 3);
        layout.SetColumnSpan(_startup, 2);
        var note = new Label
        {
            Text = "Work account: your administrator may need to register or approve the app.",
            AutoSize = true
        };
        layout.Controls.Add(note, 0, 4);
        layout.SetColumnSpan(note, 2);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var save = new Button { Text = "&Save", AutoSize = true };
        var cancel = new Button { Text = "&Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };
        save.Click += (_, _) =>
        {
            if (!Guid.TryParse(ClientId, out var id) || id == Guid.Empty || !AppSettings.IsValidTenant(Tenant))
            {
                MessageBox.Show(this, "Enter a valid client GUID and a tenant GUID, common, organizations, or consumers.",
                    "Check Microsoft app settings", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            DialogResult = DialogResult.OK;
        };
        buttons.Controls.AddRange([save, cancel]);
        layout.Controls.Add(buttons, 0, 5);
        layout.SetColumnSpan(buttons, 2);
        AcceptButton = save;
        CancelButton = cancel;
        Controls.Add(layout);
    }
}
