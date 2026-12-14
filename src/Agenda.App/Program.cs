using System.Security.Principal;
using System.Text.Json;
using Agenda.Core;

namespace Agenda.App;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        var demo = args.Contains("--demo", StringComparer.OrdinalIgnoreCase);
        using var identity = WindowsIdentity.GetCurrent();
        using var mutex = new Mutex(true,
            $@"Local\WeeklyOutlookAgenda-{identity.User?.Value}-{demo}", out var firstInstance);
        if (!firstInstance)
        {
            MessageBox.Show("Weekly Outlook Agenda is already running. Use its app icon in the system tray.",
                "Weekly Outlook Agenda");
            return;
        }

        var directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WeeklyOutlookAgenda");
        var store = new SettingsStore(directory);
        AppSettings settings;
        try
        {
            settings = demo ? new() : store.Load();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            MessageBox.Show($"Cannot read settings in {directory}.\n\n{ex.Message}",
                "Weekly Outlook Agenda", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        using var context = new AgendaApplicationContext(store, settings, directory, demo);
        Application.Run(context);
    }
}